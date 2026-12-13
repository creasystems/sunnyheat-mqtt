//-------------------------------------------------------------------------------------------------------
// <copyright file="BrokerOptions.cs" company="CREA SYSTEMS Electronic GmbH">
// Copyright (c) CREA SYSTEMS Electronic GmbH. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------------

namespace CreaSystems.MqttBroker.Web.Models
{
    /// <summary>
    /// Configures the hosted MQTT broker. Bound to the <c>MqttBroker</c> configuration section.
    /// </summary>
    public sealed class BrokerOptions
    {
        #region Variables

        /// <summary>
        /// The configuration section name.
        /// </summary>
        public const string _sectionName = "MqttBroker";

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets the TCP port of the unencrypted endpoint.
        /// </summary>
        public int Port { get; set; } = 1883;

        /// <summary>
        /// Gets or sets the bind address for both endpoints, for example <c>0.0.0.0</c>.
        /// </summary>
        public string BindAddress { get; set; } = "0.0.0.0";

        /// <summary>
        /// Gets or sets the maximum number of pending incoming connections.
        /// </summary>
        public int ConnectionBacklog { get; set; } = 100;

        /// <summary>
        /// Gets or sets the prepared user name and password authentication.
        /// </summary>
        public BrokerAuthenticationOptions Authentication { get; set; } = new();

        /// <summary>
        /// Gets or sets the prepared TLS endpoint settings.
        /// </summary>
        public BrokerTlsOptions Tls { get; set; } = new();

        #endregion
    }
}
