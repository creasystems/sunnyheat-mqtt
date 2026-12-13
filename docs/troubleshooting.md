# Troubleshooting

Common issues when running Sunnyheat MQTT locally. For protocol fields see [mqtt-protocol.md](mqtt-protocol.md); for component roles see [architecture.md](architecture.md).

## MQTT broker does not start

**Symptom:** Log entry *MQTT broker could not start*; web UI may still run.

**Typical causes:**

| Cause | What to do |
| --- | --- |
| Port **1883** already in use | Stop the other service (another broker, old app instance) or change `MqttBroker:Port` in `appsettings.json`. |
| Port **8883** in use when TLS is on | Disable TLS for testing or free the TLS port. |
| Missing or invalid TLS certificate | Set `MqttBroker:Tls:Enabled` to `false` for local testing, or generate a PFX (see example `scripts/New-MqttBrokerCertificate.ps1`). |

On Windows the WebApp **MQTT Diagnose** page (`/mqtt`, admin) runs a firewall check for broker ports.

## Cannot connect to the broker

**Symptom:** Client stays disconnected; authentication errors in logs.

| Check | Action |
| --- | --- |
| Host / port | Default sample: `localhost:1883` without TLS. |
| Credentials | Default sample: user `user`, password `password` (`MqttBroker:Authentication` in `appsettings.json`). |
| TLS mismatch | Client `useTls` must match broker `Tls:Enabled`; TLS usually uses port **8883**. |
| Wrong broker | Heater and controller must use the **same** broker IP/hostname. |

## No telemetry / room shows offline

**Symptom:** UI shows offline; no temperature updates.

| Check | Action |
| --- | --- |
| Topic names | Heater must publish to the topic you subscribe to, typically `sunnyheat/<roomKey>/telemetry`. |
| Room configuration | In the WebApp example, `App_Data/rooms.json` must list matching `subscribeTopic`, `publishTopic`, `deviceId`, and `deviceType`. |
| `currentState` timing | Offline is declared after **120 s** without `currentState` (`Heater:OfflineAfterSeconds`). |
| JSON / IDs | Payload must include `key`, `type`, `deviceId`; `type` is **1** for standard heaters; `deviceId` must match the room entry. |
| Gateway running | Ensure the sample app (or your client) is connected and subscribed. |

## Commands have no effect

**Symptom:** `setTemp` or other commands published but heater does not react.

| Check | Action |
| --- | --- |
| Set topic | Publish to `sunnyheat/<roomKey>/set`, not telemetry. |
| Envelope | Include correct `key`, `type`, and `deviceId`. |
| Temperature limits | Sample gateway clamps **5.0–30.0 °C**, 0.5 °C steps. |
| QoS / retain | Match heater expectations; sample rooms often use QoS **1**. |

## Web login fails

**Symptom:** Cannot sign in to the Blazor UI.

| Check | Action |
| --- | --- |
| Default admin | If `App_Data/users.json` is empty `[]`, use **admin** / **admin** (created on first use). |
| Changed passwords | Reset via another admin user or clear `users.json` to `[]` in a dev environment only. |

## Build or run issues (example app)

| Issue | Action |
| --- | --- |
| Wrong startup project | Open `CreaSystems.Examples.WebApp.sln`; startup project must be `CreaSystems.Examples.WebApp`. |
| Missing .NET SDK | Install **.NET SDK 11**. |
| Locked files on build | Stop a running instance of the WebApp before rebuilding. |

## Still stuck?

1. Confirm MQTT with the **MQTT Diagnose** page or a desktop MQTT client (subscribe to telemetry, publish a test to set).
2. Capture one raw JSON payload from telemetry and verify it against [mqtt-protocol.md](mqtt-protocol.md).
3. Open an issue with broker OS, ports, TLS on/off, redacted config, and a sample payload (no real passwords).