//-------------------------------------------------------------------------------------------------------
// <copyright file="DeviceInfoValue.cs" company="CREA SYSTEMS Electronic GmbH">
// Copyright (c) CREA SYSTEMS Electronic GmbH. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------------

#region Namespaces

#endregion

namespace CreaSystems.Examples.WebApp.Core.Models.Protocol
{
    /// <summary>
    /// The <c>value</c> of a <c>deviceInfo</c> message.
    /// </summary>
    public sealed class DeviceInfoValue
    {
        #region Properties

        /// <summary>
        /// Gets or sets the software version.
        /// </summary>
        public string SwVersion { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the hardware version.
        /// </summary>
        public string HwVersion { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the firmware version.
        /// </summary>
        public string Firmware { get; set; } = string.Empty;

        #endregion
    }
}
