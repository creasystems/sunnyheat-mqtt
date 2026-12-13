//-------------------------------------------------------------------------------------------------------
// <copyright file="HeaterGatewayService.cs" company="CREA SYSTEMS Electronic GmbH">
// Copyright (c) CREA SYSTEMS Electronic GmbH. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------------

#region Namespaces

using System.Collections.Concurrent;
using CreaSystems.MqttBroker.Web.Models;
using CreaSystems.MqttBroker.Web.Services;
using CreaSystems.Examples.WebApp.Core.Models;
using CreaSystems.Examples.WebApp.Core.Models.Protocol;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

#endregion

namespace CreaSystems.Examples.WebApp.Core.Services
{
    /// <summary>
    /// Subscribes to every room, keeps the latest heater values and publishes commands.
    /// </summary>
    public sealed class HeaterGatewayService : IHostedService, IAsyncDisposable
    {
        #region Variables

        /// <summary>
        /// The step size used when rounding target temperatures.
        /// </summary>
        private const double _targetTempStep = 0.5;

        /// <summary>
        /// The MQTT client identifier of the gateway.
        /// </summary>
        private const string _clientId = "sunnyheat-gateway";

        /// <summary>
        /// The room repository.
        /// </summary>
        private readonly RoomRepository _rooms;

        /// <summary>
        /// The heater options.
        /// </summary>
        private readonly HeaterOptions _options;

        /// <summary>
        /// The broker options.
        /// </summary>
        private readonly BrokerOptions _brokerOptions;

        /// <summary>
        /// The TLS certificate of the embedded broker.
        /// </summary>
        private readonly BrokerCertificate _brokerCertificate;

        /// <summary>
        /// The logger.
        /// </summary>
        private readonly ILogger<HeaterGatewayService> _logger;

        /// <summary>
        /// The MQTT client used for subscriptions and publishes.
        /// </summary>
        private readonly MqttClientService _client;

        /// <summary>
        /// The cached heater state keyed by room identifier.
        /// </summary>
        private readonly ConcurrentDictionary<Guid, HeaterState> _states = new();

        /// <summary>
        /// The timer that periodically checks for offline heaters.
        /// </summary>
        private readonly PeriodicTimer _offlineTimer;

        #endregion

        #region Constructors

        /// <summary>
        /// Initializes a new instance of the <see cref="HeaterGatewayService"/> class.
        /// </summary>
        /// <param name="rooms">The room repository.</param>
        /// <param name="options">The heater options.</param>
        /// <param name="brokerOptions">The broker options.</param>
        /// <param name="brokerCertificate">The TLS certificate of the embedded broker.</param>
        /// <param name="clientFactory">The MQTT client factory.</param>
        /// <param name="logger">The logger.</param>
        public HeaterGatewayService(
            RoomRepository rooms,
            IOptions<HeaterOptions> options,
            IOptions<BrokerOptions> brokerOptions,
            BrokerCertificate brokerCertificate,
            MqttClientServiceFactory clientFactory,
            ILogger<HeaterGatewayService> logger)
        {
            ArgumentNullException.ThrowIfNull(rooms);
            ArgumentNullException.ThrowIfNull(options);
            ArgumentNullException.ThrowIfNull(brokerOptions);
            ArgumentNullException.ThrowIfNull(brokerCertificate);
            ArgumentNullException.ThrowIfNull(clientFactory);
            ArgumentNullException.ThrowIfNull(logger);

            _rooms = rooms;
            _options = options.Value;
            _brokerOptions = brokerOptions.Value;
            _brokerCertificate = brokerCertificate;
            _logger = logger;
            _client = clientFactory.Create();
            _offlineTimer = new PeriodicTimer(TimeSpan.FromSeconds(Math.Max(1, _options.OfflineAfterSeconds / 2)));
        }

        #endregion

        #region Events

        /// <summary>
        /// Raised when the cached state of a heater changed. The argument is the room identifier.
        /// </summary>
        public event Func<Guid, Task>? HeaterStateChanged;

