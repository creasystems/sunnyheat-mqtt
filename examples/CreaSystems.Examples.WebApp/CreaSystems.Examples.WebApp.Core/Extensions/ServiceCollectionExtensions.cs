//-------------------------------------------------------------------------------------------------------
// <copyright file="ServiceCollectionExtensions.cs" company="CREA SYSTEMS Electronic GmbH">
// Copyright (c) CREA SYSTEMS Electronic GmbH. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------------

#region Namespaces

using CreaSystems.Examples.WebApp.Core.Models;
using CreaSystems.Examples.WebApp.Core.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

#endregion

namespace CreaSystems.Examples.WebApp.Core.Extensions
{
    /// <summary>
    /// Registers shared room, user and heater services.
    /// </summary>
    public static class ServiceCollectionExtensions
    {
        #region Methods

        /// <summary>
        /// Adds repositories, heater gateway and shell options.
        /// </summary>
        /// <param name="services">The service collection.</param>
        /// <param name="configuration">The application configuration.</param>
        /// <returns>The service collection.</returns>
        public static IServiceCollection AddWebAppCore(this IServiceCollection services, IConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);

            services.Configure<WebAppShellOptions>(configuration.GetSection(WebAppShellOptions._sectionName));
            services.Configure<HeaterOptions>(configuration.GetSection(HeaterOptions._sectionName));

            string roomsFilePath = configuration[RoomRepository._roomsFilePathKey] ?? RoomRepository._defaultRoomsFilePath;
            services.AddSingleton(new RoomRepository(roomsFilePath));

            string usersFilePath = configuration[UserRepository._usersFilePathKey] ?? UserRepository._defaultUsersFilePath;
            services.AddSingleton(new UserRepository(usersFilePath));

            services.AddSingleton<HeaterGatewayService>();
            services.AddHostedService(serviceProvider => serviceProvider.GetRequiredService<HeaterGatewayService>());

            return services;
        }

        #endregion
    }
}
