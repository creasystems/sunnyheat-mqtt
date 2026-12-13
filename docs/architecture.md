# Architecture

Sunnyheat MQTT integration keeps control and telemetry on your local network. No cloud service is required for the patterns described in this repository.

## Components

| Component | Role |
| --- | --- |
| **Infrared heater** | Runs the heater firmware, connects to an MQTT broker as a client, publishes status on a telemetry topic and listens on a command topic. |
| **MQTT broker** | Routes messages between clients. The [CreaSystems.Examples.WebApp](../examples/CreaSystems.Examples.WebApp/README.md) sample hosts an embedded broker; you can also use Mosquitto or another broker on your LAN. |
| **Gateway / WebApp** | Optional application that subscribes to telemetry per room, caches state, and publishes commands (see `HeaterGatewayService` in the WebApp example). |
| **Smart home or custom client** | Home Assistant, ioBroker, or your own code: another MQTT client that uses the same topics and JSON protocol. |

## Data flow

```text
                    ┌─────────────────┐
                    │   MQTT broker   │
                    │  (e.g. :1883)   │
                    └────────┬────────┘
           publish           │           publish
     telemetry               │               commands
           │                 │                 │
    ┌──────▼──────┐    subscribe/subscribe  ┌──▼────────────┐
    │   Heater    │◄───────────────────────│ WebApp / HA / │
    │  (device)   │      commands          │   ioBroker    │
    └─────────────┘                        └───────────────┘
           ▲
           │ subscribe commands
           │ (sunnyheat/<key>/set)
```

1. The **heater** publishes JSON messages (for example `currentState`) to its **telemetry** topic.
2. Controllers **subscribe** to telemetry and **publish** commands to the **set** topic.
3. The broker forwards payloads; it does not interpret Sunnyheat JSON.

## Topics and rooms

Each heater (or room) uses a short **room key** in the topic path, for example `gl` or `livingroom`:

- Telemetry (heater → network): `sunnyheat/<roomKey>/telemetry`
- Commands (network → heater): `sunnyheat/<roomKey>/set`

The WebApp example stores per-room `subscribeTopic`, `publishTopic`, `deviceId`, and `deviceType` in `App_Data/rooms.json`. Templates in `appsettings.json` default to `sunnyheat/{roomKey}/telemetry` and `sunnyheat/{roomKey}/set`.

## Example WebApp stack

The sample solution under `examples/` is structured as:

- **`CreaSystems.MqttBroker.Web`** – embedded MQTT broker, TLS optional, diagnostic MQTT client page.
- **`CreaSystems.Examples.WebApp.Core`** – room/user storage, heater protocol parsing, gateway service.
- **`CreaSystems.Examples.WebApp`** – Blazor Server host, authentication, UI for rooms and administration.

On startup the host enables the broker, runs the gateway against configured rooms, and serves the web UI. Platform-specific integration steps live under `integrations/`; protocol details live in [mqtt-protocol.md](mqtt-protocol.md).

## Design principles

- **Local-first** – broker and clients on the LAN.
- **One protocol** – all integrations use the same JSON envelope and message keys.
- **Separation** – integration guides reference shared docs instead of duplicating protocol text.