        #endregion

        #region Methods

        /// <summary>
        /// Returns the cached state of a heater.
        /// </summary>
        /// <param name="roomId">The room identifier.</param>
        /// <returns>The state, or <see langword="null"/> when nothing was received yet.</returns>
        public HeaterState? GetState(Guid roomId)
            => _states.TryGetValue(roomId, out HeaterState? state) ? state : null;

        /// <inheritdoc />
        public async Task StartAsync(CancellationToken cancellationToken)
        {
            _client.MessageReceived += HandleMessageAsync;
            _client.ConnectionStateChanged += OnBrokerConnectionChangedAsync;
            _rooms.RoomsChanged += SynchronizeSubscriptionsAsync;

            try
            {
                await _client.ConnectAsync(CreateClientSettings(), cancellationToken);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Heater gateway could not connect. Reconnect stays active.");
            }

            _ = WatchOfflineHeatersAsync();
        }

        /// <inheritdoc />
        public async Task StopAsync(CancellationToken cancellationToken)
        {
            _rooms.RoomsChanged -= SynchronizeSubscriptionsAsync;
            _client.ConnectionStateChanged -= OnBrokerConnectionChangedAsync;
            _client.MessageReceived -= HandleMessageAsync;
            _offlineTimer.Dispose();
            await _client.DisposeAsync();
        }

        /// <summary>
        /// Publishes a target temperature, rounded to 0.5 and limited to the configured range.
        /// </summary>
        /// <param name="roomId">The room identifier.</param>
        /// <param name="targetTemp">The requested temperature.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
        public async Task SendTargetTemperatureAsync(Guid roomId, double targetTemp, CancellationToken cancellationToken = default)
        {
            double clamped = Math.Clamp(targetTemp, _options.MinTargetTemp, _options.MaxTargetTemp);
            double rounded = Math.Round(clamped / _targetTempStep) * _targetTempStep;

            await PublishAsync(
                roomId,
                new HeaterMessage<SetTempValue>
                {
                    Key = HeaterMessageKeys.SetTemp,
                    Value = new SetTempValue { TargetTemp = rounded },
                },
                cancellationToken);
        }

        /// <summary>
        /// Publishes a light command.
        /// </summary>
        /// <param name="roomId">The room identifier.</param>
        /// <param name="lightOn">A value indicating whether the light is switched on.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
        public Task SendLightAsync(Guid roomId, bool lightOn, CancellationToken cancellationToken = default)
            => PublishAsync(
                roomId,
                new HeaterMessage<SetLightValue>
                {
                    Key = HeaterMessageKeys.SetLight,
                    Value = new SetLightValue { Light = lightOn ? 1 : 0 },
                },
                cancellationToken);

        /// <summary>
        /// Requests the device information of a heater.
        /// </summary>
        /// <param name="roomId">The room identifier.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
        public Task RequestDeviceInfoAsync(Guid roomId, CancellationToken cancellationToken = default)
            => PublishGetAsync(roomId, HeaterMessageKeys.GetDeviceInfo, cancellationToken);

        /// <summary>
        /// Requests current temperatures and output state from a heater.
        /// </summary>
        /// <param name="roomId">The room identifier.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
        public Task RequestCurrentStateAsync(Guid roomId, CancellationToken cancellationToken = default)
            => PublishGetAsync(roomId, HeaterMessageKeys.GetCurrentState, cancellationToken);

        /// <summary>
        /// Requests every daily plan entry of one calendar week.
        /// </summary>
        /// <param name="roomId">The room identifier.</param>
        /// <param name="calendarWeek">The calendar week, from 1 to 53.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
        public async Task RequestDailyPlanAsync(Guid roomId, int calendarWeek, CancellationToken cancellationToken = default)
        {
            int week = Math.Clamp(calendarWeek, 1, 53);
            HeaterState state = _states.GetOrAdd(roomId, _ => new HeaterState());
            state.DailyPlanWeek = week;
            state.DailyPlanRefreshPending = true;

            await PublishAsync(
                roomId,
                new HeaterMessage<int>
                {
                    Key = HeaterMessageKeys.GetDailyPlan,
                    Value = week,
                },
                cancellationToken);
        }

