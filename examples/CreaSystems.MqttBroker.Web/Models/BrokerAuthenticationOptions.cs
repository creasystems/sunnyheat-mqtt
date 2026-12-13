//-------------------------------------------------------------------------------------------------------
// <copyright file="BrokerAuthenticationOptions.cs" company="CREA SYSTEMS Electronic GmbH">
// Copyright (c) CREA SYSTEMS Electronic GmbH. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------------

namespace CreaSystems.MqttBroker.Web.Models
{
    /// <summary>
    /// User name and password authentication for the broker.
    /// </summary>
    public sealed class BrokerAuthenticationOptions
    {
        #region Properties

        /// <summary>
        /// Gets or sets a value indicating whether credentials are required.
        /// </summary>
        public bool Enabled { get; set; }

        /// <summary>
        /// Gets or sets the expected user name.
        /// </summary>
        public string UserName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the expected password.
        /// </summary>
        public string Password { get; set; } = string.Empty;

        #endregion
    }
}
