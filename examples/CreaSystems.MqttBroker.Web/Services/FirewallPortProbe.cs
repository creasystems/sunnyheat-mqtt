//-------------------------------------------------------------------------------------------------------
// <copyright file="FirewallPortProbe.cs" company="CREA SYSTEMS Electronic GmbH">
// Copyright (c) CREA SYSTEMS Electronic GmbH. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------------

#region Namespaces

using System.Collections;
using System.Reflection;
using CreaSystems.MqttBroker.Web.Models;

#endregion

namespace CreaSystems.MqttBroker.Web.Services
{
    /// <summary>
    /// Checks whether the Windows Firewall allows inbound TCP traffic on a port.
    /// Only rules for every program or for this process count. Rules of other applications do not.
    /// </summary>
    public sealed partial class FirewallPortProbe
    {
        #region Variables

        /// <summary>
        /// The Windows Firewall domain profile bit.
        /// </summary>
        private const int _profileDomain = 1;

        /// <summary>
        /// The Windows Firewall private profile bit.
        /// </summary>
        private const int _profilePrivate = 2;

        /// <summary>
        /// The Windows Firewall public profile bit.
        /// </summary>
        private const int _profilePublic = 4;

        /// <summary>
        /// The TCP protocol number in firewall rules.
        /// </summary>
        private const int _protocolTcp = 6;

        /// <summary>
        /// The any-protocol value in firewall rules.
        /// </summary>
        private const int _protocolAny = 256;

        /// <summary>
        /// The inbound direction value in firewall rules.
        /// </summary>
        private const int _directionInbound = 1;

        /// <summary>
        /// The allow action value in firewall rules.
        /// </summary>
        private const int _ationAllow = 1;

        /// <summary>
        /// The COM ProgID of the firewall policy object.
        /// </summary>
        private const string _policyProgId = "HNetCfg.FwPolicy2";

        #endregion

        #region Methods

        /// <summary>
        /// Checks the inbound rules of the active firewall profiles.
        /// </summary>
        /// <param name="port">The TCP port.</param>
        /// <returns>The check result.</returns>
        public static FirewallPortReport Check(int port)
        {
            if (!OperatingSystem.IsWindows())
            {
                return new FirewallPortReport { Port = port, Error = "Nur unter Windows verfügbar." };
            }

            try
            {
                var policyType = Type.GetTypeFromProgID(_policyProgId);

                if (policyType is null)
                {
                    return new FirewallPortReport { Port = port, Error = "Windows-Firewall-API nicht verfügbar." };
                }

                object policy = Activator.CreateInstance(policyType)
                    ?? throw new InvalidOperationException("Windows-Firewall-API nicht verfügbar.");
                int activeProfiles = Read<int>(policy, "CurrentProfileTypes");
                string? processPath = Environment.ProcessPath;
                List<FirewallRuleSnapshot> rules = ReadRules(Read<object>(policy, "Rules"));

                List<FirewallProfileResult> profiles = [];
                AddProfile(profiles, policy, rules, activeProfiles, _profileDomain, "Domäne", port, processPath);
                AddProfile(profiles, policy, rules, activeProfiles, _profilePrivate, "Privat", port, processPath);
                AddProfile(profiles, policy, rules, activeProfiles, _profilePublic, "Öffentlich", port, processPath);

                return new FirewallPortReport { Port = port, IsSupported = true, Profiles = profiles };
            }
            catch (Exception exception)
            {
                return new FirewallPortReport { Port = port, Error = exception.Message };
            }
        }