        /// <summary>
        /// Adds, edits or removes one daily plan entry, then requests that week again.
        /// </summary>
        /// <param name="roomId">The room identifier.</param>
        /// <param name="entry">The entry. Index <see cref="DailyPlanIndexes.Add"/> adds, <see cref="DailyPlanIndexes.Remove"/> removes.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
        public async Task EditDailyPlanAsync(Guid roomId, DailyPlanEntry entry, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(entry);
            entry.CalendarWeek = Math.Clamp(entry.CalendarWeek, 1, 53);
            entry.Hour = Math.Clamp(entry.Hour, 0, 23);
            entry.Minute = Math.Clamp(entry.Minute, 0, 59);
            entry.Temperature = Math.Round(Math.Clamp(entry.Temperature, _options.MinTargetTemp, _options.MaxTargetTemp) / _targetTempStep) * _targetTempStep;

            await PublishAsync(
                roomId,
                new HeaterMessage<DailyPlanEntry>
                {
                    Key = HeaterMessageKeys.EditDailyPlan,
                    Value = entry,
                },
                cancellationToken);

            await Task.Delay(TimeSpan.FromMilliseconds(800), cancellationToken);
            await RequestDailyPlanAsync(roomId, entry.CalendarWeek, cancellationToken);
        }

        /// <summary>
        /// Requests <c>currentState</c> and <c>deviceInfo</c> from one heater.
        /// </summary>
        /// <param name="roomId">The room identifier.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
        public async Task RequestHeaterSnapshotAsync(Guid roomId, CancellationToken cancellationToken = default)
        {
            await RequestCurrentStateAsync(roomId, cancellationToken);
            await RequestDeviceInfoAsync(roomId, cancellationToken);
        }

        /// <summary>
        /// Requests fresh values from every configured room.
        /// </summary>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
        public async Task RequestAllHeaterSnapshotsAsync(CancellationToken cancellationToken = default)
        {
            if (!_client.IsConnected)
            {
                return;
            }

            foreach (Room room in await _rooms.GetAllAsync(cancellationToken))
            {
                await RequestHeaterSnapshotAsync(room.Id, cancellationToken);
            }
        }

        /// <inheritdoc />
        public ValueTask DisposeAsync() => _client.DisposeAsync();

        /// <summary>
        /// Builds local client settings for the in-process broker (always plain MQTT on loopback).
        /// </summary>
        /// <returns>The MQTT client settings.</returns>
        private MqttClientSettings CreateClientSettings()
        {
            if (_brokerOptions.Tls.Enabled && _brokerCertificate.Certificate is null)
            {
                _logger.LogWarning(
                    "TLS endpoint is not available ({LoadError}). External heaters need port {TlsPort} when TLS is fixed.",
                    _brokerCertificate.LoadError ?? "no certificate",
                    _brokerOptions.Tls.Port);
            }

            return new MqttClientSettings
            {
                Host = "localhost",
                Port = _brokerOptions.Port,
                ClientId = _clientId,
                CleanSession = true,
                UseTls = false,
                UserName = string.Empty,
                Password = string.Empty,
            };
        }

        /// <summary>
        /// Publishes an empty get-request.
        /// </summary>
        /// <param name="roomId">The room identifier.</param>
        /// <param name="key">The message key.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
        private Task PublishGetAsync(Guid roomId, string key, CancellationToken cancellationToken)
            => PublishAsync(
                roomId,
                new HeaterMessage<object> { Key = key, Value = new object() },
                cancellationToken);

