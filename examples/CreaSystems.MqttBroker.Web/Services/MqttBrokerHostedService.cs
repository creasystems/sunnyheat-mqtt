//-------------------------------------------------------------------------------------------------------
// <copyright file="MqttBrokerHostedService.cs" company="CREA SYSTEMS Electronic GmbH">
// Copyright (c) CREA SYSTEMS Electronic GmbH. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------------

#region Namespaces

using System.Net;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using CreaSystems.MqttBroker.Web.Models;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MQTTnet.Formatter;
using MQTTnet.Protocol;
using MQTTnet.Server;

#endregion

namespace CreaSystems.MqttBroker.Web.Services
{
    /// <summary>
    /// Hosts an MQTT 3.1.1 broker inside the web application.
    /// </summary>
    public sealed class MqttBrokerHostedService : IHostedService
    {
        #region Variables

        /// <summary>
        /// The broker configuration.
        /// </summary>
        private readonly BrokerOptions _options;

        /// <summary>
        /// The connection validator.
        /// </summary>
        private readonly IMqttConnectionValidator _connectionValidator;

        /// <summary>
        /// The TLS certificate loader.
        /// </summary>
        private readonly BrokerCertificate _certificate;

        /// <summary>
        /// The logger.
        /// </summary>
        private readonly ILogger<MqttBrokerHostedService> _logger;

        /// <summary>
        /// The MQTTnet server instance.
        /// </summary>
        private MqttServer? _server;

        /// <summary>
        /// The certificate provider for the TLS endpoint, when enabled.
        /// </summary>
        private Pkcs12CertificateProvider? _tlsCertificateProvider;

        #endregion

        #region Constructors

        /// <summary>
        /// Initializes a new instance of the <see cref="MqttBrokerHostedService"/> class.
        /// </summary>
        /// <param name="options">The broker configuration.</param>
        /// <param name="connectionValidator">The connection validator.</param>
        /// <param name="certificate">The TLS certificate.</param>
        /// <param name="logger">The logger.</param>
        public MqttBrokerHostedService(
            IOptions<BrokerOptions> options,
            IMqttConnectionValidator connectionValidator,
            BrokerCertificate certificate,
            ILogger<MqttBrokerHostedService> logger)
        {
            ArgumentNullException.ThrowIfNull(options);
            ArgumentNullException.ThrowIfNull(connectionValidator);
            ArgumentNullException.ThrowIfNull(certificate);
            ArgumentNullException.ThrowIfNull(logger);

            _options = options.Value;
            _connectionValidator = connectionValidator;
            _certificate = certificate;
            _logger = logger;
        }

        #endregion

        #region Methods

        /// <inheritdoc />
        public async Task StartAsync(CancellationToken cancellationToken)
        {
            try
            {
                var bindAddress = IPAddress.Parse(_options.BindAddress);
                MqttServerOptionsBuilder builder = new MqttServerOptionsBuilder()
                    .WithDefaultEndpoint()
                    .WithDefaultEndpointBoundIPAddress(bindAddress)
                    .WithDefaultEndpointPort(_options.Port)
                    .WithConnectionBacklog(_options.ConnectionBacklog);

                if (_options.Tls.Enabled)
                {
                    if (_certificate.Certificate is null)
                    {
                        _logger.LogError(
                            "MQTT TLS endpoint is disabled: {LoadError}",
                            _certificate.LoadError ?? "No server certificate is available.");
                    }
                    else if (string.IsNullOrWhiteSpace(_certificate.PfxPassword))
                    {
                        _logger.LogError(
                            "MQTT TLS endpoint is disabled: PFX password is missing. Set MqttBroker:Tls:CertificatePassword.");
                    }
                    else
                    {
                        _tlsCertificateProvider = new Pkcs12CertificateProvider(
                            _certificate.CertificatePath,
                            _certificate.PfxPassword);
                        X509Certificate2 serverCertificate = _tlsCertificateProvider.GetCertificate();

                        if (await TlsServerSelfTest.TryValidateAsync(serverCertificate, _logger).ConfigureAwait(false))
                        {
                            builder
                                .WithEncryptedEndpoint()
                                .WithEncryptedEndpointBoundIPAddress(bindAddress)
                                .WithEncryptedEndpointBoundIPV6Address(IPAddress.None)
                                .WithEncryptedEndpointPort(_options.Tls.Port)
                                .WithEncryptionCertificate(_tlsCertificateProvider)
                                .WithEncryptionSslProtocol(SslProtocols.Tls12);
                        }
                        else
                        {
                            _tlsCertificateProvider.Dispose();
                            _tlsCertificateProvider = null;
                            _logger.LogError("MQTT TLS endpoint is disabled: server certificate failed the TLS self-test.");
                        }
                    }
                }

                MqttServerOptions serverOptions = builder.Build();

                _server = new MqttServerFactory().CreateMqttServer(serverOptions);
                _server.ValidatingConnectionAsync += ValidateConnectionAsync;
                _server.ClientConnectedAsync += ClientConnectedAsync;
                _server.ClientDisconnectedAsync += ClientDisconnectedAsync;
                _server.InterceptingPublishAsync += InterceptPublishAsync;

                await _server.StartAsync();
                _logger.LogInformation(
                    "MQTT broker started on {BindAddress}:{Port}.",
                    _options.BindAddress,
                    _options.Port);

                if (_options.Tls.Enabled && _tlsCertificateProvider is not null)
                {
                    _logger.LogInformation(
                        "MQTT TLS endpoint started on {BindAddress}:{Port} (certificate thumbprint {Thumbprint}, TLS self-test passed).",
                        _options.BindAddress,
                        _options.Tls.Port,
                        _certificate.Thumbprint);
                }
            }
            catch (Exception exception)
            {
                if (exception is System.Net.Sockets.SocketException socketException
                    && socketException.SocketErrorCode == System.Net.Sockets.SocketError.AddressAlreadyInUse)
                {
                    _logger.LogError(
                        socketException,
                        "MQTT broker could not bind to port {Port}: the address is already in use. Stop the other MQTT broker (for example CreaSystems.Examples.WebApp) or set a different MqttBroker:Port.",
                        _options.Port);
                }
                else
                {
                    _logger.LogError(exception, "MQTT broker could not start.");
                }
            }
        }

