//-------------------------------------------------------------------------------------------------------
// <copyright file="MqttReceivedMessage.cs" company="CREA SYSTEMS Electronic GmbH">
// Copyright (c) CREA SYSTEMS Electronic GmbH. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------------

#region Namespaces

using MQTTnet.Protocol;

#endregion

namespace CreaSystems.MqttBroker.Web.Services
{
    /// <summary>
    /// A received MQTT application message.
    /// </summary>
    /// <param name="Topic">The topic the message was published on.</param>
    /// <param name="Payload">The payload decoded as UTF-8 text.</param>
    /// <param name="QualityOfService">The quality of service the message was delivered with.</param>
    /// <param name="Retain">A value indicating whether the broker stored the message as retained.</param>
    /// <param name="ReceivedAt">The local time the message was received.</param>
    public sealed record MqttReceivedMessage(
        string Topic,
        string Payload,
        MqttQualityOfServiceLevel QualityOfService,
        bool Retain,
        DateTimeOffset ReceivedAt);
}
