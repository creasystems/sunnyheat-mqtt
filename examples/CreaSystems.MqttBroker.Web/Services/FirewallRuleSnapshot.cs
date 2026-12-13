//-------------------------------------------------------------------------------------------------------
// <copyright file="FirewallRuleSnapshot.cs" company="CREA SYSTEMS Electronic GmbH">
// Copyright (c) CREA SYSTEMS Electronic GmbH. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------------

namespace CreaSystems.MqttBroker.Web.Services
{
    public sealed partial class FirewallPortProbe
    {
        /// <summary>
        /// The fields of one firewall rule needed for the port check.
        /// </summary>
        /// <param name="name">The rule name.</param>
        /// <param name="applicationName">The application path, if restricted to one program.</param>
        /// <param name="serviceName">The service name, if restricted to a service.</param>
        /// <param name="localPorts">The local port list expression.</param>
        /// <param name="profiles">The profiles the rule applies to.</param>
        /// <param name="action">The allow or block action.</param>
        private sealed class FirewallRuleSnapshot(
            string name,
            string? applicationName,
            string? serviceName,
            string? localPorts,
            int profiles,
            int action)
        {
            /// <summary>
            /// Gets the rule name.
            /// </summary>
            public string Name { get; } = name;

            /// <summary>
            /// Gets the allow or block action.
            /// </summary>
            public int Action { get; } = action;

            /// <summary>
            /// Returns whether the rule covers this profile, process and port.
            /// </summary>
            /// <param name="profileBit">The profile bit.</param>
            /// <param name="port">The TCP port.</param>
            /// <param name="processPath">The path of this process.</param>
            /// <returns><see langword="true"/> when the rule applies.</returns>
            public bool AppliesTo(int profileBit, int port, string? processPath)
            {
                if ((profiles & profileBit) == 0 || !string.IsNullOrWhiteSpace(serviceName))
                {
                    return false;
                }

                bool isOurProcess = !string.IsNullOrWhiteSpace(applicationName)
                    && string.Equals(applicationName, processPath, StringComparison.OrdinalIgnoreCase);

                return (string.IsNullOrWhiteSpace(applicationName) || isOurProcess) && MatchesPort(localPorts, port, isOurProcess);
            }

            /// <summary>
            /// Returns whether the port list contains the port. An empty list is ignored, because packaged
            /// apps leave it empty without opening the port for every program. It counts only for this process.
            /// </summary>
            /// <param name="localPorts">The local port list from the rule.</param>
            /// <param name="port">The TCP port.</param>
            /// <param name="isOurProcess">A value indicating whether the rule targets this executable.</param>
            /// <returns><see langword="true"/> when the port matches.</returns>
            private static bool MatchesPort(string? localPorts, int port, bool isOurProcess)
            {
                if (string.IsNullOrWhiteSpace(localPorts))
                {
                    return isOurProcess;
                }

                if (localPorts == "*")
                {
                    return true;
                }

                foreach (string part in localPorts.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    if (part == "*")
                    {
                        return true;
                    }

                    int dash = part.IndexOf('-');

                    if (dash > 0
                        && int.TryParse(part[..dash], out int start)
                        && int.TryParse(part[(dash + 1)..], out int end)
                        && port >= start
                        && port <= end)
                    {
                        return true;
                    }

                    if (int.TryParse(part, out int value) && value == port)
                    {
                        return true;
                    }
                }

                return false;
            }
        }
    }
}
