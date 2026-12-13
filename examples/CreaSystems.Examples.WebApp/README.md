# CreaSystems.Examples.WebApp

A Blazor Server sample application for controlling SunnyHeat infrared heaters via MQTT.

The application includes an embedded MQTT broker and provides local control without requiring any cloud services.

## Features

- Blazor Server web application
- Embedded MQTT broker
- Local control of SunnyHeat infrared heaters
- No cloud dependency
- Web-based user authentication
- MQTT communication without TLS or optionally with TLS
- Configurable MQTT broker settings

## Requirements

- [.NET SDK 11](https://dotnet.microsoft.com/download)
- Visual Studio 2026 (or newer) with the ASP.NET workload

## Run the Application

1. Open `CreaSystems.Examples.WebApp.sln` in Visual Studio.
2. Set `CreaSystems.Examples.WebApp` as the startup project.
3. Press **F5** to build and start the application.
4. Open the application in your browser.
5. Sign in using the default administrator account.

### Default Administrator Account

The application creates a default administrator account on first startup when `App_Data/users.json` is empty.

| Property | Value |
|---|---|
| Username | `admin` |
| Password | `admin` |
| Role | Administrator |

**Security Notice**

The default credentials are intended for testing and demonstration purposes only.

Before using the application in a production environment:

- Change the default administrator password.
- Use a strong, unique password.
- Never expose the application to the public internet with default credentials.
- Ensure that passwords are stored securely.

## MQTT Broker Configuration

The application includes an embedded MQTT broker.

### Default MQTT Settings

| Property | Default Value |
|---|---|
| Protocol | MQTT |
| TLS | Disabled |
| Port | `1883` |
| Username | `user` |
| Password | `password` |

The MQTT credentials and broker configuration are defined in `appsettings.json`.

**Security Notice**

The default MQTT credentials are intended for local testing only. Change them before deploying the application in a production environment.

## Optional TLS Configuration

TLS encryption can optionally be enabled for MQTT communication.

There are two ways to enable TLS:

1. Open the web application and enable TLS in the MQTT settings.
2. Set `MqttBroker:Tls:Enabled` to `true` in `appsettings.json`.

### Generate a TLS Certificate

A certificate can be generated using the provided PowerShell script:

```powershell
scripts/New-MqttBrokerCertificate.ps1
```

Make sure the certificate is correctly configured and trusted by the MQTT clients connecting to the broker.

## Configuration

Application settings are maintained in:

```text
appsettings.json
```

User account information is stored in:

```text
App_Data/users.json
```

MQTT broker certificates and additional configuration files are maintained according to the application settings.

## Project Purpose

This sample demonstrates how SunnyHeat infrared heaters can be integrated and controlled through a locally hosted MQTT broker and a Blazor Server application.

The goal is to provide a simple, self-hosted solution without relying on external cloud services.

## License

See the repository license for usage and distribution terms.