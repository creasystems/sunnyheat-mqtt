//-------------------------------------------------------------------------------------------------------
// <copyright file="FirewallPortReport.cs" company="CREA SYSTEMS Electronic GmbH">
// Copyright (c) CREA SYSTEMS Electronic GmbH. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------------

namespace CreaSystems.MqttBroker.Web.Models
{
    /// <summary>
    /// Result of checking whether the firewall accepts inbound traffic on one TCP port.
    /// </summary>
    public sealed class FirewallPortReport
    {
        #region Properties

        /// <summary>
        /// Gets the checked TCP port.
        /// </summary>
        public int Port { get; init; }

        /// <summary>
        /// Gets a value indicating whether the check could be performed.
        /// </summary>
        public bool IsSupported { get; init; }

        /// <summary>
        /// Gets the failure text when the check could not be performed.
        /// </summary>
        public string? Error { get; init; }

        /// <summary>
        /// Gets the result per active firewall profile.
        /// </summary>
        public IReadOnlyList<FirewallProfileResult> Profiles { get; init; } = [];

        /// <summary>
        /// Gets a value indicating whether every active profile lets the port through.
        /// </summary>
        public bool IsOpen => IsSupported && Error is null && Profiles.Count > 0 && Profiles.All(profile => profile.IsOpen);

        #endregion
    }
}
