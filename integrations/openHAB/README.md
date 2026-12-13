# SUNNYHEAT Infrared Heater Integration with openHAB via MQTT

This guide explains how to connect a SUNNYHEAT infrared heater to
openHAB using MQTT, display telemetry, and change the target
temperature.

## Prerequisites

-   openHAB running
-   An MQTT broker (for example, Mosquitto) configured as an openHAB
    Thing and showing **ONLINE**
-   The SUNNYHEAT heater connected to the broker
-   The MQTT Binding installed
-   The heater's device ID

Example topics:

-   Telemetry: `sunnyheat/yourheater/telemetry`
-   Commands: `sunnyheat/yourheater/set`
-   Example device ID: `12345`

**Important:** The device ID and MQTT broker Thing UID are
installation-specific. Replace the example values below with the values
from your own system.

## 1. Install the JSONPath Transformation add-on

1.  Open **Settings → Add-ons** in openHAB.
2.  Select **Transformations**.
3.  Find **JSONPath Transformation**.
4.  Click **Install**.

## 2. Find your MQTT broker Thing UID

Open **Settings → Things**, select your MQTT Broker Thing, and note its
Thing UID.

The example installation used:

`mqtt:broker:d51369b876`

Use your own broker Thing UID in the configuration below. Do not copy
this example UID unless it matches your installation.

## 3. Create the SUNNYHEAT Thing

Create or edit this file:

`$OPENHAB_CONF/things/sunnyheat.things`

For the Docker Compose example installation, the host-side path was:

`~/smarthome/openhab/conf/things/sunnyheat.things`

Paste the following. Replace the broker Thing UID and device ID as
needed.

``` java
Thing mqtt:topic:sunnyheat "SUNNYHEAT Infrared Heater" (mqtt:broker:d51369b876) {
    Channels:
        Type number : currentTemp "Room Temperature" [
            stateTopic="sunnyheat/yourheater/telemetry",
            transformationPattern="JSONPATH:$.value.currentTemp"
        ]

        Type number : targetTemp "Target Temperature" [
            stateTopic="sunnyheat/gl/telemetry",
            commandTopic="sunnyheat/yourheater/set",
            transformationPattern="JSONPATH:$.value.targetTemp",
            formatBeforePublish="{\"key\":\"setTemp\",\"type\":1,\"deviceId\":11681,\"value\":{\"targetTemp\":%s}}"
        ]

        Type number : power "Heating Output" [
            stateTopic="sunnyheat/yourheater/telemetry",
            transformationPattern="JSONPATH:$.value.currentSetpoint"
        ]

        Type number : rssi "Wi-Fi Signal" [
            stateTopic="sunnyheat/yourheater/telemetry",
            transformationPattern="JSONPATH:$.value.rssi"
        ]

        Type number : light "Light Status" [
            stateTopic="sunnyheat/yourheater/telemetry",
            transformationPattern="JSONPATH:$.value.light"
        ]

        Type number : window "Window Sensor" [
            stateTopic="sunnyheat/yourheater/telemetry",
            transformationPattern="JSONPATH:$.value.window"
        ]

        Type number : humidity "Humidity" [
            stateTopic="sunnyheat/yourheater/telemetry",
            transformationPattern="JSONPATH:$.value.humidity"
        ]
}
```

Save the file. Check **Settings → Things** and confirm that **SUNNYHEAT
Infrared Heater** becomes **ONLINE**.

If it shows `ERROR: HANDLER`, verify the broker Thing UID and check the
openHAB logs.

## 4. Channel reference

  -------------------------------------------------------------------------
  Channel ID            JSONPath                    Meaning
  --------------------- --------------------------- -----------------------
  `currentTemp`         `$.value.currentTemp`       Current room
                                                    temperature in °C

  `targetTemp`          `$.value.targetTemp`        Target temperature in
                                                    °C

  `power`               `$.value.currentSetpoint`   Current output
                                                    percentage (0--100)

  `rssi`                `$.value.rssi`              Wi-Fi signal value

  `light`               `$.value.light`             `-1`
                                                    unavailable/disabled,
                                                    `0` off, `1` on

  `window`              `$.value.window`            `-1`
                                                    unavailable/disabled,
                                                    `0` closed, `1` open

  `humidity`            `$.value.humidity`          `-1` unavailable,
                                                    otherwise humidity
                                                    percentage
  -------------------------------------------------------------------------

The expected telemetry message has this general structure:

