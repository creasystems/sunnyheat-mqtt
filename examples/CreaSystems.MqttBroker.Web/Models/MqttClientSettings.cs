//-------------------------------------------------------------------------------------------------------
// <copyright file="MqttClientSettings.cs" company="CREA SYSTEMS Electronic GmbH">
// Copyright (c) CREA SYSTEMS Electronic GmbH. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------------

#region Namespaces

using MQTTnet.Protocol;

#endregion

namespace CreaSystems.MqttBroker.Web.Models
{
    /// <summary>
    /// Connection and messaging settings of an MQTT 3.1.1 client.
    /// </summary>
    public sealed class MqttClientSettings
    {
        #region Properties

        /// <summary>
        /// Gets or sets the broker host.
        /// </summary>
        public string Host { get; set; } = "localhost";

        /// <summary>
        /// Gets or sets the broker port.
        /// </summary>
        public int Port { get; set; } = 1883;

        /// <summary>
        /// Gets or sets a value indicating whether the connection uses TLS.
        /// </summary>
        public bool UseTls { get; set; }

        /// <summary>
        /// Gets or sets the client identifier.
        /// </summary>
        public string ClientId { get; set; } = "sunnyheat-web";

        /// <summary>
        /// Gets or sets a value indicating whether the session starts clean.
        /// </summary>
        public bool CleanSession { get; set; } = true;

        /// <summary>
        /// Gets or sets the keep alive interval in seconds.
        /// </summary>
        public int KeepAliveSeconds { get; set; } = 30;

        /// <summary>
        /// Gets or sets the topic used for publishing.
        /// </summary>
        public string PublishTopic { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the quality of service used for publishing.
        /// </summary>
        public MqttQualityOfServiceLevel PublishQos { get; set; } = MqttQualityOfServiceLevel.AtLeastOnce;

        /// <summary>
        /// Gets or sets a value indicating whether published messages are retained.
        /// </summary>
        public bool PublishRetain { get; set; }

        /// <summary>
        /// Gets or sets the topic used for subscribing.
        /// </summary>
        public string SubscribeTopic { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the quality of service used for subscribing.
        /// </summary>
        public MqttQualityOfServiceLevel SubscribeQos { get; set; } = MqttQualityOfServiceLevel.AtLeastOnce;

        /// <summary>
        /// Gets or sets a value indicating whether a last will is registered.
        /// </summary>
        public bool WillEnabled { get; set; }

        /// <summary>
        /// Gets or sets the last will topic.
        /// </summary>
        public string WillTopic { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the last will payload.
        /// </summary>
        public string WillPayload { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the quality of service of the last will.
        /// </summary>
        public MqttQualityOfServiceLevel WillQos { get; set; } = MqttQualityOfServiceLevel.AtLeastOnce;

        /// <summary>
        /// Gets or sets a value indicating whether the last will is retained.
        /// </summary>
        public bool WillRetain { get; set; }

        /// <summary>
        /// Gets or sets the user name. Prepared for the later authentication step.
        /// </summary>
        public string UserName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the password. Prepared for the later authentication step and never persisted.
        /// </summary>
        public string Password { get; set; } = string.Empty;

        #endregion
    }
}
