//-------------------------------------------------------------------------------------------------------
// <copyright file="FirewallProfileResult.cs" company="CREA SYSTEMS Electronic GmbH">
// Copyright (c) CREA SYSTEMS Electronic GmbH. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------------

namespace CreaSystems.MqttBroker.Web.Models
{
    /// <summary>
    /// Firewall result for one active network profile.
    /// </summary>
    public sealed class FirewallProfileResult
    {
        #region Properties

        /// <summary>
        /// Gets the profile name.
        /// </summary>
        public string Name { get; init; } = string.Empty;

        /// <summary>
        /// Gets a value indicating whether the firewall is enabled for the profile.
        /// </summary>
        public bool FirewallEnabled { get; init; }

        /// <summary>
        /// Gets a value indicating whether inbound traffic on the port is allowed.
        /// </summary>
        public bool IsOpen { get; init; }

        /// <summary>
        /// Gets the name of the rule that decided the result.
        /// </summary>
        public string? RuleName { get; init; }

        #endregion
    }
}