``` json
{
  "key": "currentState",
  "type": 1,
  "deviceId": 12345,
  "value": {
    "targetTemp": 22.0,
    "currentTemp": 21.2,
    "currentSetpoint": 85,
    "rssi": 54,
    "light": -1,
    "window": 0,
    "humidity": -1
  }
}
```

## 5. Create and link Items

1.  Open **Settings → Things**.
2.  Select **SUNNYHEAT Infrared Heater**.
3.  Open **Channels**.
4.  Expand a channel and click **Add Link to Item...**.
5.  Create a new Item of type **Number**, or link an existing Number
    Item.

Suggested Items:

  -------------------------------------------------------------------------------
  Channel              Item name                 Suggested label
  -------------------- ------------------------- --------------------------------
  `currentTemp`        `SunnyHeat_CurrentTemp`   `SUNNYHEAT Room Temperature`

  `targetTemp`         `SunnyHeat_TargetTemp`    `SUNNYHEAT Target Temperature`

  `power`              `SunnyHeat_Power`         `SUNNYHEAT Heating Output`

  `rssi`               `SunnyHeat_RSSI`          `SUNNYHEAT Wi-Fi Signal`

  `light`              `SunnyHeat_Light`         `SUNNYHEAT Light Status`

  `window`             `SunnyHeat_Window`        `SUNNYHEAT Window Sensor`

  `humidity`           `SunnyHeat_Humidity`      `SUNNYHEAT Humidity`
  -------------------------------------------------------------------------------

For the first test, create at least `SunnyHeat_CurrentTemp` and
`SunnyHeat_TargetTemp`. Incoming telemetry should update these Items
automatically.

## 6. Add a target-temperature control

The Item detail page may display the current value without providing a
control to change it. One option is to configure a stepper widget for
the target-temperature Item:

1.  Open the `SunnyHeat_TargetTemp` Item.
2.  In **Metadata**, click **Add Metadata**.
3.  Select **Default List Widget**.
4.  Choose **Stepper List Item** (`oh-stepper-item`), if available in
    your openHAB version.
5.  Configure the minimum as `5`, maximum as `35`, and step as `0.5`.
6.  Save and open the Overview page.

The heater accepts target temperature changes in **0.5 °C increments**.
The suggested minimum and maximum are interface limits; adjust them to
your needs and the heater's supported range.

## 7. How temperature commands work

When a command is sent to `SunnyHeat_TargetTemp`, the channel publishes
to:

`sunnyheat/gl/set`

The `formatBeforePublish` option wraps the numeric Item command (`%s`)
in the JSON structure expected by the heater. For example, a command of
`22.5` should publish:

``` json
{
  "key": "setTemp",
  "type": 1,
  "deviceId": 12345,
  "value": {
    "targetTemp": 22.5
  }
}
```

The heater should then report its updated target temperature on the
telemetry topic, and openHAB should update the Item from that message.

## 8. Troubleshooting

### MQTT Broker is OFFLINE

-   Check that Mosquitto is running.
-   Check the broker host, port, credentials, and network connectivity.
-   Confirm that the MQTT Broker Thing is **ONLINE**.

### SUNNYHEAT Thing shows `ERROR: HANDLER`

-   Verify that the broker Thing UID in the `.things` file exactly
    matches the UID shown in openHAB.
-   Check the openHAB logs for configuration errors.
-   Confirm that the MQTT Binding is installed.

### Channels exist, but Items do not update

-   Confirm that the heater publishes to `sunnyheat/yourheater/telemetry`.
-   Check that the message is valid JSON and contains the expected
    `value` fields.
-   Confirm that JSONPath Transformation is installed.
-   Verify the JSONPath expressions in the channel configuration.

### The target-temperature command is not received

-   Confirm that the target-temperature channel has
    `commandTopic="sunnyheat/yourheater/set"`.
-   Confirm that `formatBeforePublish` contains the correct device ID.
-   Confirm that the `SunnyHeat_TargetTemp` Item is linked to the
    `targetTemp` channel.
-   Use temperature values in 0.5 °C increments.

## 9. MQTT topics

  Direction          Topic                              Purpose
  ------------------ ---------------------------------- ----------------------------
  Heater → openHAB   `sunnyheat/yourheater/telemetry`   State and sensor data
  openHAB → heater   `sunnyheat/yourheater/set`         Target-temperature command

------------------------------------------------------------------------------------

This guide is based on the topic names and message format used in the
example installation. Your broker Thing UID and heater device ID may be
different. Verify both before applying the configuration.
