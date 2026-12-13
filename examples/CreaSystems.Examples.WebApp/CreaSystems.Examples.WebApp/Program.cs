//-------------------------------------------------------------------------------------------------------
// <copyright file="Program.cs" company="CREA SYSTEMS Electronic GmbH">
// Copyright (c) CREA SYSTEMS Electronic GmbH. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------------

#region Namespaces

using CreaSystems.MqttBroker.Web.Components.Pages;
using CreaSystems.MqttBroker.Web.Extensions;
using CreaSystems.Examples.WebApp.Components;
using CreaSystems.Examples.WebApp.Core;
using CreaSystems.Examples.WebApp.Core.Authentication;
using CreaSystems.Examples.WebApp.Core.Extensions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;

#endregion

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

Directory.CreateDirectory(Path.Combine(builder.Environment.ContentRootPath, "App_Data"));
Directory.CreateDirectory(Path.Combine(builder.Environment.ContentRootPath, "logs"));
string dataProtectionKeysPath = Path.Combine(builder.Environment.ContentRootPath, "App_Data", "keys");
Directory.CreateDirectory(dataProtectionKeysPath);

builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeysPath))
    .SetApplicationName("CreaSystems.Examples.WebApp");

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddMqttBrokerWeb(builder.Configuration);
builder.Services.AddWebAppCore(builder.Configuration);
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/account/login";
        options.Events.OnValidatePrincipal = WebAppCookieAuthentication.ValidatePrincipalAsync;
    });
builder.Services.AddAuthorization();

WebApplication app = builder.Build();

app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddAdditionalAssemblies(typeof(WebAppCoreAssemblyMarker).Assembly, typeof(MqttClient).Assembly)
    .RequireAuthorization();

app.MapGet("/", () => Results.Redirect("/rooms"));

app.MapPost(
        "/account/logout",
        async (HttpContext context) =>
        {
            await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Results.Redirect("/account/login");
        })
    .RequireAuthorization();

app.Run();