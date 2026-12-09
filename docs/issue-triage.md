# IO-Mini2 App issue triage

This review covers five open GitHub issues. The hardware and Windows checks below are pending.

| Priority | Issue | Next step |
| --- | --- | --- |
| 1 | [#6 Output activity](https://github.com/ptmotorsport/PT-IO-Mini2-APP/issues/6) | Bench-check the dashboard at 0%, intermediate, and 100% duty in both high-side and low-side modes. Compare the reported activity with firmware telemetry and observed output behavior before changing the display logic. |
| 2 | [#3 COM port selection](https://github.com/ptmotorsport/PT-IO-Mini2-APP/issues/3) | The [October prerelease](https://github.com/ptmotorsport/PT-IO-Mini2-APP/releases/tag/dev_30102026a) and [source at 450c51d](https://github.com/ptmotorsport/PT-IO-Mini2-APP/tree/450c51d) already refresh the port list in place and retain an available selection. Verify on Windows with multiple ports, several refresh cycles, and removal and reconnection of the selected device. This also covers the COM port report in #1. |
| 3 | [#2 CAN counters](https://github.com/ptmotorsport/PT-IO-Mini2-APP/issues/2) | Compare firmware telemetry and dashboard values near the reported limit of 65,000. Determine where the count stops and establish the expected rollover behavior before choosing a change. |
| 4 | [#4 CAN timing diagnostics](https://github.com/ptmotorsport/PT-IO-Mini2-APP/issues/4) | Check whether the device exposes time since the last valid CAN message or the remaining safe-state timeout. Verify the proposed indicator against traffic loss and recovery. |
| Follow-up | [#1 Settings and layout](https://github.com/ptmotorsport/PT-IO-Mini2-APP/issues/1) | Confirm the intended Safe and Override behavior on a bench device, including what should persist when switching views. Track layout, resizing, and scrolling separately. |
