# MQTT protocol

Sunnyheat heaters exchange **UTF-8 JSON** over MQTT. Every message shares the same envelope; the `key` field defines the payload shape in `value`.

This document is the canonical reference for Home Assistant, ioBroker, and custom clients. Integration READMEs should link here instead of copying the full specification.

## Topics

| Direction | Topic pattern | Typical use |
| --- | --- | --- |
| Heater → clients | `sunnyheat/<roomKey>/telemetry` | Status, device info, daily-plan fragments |
| Clients → heater | `sunnyheat/<roomKey>/set` | Commands and requests |

Replace `<roomKey>` with a stable identifier (letters/numbers), for example `gl` → `sunnyheat/gl/telemetry` and `sunnyheat/gl/set`.

Configure QoS and retain per room in the WebApp example (`rooms.json`). Defaults in the sample app use QoS 1 for publish/subscribe unless you change them.

## Message envelope

All payloads are JSON objects:

| Field | Type | Description |
| --- | --- | --- |
| `key` | string | Message type (see table below). |
| `type` | number | Device type; infrared heater uses `1` (`HeaterDeviceTypes.InfraredHeater`). |
| `deviceId` | number | Heater instance ID configured for the room. |
| `value` | object or number | Payload; shape depends on `key`. May be omitted or empty for some requests. |

Serialization uses ASP.NET Core default JSON naming (**camelCase** property names in payloads).

### Example: current state (telemetry)

```json
{
  "key": "currentState",
  "type": 1,
  "deviceId": 11681,
  "value": {
    "targetTemp": 21.5,
    "currentTemp": 20.0,
    "currentSetpoint": 45,
    "rssi": -62,
    "currentLight": 0,
    "window": 0,
    "humidity": 42
  }
}
```

## Message keys

| `key` | Direction | `value` | Description |
| --- | --- | --- | --- |
| `currentState` | Heater → clients | `CurrentStateValue` | Cyclic status (temperatures, output, sensors). |
| `deviceInfo` | Heater → clients | `DeviceInfoValue` | Software, hardware, and firmware strings. |
| `getCurrentState` | Clients → heater | empty | Request a fresh `currentState`. |
| `getDeviceInfo` | Clients → heater | empty | Request `deviceInfo`. |
| `setTemp` | Clients → heater | `SetTempValue` | Set target temperature (0.5 °C steps). |
| `setLight` | Clients → heater | `SetLightValue` | Light on/off where supported. |
| `getDP` | Clients → heater | calendar week (number) | Request daily-plan data for a week. |
| `editDP` | Clients → heater | `DailyPlanEntry` | Add, change, or remove a schedule point. |
| `dp` | Heater → clients | `DailyPlanEntry` | One daily-plan entry from the heater. |

## Value types

### `currentState` → `value`

| Field | Type | Notes |
| --- | --- | --- |
| `targetTemp` | number | Target temperature (°C). |
| `currentTemp` | number | Measured room temperature (°C). |
| `currentSetpoint` | number | Current heating output 0–100 (%). |
| `rssi` | number | Wi‑Fi signal strength. |
| `currentLight` | number | `1` on, `0` off, `-1` if no light output. |
| `window` | number | `1` open, `0` closed, `-1` if no window sensor. |
| `humidity` | number | 0–100 (%), or `-1` if unavailable. |

The WebApp example treats the room as **offline** if no `currentState` arrives within `OfflineAfterSeconds` (default **120**).

### `setTemp` → `value`

```json
{ "targetTemp": 22.0 }
```

Valid range in the sample gateway: **5.0–30.0 °C**, rounded to **0.5 °C**.

### `setLight` → `value`

```json
{ "light": 1 }
```

`1` = on, `0` = off.

### `deviceInfo` → `value`

| Field | Type |
| --- | --- |
| `swVersion` | string |
| `hwVersion` | string |
| `firmware` | string |

### Daily plan (`editDP`, `dp`)

`value` uses short JSON names:

| Field | JSON name | Description |
| --- | --- | --- |
| Index | `i` | `-1` add, `-2` remove, `≥ 0` edit existing. |
| Calendar week | `cw` | Week number. |
| Weekday | `wd` | Monday = `0`. |
| Hour | `hr` | 0–23. |
| Minute | `min` | 0–59. |
| Temperature | `temp` | Target (°C). |
| Light | `li` | `1` / `0`. |

Example edit command:

```json
{
  "key": "editDP",
  "type": 1,
  "deviceId": 11681,
  "value": {
    "i": -1,
    "cw": 12,
    "wd": 2,
    "hr": 7,
    "min": 30,
    "temp": 20.0,
    "li": 0
  }
}
```

## Client behaviour (reference)

The WebApp **gateway** (`HeaterGatewayService`):

- Connects to the broker with client id `sunnyheat-gateway`.
- Subscribes to each room’s telemetry topic.
- Parses envelopes via `key`, updates cached state, publishes commands on the room’s set topic.

Your integration should:

1. Subscribe to `sunnyheat/<roomKey>/telemetry`.
2. Publish commands to `sunnyheat/<roomKey>/set` with the envelope above.
3. Match `type` and `deviceId` to the heater you control.

## Related documentation

- [architecture.md](architecture.md) – system overview.
- [troubleshooting.md](troubleshooting.md) – connection and status issues.
- Future: [mqtt-topics.md](mqtt-topics.md), [configuration.md](configuration.md), [security.md](security.md).