        /// <summary>
        /// Adds the result of one profile when it is active.
        /// </summary>
        /// <param name="profiles">The profile results to append to.</param>
        /// <param name="policy">The firewall policy COM object.</param>
        /// <param name="rules">The inbound rule snapshots.</param>
        /// <param name="activeProfiles">The bitmask of active profiles.</param>
        /// <param name="profileBit">The profile bit to evaluate.</param>
        /// <param name="profileName">The display name of the profile.</param>
        /// <param name="port">The TCP port.</param>
        /// <param name="processPath">The path of this process, or <see langword="null"/>.</param>
        private static void AddProfile(
            List<FirewallProfileResult> profiles,
            object policy,
            List<FirewallRuleSnapshot> rules,
            int activeProfiles,
            int profileBit,
            string profileName,
            int port,
            string? processPath)
        {
            if ((activeProfiles & profileBit) == 0)
            {
                return;
            }

            bool firewallEnabled = Read<bool>(policy, "FirewallEnabled", profileBit);

            if (!firewallEnabled)
            {
                profiles.Add(new FirewallProfileResult { Name = profileName, IsOpen = true });
                return;
            }

            FirewallRuleSnapshot? blockRule = null;
            FirewallRuleSnapshot? allowRule = null;

            foreach (FirewallRuleSnapshot rule in rules)
            {
                if (!rule.AppliesTo(profileBit, port, processPath))
                {
                    continue;
                }

                if (rule.Action == _ationAllow)
                {
                    allowRule ??= rule;
                }
                else
                {
                    blockRule ??= rule;
                }
            }

            // A matching block rule overrides an allow rule.
            bool defaultAllows = Read<int>(policy, "DefaultInboundAction", profileBit) == _ationAllow;
            bool isOpen = blockRule is null && (allowRule is not null || defaultAllows);
            profiles.Add(new FirewallProfileResult
            {
                Name = profileName,
                FirewallEnabled = true,
                IsOpen = isOpen,
                RuleName = blockRule?.Name ?? allowRule?.Name,
            });
        }

        /// <summary>
        /// Reads the inbound TCP rules once.
        /// </summary>
        /// <param name="rules">The firewall rules collection.</param>
        /// <returns>The rule snapshots.</returns>
        private static List<FirewallRuleSnapshot> ReadRules(object rules)
        {
            List<FirewallRuleSnapshot> snapshots = [];

            foreach (object rule in (IEnumerable)rules)
            {
                int protocol = Read<int>(rule, "Protocol");
                int direction = Read<int>(rule, "Direction");

                if (!Read<bool>(rule, "Enabled") || direction != _directionInbound || (protocol != _protocolTcp && protocol != _protocolAny))
                {
                    continue;
                }

                snapshots.Add(new FirewallRuleSnapshot(
                    Read<string>(rule, "Name") ?? string.Empty,
                    Read<string>(rule, "ApplicationName"),
                    Read<string>(rule, "ServiceName"),
                    Read<string>(rule, "LocalPorts"),
                    Read<int>(rule, "Profiles"),
                    Read<int>(rule, "Action")));
            }

            return snapshots;
        }

        /// <summary>
        /// Reads a COM property. Parameterized firewall properties are only exposed through IDispatch,
        /// so late binding is required here.
        /// </summary>
        /// <typeparam name="T">The property type.</typeparam>
        /// <param name="target">The COM object.</param>
        /// <param name="name">The property name.</param>
        /// <param name="argument">The optional index argument for profile-specific properties.</param>
        /// <returns>The property value.</returns>
        private static T Read<T>(object target, string name, object? argument = null)
        {
            object? value;

            try
            {
                value = target.GetType().InvokeMember(
                    name,
                    BindingFlags.GetProperty,
                    binder: null,
                    target,
                    argument is null ? null : [argument]);
            }
            catch (TargetInvocationException)
            {
                return default!;
            }

            if (value is null)
            {
                return default!;
            }

            if (value is T typed)
            {
                return typed;
            }

            try
            {
                return (T)Convert.ChangeType(value, typeof(T));
            }
            catch (InvalidCastException)
            {
                throw new InvalidOperationException($"Firewall-Eigenschaft {name} hat den Typ {value.GetType().FullName}.");
            }
        }

        #endregion
    }
}
