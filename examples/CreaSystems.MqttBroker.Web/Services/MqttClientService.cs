//-------------------------------------------------------------------------------------------------------
// <copyright file="MqttClientService.cs" company="CREA SYSTEMS Electronic GmbH">
// Copyright (c) CREA SYSTEMS Electronic GmbH. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------------

#region Namespaces

using System.Collections.Concurrent;
using System.Security.Authentication;
using CreaSystems.MqttBroker.Web.Models;
using Microsoft.Extensions.Logging;
using MQTTnet;
using MQTTnet.Formatter;
using MQTTnet.Protocol;

#endregion

namespace CreaSystems.MqttBroker.Web.Services
{
    /// <summary>
    /// A reconnecting MQTT 3.1.1 client. Independent of any user interface so that background
    /// services and Razor components can share it.
    /// </summary>
    public sealed class MqttClientService : IAsyncDisposable
    {
        #region Variables

        /// <summary>
        /// The delay before an automatic reconnect attempt.
        /// </summary>
        private const int _reconnectDelaySeconds = 5;

        /// <summary>
        /// The logger.
        /// </summary>
        private readonly ILogger<MqttClientService> _logger;

        /// <summary>
        /// The broker certificate used to validate the TLS endpoint.
        /// </summary>
        private readonly BrokerCertificate _certificate;

        /// <summary>
        /// The remembered topic subscriptions.
        /// </summary>
        private readonly ConcurrentDictionary<string, MqttQualityOfServiceLevel> _subscriptions = new(StringComparer.Ordinal);

        /// <summary>
        /// The mutex that serializes connect and disconnect.
        /// </summary>
        private readonly SemaphoreSlim _connectionLock = new(1, 1);

        /// <summary>
        /// The underlying MQTT client.
        /// </summary>
        private readonly IMqttClient _client;

        /// <summary>
        /// The last connection settings.
        /// </summary>
        private MqttClientSettings? _settings;

        /// <summary>
        /// A value indicating whether unexpected disconnects trigger reconnect.
        /// </summary>
        private bool _reconnectEnabled;

        /// <summary>
        /// A value indicating whether the client was disposed.
        /// </summary>
        private bool _disposed;

        /// <summary>
        /// Suppresses reconnect when <see cref="ConnectAsync"/> disconnects an existing session first.
        /// </summary>
        private bool _intentionalDisconnect;

        #endregion

        #region Constructors