        /// <summary>
        /// Fills device type and identifier and publishes the message.
        /// </summary>
        /// <typeparam name="TValue">The value type.</typeparam>
        /// <param name="roomId">The room identifier.</param>
        /// <param name="message">The message to publish.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
        private async Task PublishAsync<TValue>(
            Guid roomId,
            HeaterMessage<TValue> message,
            CancellationToken cancellationToken)
        {
            Room room = await _rooms.GetAsync(roomId, cancellationToken)
                ?? throw new InvalidOperationException($"Room {roomId} does not exist.");

            message.Type = room.DeviceType;
            message.DeviceId = room.DeviceId;

            await _client.PublishAsync(
                room.PublishTopic,
                HeaterMessageParser.Write(message),
                room.PublishQos,
                room.PublishRetain,
                cancellationToken);
        }

        /// <summary>
        /// Aligns the subscriptions with the current rooms.
        /// </summary>
        /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
        private async Task SynchronizeSubscriptionsAsync()
        {
            IReadOnlyList<Room> rooms = await _rooms.GetAllAsync();
            HashSet<string> wanted = new(StringComparer.Ordinal);

            foreach (Room room in rooms)
            {
                if (string.IsNullOrWhiteSpace(room.SubscribeTopic) || !wanted.Add(room.SubscribeTopic))
                {
                    continue;
                }

                await _client.SubscribeAsync(room.SubscribeTopic, room.SubscribeQos);
            }

            await RequestAllHeaterSnapshotsAsync();
        }

        /// <summary>
        /// Resubscribes and requests values after the gateway MQTT client connected.
        /// </summary>
        /// <param name="connected">A value indicating whether the client is connected.</param>
        /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
        private async Task OnBrokerConnectionChangedAsync(bool connected)
        {
            if (!connected)
            {
                return;
            }

            await SynchronizeSubscriptionsAsync();
        }

        /// <summary>
        /// Updates the cached state from one incoming message.
        /// </summary>
        /// <param name="message">The received MQTT message.</param>
        /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
        private async Task HandleMessageAsync(MqttReceivedMessage message)
        {
            try
            {
                await HandleMessageCoreAsync(message);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Failed to process heater message on {Topic}.", message.Topic);
            }
        }

        /// <summary>
        /// Parses one heater payload and updates the in-memory state.
        /// </summary>
        /// <param name="message">The received MQTT message.</param>
        /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
        private async Task HandleMessageCoreAsync(MqttReceivedMessage message)
        {
            if (!HeaterMessageParser.TryReadEnvelope(message.Payload, out string key, out int type, out int deviceId))
            {
                if (HeaterMessageParser.TryReadDailyPlanEntry(message.Payload, out DailyPlanEntry? bareEntry) && bareEntry is not null)
                {
                    Room? bareRoom = (await _rooms.GetAllAsync())
                        .FirstOrDefault(candidate => candidate.SubscribeTopic == message.Topic);
                    if (bareRoom is not null)
                    {
                        ApplyDailyPlanEntry(bareRoom.Id, message.ReceivedAt, bareEntry);
                        await NotifyStateChangedAsync(bareRoom.Id);
                    }

                    return;
                }

                _logger.LogWarning("Discarded invalid heater payload on {Topic}.", message.Topic);
                return;
            }

            if (type != HeaterDeviceTypes.InfraredHeater)
            {
                _logger.LogWarning("Discarded message with unknown device type {DeviceType}.", type);
                return;
            }

            Room? room = (await _rooms.GetAllAsync())
                .FirstOrDefault(candidate => candidate.SubscribeTopic == message.Topic);
            if (room is null)
            {
                return;
            }

            if (room.DeviceId != deviceId)
            {
                _logger.LogWarning(
                    "Discarded message on {Topic}: deviceId {DeviceId} does not match room {RoomId}.",
                    message.Topic,
                    deviceId,
                    room.DeviceId);
                return;
            }

            HeaterState state = _states.GetOrAdd(room.Id, _ => new HeaterState());
            bool wasOnline = state.IsOnline;
            state.LastSeenAt = message.ReceivedAt;
            state.IsOnline = true;

            switch (key)
            {
                case HeaterMessageKeys.CurrentState:
                    state.CurrentState = HeaterMessageParser.ReadValue<CurrentStateValue>(message.Payload);
                    break;
                case HeaterMessageKeys.DeviceInfo:
                    state.DeviceInfo = HeaterMessageParser.ReadValue<DeviceInfoValue>(message.Payload);
                    break;
                case HeaterMessageKeys.DailyPlan:
                case HeaterMessageKeys.GetDailyPlan:
                case HeaterMessageKeys.EditDailyPlan:
                    if (!HeaterMessageParser.TryReadDailyPlanEntry(message.Payload, out DailyPlanEntry? entry) || entry is null || entry.Index < 0)
                    {
                        return;
                    }

                    ApplyDailyPlanEntry(room.Id, message.ReceivedAt, entry);
                    break;
                default:
                    if (HeaterMessageParser.TryReadDailyPlanEntry(message.Payload, out DailyPlanEntry? planned) && planned is not null && planned.Index >= 0)
                    {
                        ApplyDailyPlanEntry(room.Id, message.ReceivedAt, planned);
                        break;
                    }

                    _logger.LogWarning("Discarded message with unknown key {Key}.", key);
                    return;
            }

            await NotifyStateChangedAsync(room.Id);

            if (!wasOnline)
            {
                await RequestHeaterSnapshotAsync(room.Id);
            }
        }

