//-------------------------------------------------------------------------------------------------------
// <copyright file="IMqttConnectionValidator.cs" company="CREA SYSTEMS Electronic GmbH">
// Copyright (c) CREA SYSTEMS Electronic GmbH. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------------

#region Namespaces

#endregion

namespace CreaSystems.MqttBroker.Web.Services
{
    /// <summary>
    /// Decides whether an MQTT client may connect. The extension point for the later
    /// user name and password check.
    /// </summary>
    public interface IMqttConnectionValidator
    {
        #region Methods

        /// <summary>
        /// Checks the credentials of a connecting client.
        /// </summary>
        /// <param name="userName">The user name from the CONNECT packet, or <see langword="null"/>.</param>
        /// <param name="password">The password from the CONNECT packet, or <see langword="null"/>.</param>
        /// <returns><see langword="true"/> when the client is accepted.</returns>
        bool Validate(string? userName, string? password);

        #endregion
    }
}