        /// <summary>
        /// Initializes a new instance of the <see cref="MqttClientService"/> class.
        /// </summary>
        /// <param name="logger">The logger.</param>
        /// <param name="certificate">The broker certificate used to trust the TLS endpoint.</param>
        public MqttClientService(ILogger<MqttClientService> logger, BrokerCertificate certificate)
        {
            ArgumentNullException.ThrowIfNull(logger);
            ArgumentNullException.ThrowIfNull(certificate);
            _logger = logger;
            _certificate = certificate;
            _client = new MqttClientFactory().CreateMqttClient();
            _client.ApplicationMessageReceivedAsync += HandleMessageReceivedAsync;
            _client.DisconnectedAsync += HandleDisconnectedAsync;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets a value indicating whether the client is currently connected.
        /// </summary>
        public bool IsConnected => _client.IsConnected;

        #endregion

        #region Events

        /// <summary>
        /// Raised when an application message arrives.
        /// </summary>
        public event Func<MqttReceivedMessage, Task>? MessageReceived;

        /// <summary>
        /// Raised when the connection state changes. The argument is the new state.
        /// </summary>
        public event Func<bool, Task>? ConnectionStateChanged;

        #endregion

        #region Methods

        /// <summary>
        /// Connects to the broker and registers the last will when configured.
        /// </summary>
        /// <param name="settings">The connection settings.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
        public async Task ConnectAsync(MqttClientSettings settings, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(settings);

            await _connectionLock.WaitAsync(cancellationToken);

            try
            {
                _settings = settings;
                _reconnectEnabled = true;

                _intentionalDisconnect = true;
                try
                {
                    if (_client.IsConnected)
                    {
                        await _client.DisconnectAsync(new MqttClientDisconnectOptions(), cancellationToken);
                    }

                    MqttClientConnectResult result = await _client.ConnectAsync(BuildOptions(settings), cancellationToken);

                    if (result.ResultCode != MqttClientConnectResultCode.Success)
                    {
                        throw new InvalidOperationException($"MQTT connect rejected: {result.ResultCode}.");
                    }

                    await RestoreSubscriptionsAsync(cancellationToken);
                }
                finally
                {
                    _intentionalDisconnect = false;
                }
            }
            finally
            {
                _connectionLock.Release();
            }

            await NotifyConnectionStateAsync(true);
            _logger.LogInformation("MQTT client {ClientId} connected to {Host}:{Port}.", settings.ClientId, settings.Host, settings.Port);
        }

        /// <summary>
        /// Disconnects and stops automatic reconnects.
        /// </summary>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
        public async Task DisconnectAsync(CancellationToken cancellationToken = default)
        {
            _reconnectEnabled = false;

            if (_client.IsConnected)
            {
                await _client.DisconnectAsync(new MqttClientDisconnectOptions(), cancellationToken);
            }

            await NotifyConnectionStateAsync(false);
        }

        /// <summary>
        /// Subscribes to a topic and remembers it for automatic resubscription.
        /// </summary>
        /// <param name="topic">The topic filter.</param>
        /// <param name="qualityOfService">The requested quality of service.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
        public async Task SubscribeAsync(string topic, MqttQualityOfServiceLevel qualityOfService, CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(topic);
            _subscriptions[topic] = qualityOfService;

            if (!_client.IsConnected)
            {
                return;
            }

            MqttClientSubscribeOptions options = new MqttClientSubscribeOptionsBuilder()
                .WithTopicFilter(topic, qualityOfService)
                .Build();
            await _client.SubscribeAsync(options, cancellationToken);
            _logger.LogInformation("Subscribed to {Topic} with QoS {QualityOfService}.", topic, qualityOfService);
        }

        /// <summary>
        /// Removes a subscription.
        /// </summary>
        /// <param name="topic">The topic filter.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
        public async Task UnsubscribeAsync(string topic, CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(topic);
            _subscriptions.TryRemove(topic, out _);

            if (!_client.IsConnected)
            {
                return;
            }

            MqttClientUnsubscribeOptions options = new MqttClientUnsubscribeOptionsBuilder()
                .WithTopicFilter(topic)
                .Build();
            await _client.UnsubscribeAsync(options, cancellationToken);
            _logger.LogInformation("Unsubscribed from {Topic}.", topic);
        }

        /// <summary>
        /// Publishes a text payload.
        /// </summary>
        /// <param name="topic">The topic.</param>
        /// <param name="payload">The UTF-8 payload.</param>
        /// <param name="qualityOfService">The quality of service.</param>
        /// <param name="retain">A value indicating whether the broker retains the message.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
        public async Task PublishAsync(
            string topic,
            string payload,
            MqttQualityOfServiceLevel qualityOfService,
            bool retain,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(topic);

            MqttApplicationMessage message = new MqttApplicationMessageBuilder()
                .WithTopic(topic)
                .WithPayload(payload)
                .WithQualityOfServiceLevel(qualityOfService)
                .WithRetainFlag(retain)
                .Build();
            await _client.PublishAsync(message, cancellationToken);
        }

        /// <inheritdoc />
        public async ValueTask DisposeAsync()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _reconnectEnabled = false;
            _client.ApplicationMessageReceivedAsync -= HandleMessageReceivedAsync;
            _client.DisconnectedAsync -= HandleDisconnectedAsync;
            _client.Dispose();
            _connectionLock.Dispose();
            await Task.CompletedTask;
        }

        /// <summary>
        /// Builds the MQTT 3.1.1 connection options including TLS and the last will.
        /// </summary>
        /// <param name="settings">The connection settings.</param>
        /// <returns>The MQTT client options.</returns>
        private MqttClientOptions BuildOptions(MqttClientSettings settings)
        {
            MqttClientOptionsBuilder builder = new MqttClientOptionsBuilder()
                .WithTcpServer(settings.Host, settings.Port)
                .WithClientId(settings.ClientId)
                .WithProtocolVersion(MqttProtocolVersion.V311)
                .WithCleanSession(settings.CleanSession)
                .WithKeepAlivePeriod(TimeSpan.FromSeconds(settings.KeepAliveSeconds));

            if (settings.UseTls)
            {
                string expectedThumbprint = _certificate.Thumbprint;
                builder.WithTlsOptions(options => options
                    .UseTls()
                    .WithSslProtocols(SslProtocols.Tls12)
                    .WithCertificateValidationHandler(arguments =>
                    {
                        if (arguments.Certificate is null)
                        {
                            return false;
                        }

                        string actualThumbprint = arguments.Certificate is System.Security.Cryptography.X509Certificates.X509Certificate2 typed
                            ? typed.Thumbprint
                            : arguments.Certificate.GetCertHashString();
                        return string.Equals(
                            actualThumbprint,
                            expectedThumbprint,
                            StringComparison.OrdinalIgnoreCase);
                    }));
            }

            if (!string.IsNullOrEmpty(settings.UserName))
            {
                builder.WithCredentials(settings.UserName, settings.Password);
            }

            if (settings.WillEnabled && !string.IsNullOrWhiteSpace(settings.WillTopic))
            {
                builder
                    .WithWillTopic(settings.WillTopic)
                    .WithWillPayload(settings.WillPayload)
                    .WithWillQualityOfServiceLevel(settings.WillQos)
                    .WithWillRetain(settings.WillRetain);
            }

            return builder.Build();
        }

