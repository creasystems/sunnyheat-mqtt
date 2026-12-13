# SunnyHeat Integration for Home Assistant via MQTT

This guide explains how to integrate and control SunnyHeat infrared heaters in **Home Assistant** using the local MQTT interface.

The integration allows you to monitor and control your heating system locally, without requiring any cloud services.

## Prerequisites

Before starting, make sure you have:

- A running **Home Assistant** installation.
- An **MQTT broker** available in your local network (for example, the official Mosquitto Broker Add-on for Home Assistant).
- The **MQTT integration** configured in Home Assistant and connected to your broker.
- The **Device ID** of your SunnyHeat heater. You can find it in the heater's web interface under *MQTT API*.

## Step 1: Enable MQTT in the SunnyHeat Web Interface

1. Open the local web interface of your SunnyHeat heater in your browser.
2. Navigate to the **MQTT API** settings.
3. Note the **Device ID** displayed at the top of the page (for example, `11681`).
4. Enter your MQTT broker connection details:

   | Setting | Description |
   |---|---|
   | Host | IP address of your Home Assistant server or MQTT broker |
   | Port | `1883` (default MQTT port) |
   | Username | Your MQTT broker username |
   | Password | Your MQTT broker password |

5. Check the MQTT topics under **TOPICS**. The recommended default values are:

   | Setting | Topic | Recommended configuration |
   |---|---|---|
   | Publish topic | `sunnyheat/yourheater/telemetry` | QoS 1, retain enabled |
   | Subscribe topic | `sunnyheat/yourheater/set` | QoS 1 |

6. Save the settings.

Once the status **Client: connected** appears at the top of the page, the heater is successfully connected to your MQTT broker.

## Step 2: Configure the Heater in Home Assistant

To make Home Assistant recognize your SunnyHeat heater as a thermostat, add the following configuration to your `configuration.yaml` file.

You can edit this file using the Home Assistant **File Editor** Add-on or **Studio Code Server**.

### 2.1 Add the MQTT Configuration

1. Open `configuration.yaml`.
2. Add the following YAML configuration.
3. Replace `11681` with the actual Device ID of your heater in all relevant places.
4. Replace `yourheater`with your heater name.

```yaml
mqtt:
  climate:
    - name: "SunnyHeat Heater"
      unique_id: "sunnyheat_11681_climate"

      # Read current room temperature
      current_temperature_topic: "sunnyheat/yourheater/telemetry"
      current_temperature_template: >
        {% if value_json.deviceId == 11681 and value_json.key == 'currentState' %}
          {{ value_json.value.currentTemp }}
        {% endif %}

      # Read configured target temperature
      temperature_state_topic: "sunnyheat/yourheater/telemetry"
      temperature_state_template: >
        {% if value_json.deviceId == 11681 and value_json.key == 'currentState' %}
          {{ value_json.value.targetTemp }}
        {% endif %}

      # Send a new target temperature to the heater
      temperature_command_topic: "sunnyheat/yourheater/set"
      temperature_command_template: >
        {"key":"setTemp","type":1,"deviceId":11681,"value":{"targetTemp":{{ value | float }}}}

      min_temp: 5
      max_temp: 30
      temp_step: 0.5
      precision: 0.1

      modes:
        - "heat"

      mode_state_topic: "sunnyheat/yourheater/telemetry"
      mode_state_template: "heat"

  sensor:
    - name: "SunnyHeat WiFi Signal"
      unique_id: "sunnyheat_11681_rssi"
      state_topic: "sunnyheat/yourheater/telemetry"
      value_template: >
        {% if value_json.deviceId == 11681 and value_json.key == 'currentState' %}
          {{ value_json.value.rssi }}
        {% endif %}
      unit_of_measurement: "%"
      icon: "mdi:wifi"

    - name: "SunnyHeat Current Setpoint"
      unique_id: "sunnyheat_11681_setpoint"
      state_topic: "sunnyheat/yourheater/telemetry"
      value_template: >
        {% if value_json.deviceId == 11681 and value_json.key == 'currentState' %}
          {{ value_json.value.currentSetpoint }}
        {% endif %}
      unit_of_measurement: "°C"
      device_class: temperature
```

### 2.2 Important: Multiple Heaters

If you want to integrate multiple SunnyHeat heaters, you do not need a separate MQTT configuration for each device.

Add additional entries under the existing `climate:` and `sensor:` sections.

For each additional heater:

- Use its own Device ID.
- Assign unique `unique_id` values.
- Keep the MQTT topics consistent if all heaters use the same topics.
- Make sure each template filters messages using the correct Device ID.

**Important:** Do not create multiple top-level `mqtt:` sections in your `configuration.yaml`. Extend the existing configuration instead.

### 2.3 Validate and Restart Home Assistant

After saving the configuration:

1. Open **Developer Tools** in Home Assistant.
2. Select **YAML**.
3. Click **Check Configuration**.
4. If the configuration is valid, restart Home Assistant using **Restart**.

After restarting, the SunnyHeat climate entity and sensor entities should become available.

## Step 3: Display the Thermostat on Your Dashboard

You can add the SunnyHeat heater to your Home Assistant dashboard using the built-in Thermostat card.

1. Open your Home Assistant **Overview** dashboard.
2. Click the pencil icon in the upper-right corner to enter dashboard edit mode.
3. Click **Add Card** (the plus icon).
4. Select the **Thermostat** card.
5. Under **Entity**, select your newly created SunnyHeat heater.
6. Click **Save**.
7. Click **Done** to exit dashboard edit mode.

Your SunnyHeat heater can now be controlled directly from the Home Assistant dashboard and the Home Assistant mobile app.

You can also use the thermostat entity in Home Assistant automations, for example:

- Heating schedules
- Time-based temperature control
- Window-open detection
- Room temperature automation
- Energy-saving scenarios

## MQTT Entities

The configuration creates the following Home Assistant entities:

| Entity | Description | Unit |
|---|---|---|
| SunnyHeat Heater | Thermostat and target temperature control | °C |
| SunnyHeat WiFi Signal | WiFi signal strength | % |
| SunnyHeat Current Setpoint | Current setpoint reported by the heater | °C |

The actual entity IDs are generated by Home Assistant and may differ depending on your installation.

## Troubleshooting

If the heater does not appear in Home Assistant, check the following:

1. Verify that the MQTT broker is running.
2. Check the MQTT connection status in the SunnyHeat web interface.
3. Make sure the status displays **Client: connected**.
4. Verify the Device ID in all YAML templates and command payloads.
5. Check that the MQTT topics match the configuration in the heater.
6. Validate the YAML configuration and inspect the Home Assistant logs.
7. Use the MQTT integration or an MQTT client to check whether telemetry messages are being published.

## Security Recommendations

- Use individual MQTT credentials instead of default credentials.
- Do not expose the MQTT broker directly to the public internet.
- Use TLS encryption when communicating across untrusted networks.
- Keep Home Assistant and the MQTT broker updated.

## Further Enhancements

Depending on the available SunnyHeat MQTT API functionality, additional entities and controls can be implemented, for example:

- Current light or brightness values (`currentLight`).
- Heater power on/off control.
- Additional operating parameters.
- Extended monitoring sensors.

These features can be added as soon as the corresponding MQTT API commands and telemetry fields are available.

---

**SunnyHeat MQTT – Local heating control without cloud dependency.**