//-------------------------------------------------------------------------------------------------------
// <copyright file="WebAppCookieAuthentication.cs" company="CREA SYSTEMS Electronic GmbH">
// Copyright (c) CREA SYSTEMS Electronic GmbH. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------------

#region Namespaces

using System.Security.Claims;
using CreaSystems.Examples.WebApp.Core.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.DependencyInjection;

#endregion

namespace CreaSystems.Examples.WebApp.Core.Authentication
{
    /// <summary>
    /// Cookie authentication helpers for the shared web application.
    /// </summary>
    public static class WebAppCookieAuthentication
    {
        #region Methods

        /// <summary>
        /// Re-validates the cookie principal against the user store and renews stale claims.
        /// </summary>
        /// <param name="context">The cookie validation context.</param>
        /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
        public static async Task ValidatePrincipalAsync(CookieValidatePrincipalContext context)
        {
            string? userIdValue = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!Guid.TryParse(userIdValue, out Guid userId))
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return;
            }

            UserRepository repository = context.HttpContext.RequestServices.GetRequiredService<UserRepository>();
            Models.AppUser? user = await repository.FindByIdAsync(userId);

            if (user is null)
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return;
            }

            bool hasAdminRole = context.Principal!.IsInRole(UserRepository._adminRole);

            if (hasAdminRole != user.IsAdmin)
            {
                context.ReplacePrincipal(UserRepository.CreatePrincipal(user));
                context.ShouldRenew = true;
            }

            string? name = context.Principal.FindFirstValue(ClaimTypes.Name);

            if (!string.Equals(name, user.UserName, StringComparison.Ordinal))
            {
                context.ReplacePrincipal(UserRepository.CreatePrincipal(user));
                context.ShouldRenew = true;
            }
        }

        #endregion
    }
}
