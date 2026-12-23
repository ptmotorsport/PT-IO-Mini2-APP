# Factory Verification Checklist

Use this before releasing firmware or hardware revisions.

## USB / Driver Requirements

- DFU interface exposes Microsoft OS descriptors for automatic WinUSB binding.
- DFU descriptors are valid and stable across resets.
- VID/PID values are final and documented.
- USB serial number is unique per unit.

## Validation on Clean PCs

1. Use a clean Windows 10/11 machine with no manual driver tools.
2. Connect board in DFU mode.
3. Confirm device appears without manual INF install.
4. Confirm `dfu-util -l` can enumerate.
5. Flash known-good firmware and verify normal boot.
6. Repeat on multiple USB ports and with hub/no-hub.

## DPO frequency retention

1. Use a scope and a suitable low-current test load, not a vehicle solenoid. Set 33 Hz, enable frequency and duty locks, and set 50% duty on an unrouted output. Check for about 30.3 ms per cycle.
2. Power-cycle, verify the saved Hz, reapply the test duty, and measure again. Repeat at 1 Hz and 20,000 Hz. On Mini2, also change DPO7/8 live with DPO5/6 set to a different frequency and check both pairs. On DTM2, verify another output's frequency is unchanged.
3. Check that a 0 Hz or 20,001 Hz app edit is rejected with a range message and leaves the previous setting intact. With the frequency lock enabled, send a different valid ECU frequency and verify that the app's saved rate still drives the output.

## Blink settings over USB and CAN

1. On an isolated bench bus with the app connected, set Blink mode and change the node over CAN. Confirm **On device** and the ID preview update. Change only a local DPO route in the app and confirm the node stays at the CAN value. Explicitly edit and apply a different node in the app, then change it again over CAN. Confirm the last write is shown and used in each direction.
2. Change CAN speed from either source. Confirm the selector and Dashboard show the applied rate, the node is unchanged, and the CAN acknowledgement was sent at the old rate. Restart CANopen communications at the new rate. Power-cycle and check that node and rate are retained.
3. On Mini2, repeat for current and startup indicator brightness while observing an ECU-driven pixel. Verify changing startup brightness leaves the current brightness alone until reset. Check that DTM2 hides brightness controls and that a Blink programming message outside mode 10 leaves these settings unchanged.

## Multi-device Validation

- Connect 2+ units simultaneously.
- Verify each unit can be targeted by USB serial.
- Confirm no cross-flashing occurs.