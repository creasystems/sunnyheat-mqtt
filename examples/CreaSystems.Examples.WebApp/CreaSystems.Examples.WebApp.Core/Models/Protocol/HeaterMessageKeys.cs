//-------------------------------------------------------------------------------------------------------
// <copyright file="HeaterMessageKeys.cs" company="CREA SYSTEMS Electronic GmbH">
// Copyright (c) CREA SYSTEMS Electronic GmbH. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------------

#region Namespaces

#endregion

namespace CreaSystems.Examples.WebApp.Core.Models.Protocol
{
    /// <summary>
    /// Message keys of the SUNNYHEAT infrared heater protocol.
    /// </summary>
    public static class HeaterMessageKeys
    {
        /// <summary>
        /// Cyclic state reported by the heater.
        /// </summary>
        public const string CurrentState = "currentState";

        /// <summary>
        /// Device information reported by the heater.
        /// </summary>
        public const string DeviceInfo = "deviceInfo";

        /// <summary>
        /// Requests the device information. The value is empty.
        /// </summary>
        public const string GetDeviceInfo = "getDeviceInfo";

        /// <summary>
        /// Requests a fresh <see cref="CurrentState"/> reading. The value is empty.
        /// </summary>
        public const string GetCurrentState = "getCurrentState";

        /// <summary>
        /// Sets the target temperature.
        /// </summary>
        public const string SetTemp = "setTemp";

        /// <summary>
        /// Switches the light.
        /// </summary>
        public const string SetLight = "setLight";

        /// <summary>
        /// Requests one calendar week of the daily plan. The value is the week number.
        /// </summary>
        public const string GetDailyPlan = "getDP";

        /// <summary>
        /// Adds, edits or removes one daily plan entry.
        /// </summary>
        public const string EditDailyPlan = "editDP";

        /// <summary>
        /// One daily plan entry reported by the heater.
        /// </summary>
        public const string DailyPlan = "dp";
    }
}
