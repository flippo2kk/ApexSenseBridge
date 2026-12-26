# ApexSenseBridge Extended 1.2.8

**Flydigi APEX controllers with native DualSense features on Windows.**

ApexSenseBridge Extended is a Windows controller bridge for **Flydigi APEX 4, APEX 5 and APEX 6 Pro**. It exposes a virtual DualSense to supported PC games, translates their adaptive-trigger commands and haptic feedback, and brings those effects to your existing controller.

[Download the latest stable release](https://github.com/flippo2kk/ApexSenseBridge-Extended/releases/latest) · [Supported games](GAMES.md) · [Release history](CHANGELOG.md) · [Troubleshooting](TROUBLESHOOTING.md)

[![Latest release](https://img.shields.io/github/v/release/flippo2kk/ApexSenseBridge-Extended?color=brightgreen)](https://github.com/flippo2kk/ApexSenseBridge-Extended/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/flippo2kk/ApexSenseBridge-Extended/total?label=downloads&color=blue)](https://github.com/flippo2kk/ApexSenseBridge-Extended/releases)
[![Windows](https://img.shields.io/badge/Windows-10%20%7C%2011%20x64-0078D4)](#requirements)
[![License](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

<img width="1135" height="713" alt="изображение" src="https://github.com/user-attachments/assets/6465cc8d-a3c7-4ef0-85c5-c8a6e0637403" />

## What's new in 1.2.8

Version **1.2.8** is the stable successor to 1.2.6. It includes the features introduced in the 1.2.7 pre-release, plus the following improvements.

- **Appearance options.** Four seasonal themes and six controller-edition themes for APEX 5 and APEX 6 Pro. Automatic appearance follows a recognized controller edition or the current season. The dashboard can be resized and maximized.
- **Controller switching.** Choose a verified controller from the dashboard badge to transfer an active bridge or move from dual bridge to single bridge. Device selection is pinned to the physical HID path.
- **Game RGB gradients.** Both APEX 5 and APEX 6 Pro can detect alternating game colors and fade between them through black, retaining the game's hues. RGB lighting has its own settings section.
- **Charging dock editor.** Gradients now support two to four colors and an adjustable angle. An improved editor layout, resizable window and image/GIF import preview make it easier to create animations.
- **Trigger Effect Studio.** Editable travel ranges, personal and global presets, independent vibration rhythms, press-only effects and transfer of game profiles are included in the stable release.
- **Background performance.** Dedicated RGB, dock-sync and recovery processes reduce redundant process enumeration and improve cleanup. The home shelf can be hidden to avoid loading game covers.
- **Audio and recovery fixes.** Improved APEX 5 speaker routing, virtual audio-device detection, controller reconnection, and recovery watchdog lifetime.
- **Updated game catalogue.** Daily catalogue updates, recent additions and support information remain available from the dashboard and the full game list.

See [release notes for 1.2.8](https://github.com/flippo2kk/ApexSenseBridge-Extended/releases/tag/v1.2.8) and the [changelog](CHANGELOG.md) for all changes.

## Contents

- [Supported controllers](#supported-controllers)
- [How it works](#how-it-works)
- [Game compatibility](#game-compatibility)
- [Installation and getting started](#installation--getting-started)
- [Usage modes](#usage-modes)
- [App settings and recovery](#app-settings--recovery)
- [Trigger Effect Studio](#trigger-effect-studio-apex-6-pro)
- [RGB lighting](#rgb-lighting)
- [Audio routing](#audio-routing)
- [Charging dock presets](#charging-dock-presets-flydigi-charging-dock-2-pro)
- [Dual bridge](#dual-bridge-mode-experimental)
- [Touchpad shortcuts](#touchpad-shortcuts)
- [Diagnostics](#diagnostics--cli)
- [Security and privacy](#security-signing--crash-recovery)
- [Building from source](#building-from-source)

## Supported controllers

| Controller | Connection | Features |
|---|---|---|
| **APEX 6 Pro** | USB / 2.4 GHz receiver | Four voice-coil actuators, native PCM haptics, translated trigger vibration, 2 kHz haptic audio, motion sensors, battery, onboard profiles and RGB |
| **APEX 5** | USB / 2.4 GHz receiver | FORCEADAPT trigger resistance, audio-derived grip vibration, onboard profiles, battery, RGB and stick touchpad |
| **APEX 4** | USB / 2.4 GHz receiver in DInput mode | FORCEADAPT trigger resistance, audio-derived grip vibration, native gyroscope and sensitivity/yaw tuning |

The APEX 6 Pro supports the standard model and recognized special editions, including Phantom Blade Zero and Zenless Zone Zero. Hardware verification is based on the controller identity detected by the engine. APEX 5 special editions have their own appearance artwork where recognized.

See [APEX 6 validation results](APEX6_DUALSENSE_VALIDATION.md) for device-level measurements and [Troubleshooting](TROUBLESHOOTING.md) for controller-specific setup.

## How it works

The C++ engine reads the physical APEX through Windows HID and presents a virtual DualSense through a local USB/IP backend. It translates reports in both directions. HidHide isolates the physical controller while the bridge is active to prevent duplicate input.

```text
Flydigi APEX --> ApexSenseBridge --> virtual DualSense --> PC game
                        ^                                   |
                        +-- trigger, haptic and RGB feedback-+
```

Outside a bridge session, the physical controller is available for normal use. Optional background RGB and charging-dock synchronization can continue independently. The bridge uses OS-level interfaces and does not inject code into games or modify game memory.

The verified APEX 5 setup measured approximately 0.67–1.54 ms p99 report forwarding at 800–900 Hz. Total input latency depends on the controller connection, Windows and the game.

## Game compatibility

The catalogue tracks native DualSense support using PCGamingWiki. Games with adaptive triggers and haptic feedback can be detected automatically by the standalone Tray or Playnite integration.

[Browse the complete, automatically updated game catalogue](GAMES.md) to see supported features, recent additions, cover art and manual-fix references.

Hardware-tested titles include Marvel's Spider-Man 2, Marvel's Spider-Man: Miles Morales, Ghost of Tsushima Director's Cut, Grand Theft Auto V Enhanced, Death Stranding 2 and Warframe. Effects vary by title, controller and connection mode.

### What does "Manual fix" mean?

Some games require a community modification or configuration before native DualSense features work. Apply the documented fix yourself, then enable automatic activation for that game in its detail panel. The catalogue links to the relevant instructions.

Catalogue entries describe game support and do not guarantee that every feature has been hardware-tested on every APEX model. [Manual-fix troubleshooting](TROUBLESHOOTING.md#8-what-does-manual-fix-mean).

## Installation & getting started

### Requirements

- Windows 10 or Windows 11, x64.
- A supported Flydigi controller connected over USB or its 2.4 GHz receiver.
- APEX 4 in DInput mode, with gyro enabled in the active Space Station profile for motion input.
- Administrator access for installing the USBip and HidHide drivers.
- Native DualSense support in the game. Disable Steam Input per game when it would intercept the virtual DualSense. See the [exceptions and troubleshooting guide](TROUBLESHOOTING.md).

### Install the portable release

1. Download `ApexSenseBridge-Portable.zip` and `SHA256SUMS.txt` from the [latest stable release](https://github.com/flippo2kk/ApexSenseBridge-Extended/releases/latest).
2. Verify the SHA-256 hash of the ZIP against the published checksum.

   ```powershell
   Get-FileHash .\ApexSenseBridge-Portable.zip -Algorithm SHA256
   ```
3. Extract the complete archive to a local folder.
4. Run `Install-Drivers.cmd` and accept the administrator prompt. It installs the pinned USBip 0.9.8.0 and HidHide 1.5.230 prerequisites if needed. Restart Windows after installation.
5. Launch `Start-ApexSenseBridge.cmd` or `ApexSenseBridgeTray.exe`.

Keep the EXEs, DLLs and bundled folders together. The driver helper preserves compatible installations and reports incompatible or incomplete prerequisites. USBip installation briefly restarts USB 3.0 hubs. See the package's [portable instructions](portable/README-PORTABLE.txt) for details.

### Updating

The Tray checks the fork's latest stable GitHub release. When a new version is available, the update dialog displays its release highlights and offers a SHA-256-verified portable update with progress and an automatic restart. The 1.2.7 pre-release can update to 1.2.8 through the same mechanism.

For older builds that open the release page, close the Tray and extract the verified new archive into the existing portable folder or a new folder. Settings, learned game associations and custom profiles are stored in `%LOCALAPPDATA%\ApexSenseBridge`.

### Your first session

1. Connect the controller and wait for its model to appear on Home.
2. Select a controller using the top-bar controller badge if more than one device is connected.
3. Launch a supported game with automatic activation enabled, or use **Force continuous activation** on Home to start a manual bridge.
4. Wait for the ready status, then use the controller normally. The game should see a DualSense.
5. Stop the manual bridge from Home or the system tray when finished.

## Usage modes

### Standalone Tray

The portable package includes the Tray application for Steam, Epic, EA, Game Pass and other launchers. It offers automatic game detection, manual bridge sessions, controller selection, per-game settings, gamepad diagnostics and update management.

The interface supports mouse, keyboard and gamepad navigation, including D-pad, analog sticks, A/Cross, B/Circle and shoulder buttons. Nine interface languages are available.

### Playnite integration

The source includes a Playnite extension for starting and stopping the bridge with a Playnite game session. It maintains independent settings. A Playnite-owned session is managed by Playnite; use one automation owner per game.

See [Playnite integration](playnite/ApexSenseBridge/README.md) for build and usage instructions.

### Xbox Game Bar widget

The optional source-built Game Bar widget exposes live trigger strength, grip intensity, mute and per-game adjustments through the active session. See the [widget build script](scripts/build-widget.ps1) and [release checklist](RELEASE_CHECKLIST.md).

## App settings & recovery

### Main app and navigation

Home shows bridge state, active controller, game, profile, battery level where available and recovery actions. The game catalogue and learned games support search, filters and editing equivalent per-game settings. Add a custom game by choosing its executable and name.

In Settings, choose automatic or manual activation, startup behavior, appearance, recent-game visibility, notifications, language and controller effects. Automatic appearance recognizes supported controller editions or rotates through the seasons. Manually choose Winter, Spring, Summer, Autumn, an edition theme, or Off.

The **Recent games** switch hides the shelf on Home and skips its cover loading. The dashboard and dock editor can be resized or maximized.

### Controller selection and feel

Select a verified physical controller from the top-bar badge. While a Tray bridge runs, choosing another controller transfers the current session to that device and preserves the game and profile. Selecting one controller from an active dual bridge switches to single mode.

Hardware settings are stored independently for APEX 4, APEX 5 and APEX 6 Pro.

| Setting | Range / behavior |
|---|---|
| Trigger strength | 0–100% on APEX 4/5 |
| Trigger vibration limit | 0–200% on APEX 6 Pro |
| Grip vibration gain | 0–200% on supported models |
| Audio-haptic threshold | 0–95% on APEX 4/5; fixed at 0 on APEX 6 Pro |
| APEX 4 gyro sensitivity | 25–400%, with separate yaw correction |

On APEX 6 Pro, the trigger setting limits vibration peaks. With a 50% limit, a 40% effect remains at 40% and a 90% effect is capped at 50%. Above 100%, signal gain and the peak limit increase together. The per-game limit overrides the model's global limit. Trigger and grip strength can be adjusted during a running Tray session.

> [!WARNING]
> APEX 6 Pro vibration settings above 100% and the 2 kHz haptic mode increase motor activity. Long-term hardware durability at high output is not validated. The Tray asks for confirmation before exceeding the standard grip range.

### 2 kHz haptics on the APEX 6 Pro

The integrated backend can deliver native 2,000-sample-per-second haptic waveforms to APEX 6 Pro voice-coil actuators. This preserves fine texture and high-frequency feedback from native DualSense games. The mode is enabled by default and can be turned off in controller preferences.

### Disconnection recovery

The Tray preserves the game, profile and slot when a controller disconnects. Reconnect or wake it, then use **Resume bridge** if prompted. If the game cannot reacquire the virtual DualSense, restart it manually.

A recovery watchdog restores original controller visibility and releases parked trigger effects after a failed engine session. Open the dashboard for the failure reason and retry actions. The Tray also pauses bridge activation and controller helpers while Flydigi Space Station is updating firmware.

## Trigger Effect Studio (APEX 6 Pro)

Open the **Trigger Effect Editor** to record trigger commands from a game and customize their playback. The editor supports recorded effects and manual configuration.

<img width="960" alt="Trigger editor with adjustable travel ranges, custom vibration rhythm, and game profiles" src="docs/screenshots/trigger-editor.png" />

*Tune trigger travel ranges, strength and frequency, draw custom vibration rhythms, and save or transfer game profiles.*

- Record an action in a game, stop recording and select the captured trigger effect.
- Drag vibration sections or effect presets onto the travel timeline. Adjust start and end, strength, frequency, effect shape and weapon firing rate where applicable.
- Use twelve weapon presets and additional resistance, pulsation, bow and click modes. Select a card for preview, or add it to the timeline.
- Draw a custom 2–16-step rhythm for each vibration zone, with separate strength and frequency, step duration, pauses, repeats and smoothing.
- Create reusable personal presets from a selected effect or a complete trigger. Use **My presets** to apply, preview, rename, edit or delete them.
- Enable **Press only** on an effect to prevent playback on the return stroke.
- Enable **Global** to match a full recorded trigger command across games. A matching game-specific profile takes priority.
- Export/import game profiles in INI format, including choosing a new executable as the destination or importing all games.
- Preview on the recorded trigger or both triggers. Save the profile and restart the bridge to apply edits in game.

<img width="715" alt="Trigger presets library with weapon effects, resistance, vibration and bow tension" src="docs/screenshots/trigger-presets.png" />

*Choose built-in weapon or resistance effects, adjust their strength and timing, preview them on the controller, or create reusable personal presets.*

The preview stops an active bridge. Existing profiles retain their original strength interpretation until the strength is edited, and the per-game trigger limit also applies to previews. The personal library is stored in `trigger_presets.json` under the application's local data folder.

## RGB lighting

APEX 5 and APEX 6 Pro support syncing the virtual DualSense lightbar color to the controller. Enable RGB sync and set brightness in the RGB lighting settings. A global default and per-game fallback color can be configured independently.

A non-black color sent by a game takes priority when synchronization is enabled. Missing or black feedback uses the configured fallback when enabled. Disabling sync lets a per-game color remain static. The idle RGB helper can apply colors outside a bridge and restore Space Station lighting when disabled or when a game ends.

When the game alternates between two distinct non-black colors within two seconds, the bridge activates a controller gradient that fades through black. APEX 5 uses eight animated frames, and APEX 6 Pro uses a firmware palette. A third color, black feedback, or a pause in transitions ends the gradient. This avoids continuous RGB writes during effects such as police lights.

The bridge saves and restores original lighting, and the APEX 6 Pro recovery file protects against interrupted sessions. Diagnostic lightbar tests return to the active fallback or original profile afterward.

## Audio routing

<img width="539" alt="Audio routing settings with playback device, gain and microphone selection" src="docs/screenshots/audio-routing.png" />

*Route DualSense speaker audio to a Windows output device, adjust volume gain, and select a microphone for the virtual controller.*

The Tray can route the virtual DualSense speaker to a selected Windows playback device using WASAPI loopback, with gain from 0 to 200%. Games must use the virtual DualSense speaker endpoint for this route to carry sound.

Microphone routing forwards a selected recording device to the virtual DualSense microphone and requires the integrated libVIIPER backend. The recording device is opened when an application captures from the virtual microphone.

Select devices in **Audio routing**, refresh the endpoint list when needed, and restart the bridge to apply changes. A disconnected selected endpoint is awaited. 1.2.8 improves APEX 5 speaker pacing and recognizes reused virtual audio endpoints after a bridge restart.

## Charging dock presets (Flydigi Charging Dock 2 Pro)

Create and manage custom LED animations for the triangular charging-dock matrix. Assign a preset to APEX onboard profile slots, duplicate or unassign presets, and synchronize the dock with the active controller profile.

<img width="960" alt="Charging dock preset editor with LED matrix, drawing tools, gradients, and animation timeline" src="docs/screenshots/charging-dock-presets.png" />

*Draw custom LED patterns, blend colors with gradients, create frame-by-frame animations, and assign presets to controller profiles.*

The editor provides brush, line, rectangle, ellipse, fill/move, color replacement, a pipette, frame duplication, blank frames, mirroring, reordering and undo/redo. Build a gradient from two to four colors, choose the order and angle, then apply it to selected LEDs, lit LEDs or an empty matrix.

Import GIF, PNG, JPG or BMP files and preview the result on the actual matrix layout. Use up to 48 animation frames, choose Classic, Matrix or Monochrome sampling, adjust the shadow threshold, move and zoom the source image, then accept the replacement. Save and close the editor to apply changes to the dock.

## Dual-bridge mode (experimental)

Enable **Dual bridge** in Settings or use its Home tile to bridge two supported APEX controllers into two virtual DualSense devices. APEX 5 + APEX 5, APEX 6 Pro + APEX 6 Pro and mixed APEX 5/6 Pro configurations are supported.

With one controller connected, the mode can wait for the other controller or operate as a single bridge according to the selected session mode. More than two candidates require selecting a single controller or disconnecting the extra devices.

- Each physical controller has an independent virtual identity and input stream.
- RGB sync and controller-specific calibration remain available.
- Audio routing, dock synchronization, onboard profile switching and trigger logging are unavailable in simultaneous dual mode.
- Some games expose feedback to only one controller. The game determines the outgoing feedback streams.

The dual mode is experimental. Use the controller picker to select one controller and return to single mode when needed.

## Touchpad shortcuts

The bridge translates title-specific controller combinations into DualSense touchpad actions.

| Game | Controller action | Touchpad output |
|---|---|---|
| Marvel's Spider-Man 2 | Hold View / hold D-pad Up | FNSM swipe / camera gesture |
| Marvel's Spider-Man: Miles Morales | Hold View | Swipe left |
| Ghost of Tsushima | Hold D-pad Right + flick right stick | Directional Guiding Wind swipe |
| Warframe | Hold RB + press A/B/X/Y | Directional ability swipes |
| Death Stranding 2 | View / LB + Menu | Right or left touchpad click |
| Alan Wake 2 | Press or hold View | Mind Place / Map |
| Other supported games | Press View | Standard touchpad click |

Rear buttons M1–M4 can be assigned to standard controller buttons or keyboard/mouse actions in Flydigi Space Station. They are not independent standard DualSense inputs. See [rear-button troubleshooting](TROUBLESHOOTING.md#rear-buttons-m1m4-do-nothing-in-an-emulator-or-pc-port).

### Touchpad from the sticks (APEX 5 / 6 / 6 Pro)

Choose **Center**, **Sides** or **Off** in Touchpad settings. Select one or more activation buttons and choose **Hold** or **Press (toggle)** activation.

<img width="538" alt="Stick touchpad settings with Center mode, toggle activation, and selectable buttons" src="docs/screenshots/touchpad-settings.png" />

*Configure how the sticks emulate the DualSense touchpad and choose which controller buttons activate touch gestures and clicks.*

- In Center mode, each stick drives an independent touch contact from the center. Move both outward to zoom in or toward each other to zoom out. Diagonal pinches and rotation are supported.
- Rotate clockwise with the left stick up and right stick down, or counterclockwise with the opposite positions. Movement is smoothed and centered.
- Sides mode uses separate left and right touchpad regions.
- Press L3 or R3 while the touchpad is active to click it. Stick input is consumed as touchpad input until deactivation.

On APEX 5, TURBO is transmitted as a short pulse, so press it and move a stick immediately. Existing activation settings are stored separately per controller model. The feature is unavailable on APEX 4.

## Diagnostics & CLI

Select **Gamepad test** from Home or Settings to inspect live trigger, vibration, RGB, motion, latency, mapping and sound diagnostics. Most test tabs work through the virtual DualSense while a bridge is running. Standalone latency measurements require stopping the bridge.

These commands are available from the portable directory.

```powershell
.\ApexSenseBridge.exe list
.\ApexSenseBridge.exe diagnose --all-hid --json
.\ApexSenseBridge.exe identify
.\ApexSenseBridge.exe input-status --seconds 5
.\ApexSenseBridge.exe audio-devices --json
.\ApexSenseBridge.exe test-trigger --side both
.\ApexSenseBridge.exe test-rumble --left 128 --right 128
.\ApexSenseBridge.exe restore-controller-visibility
```

The main executable also opens the Tray when launched without a command. Dedicated background helpers in 1.2.8 are `ApexSenseBridgeRGB.exe`, `ApexSenseBridgeDock.exe` and `ApexSenseBridgeRecovery.exe`. The control panel and updater are included in the portable distribution as well.

## Security, signing & crash recovery

HidHide isolation is restored at the end of a bridge session. The recovery watchdog and RunOnce mechanism protect original visibility after crashes. Use the control panel or the restore-controller-visibility command if manual recovery is required.

The current stable release is a portable ZIP. Check its published SHA-256 before extraction. The automatic updater verifies the downloaded archive before replacing files.

### Code signing policy

The fork's SignPath installer workflow requires a configured signing project and certificate. The 1.2.8 portable release is distributed without a project Authenticode signature. The bundled USBip and HidHide installers are upstream packages with pinned hashes. The patched VIIPER source reference and license are included.

The source contains [SignPath artifact configurations](signpath/) and a [release workflow](.github/workflows/release.yml) for signed packaging when configuration and approval are available.

### Privacy policy

ApexSenseBridge Extended operates on the local PC. Controller communications and the virtual USB connection use local interfaces.

| Activity | Data and destination |
|---|---|
| Update checks | GitHub Releases on the fork; no installation ID or controller input |
| Catalogue refresh | Public `supported_games.json` from GitHub or jsDelivr |
| Game covers | Public image URLs from the catalogue, when displayed |
| Firmware update checks | Flydigi firmware service when requested by the user |
| Update downloads | Release files from GitHub with SHA-256 verification |
| Bug reports | The application prepares a GitHub issue draft with optional reviewed logs; the user submits it in the browser |

The fork does not send anonymous version statistics to the upstream reporting relay. Settings, learned associations, custom effects and logs remain in `%LOCALAPPDATA%\ApexSenseBridge` unless you choose to share them.

## Reporting a problem

Use **Settings > Send a report** or [open an issue](https://github.com/flippo2kk/ApexSenseBridge-Extended/issues). Include the version, controller model, connection type, game/executable, Space Station state, Steam Input setting and relevant logs.

The logs are stored in `%LOCALAPPDATA%\ApexSenseBridge\logs`, including `tray_bridge.log` and `tray_detection.log`. See [Troubleshooting](TROUBLESHOOTING.md#9-what-to-attach-to-a-bug-report) for the diagnostic checklist.

## Building from source

### Build requirements

- Windows 10/11 x64, Visual Studio 2022 or 2026 Build Tools with Desktop C++ and Windows SDK
- CMake, MSBuild and .NET Framework 4.6.2 targeting tools
- Go 1.27.2 for VIIPER and the pinned LLVM-MinGW toolchain for libVIIPER
- Inno Setup 6 for the optional installer packaging path

```powershell
.\scripts\build-windows.ps1
.\scripts\build-viiper-windows.ps1
.\scripts\build-libviiper-windows.ps1
.\scripts\build-tray-app.ps1
.\scripts\build-updater.ps1
ctest --test-dir .\build-win -C Release --output-on-failure
.\scripts\verify-version-consistency.ps1 -ExpectedVersion v1.2.8
.\scripts\build-portable.ps1 -SkipBuild
```

The local runnable binaries are in `build-win\Release`. The portable package is written to `dist\ApexSenseBridge-Portable.zip`. Build the Playnite extension or installer separately when needed. See [Release checklist](RELEASE_CHECKLIST.md).

## License & third-party notices

ApexSenseBridge Extended is maintained by [flippo2kk](https://github.com/flippo2kk), based on [ApexSenseBridge by ReynArts](https://github.com/ReynArts/ApexSenseBridge). The project is distributed under the [MIT License](LICENSE).

The patched VIIPER backend, usbip-win2 and HidHide retain their own licenses. See [Third-party notices](THIRD_PARTY_NOTICES.md) and [controller image sources](assets/controller-images.sources.md).
