# Pulse BLE

Pulse turns a Windows PC into a Bluetooth Low Energy mouse for a paired device. Its Russian-language desktop interface supports pointer movement, single clicks and repeated clicks with a timer or count limit. The intended use is hands-free repetition at a location chosen by the user on their own device.

## Getting started

Windows 10 or 11 with a BLE Peripheral capable adapter and driver is required. The Bluetooth service and simulated click loop have been tested on Windows. End-to-end compatibility with an iPhone has not been verified.

1. Open Pulse.exe and select **Подключить**. On iPhone, enable AssistiveTouch under Accessibility > Touch and open its Bluetooth device list.
2. Select the Windows PC and confirm pairing on both devices. Check that the pointer moves on the intended device. Pulse cannot identify the phone model.
3. Try a single click in Calculator. Use the arrow keys to position the pointer and Shift for precision.
4. Start with a low rate and a small click count. Stop with **Стоп**, Esc in the window, or F8 globally if available. The counter tracks sent reports, not clicks accepted by the phone. Changes on the phone screen can put a different control under the pointer. Supervise each session.

See the [Russian guide](GUIDE.ru.txt). Close the program and delete the portable file to uninstall. Remove Bluetooth pairing in device settings if desired.

## Build from source

From a clean checkout on 64-bit Windows with .NET Framework 4.8 and PowerShell, run `./Build.ps1 -Test`. The build verifies the pinned Windows SDK contracts NuGet package, compiles the program with the framework C# compiler and runs software tests. The executable and SHA-256 checksum are written to outputs/. The app needs no Python installation. The optional hardware test starts a BLE advertisement briefly if PULSE_BLE_TEST is set to 1. Local test previews include your PC name and are excluded from Git.

## Privacy

The app displays the computer name and uses Windows Bluetooth services for discovery and encrypted HID reports. Only connect to a device you control. Pulse does not operate a server, upload telemetry or read the phone screen. Windows manages device pairing and may keep pairing records. The build downloads SDK metadata from NuGet.

## Code signing policy

Version 4.2 is unsigned. No certificate or endorsement from SignPath Foundation is claimed. Only builds from reviewed project sources should be submitted for signing. Report unexpected behavior in a GitHub issue without sharing personal data.

## License

[MIT](LICENSE). The project includes AI-assisted code and AI-generated mascot and icon artwork.
