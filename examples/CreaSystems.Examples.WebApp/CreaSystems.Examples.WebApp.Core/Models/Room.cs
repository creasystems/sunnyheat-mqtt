//-------------------------------------------------------------------------------------------------------
// <copyright file="Room.cs" company="CREA SYSTEMS Electronic GmbH">
// Copyright (c) CREA SYSTEMS Electronic GmbH. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------------

#region Namespaces

using CreaSystems.Examples.WebApp.Core.Models.Protocol;
using MQTTnet.Protocol;

#endregion

namespace CreaSystems.Examples.WebApp.Core.Models
{
    /// <summary>
    /// A room with exactly one heater.
    /// </summary>
    public sealed class Room
    {
        #region Properties

        /// <summary>
        /// Gets or sets the identifier.
        /// </summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// Gets or sets the display name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the description.
        /// </summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the heater device identifier. Unique across all rooms.
        /// </summary>
        public int DeviceId { get; set; }

        /// <summary>
        /// Gets or sets the device type. Defaults to the SUNNYHEAT infrared heater.
        /// </summary>
        public int DeviceType { get; set; } = HeaterDeviceTypes.InfraredHeater;

        /// <summary>
        /// Gets or sets the topic the heater publishes its values on.
        /// </summary>
        public string SubscribeTopic { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the topic commands are published on.
        /// </summary>
        public string PublishTopic { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the quality of service for received values.
        /// </summary>
        public MqttQualityOfServiceLevel SubscribeQos { get; set; } = MqttQualityOfServiceLevel.AtLeastOnce;

        /// <summary>
        /// Gets or sets the quality of service for commands.
        /// </summary>
        public MqttQualityOfServiceLevel PublishQos { get; set; } = MqttQualityOfServiceLevel.AtLeastOnce;

        /// <summary>
        /// Gets or sets a value indicating whether commands are retained by the broker.
        /// </summary>
        public bool PublishRetain { get; set; } = true;

        #endregion
    }
}
