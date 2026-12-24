# Customer Troubleshooting

## DPO frequency changes after a restart

Older Mini2 and DTM2 firmware could silently replace 33 Hz with 300 Hz at startup. Update the firmware for your board, then set **33** in **Config → Digital Outputs → Hz** if that is what your solenoid requires. Use **F.Lck** if the app setting should take precedence over an ECU frequency command. On Mini2, both outputs in a pair share that setting.

Check the live frequency on the Dashboard. Before connecting a solenoid, power-cycle the board and verify the PWM with a scope and suitable test load. In the app, press **F1** over the Digital Outputs panel for the frequency limits and CAN exceptions.

## Device not shown in DFU list

- Re-enter board boot/DFU mode.
- Try a known-good USB data cable.
- Try another USB port.
- Press Refresh in app.

## Upload fails immediately

- Confirm firmware file is `.bin` or `.elf`.
- Confirm the selected device is the intended board.
- Disconnect other similar boards and retry.

## dfu-util missing

- Ensure `tools\dfu-util\dfu-util.exe` is present next to app output.
- Re-copy the full portable app folder.

## Corporate policy blocks operation

- Ask IT to allow the app executable and bundled `dfu-util`.
- Ask IT to allow standard WinUSB device binding for the product VID/PID.