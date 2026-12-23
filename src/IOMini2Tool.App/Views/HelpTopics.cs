using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace IOMini2Tool.Views;

/// <summary>
/// Attached property marking a section of the UI with a help topic id, plus the static
/// topic content shown by HelpWindow. Set HelpTopics.Topic="..." on a GroupBox or panel;
/// pressing F1 while hovering any part of it opens HelpWindow scrolled to that topic.
/// </summary>
public static class HelpTopics
{
    public static readonly DependencyProperty TopicProperty =
        DependencyProperty.RegisterAttached("Topic", typeof(string), typeof(HelpTopics), new PropertyMetadata(null));

    public static void SetTopic(DependencyObject element, string value) => element.SetValue(TopicProperty, value);

    public static string? GetTopic(DependencyObject element) => (string?)element.GetValue(TopicProperty);

    public sealed record Topic(string Id, string Title, string Body);

    public const string GeneralTopicId = "general";

    public static readonly IReadOnlyList<Topic> All = new List<Topic>
    {
        new(GeneralTopicId, "Overview",
            "Use the Dashboard tab to watch live input/output/CAN telemetry, and the Config " +
            "tab to change device settings.\n\n" +
            "Press F1 while hovering any panel to open help for that specific panel - any part " +
            "of the panel works, not just a particular control.\n\n" +
            "On the Config tab, use Help for CAN setup, including IO16 and keypad instructions.\n\n" +
            "See the \"Device Overview\" topic in the list on the left for a rundown of every " +
            "channel the hardware has and what it's for."),

        new("device.overview", "Device Overview",
            "This app supports two PT Motorsport IO expander hardware variants, identified " +
            "automatically when you connect. Full wiring pinouts for each are below (from the " +
            "PT Motorsport quick reference wiring guides).\n\n" +
            "=== IO Mini2 (8-channel) ===\n\n" +
            "Digital Inputs - two 5-pin headers: D1,D2,D3,D4,0V and D5,D6,D7,D8,0V. 0-12V " +
            "tolerant; report HIGH/LOW state plus 0-100% duty cycle and 0-20,000Hz frequency. " +
            "The 0V pin on each header is the sensor ground for that header's inputs.\n\n" +
            "Analog Inputs - two 6-pin headers: Sensor GND,A1,A2,A3,A4,+5V and Sensor " +
            "GND,A5,A6,A7,A8,+5V. 0-5V inputs, 12V tolerant.\n\n" +
            "Digital Pulsed Outputs - two 4-pin \"OUT\" headers: OUT1-4 = DPO1,DPO2,DPO3,DPO4 " +
            "and OUT5-8 = DPO5,DPO6,DPO7,DPO8. 0-100% duty, 1-20,000 Hz on updated " +
            "firmware, 500mA limit per output, low-side switched.\n\n" +
            "CAN/Power connector (4-pin): L = CAN Lo, H = CAN Hi, G = GND, 12 = +12V switched.\n\n" +
            "USB-C port - direct connection to the companion app / for firmware flashing.\n\n" +
            "Onboard solder pads (advanced, not part of the wiring harness):\n" +
            "- SWD pads: debug/flash via a Tag-Connect TC2030-MCP-NL probe.\n" +
            "- SDA/SCL pads: I2C lines.\n" +
            "- MD pad: boot mode select at reset (open = normal, bridged = bootloader).\n" +
            "- Reset pad: reset mode select (open = normal, bridged = bootloader).\n" +
            "- LED pad: open this bridge to disconnect the onboard diagnostic LED.\n" +
            "- NEO pad: onboard NeoPixel output, for extending an LED strip.\n" +
            "- An1-An8 Pullup pads: bridge with solder to enable a 1k pull-up on that analog " +
            "input.\n" +
            "- 120ohm CAN termination pad: bridge with solder to enable the bus terminating " +
            "resistor.\n" +
            "- VCC test pad: 12V (protected, ~0.3V under battery voltage), test point only.\n" +
            "- 3V3 test pad: 3.3V output, 20mA max, test point only.\n" +
            "- AREF pad (advanced): open = 5V reference from the MCU, bridged = reference from " +
            "the connector.\n\n" +
            "=== IO DTM2 (4-channel) ===\n\n" +
            "Digital Pulsed Outputs - two 3-pin connectors: DPO1,DPO2,VCC/+12V and " +
            "DPO3,DPO4,VCC/+12V. 3A limit per output, 7A total limit, low-side switched, fully " +
            "independent 1-20,000 Hz per output on updated firmware. DPOs can also be used " +
            "as 0-30V analog voltage-sense inputs.\n\n" +
            "Analog/Digital Input connector (two 6-pin rows on the same block):\n" +
            "- AVI1,AVI2,AVI3,AVI4,+5V,Sensor GND - 0-5V analog inputs.\n" +
            "- DI1,DI2,DI3,DI4,+5V,Sensor GND - digital/frequency inputs, 0-20,000Hz; can also " +
            "be used as AVIs.\n\n" +
            "CAN/Power connector: CAN H, CAN L, VCC/+12V, GND.\n\n" +
            "Onboard indicators (LEDs, not wiring pins): CAN activity light, power indicator " +
            "light.\n\n" +
            "Note: this is a text transcription of the PT Motorsport wiring diagrams, not the " +
            "diagrams themselves - check the official wiring guide/datasheet for the full " +
            "pictures and exact connector part numbers."),

        new("dashboard.analog", "Dashboard - Analog Input Information",
            "Live analog input voltages (0-5V, measured on a 14-bit ADC).\n\n" +
            "DTM2 only: also shows DPO1-4 output voltage sense (0-30V), on hardware/firmware " +
            "that supports it."),

        new("dashboard.digitalIn", "Dashboard - Digital Input Information",
            "Each row reads: DIn - STATE - Duty% - Freq Hz.\n\n" +
            "STATE is the input's current electrical level (HIGH/LOW). Duty%/Freq are measured " +
            "from the incoming signal's edges and show N/A if the signal isn't toggling."),

        new("dashboard.digitalOut", "Dashboard - Digital Output Information",
            "Each DPO (digital power output) row reads: DPOn - STATE - Duty% - Freq Hz.\n\n" +
            "ACTIVE means the firmware is commanding the output to ground for some or all " +
            "of the PWM cycle. At 0% duty, an Active Low output is released and an Active " +
            "High output is inverted. A local keypad route reports its own ground-switch state. " +
            "It does not measure load current. Test the physical output before attaching loads.\n\n" +
            "If a value shows a bracket like \"(CAN: 80%)\", this channel is locked to the app's " +
            "value, and the bracketed number is what the CAN bus is currently requesting (which " +
            "has no effect while locked). An output assigned to a local button in keypad mode " +
            "follows that button even when Duty Lock is on."),

        new("dashboard.can", "Dashboard - CAN Information",
            "CAN Speed/Mode/TX Rate/IDs/RX Timeout mirror the Config tab's settings. The shown " +
            "TX rate and base IDs are not necessarily what a fixed CAN protocol uses.\n\n" +
            "Safe State Active reports the CAN output fallback. Updated IO16 counts only valid " +
            "DPO control frames for the RX Timeout. In keypad mode, Safe State can show YES " +
            "while a locally assigned output is active; use that output's live row instead.\n\n" +
            "RX Count / TX Count: total CAN frames received/transmitted since power-up."),

        new("config.digitalIn", "Config - Digital Inputs",
            "Input Pull up: enables the device's internal pull-up resistor for that digital " +
            "input channel.\n\n" +
            "Analog Input Pull up (1k) (DTM2 only): enables an external 1k pull-up on AV1-4.\n\n" +
            "DI State Debounce: minimum time (ms) a digital input must hold a new level before " +
            "the reported state changes, to filter electrical noise/bounce. In keypad modes, " +
            "the same interval applies to both DI and AV buttons."),

        new("config.digitalOut", "Config - Output Settings",
            "Each DPO row controls:\n\n" +
            "Safe - fallback duty for an unlocked output: checked = 100%, unchecked = 0%, " +
            "before Active polarity. In updated DTM2 IO16, a channel can stay at its Safe " +
            "duty until it gets a fresh command, even after the global Safe State indicator clears.\n\n" +
            "Active - changes output polarity. A DPO can pull its pin to ground or release " +
            "it; neither setting can source current to a load. An external pull-up can bias " +
            "a logic signal but does not make the DPO a high-side relay driver. Verify which " +
            "setting energizes your load before connecting it.\n\n" +
            "D.Lck/F.Lck/S.Lck/A.Lck - locks this channel's Duty/Frequency/Safe level/Active " +
            "polarity to the app's value shown. While locked, CAN messages cannot change that " +
            "parameter for that channel. Editing Hz/%/Safe/Active does not enable a lock. A local " +
            "keypad assignment uses its own input trigger and takes priority over output " +
            "polarity, Duty Lock and the CAN Safe State.\n\n" +
            "Hz - updated firmware saves any whole frequency from 1 to 20,000 Hz, including 33 Hz. " +
            "Use % (duty) for on/off, not 0 Hz. Mini2 shares one timer and one frequency lock " +
            "per pair (1/2, 3/4, 5/6, 7/8); DTM2 rates and locks are independent. With F.Lck on, " +
            "the saved Hz wins over ECU requests. Without it, a CAN frequency command can change " +
            "the live Hz but not the saved setting.\n\n" +
            "CAN frequency exceptions: PT Default and IO12 keep the current Hz on a zero field. " +
            "IO16 and E888 use 300 Hz for zero. Nonzero requests are limited to the rated range " +
            "of 1-20,000 Hz; IO12 converts wire periods to whole Hz. ECUMaster, Emtron and " +
            "keypad modes do not set PWM frequency over CAN.\n\n" +
            "Older firmware changes saved settings outside 50-10,000 Hz to 300 Hz at startup. " +
            "If 33 Hz won't stick, update the board firmware and re-enter 33. On updated firmware, " +
            "the app warns if an invalid saved frequency was replaced at boot.\n\n" +
            "State - the live ACTIVE/INACTIVE status (same meaning as the Dashboard). Hover a " +
            "row's State cell for its current duty/frequency and what CAN is currently " +
            "requesting."),

        new("config.can", "Config - CAN Settings",
            "CAN Speed - bus bitrate (kbps); must match the rest of the CAN network.\n\n" +
            "CAN TX Base / RX Base - starting CAN IDs (hex) for modes that use configurable " +
            "IDs. CAN TX Rate is the broadcast cycle rate (Hz), not the output PWM frequency. " +
            "Updated IO16 and keypad modes do not use these fields. In keypad modes they " +
            "are hidden; use the profile or node ID in Keypad settings instead.\n\n" +
            "RX Timeout - the device-wide CAN output watchdog in milliseconds. In updated " +
            "IO16 A/B, only valid DPO commands refresh it. On older IO16 or other CAN output " +
            "modes, unrelated traffic may keep it alive. It does not time out a locally " +
            "assigned keypad output.\n\n" +
            "CAN Mode - choose the protocol that matches your ECU, dash, or logger. " +
            "Changing mode resets the Duty/Freq/Safe/Active locks to the new mode's defaults. " +
            "Do not select a reserved mode. For modes 4/5, see Haltech IO16 A/B. For modes " +
            "9 and 10, see Keypad Settings."),

        new("config.io16", "Config - Haltech IO16 A/B",
            "Use Mini2 firmware 0.1.2 or newer with updated IO16 support, or the DTM2 build " +
            "with the new IO16 support. The published DTM2 0.1.0 and Mini2 0.1.1 binaries use " +
            "the older IO16 implementation; the instructions below are for the updated one.\n\n" +
            "1. In Config, set CAN Speed to 1000 kbps. Select mode 4 (Haltech IO16A) or mode " +
            "5 (Haltech IO16B). In Haltech NSP, enable IO16 under Connections > CAN > " +
            "Haltech CAN System and select the same Box A or Box B. Use a slot not already " +
            "occupied by another device.\n\n" +
            "2. Use DI1-4 as SPI1-4 for switch state, frequency, and duty. SPI voltage is " +
            "reported as 0 or 5 V from the digital state, not measured. On Mini2, AVI1-8 " +
            "are the eight dedicated analog inputs. On DTM2, AVI5-8 are voltage readings of " +
            "DI1-4, not extra pins. AVI7-8 are dash-only in the Haltech protocol.\n\n" +
            "3. Use DPO1-6 on Mini2 (paired PWM frequencies) or DPO1-4 on DTM2 (independent " +
            "PWM frequencies). Leave the relevant locks off for ECU control. IO16 can set " +
            "DI pull-ups and AVI switch thresholds, but cannot enable AV pull-ups. These are " +
            "low-side outputs; Haltech half-bridge functions and open-circuit safe state " +
            "are not supported.\n\n" +
            "4. Test with USB connected and loads disconnected. Packed input frames run at " +
            "100 Hz, each multiplexed SPI1-4/AVI1-4 at 20 Hz, and status at 2 Hz. Output " +
            "commands use 0x6A8 (A) or 0x6B0 (B); configuration is on the next ID. Stop the " +
            "DPO command stream and confirm unlocked outputs reach their configured Safe " +
            "level after RX Timeout. On DTM2, each stays at its Safe level until that channel " +
            "receives a fresh command."),

        new("config.keypad", "Config - Keypad Settings",
            "These modes turn switches wired to the expander into CAN keypad buttons. They " +
            "do not read an external CAN keypad. The app only lists keypad modes and " +
            "lighting settings the connected firmware supports.\n\n" +
            "WIRING AND BUTTON NUMBERS\n" +
            "Wire each normally open switch between one input and sensor ground. Enable the " +
            "DI pull-up or provide a suitable external pull-up. AV buttons need a pull-up to " +
            "a suitable voltage within the 0-5 V input range: released at 2 V or above, pressed " +
            "at 1 V or below. On DTM2, enable Analog Input Pull up (1k) for AV1-4 in Config. " +
            "Both input types use DI State Debounce. A held key must first be released.\n\n" +
            "Mini2: DI1-8 = keys 1-8; AV1-8 = keys 9-16. The 15-key Haltech and Blink " +
            "formats send keys 1-15. Key 16 (AV8) can only be used locally.\n" +
            "DTM2: DI1-4 = keys 1-4; AV1-4 = keys 5-8. Keypad modes send all eight physical " +
            "keys. AV5-8 are alternate readings of DI1-4, not extra inputs.\n\n" +
            "CAN SETUP\n" +
            "Haltech: set CAN Speed to 1000 kbps and choose mode 9, Haltech CAN Keypad. " +
            "In Keypad settings, choose the Haltech profile that matches the size and slot " +
            "in NSP, then select Apply keypad settings. Older firmware lists these separately.\n\n" +
            "Button ID / heartbeat ID: 3x5 A = 0x18C / 0x70C; 3x5 B = 0x18D / 0x70D; " +
            "2x4 A = 0x18A / 0x70A; 2x4 B = 0x18B / 0x70B. Each heartbeat sends one byte " +
            "05 every 150 ms. All four profiles passed the initial NSP bench check. " +
            "B-slot ECU lighting still needs bench verification.\n\n" +
            "Mode 10, Blink Marine Keypad: match CAN Speed to the receiver. Choose CANopen " +
            "or Motorsport (CANLite), set the Blink node ID in decimal and select Apply " +
            "keypad settings. The default is 21 (0x15); older firmware fixes it at 21. " +
            "On CAN ID 0x000, NMT Start is 01 followed by the node ID, or 01 00 for broadcast. " +
            "Start again after a restart or a change of style, bitrate, or node ID from this app.\n\n" +
            "For PCLink, choose CANopen and enter the displayed button CAN ID in the " +
            "CAN Keypad channel: 384 + node ID, or 405 (0x195) at the default node. " +
            "1813 (0x715) is the heartbeat, not the button ID. Use matching bit rates and " +
            "select the Blink Marine PKP-3500-SI keypad model. Updated firmware answers the " +
            "CANopen vendor-ID read for Find Devices on the selected bus.\n\n" +
            "Blink programming messages can read/write the node ID and the 125/250/500/1000 " +
            "kbps bitrate. Change bitrate on an isolated setup bus; the board switches after replying. " +
            "Mini2 also accepts current and startup indicator brightness (0-63) for ECU-driven " +
            "pixels. DTM2 has no keypad strip. Backlight and the full PCLink Configure Device " +
            "and Send Default Coms Setup workflows are not implemented.\n\n" +
            "In Blink mode, the last valid USB or CAN write wins for that setting. On device " +
            "shows the applied values. Apply keypad settings sends only edited node and brightness " +
            "fields, so editing a DPO route leaves CAN-programmed values alone. The current " +
            "brightness returns to the saved startup value at power-up or Blink reset.\n\n" +
            "Avoid another keypad using the same IDs. The 3x5 A button frame is sent only " +
            "on a change. Other keypad profiles also refresh buttons every 100 ms. CAN TX " +
            "Rate and the base IDs do not affect them.\n\n" +
            "OPTIONAL KEYPAD LEDS (MINI2)\n" +
            "Pixel 1 is the onboard status LED. The first external pixel (pixel 2 in the " +
            "chain) shows key 1 (DI1). Wire the strip's DIN to the NEO data pad on the back " +
            "of the Mini2. Use a 5 V WS2812-compatible GRB strip with a separate adequately " +
            "rated 5 V supply and common ground. NEO is a data " +
            "pad, not a power output. Up to 16 external pixels map to keys 1-16.\n\n" +
            "Choose Keypad LEDs, then Apply keypad settings. Off keeps the onboard status " +
            "LED and clears the strip. Follow buttons lights a key green while pressed or " +
            "while any DPO assigned to it is on, including a latch. With ECU override, a " +
            "CAN command takes over the addressed pixels, including an explicit off. Without " +
            "a command for a key, only an assigned DPO that is on lights it, not a press alone. " +
            "Keypad commands do not change the onboard status LED.\n\n" +
            "Blink: the node must be started. At node 21, CANopen uses 0x215 for steady " +
            "color, 0x315 for flashing, and 0x415 for indicator brightness (0 is minimum). " +
            "The steady and flashing masks are independent. Clear both to turn a key off. " +
            "Motorsport uses steady IDs 0x215/0x235/0x255 and blink IDs 0x315/0x335/0x355. " +
            "All these IDs shift with the node ID. Backlight commands are ignored.\n\n" +
            "Haltech lamp IDs: 2x4 A = 0x60A, 2x4 B = 0x60B, 3x5 A = 0x60C, and 3x5 B " +
            "= 0x60D. B mirrors A at its own node and needs a bench check. If several " +
            "indicators are on, red wins over orange, then green. NSP brightness preview " +
            "sends lamp-on and lamp-off commands; backlight is not displayed on the strip. " +
            "Key 16 can only use local feedback, since CAN never addresses it.\n\n" +
            "The last ECU LED command holds, even if CAN is unplugged, until another " +
            "command, a mode/profile/node/style/lighting change, or a CAN restart clears it. Leaving Blink's " +
            "operational state also clears it. LEDs indicate button, latch or ECU state, not " +
            "relay current. Test the strip and CAN reception on a bench first.\n\n" +
            "OPTIONAL LOCAL OUTPUTS\n" +
            "Choose a DI or AV for each DPO you want to control, then choose Input Low or " +
            "Input High. This selects the input level that triggers the route. An active " +
            "route always pulls its DPO to ground, regardless of the Digital Outputs Active " +
            "setting or Duty Lock. This does not change CAN button reporting.\n\n" +
            "Momentary: the output grounds while the input is at the selected level. " +
            "Latching: each transition into that level toggles the ground switch once. " +
            "Keep a high-trigger input low when idle, not floating. Leave unused rows " +
            "Unassigned. Apply keypad settings saves the assignment, behavior and trigger.\n\n" +
            "Local routes work without CAN and do not need NMT Start. CAN timeout, cable " +
            "unplug, and Blink NMT Stop do not turn off a latch. Latched states are not " +
            "saved. After startup or configuration changes, the input must settle at the " +
            "opposite level before triggering. Verify both levels with a meter or test " +
            "load before attaching relays. Do not use local routes for safety-critical loads."),

        new("config.reset", "Config - Default Button",
            "Resets all configuration (CAN settings, output settings, pull-ups, debounce, " +
            "and keypad style, assignments, and lighting) to factory defaults. Recheck output polarity " +
            "and Safe levels before reconnecting loads."),
    };

    public static Topic Find(string? id)
    {
        return All.FirstOrDefault(t => t.Id == id) ?? All[0];
    }
}
