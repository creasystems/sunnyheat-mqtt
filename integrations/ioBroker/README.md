# SunnyHeat Integration for ioBroker via MQTT

This guide explains how to integrate and control SunnyHeat infrared heaters in **ioBroker** using the local MQTT interface.

The integration allows you to monitor and control your heating system locally, without requiring any cloud services.

All required data points are created automatically and can be used for visualizations (VIS, Jarvis, Lovelace) and automation scripts.

## Prerequisites

Before starting, make sure you have:

- A running **ioBroker** installation.
- The **MQTT adapter** installed (`mqtt.0`), configured either as a broker/server or as a client.
- The **JavaScript adapter** installed (`javascript.0`).
- The **Device ID** of your SunnyHeat heater. You can find it in the heater's web interface under *MQTT API* (for example, `11681`).

## Step 1: Enable MQTT in the SunnyHeat Web Interface

1. Open the local web interface of your SunnyHeat heater in your browser.
2. Navigate to **MQTT API**.
3. Note the **Device ID** displayed at the top of the page (for example, `11681`).
4. Enter the connection details of your ioBroker server or MQTT broker:

   | Setting | Description |
   |---|---|
   | Host | IP address of your ioBroker server or MQTT broker |
   | Port | `1883` (default MQTT port) |
   | Username | Your MQTT broker username |
   | Password | Your MQTT broker password |

5. Check the MQTT topics under **TOPICS**. The recommended default values are:

   | Setting | Topic | Recommended configuration |
   |---|---|---|
   | Publish topic | `sunnyheat/yourheater/telemetry` | QoS 1, retain enabled |
   | Subscribe topic | `sunnyheat/yourheater/set` | QoS 1 |

6. Save the settings.

Once the status **Client: connected** appears in the web interface, the heater is successfully connected to your MQTT broker.

## Step 2: Configure the ioBroker MQTT Adapter

The MQTT adapter must receive telemetry messages from your SunnyHeat heater.

**Note:** If your ioBroker MQTT adapter is configured as a broker/server, this configuration may already be active.

If ioBroker operates as an MQTT client connected to an external broker (for example, Mosquitto), subscribe to the SunnyHeat topics.

1. Open **Instances** in the ioBroker administration interface.
2. Find the `mqtt.0` instance.
3. Click the wrench icon to open its configuration.
4. Open the **MQTT Settings** or **Client Settings** tab.
5. Enter the following subscription pattern in the subscription field:

   ```text
   sunnyheat/#
   ```

   Alternatively, you can use `#` to subscribe to all available topics.

6. Click **Save and Close**.

The MQTT adapter should now receive the telemetry messages published by the heater.

## Step 3: Add the SunnyHeat Integration Script

The JavaScript integration script automatically creates the required data points and processes incoming MQTT messages.

It also allows you to change the target temperature directly from ioBroker.

### 3.1 Create a New JavaScript

1. Open **Scripts** in the ioBroker administration interface.
2. Click the **plus (+)** icon to create a new script.
3. Select **JavaScript**.
4. Enter a name, for example:

   `SunnyHeat_11681`

5. Insert the complete script below.

### 3.2 Integration Script

```javascript
// ============================================================
// CONFIGURATION: Enter your SunnyHeat Device ID here
// ============================================================

const DEVICE_ID = 11681;

const MQTT_INSTANCE = 'mqtt.0';

const TOPIC_TELEMETRY = `${MQTT_INSTANCE}.sunnyheat.yourheater.telemetry`;
const TOPIC_SET_RAW = 'sunnyheat/yourheater/set';

const BASE_PATH = `0_userdata.0.Sunnyheat.${DEVICE_ID}`;

// 1. Automatically create data points if they do not exist

const statesToCreate = [
    {
        id: `${BASE_PATH}.IstTemperatur`,
        common: {
            name: 'Current room temperature',
            type: 'number',
            role: 'value.temperature',
            unit: '°C',
            read: true,
            write: false
        }
    },
    {
        id: `${BASE_PATH}.SollTemperatur`,
        common: {
            name: 'Target temperature',
            type: 'number',
            role: 'level.temperature',
            unit: '°C',
            min: 5,
            max: 30,
            read: true,
            write: true
        }
    },
    {
        id: `${BASE_PATH}.CurrentSetpoint`,
        common: {
            name: 'Current setpoint',
            type: 'number',
            role: 'value.temperature',
            unit: '°C',
            read: true,
            write: false
        }
    },
    {
        id: `${BASE_PATH}.WLAN_Signal`,
        common: {
            name: 'WiFi signal strength',
            type: 'number',
            role: 'value',
            unit: '%',
            read: true,
            write: false
        }
    }
];

statesToCreate.forEach(state => {
    if (!existsState(state.id)) {
        createState(state.id, 0, state.common);
    }
});

// Helper function to process incoming JSON telemetry data

function parseTelemetry(rawVal) {
    if (!rawVal) return;

    try {
        const data = JSON.parse(rawVal);

        if (
            data.deviceId === DEVICE_ID &&
            data.key === 'currentState' &&
            data.value
        ) {
            setState(`${BASE_PATH}.IstTemperatur`, data.value.currentTemp, true);
            setState(`${BASE_PATH}.SollTemperatur`, data.value.targetTemp, true);
            setState(`${BASE_PATH}.CurrentSetpoint`, data.value.currentSetpoint, true);
            setState(`${BASE_PATH}.WLAN_Signal`, data.value.rssi, true);
        }

    } catch (e) {
        log(
            `SunnyHeat (${DEVICE_ID}): Error parsing MQTT data: ${e}`,
            'warn'
        );
    }
}

// 2. Process incoming telemetry messages from the heater

on({ id: TOPIC_TELEMETRY, change: 'any' }, function (obj) {
    if (obj.state) {
        parseTelemetry(obj.state.val);
    }
});

// Read the last stored value (retained MQTT message) on script startup

if (existsState(TOPIC_TELEMETRY)) {
    const initialVal = getState(TOPIC_TELEMETRY).val;

    setTimeout(() => parseTelemetry(initialVal), 1000);
}

// 3. Send a new target temperature from ioBroker to the heater

on({ id: `${BASE_PATH}.SollTemperatur`, ack: false }, function (obj) {
    const newTemp = parseFloat(obj.state.val);

    if (isNaN(newTemp)) return;

    const payload = JSON.stringify({
        key: 'setTemp',
        type: 1,
        deviceId: DEVICE_ID,
        value: {
            targetTemp: newTemp
        }
    });

    sendTo(MQTT_INSTANCE, 'sendMessage2Client', {
        topic: TOPIC_SET_RAW,
        message: payload
    });
});
```

