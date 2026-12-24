# PT Motorsport Mini2 and DTM2: CAN mode guide

This guide covers the versions below. If a version isn't published on PT Motorsport yet, use the corresponding fork release.

| Version | PT Motorsport release | Fork release |
| --- | --- | --- |
| Windows app v0.1.1 | [PT Motorsport](https://github.com/ptmotorsport/PT-IO-Mini2-APP/releases/tag/v0.1.1) | [Fork](https://github.com/JimboJams123/PT-IO-Mini2-APP/releases/tag/v0.1.1) |
| Mini2 firmware 0.1.3 | [PT Motorsport](https://github.com/ptmotorsport/PT-IO-Mini2/releases/tag/0.1.3) | [Fork](https://github.com/JimboJams123/PT-IO-Mini2/releases/tag/0.1.3) |
| DTM2 firmware 0.1.1 | [PT Motorsport](https://github.com/ptmotorsport/PT-IO-Mini2/releases/tag/v0.1.1-dtm2) | [Fork](https://github.com/JimboJams123/PT-IO-Mini2/releases/tag/v0.1.1-dtm2) |

Mini2 0.1.2 and DTM2 0.1.0 do not have keypad modes or the updated PWM range. Always flash firmware made for your board.

## Choosing a mode

Set **Config → CAN Mode** in the IO Mini2 app and match **CAN Speed** to the ECU, dash or logger (factory setting: 1 Mbit/s). The expander broadcasts input and status data without being polled; output commands do not get individual replies. **TX** below means expander to ECU; **RX** means ECU to expander. IDs are standard 11-bit and shown in hexadecimal unless noted. **CAN TX Rate** is the broadcast cycle rate, not the output PWM frequency. A cycle can send several frames, and some modes rotate channels across cycles.

- **Mini2:** Eight analogue inputs (AV1–8), eight digital inputs (DI1–8) and eight digital pulsed outputs (DPO1–8). Each output has its own duty cycle, but 1/2, 3/4, 5/6 and 7/8 each share a PWM frequency.
- **DTM2:** Four dedicated analogue inputs (AV1–4), four dual-purpose digital inputs (DI1–4, also read in analogue slots AV5–8 where the mode sends them), and four outputs with independent PWM frequencies and terminal-voltage sensing. AV5–8 are not four extra wired inputs.
- Both boards switch loads on the low side. A CAN mode or polarity setting does not add high-side or half-bridge drive. The published output limits are 0.5 A per channel for [Mini2](https://www.ptmotorsport.com.au/product/pt-motorsport-canbus-io-expander-mini2/) and 3 A per channel, 7 A total for [DTM2](https://www.ptmotorsport.com.au/product/canbus-io-expander-dtm/).

| Mode | What the expander sends | What the expander accepts |
| --- | --- | --- |
| **0 – PT Default 1** | All AV readings, DI states/frequency/duty, and output states. Mini2 adds CAN status; DTM2 adds measured output voltage. | Duty, frequency, safe state and active polarity for every physical output; DI pull-ups. |
| **1 – Haltech IO12A** | AV1–4 and DI1–4 as Box A. | DPO1–4 duty, period, safe state and active polarity. |
| **2 – Haltech IO12B** | Same physical inputs as mode 1, on Box B CAN IDs. | Same physical outputs as mode 1, on Box B CAN IDs. |
| **3 – Haltech IO12A&B** | Box A reports channels 1–4; Box B reports channels 5–8 where present. | Box A commands DPO1–4; Box B commands Mini2 DPO5–8 only. |
| **4 – Haltech IO16A** | AVI voltages and switch states, SPI1–4 state/frequency/duty, and device status in the updated implementation. | DPO1–6 on Mini2 or DPO1–4 on DTM2; DI1–4 pull-ups and AVI switch thresholds. See the legacy note below. |
| **5 – Haltech IO16B** | Same as mode 4, on Box B TX IDs. | Same as mode 4, on Box B RX IDs in the updated implementation. |
| **6 – ECUMaster CAN Switch Board v3** | AV1–8, DI switch states, DPO1–4 logic states and a heartbeat. No DI frequency or duty. | DPO1–4 duty only. |
| **7 – MoTeC E888** | AV1–8, DI1–4 frequency, and DI1–6 switch states on Mini2 (DI1–4 on DTM2). No DI duty. | PWM duty and frequency for DPO1–8 on Mini2 or DPO1–4 on DTM2, if the ECU sends E888 output commands. |
| **8 – Emtron** | EIC16M analogue and frequency data. Extra channels differ by board. | Output duty via EMtune Custom Tx Data; frequency, safe state and polarity are set in the app. |
| **9 – Haltech CAN Keypad** | Button frames for the selected 3×5 or 2×4 A/B profile. | Slot-specific lamp and brightness writes; no CAN commands for DPOs. |
| **10 – Blink Marine Keypad** | PKP-3500-SI 15-key format; choose CANopen or Motorsport (CANLite). | Node management (NMT) and Mini2 NeoPixel indicator commands; no CAN commands for DPOs. |

**Modes 11 and 12 are legacy aliases** that map to profiles in mode 9. **Modes 13–15 are reserved.** Do not select them, even if the app lists them.

## DPO PWM frequency

In **Config → Digital Outputs → Hz**, enter any whole frequency from **1 to 20,000 Hz**, including **33 Hz**. The setting is saved when confirmed by the device and is retained across power cycles. A rejected entry leaves the previous setting unchanged. **0 Hz is not PWM**; use duty and polarity for steady on/off. The upper limit is the rated DPO range, not a recommended switching frequency for every load. Use the solenoid manufacturer's frequency and check current and flyback requirements.

- **Mini2:** DPO1/2, 3/4, 5/6 and 7/8 each share one timer. A Hz edit or **F.Lck** toggle in either row affects both outputs, but their duty cycles remain independent. Use different pairs if two loads need different frequencies.
- **DTM2:** DPO1–4 each have their own frequency and frequency lock.
- **Who sets it:** With **F.Lck** on, the saved app frequency is used even if CAN requests a different Hz. With it off, ECU modes that send a frequency can change the live Hz without replacing the saved setting. Set 33 Hz in the ECU if it should own the frequency. The **Hz** column shows the saved setting; **State** hover and **Dashboard** show the live setting, not a scope measurement. A keypad local DPO route is on/off rather than variable-duty PWM.

| CAN frequency command | Exceptions |
| --- | --- |
| PT Default 1 | `0` keeps the current frequency. Requests above 20,000 Hz are limited to 20,000 Hz. |
| Haltech IO12 | Period is in 10 µs steps and converts to nearest whole Hz within 1–20,000 Hz. A zero period keeps the current frequency. |
| Haltech IO16 and MoTeC E888 | `0` selects the protocol's existing 300 Hz fallback. Requests above 20,000 Hz are limited to 20,000 Hz. |
| ECUMaster, Emtron, and keypad modes | No CAN PWM frequency command; use the app setting. |

**Older firmware:** The startup check restored settings below 50 Hz or above 10,000 Hz to 300 Hz. PT Default 1 also limited live CAN requests to 50–10,000 Hz, and IO12 to 10–10,000 Hz. Update the firmware for the board, not just the app. If the setting had already reverted, re-enter the intended value. The updated app warns if the updated firmware had to replace an invalid saved value with 300 Hz at boot.

## PT Motorsport — Mode 0

Use this mode with a custom CAN receiver or logger when you want access to all the board's I/O data. This mode uses both configurable base IDs. The factory **TX Base** is `0x700` (1792) and **RX Base** is `0x640` (1600). If you change a base, update the entire corresponding ID range in the ECU or logger.

| Expander TX ID | Data |
| --- | --- |
| TX Base + 0 and + 1 (`0x700`, `0x701`) | AV1–4 and AV5–8 respectively. Four little-endian 16-bit words per frame, each carrying a 12-bit value. **0–4095 counts = 0–5 V**, not millivolts. |
| TX Base + 2 (`0x702`) | DI states, analogue states (high above about 2.5 V), DPO logic states, safe-state and active-polarity masks, and firmware version. Bytes 0–4 are those five masks in order; byte 7 is the version. Bit 0 is channel 1. |
| TX Base + 3 and + 4 (`0x703`, `0x704`) | DI1/2 and DI3/4 respectively. Each channel has a little-endian frequency word in Hz and a duty byte (0–255 = 0–100% active duty). Frequencies start at bytes 0 and 4; duties are at bytes 2 and 6 (bytes numbered from zero). |
| TX Base + 5 and + 6 (`0x705`, `0x706`) — Mini2 | Same format for DI5/6 and DI7/8. |
| TX Base + 7 (`0x707`) — Mini2 | CAN health and safe-state flags, RX/TX/failure counts and active mode number. |
| TX Base + 5 (`0x705`) — DTM2 | Four measured DPO voltages instead of DI5/6. Four little-endian 16-bit words, scaled as raw × 80.018 / 65535 volts. This encoding scale is not a voltage rating. DTM2 does not send + 6 or + 7 in mode 0. |

**Expander RX:** RX Base + 0 through + 3 (`0x640`–`0x643`) command output pairs 1/2, 3/4, 5/6 and 7/8. On DTM2, only the first two frames map to physical outputs, and each output has its own PWM frequency. Each frame carries two four-byte blocks: a little-endian frequency word (Hz), a duty byte (0–255), and a flags byte (bit 0: safe ON; bit 1: active-high). A frequency of zero keeps the current frequency. On Mini2, use the same frequency in both fields of a pair; the first field sets the shared timer. See [DPO PWM frequency](#dpo-pwm-frequency) for the range. RX Base + 4 (`0x644`) uses byte 0 as the DI pull-up enable mask (bit 0 is DI1).

**DBC downloads:** [Mini2](can/PT_Standard_Mini2.dbc) · [DTM2](can/PT_Standard_DTM2.dbc). Use the file for your board: `0x705` is DI5/6 frequency and duty on Mini2, but output voltage on DTM2. Both files use the factory IDs and scale voltage to volts and duty to percent. If you already use the older DBC, check any custom scaling before importing the replacement.

## Haltech IO12 — Modes 1, 2 and 3

Match the ECU's IO12 Box A/B selection. **Mode 2 does not move you to physical inputs or outputs 5–8**: it uses channels 1–4 just like mode 1 and changes only the CAN IDs. Choose a free box slot if another expander is already on the bus.

| ECU box | AV TX | DI TX | Keepalive TX | Output RX |
| --- | --- | --- | --- | --- |
| A | `0x2C0` | `0x2C2`, `0x2C4` | `0x2C6` | `0x2D0`, `0x2D2` |
| B | `0x2C1` | `0x2C3`, `0x2C5` | `0x2C7` | `0x2D1`, `0x2D3` |

Each box reports four 0–5 V analogue readings, plus state, duty and pulse period for four digital inputs. A low DI reads ON. The two output command frames carry duty, PWM period, safe state and active polarity for two outputs each. PWM period is sent in 10 µs units, not in Hz. Configure DI pull-ups in the app; the IO12 messages do not change them. The app's TX/RX base fields do not change these IDs.

**Mode 3** uses both ID sets: channels 1–4 on A and 5–8 on B. Set **CAN TX Rate** to at least **20 Hz**: the input groups alternate, so each box gets input data at half the configured cycle rate. Mini2 can use all channels this way. DTM2 reports the voltage on DI1–4 through Box B's four analogue slots, but has no hardware behind Box B's digital-capture or output channels. Leave those assignments unused on DTM2.

## Haltech IO16 — Modes 4 and 5

With **Mini2 0.1.2 or later** or **DTM2 0.1.1 or later**, select **IO16 Box A** (mode 4) or **IO16 Box B** (mode 5) in Haltech NSP. Set the bus to **1 Mbit/s**. The expander sends AVI1–8 voltage and switch bits (AVI7–8 are dash-only in the Haltech protocol). On DTM2, AVI5–8 read the voltage on DI1–4. DI1–4 appear as SPI1–4 with state, frequency and duty; SPI voltage is reported as 0 or 5 V based on digital state, not measured. Mini2 DI5–8 and DPO7–8 are not mapped; DTM2 has no DPO5/6.

| Updated IO16 | Box A | Box B | Data |
| --- | --- | --- | --- |
| Packed input TX | `0x330`–`0x333` | `0x334`–`0x337` | AVI voltages/states, SPI states and frequency (0.25 Hz/count); 100 Hz per frame. |
| Multiplexed input TX | `0x6AB` | `0x6B3` | One SPI or AVI at a time: SPI1–4 and AVI1–4 at 20 Hz each. |
| Status TX | `0x6AD` | `0x6B5` | Device status/firmware version at 2 Hz. |
| PWM command RX | `0x6A8` | `0x6B0` | DPO duty (0–1000 = 0.0–100.0%) and PWM frequency (Hz); six outputs on Mini2 and four independently timed outputs on DTM2. |
| Configuration RX | `0x6A9` | `0x6B1` | Output polarity and active/inactive safe state, DI pull-ups, and AVI switch thresholds. |

The CAN IDs and send rates are fixed; changing **CAN TX Rate**, **TX Base** or **RX Base** does not affect them. AVI thresholds are applied until reset or a mode change and can be resent by the ECU/dash. CAN control of analogue pull-ups, open-circuit safe state, and Haltech half-bridge and diagnostic functions are not supported.

**DTM2 0.1.0 and Mini2 0.1.1 use the older IO16 implementation.** They send two AVI frames and two rotating SPI frames per CAN TX cycle, without the new fast SPI frames or separate IO16 status. Both A and B listen for DPO PWM/configuration on `0x6A8`/`0x6A9`, even when B is selected. Box A does not handle DI pull-up requests; Box B only handles the older DPI-type request at `0x6B1`. Set pull-ups in the app on these releases. Use only DPO1–4 on DTM2 and verify the ECU's support for this older stream before choosing IO16.

## ECUMaster CAN Switch Board v3 — Mode 6

Use this mode for a controller configured to receive the CAN Switch Board v3 format. It sends AV1–4 at `0x640` and AV5–8 at `0x641`, in millivolts (big-endian). `0x642` sends digital switch states (DI1–8 on Mini2, DI1–4 on DTM2), analogue switch states (above about 2.5 V), DPO1–4 logic states and a rolling heartbeat. Rotary-switch fields are unused. This mode does not report DI frequency, DI duty, or measured output voltage.

The first four bytes at **RX Base + 3** (`0x643` at the factory base) are L1–L4 duty values for DPO1–4: 0 is 0%, 255 is 100%. Set PWM frequency, output polarity, safe state and pull-ups in the app. Mini2 DPO5–8 do not take commands in this mode. TX stays at `0x640`–`0x642` even if the RX base is changed.

## MoTeC E888 — Mode 7

Use this mode when the ECU or dash can receive an E888 stream. The expander reports AV1–8 in millivolts and DI1–4 frequency on `0x0F0`, rotating through five groups. The `0x0F1` diagnostics frame reports DI1–6 states (DI1–4 on DTM2). Mini2 DI5–6 are state-only; DI7–8 and DI duty are not transmitted in the E888 stream. Thermocouples and native E888 rail/temperature/fault diagnostics are not emulated. The expander also sends its own PT status frame at TX Base + 7; it is not part of the E888 protocol.

Output control requires an ECU that can **send** E888 PWM commands, not just read E888 inputs. The expander accepts 8-byte commands on any of four fixed CAN IDs: `0x0F3`, `0x0F7`, `0x0FB` or `0x0FF` (243, 247, 251 or 255 in decimal). These are **not** one ID per output pair. All four IDs use the same mapping: the first payload byte (**byte 0**) selects which two outputs the command updates.

| Byte 0 | Mini2 outputs | DTM2 outputs |
| --- | --- | --- |
| `0x00` | DPO1 and DPO2 | DPO1 and DPO2 |
| `0x01` | DPO3 and DPO4 | DPO3 and DPO4 |
| `0x02` | DPO5 and DPO6 | Not fitted |
| `0x03` | DPO7 and DPO8 | Not fitted |

For example, a frame on `0x0F7` with byte 0 set to `0x00` updates DPO1 and DPO2. The ECU can use the same CAN ID for every pair. Changing **RX Base** does not move these IDs, and using different command IDs does not isolate two PT expanders in mode 7 on the same bus.

For the first output in the pair, byte 1 is duty and bytes 2–3 are frequency. For the second output, byte 5 is duty and bytes 6–7 are frequency. Byte 4 is ignored by the expander. Duty is 0–255 for 0–100%; frequency is a big-endian value in Hz (0 selects the 300 Hz fallback). On Mini2 the pair shares one PWM frequency; set both frequency fields to the same value. Set output polarity, safe state and DI pull-ups in the app.

**Check frequency scaling in your receiver.** This firmware puts whole-Hz values on the wire. An E888 decoder configured for 0.1 Hz per count will display one tenth of the actual frequency. Verify against a known input frequency before using it for control.

## Emtron — Mode 8

In EMtune, use receive dataset **69 (EIC16M)** at base **705 decimal (`0x2C1`)**. Unlike the PT mode, that primary TX base is fixed. Use dataset **73 (EIC10)** at base **718 decimal (`0x2CE`)** for the Mini2's additional frequency inputs. See the [Emtron setup walkthrough](https://www.ptmotorsport.com.au/emtron-can-information-for-use-with-pt-motorsport-io-expanders/) for ECU menu steps.

| Expander TX ID | Mini2 | DTM2 |
| --- | --- | --- |
| `0x2C1`, `0x2C2` | AV1–8 → EIC16M ANV1–8, 0–5 V measured. | AV1–4 → ANV1–4; voltage on DI1–4 → ANV5–8. |
| `0x2C3` | DI1–4 states → ANV9–12: 0 V or 5 V, not measured voltage. | DPO1–4 measured terminal voltages → ANV9–12. |
| `0x2C4` | DI5–8 states → ANV13–16: 0 V or 5 V, not measured voltage. | Not sent. |
| `0x2C5` | DI1–4 → EIC16M Frequency 1–4. | DI1–4 → EIC16M Frequency 1–4. |
| `0x2D1` by default | DI5–8 → EIC10 Frequency 1–4. Sent only while at least one of those inputs has a valid pulse capture; bench-check this mapping in EMtune. | Not sent. |

Voltage fields are in millivolts, frequency fields in 0.1 Hz per count. Neither board sends DI duty or an EIC sensor-supply voltage frame. For DTM2, confirm your EMtune scaling displays the full intended DPO sense range: the expander sends the measured millivolts, not a value rescaled to 0–5 V.

**Outputs:** EIC16M is input-only. For outputs, configure **Custom Tx Data** in EMtune. For the usual setup, set the expander's **RX Base** to **`2D2`** and transmit on **722 decimal**. Send User Duty Cycle 1–4 there. Mini2 also receives User Duty Cycle 5–8 on the next ID, **723 decimal (`0x2D3`)**; DTM2 needs only the first frame. Each 8-byte frame carries four little-endian 16-bit values (0–1000 = 0.0–100.0%). Set PWM frequency, safe state and active polarity in the app. Leave Duty Lock off for ECU control. Do not reuse the packed safe/polarity flags from the original IO Mini/DTM Emtron setup.

## Wired buttons as a CAN keypad — Modes 9 and 10

Wire normally open switches to the board's inputs so pressing grounds the input. Enable the DI pull-up or provide a suitable external pull-up. AV inputs need to sit above **2 V** when released and at or below **1 V** when pressed; use the DTM2 AV pull-ups or an external pull-up within the board's 0–5 V input range. Both input types use the configured debounce interval. A button is ignored until it has first been released for that interval. Neither protocol drives the board's outputs over CAN in keypad mode.

| Board | Button numbers | Haltech on CAN | Blink on CAN |
| --- | --- | --- | --- |
| Mini2 | DI1–8 → 1–8; AV1–8 → 9–16 | 1–15 on 3×5; 1–8 on 2×4 | 1–15 |
| DTM2 | DI1–4 → 1–4; AV1–4 → 5–8 | 1–8 | 1–8; 9–15 remain released |

**Haltech:** Set **CAN Speed** to **1000 kbps** and choose **9 – Haltech CAN Keypad**. Under **Keypad settings → Haltech profile**, select the size and slot configured in NSP, then select **Apply keypad settings**. Existing mode 11 (3×5 B) and mode 12 (2×4 A) settings migrate to the matching profile. Mode 9 from the previous build keeps 3×5 A.

| Haltech profile | Button ID | Keep-alive and LED support |
| --- | --- | --- |
| **3×5 A** | `0x18C` | Captured `0x70C` with one byte `05` every 150 ms; A-slot lamp and brightness writes. |
| **3×5 B** | `0x18D` | `0x70D` heartbeat; recognized on the bench. Lamp writes on `0x60D` mirror 3×5 A and still need a lighting check. |
| **2×4 A** | `0x18A` | `0x70A` heartbeat; `0x60A` lamp writes and `0x58A` replies captured. On → green and boost-level colour cycling passed on the Mini2 bench. |
| **2×4 B** | `0x18B` | `0x70B` heartbeat; recognized on the bench. Lamp writes on `0x60B` mirror 2×4 A and still need a lighting check. |

Each Haltech profile sends one byte `05` on its heartbeat ID at startup and every 150 ms. Button frames are three bytes. Byte 0 carries keys 1–8 (bit 0 = key 1); byte 1 carries keys 9–15 only on 3×5 profiles; byte 2 is zero. Mini2 key 16 is local-only; DTM2 has no keys 9–15. On the bench, don't connect a genuine keypad on the same slot. Check that NSP sees the keypad before pressing a key, then look for `01 00 00` and `00 00 00` on the selected button ID when pressing and releasing key 1.

**Blink Marine:** Choose **CANopen** or **Motorsport (CANLite)** and match the receiver's bus speed. In **Keypad settings**, enter an unused **Blink node ID (decimal)** and select **Apply keypad settings**. CANopen accepts 1–127; CANLite accepts 0–31. The default is **21** (`0x15`), which is fixed on older firmware. Haltech's IDs stay fixed by profile.

| Blink traffic | ID calculation | At node 21 |
| --- | --- | --- |
| Boot-up and heartbeat | `0x700 + node` | `0x715` (1813) |
| CANopen button data, five bytes | `0x180 + node` | `0x195` (405) |
| CANLite button data, five keys per eight-byte frame | `0x180`, `0x1A0`, `0x1C0`, each plus node | `0x195`, `0x1B5`, `0x1D5` |

The expander waits for NMT Start on `0x000` with payload `01 <node>` (`01 15` at node 21, or `01 00` for broadcast). A restart, bitrate/style change, or node change from the app requires Start again. A Blink CAN programming write to change only the node keeps its NMT state. Do not share these CAN IDs with another device.

**Link G4X/G5 (PCLink):** Choose **CANopen**. In **CAN Setup**, select the bus, set **User Defined**, match its bit rate to the expander, and set a spare channel to **CAN Keypad 1**. Enter **384 + node ID** in its **CAN ID** field (**405** at node 21, not 1792 or 1813). Set the channel's transmit rate as directed by your version of PCLink Help (50 Hz in 7.8.2). In **ECU Settings → CAN → CAN Keypads**, select **Blink Marine PKP-3500-SI** and verify key states before storing the settings. Manual setup does not depend on **Find Devices**.

**Find Devices:** With **CANopen** selected, scan the matching bus in **CAN Setup → CAN Devices**. The expander answers the Blink vendor-ID read on its configured node.

**Blink programming (CANopen and CANLite):** In mode 10 only, the expander accepts the following reads and writes at `0x600 + node` while pre-operational or operational. Program the bitrate on an isolated setup bus: the reply uses the old bitrate, then the board switches and saves the new one. Update the controller to match and send NMT Start again. USB remains available to recover the settings.

| Object | Supported values and effect |
| --- | --- |
| `0x2010:00` — CAN bitrate | Codes `00`, `02`, `03`, `04` select 1000, 500, 250, 125 kbit/s. Other codes are rejected. |
| `0x2013:00` — Node ID | CANopen 1–127, CANLite 0–31. The acknowledgement uses the new node's reply ID. Save an unused node, then use **384 + node** in the PCLink keypad channel. |
| `0x2003:01` / `:05` — Indicators | **Mini2 only**, 0–63 (dimmest–brightest) for indicators in **ECU override**. `:01` changes the current level; `:05` saves the level used after a restart/reset. |

DTM2 rejects indicator-brightness programming (no keypad strip), and neither board changes its onboard status LED. Backlight, the rest of **Configure Device**, **Send Default Coms Setup**, and CANopen SYNC are not implemented as complete workflows.

**USB app and CAN together:** The last valid write the device applies wins **for that setting**, regardless of source. The app shows the live CAN speed and the **On device** Blink values without writing them back. Unsaved node and brightness edits remain separate. **Apply keypad settings** sends only the Blink node and brightness fields you edited, so changing a DPO route cannot undo a CAN-programmed node or brightness. CAN speed has its own control. Current Mini2 brightness can be changed by either source and returns to the saved startup value at power-up or Blink reset, not when a route or bitrate changes. Repeated ECU brightness commands are later writes and can supersede an app brightness edit.

3×5 A reports button changes only. Other profiles and Blink also refresh button states every 100 ms while transmitting. **CAN TX Rate** and the TX/RX base IDs do not change keypad traffic.

**Optional local outputs:** Assign one input per DPO and choose **Input Low** to trigger when the input is low, or **Input High** to trigger when it is high. For **Input High**, make sure the signal is low when idle; don't leave it floating. On an AV input, low and high use the same 1 V/2 V thresholds as button detection.

With **Momentary**, the DPO sinks to ground while the debounced input matches the selected level and releases when it no longer matches. With **Latching**, entering that level toggles the ground switch once; leaving the level re-arms it for the next transition. Select **Apply keypad settings** to save the assignment, trigger level, and behavior. Assignments from firmware without trigger selection default to **Input Low**; existing trigger settings are preserved. Unused outputs can stay unassigned.

An active local route always pulls its DPO to ground, regardless of **Digital Outputs → Active**, Duty Lock, or CAN Safe State. It does not source voltage or change which level is reported as a CAN keypad press. Local control does not depend on CAN; disconnecting the ECU or stopping the Blink node does not clear a latched output. Latch state is not saved. After power-up or changes to the keypad mode, profile, routes or trigger levels, the input must settle at its inactive level before it can trigger. Verify the input level, ground switching and release with a meter or test load before connecting relays. Do not use the bindings for safety-critical loads.

### Mini2 keypad LEDs

The external keypad LEDs must connect to the **NEO data pad on the back of the Mini2**: wire it to **DIN** on a 5 V WS2812-compatible **GRB** strip. Power the strip from a separate, adequately rated 5 V supply and share its ground with the Mini2. Do not power the strip from NEO or the sensor supply. Pixel **1** is the onboard status LED. Key **1** (DI1) lights the first external pixel, **pixel 2** in the chain. Up to 16 external pixels follow keys 1–16. Key 16 (AV8) has local feedback only. This feature is not available on DTM2.

In **Config → Keypad settings → Keypad LEDs**, choose a setting and select **Apply keypad settings**:

- **Off (status LED only):** The onboard pixel shows normal device status and the keypad strip is cleared.
- **Follow buttons:** A key lights green when pressed **or** while any DPO explicitly assigned to that key is on, including after release if latched. ECU lamp commands do not change the pixels.
- **Follow buttons + ECU override:** A valid ECU indicator write takes over the addressed pixels, including an explicit off. A key without an ECU command lights green only while one of its assigned DPOs is on. A press alone does not light it. The last ECU state holds until replaced or cleared by a power cycle, CAN restart, or a change of mode, keypad profile, Blink node ID/style, or lighting setting. Blink leaving the operational state also clears CAN LED commands. **Unplugging CAN alone does not clear an ECU color.**

Unassigned DPOs never drive a pixel. LED feedback does not measure load current.

| ECU LED format | Supported indicator commands |
| --- | --- |
| Blink CANopen | Eight-byte steady `0x200 + node` and blink `0x300 + node`: little-endian 15-bit red, green and blue masks in bytes 0–5, followed by two unused bytes. The two masks are updated separately, so flashing-mask zero does not turn off a steady lamp. Clear both masks for off. Indicator brightness `0x400 + node` is 0–63 (minimum to full indicator brightness). Requires NMT Start. |
| Blink Motorsport (CANLite) | Eight-byte steady `0x200/0x220/0x240 + node` and blink `0x300/0x320/0x340 + node`. Bytes 0–4 are the manual's color codes (0 = off) for buttons 1–5, 6–10 or 11–15 respectively. Requires NMT Start. |
| Haltech 3×5 Keypad A/B | `0x60C`/`0x60D`: `22 00 62`, bank 1–6, then the packed lamp bits for keys 1–15. Replies use `0x58C`/`0x58D`. Indicator brightness is `22 11 64 01 XX 00` (`01`–`FF`); the captured A keypad rejected `00`. Backlight subindex `02` is acknowledged but not displayed. |
| Haltech 2×4 Keypad A/B | `0x60A`/`0x60B`: indicator banks 1–3 for keys 1–8 and the indicator brightness command. Lamp replies use `0x58A`/`0x58B`. |

The B-slot lamp formats are inferred from the corresponding A slots. Haltech lamp writes may be zero-padded. The pixel shows **red over orange over green** if several indicators are on. During NSP indicator brightness previews on 2×4 A and 3×5 A, the ECU wrote `FF` to each bank, then cleared each bank with `00` roughly one second later. It can then send a new steady indicator state. Brightness changes alone do not turn on pixels.

**Haltech bench check:** Match the profile to NSP and apply **Follow buttons + ECU override**. If the preview ends but key 1 stays green, check for a later `22 00 62 01 01` write. That command keeps key 1 green until another bank 1 write clears its bit, regardless of raw press and release frames. Check the assigned switch/function state in NSP, not just the raw button input. To diagnose a mismatch, capture the preview and one steady on/off transition, including both the request and reply IDs above. Use **Follow buttons** to test button and strip wiring without ECU indicators.

The Mini2 uses a 1 Hz Blink animation and caps keypad brightness to limit strip current; this does not replace a correctly rated power supply. Blink backlight commands do not drive the strip. With ECU override enabled at the default Blink node, CANopen `0x215` with `01 00 00 00 00 00 00 00` sets steady red for the first external pixel; the blink mask for that key should be clear. On the selected Haltech lamp ID, `22 00 62 01 04` should turn the same pixel red and `22 00 62 01 00` should turn it off. Neither command changes the onboard LED. Verify CAN reception under load; sending the full 17-pixel frame briefly pauses interrupts.

## Other ECUs

- **Link G4+:** Start with mode 7 and the E888 receive preset to conserve CAN streams. Check which E888 input functions your version of PCLink exposes. A receive preset does not enable DPO control by itself.
- **Link G4X/G5:** Use mode 0 for custom CAN. Import the Link configuration from the [ECU guides page](https://www.ptmotorsport.com.au/pt-motorsport-io-expander-mini2-and-dtm2-ecu-guides/) only after checking its IDs, byte order and scaling against your board's frame map above. Mode 0 AVs are 12-bit counts, and the expander sends DI duty even if the selected Link input cannot use it. For on/off output commands, use 0% or 100% PWM duty.
- **MaxxECU:** There is no separate MaxxECU mode. Start with mode 0. In MTune, use [CAN Inputs](https://www.maxxecu.com/webhelp/settings-can-inputs.html) to map the expander's TX frames. For example, AV1 is an unsigned little-endian word at byte offset 0 of `0x700` (1792); scale 4095 counts to 5.00 V. For DPO control use [CAN Outputs](https://www.maxxecu.com/webhelp/settings-can-outputs.html) and the mode 0 RX layout above. Verify the live readings and duty with the intended ECU before connecting loads.

## Output timeout and testing

Send output commands cyclically and check the **RX Timeout** with the intended ECU on a bench. This is a device-wide timeout, not a per-output timeout. In updated IO16, only valid DPO control frames reset the timer. The DTM2 port keeps each output at its safe state after a timeout until that channel receives a fresh command. In older IO16 and other CAN output modes, unrelated traffic can keep the timer from expiring even if the ECU stops sending output commands. A Duty-locked output remains under app control during a timeout unless it has a local keypad assignment. After changing modes, recheck the output locks, polarity and safe states before connecting loads.

On Mini2 0.1.2, verify the PWM frequency on DPO7/8 if you change it live: the firmware can load DPO5/6's frequency when it reconfigures the DPO7/8 timer.