        /// <inheritdoc />
        public async Task StopAsync(CancellationToken cancellationToken)
        {
            if (_server is not null)
            {
                await _server.StopAsync();
                _server.Dispose();
                _server = null;
            }

            _tlsCertificateProvider?.Dispose();
            _tlsCertificateProvider = null;

            _logger.LogInformation("MQTT broker stopped.");
        }

        /// <summary>
        /// Accepts only MQTT 3.1.1 and delegates credential checks to the validator.
        /// </summary>
        /// <param name="arguments">The MQTTnet validation arguments.</param>
        /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
        private Task ValidateConnectionAsync(ValidatingConnectionEventArgs arguments)
        {
            if (arguments.ProtocolVersion != MqttProtocolVersion.V311)
            {
                arguments.ReasonCode = MqttConnectReasonCode.UnsupportedProtocolVersion;
                _logger.LogWarning(
                    "Rejected client {ClientId}: protocol {ProtocolVersion} is not MQTT 3.1.1.",
                    arguments.ClientId,
                    arguments.ProtocolVersion);

                return Task.CompletedTask;
            }

            bool requiresCredentials = _options.Authentication.Enabled
                && (arguments.IsSecureConnection || !_options.Tls.Enabled);

            if (requiresCredentials && !_connectionValidator.Validate(arguments.UserName, arguments.Password))
            {
                arguments.ReasonCode = MqttConnectReasonCode.NotAuthorized;
                _logger.LogWarning("Rejected client {ClientId}: not authorized.", arguments.ClientId);
            }

            return Task.CompletedTask;
        }

        /// <summary>
        /// Logs a client connection.
        /// </summary>
        /// <param name="arguments">The MQTTnet event arguments.</param>
        /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
        private Task ClientConnectedAsync(ClientConnectedEventArgs arguments)
        {
            _logger.LogInformation("MQTT client connected: {ClientId}.", arguments.ClientId);

            return Task.CompletedTask;
        }

        /// <summary>
        /// Logs a client disconnection.
        /// </summary>
        /// <param name="arguments">The MQTTnet event arguments.</param>
        /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
        private Task ClientDisconnectedAsync(ClientDisconnectedEventArgs arguments)
        {
            _logger.LogInformation("MQTT client disconnected: {ClientId}.", arguments.ClientId);

            return Task.CompletedTask;
        }

        /// <summary>
        /// Logs published messages.
        /// </summary>
        /// <param name="arguments">The MQTTnet event arguments.</param>
        /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
        private Task InterceptPublishAsync(InterceptingPublishEventArgs arguments)
        {
            ILogger<MqttBrokerHostedService> logger = _logger;
            logger.LogDebug(
                "MQTT publish from {ClientId} on {Topic}, QoS {QualityOfService}.",
                arguments.ClientId,
                arguments.ApplicationMessage.Topic,
                arguments.ApplicationMessage.QualityOfServiceLevel);
            return Task.CompletedTask;
        }

        #endregion
    }
}
