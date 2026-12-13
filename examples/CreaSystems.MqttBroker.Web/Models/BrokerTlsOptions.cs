//-------------------------------------------------------------------------------------------------------
// <copyright file="BrokerTlsOptions.cs" company="CREA SYSTEMS Electronic GmbH">
// Copyright (c) CREA SYSTEMS Electronic GmbH. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------------

namespace CreaSystems.MqttBroker.Web.Models
{
    /// <summary>
    /// TLS endpoint settings for the broker.
    /// </summary>
    public sealed class BrokerTlsOptions
    {
        #region Variables

        /// <summary>
        /// The certificate file used when <see cref="CertificatePath"/> is empty.
        /// </summary>
        public const string DefaultCertificatePath = "App_Data/mqtt-broker.pfx";

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets a value indicating whether the encrypted endpoint is enabled.
        /// </summary>
        public bool Enabled { get; set; }

        /// <summary>
        /// Gets or sets the TCP port of the encrypted endpoint.
        /// </summary>
        public int Port { get; set; } = 8883;

        /// <summary>
        /// Gets or sets the path to the server certificate file.
        /// </summary>
        public string CertificatePath { get; set; } = DefaultCertificatePath;

        /// <summary>
        /// Gets or sets the password of the server certificate.
        /// </summary>
        public string CertificatePassword { get; set; } = string.Empty;

        #endregion
    }
}
