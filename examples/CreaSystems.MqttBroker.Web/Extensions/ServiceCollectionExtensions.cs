//-------------------------------------------------------------------------------------------------------
// <copyright file="ServiceCollectionExtensions.cs" company="CREA SYSTEMS Electronic GmbH">
// Copyright (c) CREA SYSTEMS Electronic GmbH. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------------

#region Namespaces

using CreaSystems.MqttBroker.Web.Models;
using CreaSystems.MqttBroker.Web.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

#endregion

namespace CreaSystems.MqttBroker.Web.Extensions
{
    /// <summary>
    /// Registers the hosted MQTT broker and the diagnostics client.
    /// </summary>
    public static class ServiceCollectionExtensions
    {
        #region Variables

        /// <summary>
        /// The configuration key of the diagnostics settings file.
        /// </summary>
        public const string _settingsFilePathKey = "Storage:SettingsFilePath";

        /// <summary>
        /// The diagnostics settings file used when none is configured.
        /// </summary>
        private const string _defaultSettingsFilePath = "App_Data/mqttclientsettings.json";

        #endregion

        #region Methods

        /// <summary>
        /// Adds the broker, the client factory and the diagnostics page services.
        /// </summary>
        /// <param name="services">The service collection.</param>
        /// <param name="configuration">The application configuration.</param>
        /// <returns>The service collection.</returns>
        public static IServiceCollection AddMqttBrokerWeb(this IServiceCollection services, IConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);

            services.Configure<BrokerOptions>(configuration.GetSection(BrokerOptions._sectionName));
            services.AddSingleton<BrokerCertificate>();
            services.AddSingleton<IMqttConnectionValidator>(serviceProvider =>
            {
                BrokerOptions options = serviceProvider.GetRequiredService<IOptions<BrokerOptions>>().Value;
                return options.Authentication.Enabled
                    ? new CredentialConnectionValidator(options.Authentication)
                    : new AllowAllConnectionValidator();
            });
            services.AddHostedService<MqttBrokerHostedService>();
            services.AddSingleton<MqttClientServiceFactory>();
            services.AddSingleton<FirewallPortProbe>();

            string settingsFilePath = configuration[_settingsFilePathKey] ?? _defaultSettingsFilePath;
            services.AddSingleton(new JsonFileStore<MqttClientSettings>(settingsFilePath));
            services.AddScoped(serviceProvider =>
                serviceProvider.GetRequiredService<MqttClientServiceFactory>().Create());

            return services;
        }

        #endregion
    }
}
