# Portable Release Checklist

## Publish Command

```powershell
dotnet publish .\src\IOMini2Tool.App\IOMini2Tool.App.csproj -c Release -r win-x64 --self-contained true
```

Expected root layout in `publish\`:
- `IO-Mini2-Tool.exe`
- `tools\`
- `legal\`
- `docs\`

## Package Content

- App executable and required runtime files
- `tools\dfu-util\dfu-util.exe`
- Any required `libusb` DLL files used by your dfu-util build
- `docs\customer-troubleshooting.md`, the CAN mode guide and board-specific DBCs
- `legal\THIRD-PARTY-NOTICES.txt`
- `legal\SOURCE-OFFER.txt`

Publish the self-contained EXE and a ZIP of the full publish folder. Flashing requires the ZIP; the EXE alone is for setup and monitoring. The app tag and executable version should match.

For the release ZIP, copy `dfu-util.exe`, `dfu-prefix.exe`, `dfu-suffix.exe` and `libusb-1.0.dll` from the `win64` folder of the [official dfu-util 0.10 binary archive](https://dfu-util.sourceforge.net/releases/dfu-util-0.10-binaries.tar.xz) into `tools/dfu-util`, replacing the development copies in the publish output only.

Include that bundle's Win64 build notes, the dfu-util and libusb `COPYING` files, and the .NET runtime and package licence notices under `legal/`. Put the corresponding dfu-util and libusb source archives under `legal/sources/`. See the source offer for exact versions and links.

## QA Before Shipment

- Verify `tools\dfu-util\dfu-util.exe` and `libusb-1.0.dll` actually exist in
  the `publish\` output, not just `README.txt` — `PublishSingleFile` silently
  drops non-assembly `.exe`/`.dll` content items unless the item is marked
  `ExcludeFromSingleFile="true"` in the `.csproj` (already set for
  `tools\dfu-util\**\*`; if a future change touches this ItemGroup, re-check).
- Run from an arbitrary folder path with spaces.
- Verify no installer is required.
- Verify upload works on clean Windows 10 and Windows 11 machines.
- Verify behavior when device is disconnected during upload.

## Compliance

- Review obligations for distributing `dfu-util` and its dependencies.