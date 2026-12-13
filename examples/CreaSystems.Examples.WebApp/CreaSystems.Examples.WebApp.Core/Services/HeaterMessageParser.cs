//-------------------------------------------------------------------------------------------------------
// <copyright file="HeaterMessageParser.cs" company="CREA SYSTEMS Electronic GmbH">
// Copyright (c) CREA SYSTEMS Electronic GmbH. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------------

#region Namespaces

using System.Text.Json;
using CreaSystems.Examples.WebApp.Core.Models.Protocol;

#endregion

namespace CreaSystems.Examples.WebApp.Core.Services
{
    /// <summary>
    /// Reads the envelope of an incoming heater message and deserializes its value.
    /// </summary>
    public static class HeaterMessageParser
    {
        #region Variables

        /// <summary>
        /// The JSON serializer options used for heater protocol messages.
        /// </summary>
        private static readonly JsonSerializerOptions _serializerOptions = new(JsonSerializerDefaults.Web);

        #endregion

        #region Methods

        /// <summary>
        /// Reads key, type and device identifier. Returns <see langword="null"/> for invalid JSON.
        /// </summary>
        /// <param name="payload">The raw payload.</param>
        /// <param name="key">The message key.</param>
        /// <param name="type">The device type.</param>
        /// <param name="deviceId">The device identifier.</param>
        /// <returns><see langword="true"/> when the envelope could be read.</returns>
        public static bool TryReadEnvelope(string payload, out string key, out int type, out int deviceId)
        {
            key = string.Empty;
            type = 0;
            deviceId = 0;

            try
            {
                using var document = JsonDocument.Parse(payload);
                JsonElement root = document.RootElement;
                key = root.GetProperty("key").GetString() ?? string.Empty;
                type = root.GetProperty("type").GetInt32();
                deviceId = root.GetProperty("deviceId").GetInt32();
                return true;
            }
            catch (JsonException)
            {
                return false;
            }
            catch (KeyNotFoundException)
            {
                return false;
            }
        }

        /// <summary>
        /// Reads a daily plan entry from a <c>value</c> object or from a bare entry.
        /// </summary>
        /// <param name="payload">The raw payload.</param>
        /// <param name="entry">The entry when the payload contains <c>cw</c>.</param>
        /// <returns><see langword="true"/> when an entry was read.</returns>
        public static bool TryReadDailyPlanEntry(string payload, out DailyPlanEntry? entry)
        {
            entry = null;

            try
            {
                using var document = JsonDocument.Parse(payload);
                JsonElement root = document.RootElement;
                JsonElement source = root;

                if (root.TryGetProperty("value", out JsonElement value))
                {
                    if (value.ValueKind != JsonValueKind.Object || !value.TryGetProperty("cw", out _))
                    {
                        return false;
                    }

                    source = value;
                }
                else if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("cw", out _))
                {
                    return false;
                }

                entry = JsonSerializer.Deserialize<DailyPlanEntry>(source.GetRawText(), _serializerOptions);

                return entry is not null;
            }
            catch (JsonException)
            {
                entry = null;
                return false;
            }
        }

        /// <summary>
        /// Deserializes the <c>value</c> of a message.
        /// </summary>
        /// <typeparam name="TValue">The value type.</typeparam>
        /// <param name="payload">The raw payload.</param>
        /// <returns>The value, or <see langword="null"/> when it is missing.</returns>
        public static TValue? ReadValue<TValue>(string payload)
            where TValue : class
        {
            HeaterMessage<TValue>? message = JsonSerializer.Deserialize<HeaterMessage<TValue>>(payload, _serializerOptions);
            return message?.Value;
        }

        /// <summary>
        /// Serializes an outgoing message.
        /// </summary>
        /// <typeparam name="TValue">The value type.</typeparam>
        /// <param name="message">The message.</param>
        /// <returns>The JSON payload.</returns>
        public static string Write<TValue>(HeaterMessage<TValue> message)
        {
            ArgumentNullException.ThrowIfNull(message);
            return JsonSerializer.Serialize(message, _serializerOptions);
        }

        #endregion
    }
}