        /// <summary>
        /// Reapplies the remembered subscriptions after a (re)connect.
        /// </summary>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
        private async Task RestoreSubscriptionsAsync(CancellationToken cancellationToken)
        {
            foreach (KeyValuePair<string, MqttQualityOfServiceLevel> subscription in _subscriptions)
            {
                MqttClientSubscribeOptions options = new MqttClientSubscribeOptionsBuilder()
                    .WithTopicFilter(subscription.Key, subscription.Value)
                    .Build();
                await _client.SubscribeAsync(options, cancellationToken);
            }
        }

        /// <summary>
        /// Forwards a received message to the subscribers.
        /// </summary>
        /// <param name="arguments">The MQTTnet event arguments.</param>
        /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
        private async Task HandleMessageReceivedAsync(MqttApplicationMessageReceivedEventArgs arguments)
        {
            MqttReceivedMessage message = new(
                arguments.ApplicationMessage.Topic,
                arguments.ApplicationMessage.ConvertPayloadToString(),
                arguments.ApplicationMessage.QualityOfServiceLevel,
                arguments.ApplicationMessage.Retain,
                DateTimeOffset.Now);

            Func<MqttReceivedMessage, Task>? handler = MessageReceived;

            if (handler is not null)
            {
                try
                {
                    await handler(message);
                }
                catch (Exception exception)
                {
                    _logger.LogError(
                        exception,
                        "MQTT message handler failed for topic {Topic}.",
                        message.Topic);
                }
            }
        }

        /// <summary>
        /// Reconnects after an unexpected disconnect.
        /// </summary>
        /// <param name="arguments">The MQTTnet event arguments.</param>
        /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
        private async Task HandleDisconnectedAsync(MqttClientDisconnectedEventArgs arguments)
        {
            if (_intentionalDisconnect)
            {
                return;
            }

            if (!await _connectionLock.WaitAsync(0))
            {
                return;
            }

            _connectionLock.Release();

            await NotifyConnectionStateAsync(false);

            if (!_reconnectEnabled || _disposed || _settings is null)
            {
                return;
            }

            if (arguments.Reason == MqttClientDisconnectReason.NormalDisconnection)
            {
                _logger.LogDebug("MQTT client disconnected ({Reason}). Reconnecting.", arguments.Reason);
            }
            else
            {
                _logger.LogWarning("MQTT client disconnected ({Reason}). Reconnecting.", arguments.Reason);
            }

            await Task.Delay(TimeSpan.FromSeconds(_reconnectDelaySeconds));

            if (_client.IsConnected || _intentionalDisconnect || !_reconnectEnabled || _disposed || _settings is null)
            {
                return;
            }

            try
            {
                await ConnectAsync(_settings);
            }
            catch (OperationCanceledException)
            {
                _logger.LogDebug("MQTT reconnect canceled during application shutdown.");
            }
            catch (Exception exception) when (_disposed || !_reconnectEnabled)
            {
                _logger.LogDebug(exception, "MQTT reconnect skipped because the client is stopping.");
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "MQTT reconnect failed.");
            }
        }

        /// <summary>
        /// Raises <see cref="ConnectionStateChanged"/>.
        /// </summary>
        /// <param name="isConnected">A value indicating whether the client is connected.</param>
        /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
        private async Task NotifyConnectionStateAsync(bool isConnected)
        {
            Func<bool, Task>? handler = ConnectionStateChanged;
            if (handler is not null)
            {
                await handler(isConnected);
            }
        }

        #endregion
    }
}
