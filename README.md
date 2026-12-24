# PT-IO-Mini Management App

Portable Windows app for configuring PT-IO-Mini2 and PT-IO-DTM2 expanders and flashing their firmware.

Download the portable Windows ZIP from the [PT Motorsport app releases](https://github.com/ptmotorsport/PT-IO-Mini2-APP/releases), extract the whole folder, and run **IO-Mini2-Tool.exe**. The standalone EXE can configure and monitor a device; flashing also needs the ZIP's tools folder. Get the binary for your board from the [PT Motorsport firmware releases](https://github.com/ptmotorsport/PT-IO-Mini2/releases).

See the [CAN mode guide](docs/can-modes.md) for setup, compatible versions, and fork downloads if those versions aren't published on PT Motorsport yet.

## MVP Features

- Monitor Input statuses and information
- Monitor Output statuses and information
- Configure pullup resisitors on digital inputs
- Configure Drive frequency for outputs
- Change CAN modes
- Change CAN speeds
- Shows available COM ports
- Shows DFU-like USB devices
- Auto-refreshes device lists
- Lets users select `.bin` or `.elf` firmware file
- Runs upload with live status console and progress parsing
- Supports cancel during upload

## Build Prerequisites (developer machine)

- Windows 10/11
- .NET 8 SDK
