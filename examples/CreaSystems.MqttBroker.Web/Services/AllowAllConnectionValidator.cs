//-------------------------------------------------------------------------------------------------------
// <copyright file="AllowAllConnectionValidator.cs" company="CREA SYSTEMS Electronic GmbH">
// Copyright (c) CREA SYSTEMS Electronic GmbH. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------------

namespace CreaSystems.MqttBroker.Web.Services
{
    /// <summary>
    /// Accepts every connection. Used while authentication is disabled.
    /// </summary>
    public sealed class AllowAllConnectionValidator : IMqttConnectionValidator
    {
        #region Methods

        /// <summary>
        /// Always accepts the connection.
        /// </summary>
        /// <param name="userName">The user name from the CONNECT packet.</param>
        /// <param name="password">The password from the CONNECT packet.</param>
        /// <returns><see langword="true"/>.</returns>
        public bool Validate(string? userName, string? password) => true;

        #endregion
    }
}
