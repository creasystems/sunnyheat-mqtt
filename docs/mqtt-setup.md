# Connecting a SUNNYHEAT Infrared Heater to an MQTT Broker

This guide explains how to connect a SUNNYHEAT infrared heater to an MQTT broker on your local network.

The MQTT connection is independent of any specific smart home platform. An MQTT broker can be operated through Home Assistant, openHAB, ioBroker, or independently using Mosquitto.


## 1. Requirements


You will need:


- A SUNNYHEAT infrared heater with access to its local web interface (Firmware 26.51.4 or newer).
- An MQTT broker that is accessible on your network.
- The broker connection details:
  - Hostname or IP address
  - MQTT port
  - Username
  - Password


The broker must be reachable from the heater's network. If the broker is running on another device, use that device's IP address or a hostname that can be resolved within your network.


## 2. Connect SUNNYHEAT to Your Local Wi-Fi Network


Before configuring the MQTT connection, your SUNNYHEAT infrared heater must be connected to your local Wi-Fi network.


### 2.1 Enable SmartHome on ECOcontrol


1. Open the menu on your **ECOcontrol**.
2. Navigate to **SmartHome** (see manual).
3. Enable the **SmartHome** function.


Once activated, the SUNNYHEAT heater creates its own Wi-Fi access point.


### 2.2 Connect to the Heater's Access Point


1. Open the Wi-Fi settings on your computer, tablet, or smartphone.
2. Find the Wi-Fi network (access point) created by your SUNNYHEAT heater (sunnyheat_xxxxx).
3. Connect to this network.
4. Open the heater's web interface through the access point (IP address: 192.168.4.1).


### 2.3 Configure Your Local Wi-Fi Network


You can now enter your local Wi-Fi credentials in the heater's web interface.


| Setting | Description |
|---|---|
| SSID | Name of your local Wi-Fi network |
| WLAN Password | Password for your local Wi-Fi network |


1. Enter the SSID of your Wi-Fi network.
2. Enter the corresponding Wi-Fi password.
3. Save the settings.


The heater will then automatically connect to your local Wi-Fi network.


### 2.4 Find the Heater's IP Address


Once the heater has successfully connected to your local Wi-Fi network, it will display its assigned IP address.
If not, you have to check the connected clients in your router.


Make a note of this IP address.


You can then access the SUNNYHEAT heater's local web interface by entering this IP address into your browser.


**Important:** Your computer or smartphone must also be connected to the same local network to access the web interface.


The network setup is now complete. You can proceed with configuring the MQTT connection.


## 3. Create an MQTT User on the Broker


We recommend creating a dedicated MQTT user for your SUNNYHEAT heater. Avoid using administrator credentials or credentials shared with other services.


The user requires permission to:


- Publish MQTT messages to the configured telemetry topic (**publish**).
- Subscribe to MQTT messages on the configured control topic (**subscribe**).


If your broker uses Access Control Lists (ACLs), make sure these permissions are granted for the corresponding topics.


## 4. Open the MQTT Settings in SUNNYHEAT

1. Open your SUNNYHEAT heater's local web interface in a browser.

![MQTT Dashboard](images/sunnyheat_webinterface_dashboard.png)

2. Navigate to the **MQTT API** section.
3. Enter your MQTT broker's connection details.

![MQTT API](images/sunnyheat_webinterface_mqtt_api.png)

| Setting | Value |
|---|---|
| Host | IP address or hostname of the MQTT broker |
| Port | `1883` (standard MQTT port without TLS) |
| Username | MQTT username |
| Password | Password for the MQTT user |


Do not automatically use the IP address of Home Assistant or openHAB. Instead, use the address of the device or system on which the MQTT broker is actually running.


If your broker requires TLS or uses a different port, the security settings supported by both the broker and SUNNYHEAT must be compatible. The standard values shown above describe a connection using the conventional MQTT port `1883` without TLS encryption.


## 5. Configure MQTT Topics


The **TOPICS** section displays or allows you to configure the topics used for exchanging MQTT messages.


The following topics are recommended as default values:


| Setting | Topic | Recommendation |
|---|---|---|
| Publish topic | `sunnyheat/yourheater/telemetry` | QoS 1, Retain enabled |
| Subscribe topic | `sunnyheat/yourheater/set` | QoS 1 |


Replace `yourheater` with a unique name for your heater. When using multiple heaters, assign a different topic path to each device to prevent messages from overlapping.


**Publish topic:** The heater uses this topic to send status and telemetry data to the MQTT broker.


**Subscribe topic:** The heater uses this topic to receive control commands from your smart home system.


QoS 1 ensures acknowledged MQTT message delivery with at-least-once delivery semantics. The Retain option should be enabled for the telemetry topic so that the broker stores the most recently published message and makes it available to new subscribers.


## 6. Save the Settings and Verify the Connection


1. Save the MQTT settings in the SUNNYHEAT web interface.
2. Check the connection status in the MQTT section.
3. Once **Client: connected** is displayed, the heater has successfully connected to the MQTT broker.


If the connection cannot be established, check the following:


- Is the MQTT broker running and accessible on the network?
- Are the host address and port correct?
- Are the username and password correct?
- Does the MQTT user have permission to access the configured topics?
- Is a firewall blocking the connection?
- Does the broker require TLS while the heater is configured for an unencrypted connection, or vice versa?


## 7. Monitor MQTT Messages


You can use an MQTT client such as MQTT Explorer to verify that messages are being received by the broker.


1. Connect MQTT Explorer to the same MQTT broker.
2. Use an MQTT account with permission to read the relevant topics.
3. Subscribe to the telemetry topic, for example:


   ```text
   sunnyheat/yourheater/telemetry
   ```


4. Check whether the heater publishes status and telemetry data to this topic.


The exact message contents depend on the SUNNYHEAT MQTT API specification.


## 8. Using Multiple SUNNYHEAT Heaters


Multiple SUNNYHEAT heaters can connect to the same MQTT broker.


When configuring multiple devices, make sure that:


- Each heater has its own unique device ID.
- Each heater uses separate publish and subscribe topics.
- Topic paths do not overlap.
- Each heater has a unique device identity in the smart home discovery data.


Example of separate topic paths:


| Heater | Publish topic | Subscribe topic |
|---|---|---|
| Living Room | `sunnyheat/livingroom/telemetry` | `sunnyheat/livingroom/set` |
| Bathroom | `sunnyheat/bathroom/telemetry` | `sunnyheat/bathroom/set` |


## 9. Security Recommendations


- Use a dedicated MQTT user with the minimum permissions required.
- Use strong, unique passwords.
- Do not expose your MQTT broker directly to the public internet without appropriate security measures.
- Use TLS when connecting over an untrusted network, provided that both the broker and SUNNYHEAT support it.
- Restrict network access to the MQTT broker to authorized devices only.


## Next Step: Connect Your Smart Home System


Once your SUNNYHEAT heater is connected to the MQTT broker, a compatible smart home system can receive MQTT messages and control the heater.


If **Home Assistant MQTT Discovery** is enabled, SUNNYHEAT automatically publishes its discovery configuration when establishing the MQTT connection. This allows Home Assistant to automatically detect and integrate the heater without requiring you to manually define MQTT entities in a YAML configuration file.