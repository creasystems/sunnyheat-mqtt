# SunnyHeat MQTT

**A local MQTT-based integration platform for SunnyHeat infrared heaters.**

SunnyHeat MQTT provides example applications and integration guides for connecting and controlling SunnyHeat infrared heaters through MQTT.

The project focuses on local communication without requiring external cloud services.

## Overview

This repository contains C# example applications and documentation demonstrating how SunnyHeat infrared heaters can be integrated into different environments using MQTT.

The examples are designed to help developers and advanced users build their own local smart heating integrations.

## Features

- Local MQTT communication
- No mandatory cloud connection
- Embedded MQTT broker example
- Blazor Server web application
- Configurable MQTT authentication
- Optional TLS encryption
- Integration guides for smart home platforms
- C# examples for developers

## Repository Structure

```text
sunnyheat-mqtt/
│
├── examples/
│   ├── CreaSystems.Examples.WebApp/
│
├── integrations/
│   ├── Smart-Assistant/
│   └── ioBroker/
│
├── docs/
│
├── README.md
└── .gitignore
```

The example directory names above represent the intended organization. Actual project names may differ.

## Example Applications

### 1. CreaSystems.Examples.WebApp

A Blazor Server sample application with an embedded MQTT broker for controlling SunnyHeat infrared heaters.

**Features:**
- Web-based user interface
- Embedded MQTT broker
- Local operation without cloud services
- Administrator authentication
- MQTT communication on port `1883`
- Optional TLS encryption

**Requirements:**
- .NET SDK 11
- Visual Studio 2026 or newer
- ASP.NET workload

**Default login credentials:**

| Property | Value |
|---|---|
| Username | `admin` |
| Password | `admin` |

The default administrator account is created on first startup if `App_Data/users.json` is empty.

See the example-specific README for installation and configuration instructions.

### 2. Additional C# Examples

Additional C# example applications demonstrate alternative approaches to MQTT communication and SunnyHeat integration.

Documentation and setup instructions will be provided in the respective project directories.

### 3. Additional C# Examples

Further examples will extend the available integration and control possibilities.

See the `examples/` directory for the available projects.

## Smart Home Integrations

### Smart Assistant

Documentation for integrating SunnyHeat infrared heaters with Smart Assistant using MQTT.

See:

`integrations/Smart-Assistant/`

### ioBroker

Documentation and examples for integrating SunnyHeat infrared heaters into ioBroker.

See:

`integrations/ioBroker/`

## MQTT Configuration

The embedded MQTT broker example uses the following default settings:

| Property | Default Value |
|---|---|
| Protocol | MQTT |
| Host | localhost |
| Port | 1883 |
| TLS | Disabled |
| Username | `user` |
| Password | `password` |

These settings are intended for local testing and demonstration.

TLS can optionally be enabled through the application settings or the web interface.

## Security

The example applications may use predefined credentials for demonstration purposes.

**Important: Change all default passwords before using the applications in a production environment.**

Additional recommendations:

- Use strong, unique passwords.
- Enable TLS when communication takes place over untrusted networks.
- Restrict access to the MQTT broker.
- Do not expose the broker directly to the public internet.
- Never commit production credentials, private keys or certificates to GitHub.

## Getting Started

1. Clone this repository.
2. Install the required .NET SDK.
3. Open `SunnyHeat.sln` in Visual Studio.
4. Select the example application you want to run.
5. Configure the MQTT connection.
6. Start the application and test the integration.

Refer to the README files in the individual example directories for detailed instructions.

## Project Goals

The main goals of SunnyHeat MQTT are:

- Enable local control of SunnyHeat infrared heaters.
- Provide practical MQTT integration examples.
- Support smart home platforms.
- Make integration easier for developers and advanced users.
- Avoid mandatory cloud dependencies.

## Contributing

Contributions, suggestions and improvements are welcome.

If you discover a problem or have an idea for improving the examples, please open an issue or submit a pull request.

## License

See the repository license for licensing and distribution information.