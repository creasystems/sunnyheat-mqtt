//-------------------------------------------------------------------------------------------------------
// <copyright file="MqttClientServiceFactory.cs" company="CREA SYSTEMS Electronic GmbH">
// Copyright (c) CREA SYSTEMS Electronic GmbH. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------------

#region Namespaces

using Microsoft.Extensions.Logging;

#endregion

namespace CreaSystems.MqttBroker.Web.Services
{
    /// <summary>
    /// Creates <see cref="MqttClientService"/> instances for long running consumers.
    /// </summary>
    public sealed class MqttClientServiceFactory
    {
        #region Variables

        /// <summary>
        /// The logger factory.
        /// </summary>
        private readonly ILoggerFactory _loggerFactory;

        /// <summary>
        /// The broker certificate.
        /// </summary>
        private readonly BrokerCertificate _certificate;

        #endregion

        #region Constructors

        /// <summary>
        /// Initializes a new instance of the <see cref="MqttClientServiceFactory"/> class.
        /// </summary>
        /// <param name="loggerFactory">The logger factory.</param>
        /// <param name="certificate">The broker certificate.</param>
        public MqttClientServiceFactory(ILoggerFactory loggerFactory, BrokerCertificate certificate)
        {
            ArgumentNullException.ThrowIfNull(loggerFactory);
            ArgumentNullException.ThrowIfNull(certificate);
            _loggerFactory = loggerFactory;
            _certificate = certificate;
        }

        #endregion

        #region Methods

        /// <summary>
        /// Creates a new client. The caller owns and disposes it.
        /// </summary>
        /// <returns>The client.</returns>
        public MqttClientService Create() => new(_loggerFactory.CreateLogger<MqttClientService>(), _certificate);

        #endregion
    }
}