        /// <summary>
        /// Stores one daily plan entry, replacing an existing row with the same index.
        /// </summary>
        /// <param name="roomId">The room identifier.</param>
        /// <param name="receivedAt">The time the message was received.</param>
        /// <param name="entry">The daily plan entry.</param>
        private void ApplyDailyPlanEntry(Guid roomId, DateTimeOffset receivedAt, DailyPlanEntry entry)
        {
            HeaterState state = _states.GetOrAdd(roomId, _ => new HeaterState());
            if (entry.Index < 0)
            {
                return;
            }

            state.LastSeenAt = receivedAt;
            state.IsOnline = true;
            if (state.DailyPlanWeek is null)
            {
                state.DailyPlanWeek = entry.CalendarWeek;
            }

            if (state.DailyPlanRefreshPending)
            {
                state.DailyPlan.Clear();
                state.DailyPlanRefreshPending = false;
            }

            int existing = state.DailyPlan.FindIndex(candidate => candidate.Index == entry.Index);
            if (existing >= 0)
            {
                state.DailyPlan[existing] = entry;
            }
            else
            {
                state.DailyPlan.Add(entry);
            }

            state.DailyPlan.Sort(static (left, right) =>
            {
                int week = left.CalendarWeek.CompareTo(right.CalendarWeek);
                if (week != 0)
                {
                    return week;
                }

                int day = left.Weekday.CompareTo(right.Weekday);
                if (day != 0)
                {
                    return day;
                }

                int hour = left.Hour.CompareTo(right.Hour);
                return hour != 0 ? hour : left.Minute.CompareTo(right.Minute);
            });
        }

        /// <summary>
        /// Marks heaters as offline once their timeout elapsed.
        /// </summary>
        /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
        private async Task WatchOfflineHeatersAsync()
        {
            TimeSpan timeout = TimeSpan.FromSeconds(_options.OfflineAfterSeconds);

            while (await _offlineTimer.WaitForNextTickAsync())
            {
                foreach (KeyValuePair<Guid, HeaterState> entry in _states)
                {
                    HeaterState state = entry.Value;
                    if (state.IsOnline && state.LastSeenAt is not null && DateTimeOffset.Now - state.LastSeenAt > timeout)
                    {
                        state.IsOnline = false;
                        await NotifyStateChangedAsync(entry.Key);
                    }
                }
            }
        }

        /// <summary>
        /// Raises <see cref="HeaterStateChanged"/>.
        /// </summary>
        /// <param name="roomId">The room identifier.</param>
        /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
        private async Task NotifyStateChangedAsync(Guid roomId)
        {
            Func<Guid, Task>? handler = HeaterStateChanged;
            if (handler is not null)
            {
                await handler(roomId);
            }
        }

        #endregion
    }
}
