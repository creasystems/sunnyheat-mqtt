//-------------------------------------------------------------------------------------------------------
// <copyright file="HeaterOptions.cs" company="CREA SYSTEMS Electronic GmbH">
// Copyright (c) CREA SYSTEMS Electronic GmbH. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------------

namespace CreaSystems.Examples.WebApp.Core.Models
{
    /// <summary>
    /// Heater defaults. Bound to the <c>Heater</c> configuration section.
    /// </summary>
    public sealed class HeaterOptions
    {
        #region Variables

        /// <summary>
        /// The configuration section name.
        /// </summary>
        public const string _sectionName = "Heater";

        /// <summary>
        /// The placeholder replaced with the room key inside topic templates.
        /// </summary>
        public const string _roomKeyPlaceholder = "{roomKey}";

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets the MQTT topic key for a single-heater setup (console example). Replaces <see cref="_roomKeyPlaceholder"/> in the templates.
        /// </summary>
        public string RoomKey { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the default subscribe topic template.
        /// </summary>
        public string SubscribeTopicTemplate { get; set; } = "sunnyheat/{roomKey}/telemetry";

        /// <summary>
        /// Gets or sets the default publish topic template.
        /// </summary>
        public string PublishTopicTemplate { get; set; } = "sunnyheat/{roomKey}/set";

        /// <summary>
        /// Gets or sets the seconds without a message after which a heater counts as offline.
        /// </summary>
        public int OfflineAfterSeconds { get; set; } = 120;

        /// <summary>
        /// Gets or sets the lowest accepted target temperature.
        /// </summary>
        public double MinTargetTemp { get; set; } = 5;

        /// <summary>
        /// Gets or sets the highest accepted target temperature.
        /// </summary>
        public double MaxTargetTemp { get; set; } = 40;

        #endregion
    }
}