### 3.3 Configure and Start the Script

Before starting the script, adjust the Device ID.

Find this line near the beginning:

```javascript
const DEVICE_ID = 11681;
```

Replace `11681` with the actual Device ID of your SunnyHeat heater.

Then:

1. Save the script.
2. Start it using the **Play** button.
3. Check the script log for possible errors.
4. Verify that the SunnyHeat data points have been created.

### 3.4 Support for Multiple Heaters

You can integrate multiple SunnyHeat heaters using separate instances of the same script.

For each additional heater:

1. Copy the existing script.
2. Assign a unique script name, for example:
   - `SunnyHeat_11681`
   - `SunnyHeat_11682`
   - `SunnyHeat_11683`
3. Change the `DEVICE_ID` value in each script.
4. Save and start each script.

All data points are automatically organized by Device ID:

```text
0_userdata.0.Sunnyheat/
│
├── 11681/
│   ├── IstTemperatur
│   ├── SollTemperatur
│   ├── CurrentSetpoint
│   └── WLAN_Signal
│
├── 11682/
│   ├── IstTemperatur
│   ├── SollTemperatur
│   ├── CurrentSetpoint
│   └── WLAN_Signal
│
└── 11683/
    ├── IstTemperatur
    ├── SollTemperatur
    ├── CurrentSetpoint
    └── WLAN_Signal
```

This structure keeps all heaters clearly separated and easy to manage.

## Step 4: Use the SunnyHeat Data Points in ioBroker

After the script has started successfully, four data points are available for each heater.

You can find them under:

`Objects → 0_userdata.0 → Sunnyheat → DEVICE_ID`

### Available Data Points

| Data Point | Description | Access | Unit |
|---|---|---|---|
| `IstTemperatur` | Current measured room temperature | Read-only | °C |
| `SollTemperatur` | Configured target temperature | Read/Write | °C |
| `CurrentSetpoint` | Currently active setpoint reported by the heater | Read-only | °C |
| `WLAN_Signal` | WiFi signal strength | Read-only | % |

### Changing the Target Temperature

The `SollTemperatur` data point can be used to control the heater.

To change the target temperature:

1. Open **Objects** in ioBroker.
2. Navigate to `0_userdata.0.Sunnyheat.DEVICE_ID`.
3. Select `SollTemperatur`.
4. Enter the desired temperature.
5. Write the new value without setting the acknowledgement flag (`ack`).

The JavaScript integration script detects the change and sends an MQTT command to the heater.

The heater then reports its updated state through MQTT telemetry.

### Using the Data Points in Visualizations

The automatically created data points can be used in different ioBroker visualization and automation solutions, for example:

- **VIS** – Create dashboards displaying temperatures and WiFi signal strength.
- **Jarvis** – Integrate temperature values and controls into your smart home interface.
- **Lovelace** – Use the data points in compatible visualization setups.
- **JavaScript** – Create custom automation scripts and heating schedules.

## Troubleshooting

If the data points are not created or the heater cannot be controlled, check the following:

1. Make sure the MQTT broker is running.
2. Verify that the SunnyHeat web interface displays **Client: connected**.
3. Check the MQTT adapter instance (`mqtt.0`) in ioBroker.
4. Verify that the subscription pattern includes `sunnyheat/#`.
5. Check the Device ID in the JavaScript integration script.
6. Make sure the JavaScript adapter is running.
7. Check the script log for parsing or MQTT errors.
8. Verify that the MQTT telemetry topic is received by ioBroker.
9. Check that the MQTT adapter supports the `sendMessage2Client` command used by the script.

**Important:** The MQTT topic state path and the `sendMessage2Client` command depend on the MQTT adapter configuration and operating mode. If you use an external broker or a different adapter configuration, these settings may need to be adjusted.

## Security Recommendations

- Use individual MQTT credentials instead of default credentials.
- Do not expose the MQTT broker directly to the public internet.
- Use TLS encryption when communicating across untrusted networks.
- Keep ioBroker, its adapters and the MQTT broker updated.
- Protect access to the ioBroker administration interface.

## Further Enhancements

Depending on the available SunnyHeat MQTT API functionality, additional data points and controls can be implemented, for example:

- Current light or brightness values (`currentLight`).
- Heater power on/off control.
- Additional operating parameters.
- Extended monitoring sensors.
- Automatic MQTT device discovery.

These features can be added when the corresponding MQTT API commands and telemetry fields are available.

---

**SunnyHeat MQTT – Local heating control without cloud dependency.**