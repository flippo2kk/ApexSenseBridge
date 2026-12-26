# ApexSenseBridge Extended 1.2.7

**Your Flydigi APEX. Native DualSense features. On Windows.**

ApexSenseBridge Extended brings native PlayStation 5 DualSense input and feedback to
Flydigi **APEX 4, APEX 5 and APEX 6 Pro** controllers through a virtual DualSense.
APEX 4/5 translate adaptive triggers into FORCEADAPT resistance and audio haptics
into grip vibration. APEX 6 Pro uses its four voice-coil actuators for native
haptic audio and translated trigger feedback.

**ApexSenseBridge Extended 1.2.7** is a release of this fork by
[flippo2kk](https://github.com/flippo2kk/ApexSenseBridge-Extended), built on the upstream
ApexSenseBridge 1.2.0 by ReynArts. It brings a redesigned Trigger Effect Studio
and charging-dock editor, personal and global trigger presets, independently
editable vibration rhythms, a game-specific trigger peak limit and automatic
two-color game RGB gradients on APEX 6 Pro.
It builds on the fork features from earlier releases: automatic controller-model handoff in
a forced manual bridge, two independent centre touchpad contacts, the charging-dock
move-all tool and animation-safe editor sync, **automatic portable updates**, app-themed
update and bridge-error dialogs, optional update checks at startup, Windows autostart
and a **Start bridge** startup option, dual bridge, **APEX 5 / APEX 6 touchpad on the
sticks**, multi-select activation buttons, touchpad clicks and conflict-free stick
input, DualSense audio routing, Trigger Effect Editor, charging-dock presets and
in-bridge gamepad diagnostics. The familiar PlayStation-blue theme is unchanged;
only the word **Extended** in the app header gets a brighter PlayStation-blue
gradient. Updates are checked against this fork's GitHub releases. See
[What's new in 1.2.7](#whats-new-in-127), [What's new in 1.2.6](#whats-new-in-126), [What's new in 1.2.5](#whats-new-in-125), [What's new in 1.2.4](#whats-new-in-124), [What's new in 1.2.3](#whats-new-in-123), [What's new in 1.2.2](#whats-new-in-122),
[What's new in 1.2.1](#whats-new-in-121) and [What's new in ApexSenseBridge Extended 1.2.0](#whats-new-in-apexsensebridge-extended-120).

**1.2.0 accepts the new APEX 6 Pro editions** (DeviceType `0x99`, such as the
Zenless Zone Zero edition), **lets the APEX 6 Pro vibrate up to 200 %** behind a
warning, **lowers the input latency**, fixes several APEX 6 Pro problems, and
adds a privacy policy to the installer. See [What's new in 1.2.0](#whats-new-in-120).

**1.1.0 was a major update**, even though the version number only moved from
1.0 to 1.1. **Trigger effects have been reworked on the APEX 6 Pro and the
APEX 5**: each DualSense effect now follows what it means (weapon breaks, Bow,
progressive resistance, vibration, Machine, Galloping) instead of a flat
translation. The APEX 4 triggers are unchanged. The APEX 6 Pro also gains its motion sensors, real battery level,
onboard profile slots and a trigger-effect translation tuned by meaning. You can
now choose between several connected controllers. On APEX 4 and APEX 5 the
virtual DualSense is kept alive across a controller power cycle, and the automatic
activation is far more robust. See [What's new in 1.1.0](#whats-new-in-110).

**The flagship feature of 1.1.0 is 2 kHz haptics on the APEX 6 Pro**, on by
default: the controller's voice coils now receive the full 2000 samples per
second they can play, so DualSense haptic effects keep their 500 to 1000 Hz
content instead of being folded down. See
[2 kHz haptics](#2-khz-haptics-on-the-apex-6-pro).

> [!WARNING]
> **The 2 kHz mode is new and has not been tested over the long term.** The
> stability of the controller hardware under long sessions at this rate is not
> validated. You can turn it off at any time (see
> [how](#2-khz-haptics-on-the-apex-6-pro)).

[Download ApexSenseBridge Extended 1.2.7](https://github.com/flippo2kk/ApexSenseBridge-Extended/releases/latest) ·
[Troubleshooting](TROUBLESHOOTING.md) · [Changelog](CHANGELOG.md) ·
[Roadmap](ROADMAP.md)

[![License](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
[![Platform](https://img.shields.io/badge/platform-Windows%2010%20%7C%2011%20x64-lightgrey.svg)](#requirements)
[![Release](https://img.shields.io/github/v/release/flippo2kk/ApexSenseBridge-Extended?color=brightgreen)](https://github.com/flippo2kk/ApexSenseBridge-Extended/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/flippo2kk/ApexSenseBridge-Extended/total?label=downloads&color=blue)](https://github.com/flippo2kk/ApexSenseBridge-Extended/releases)
[![Authenticode](https://img.shields.io/badge/code%20signing-Authenticode-blueviolet.svg)](#security-signing--crash-recovery)

<img width="760" alt="ApexSenseBridge Extended main window" src="docs/screenshots/main-menu-extended.png" />

---

## Contents

- [What's new in 1.2.7](#whats-new-in-127)
- [What's new in 1.2.6](#whats-new-in-126)
- [What's new in 1.2.5](#whats-new-in-125)
- [What's new in 1.2.4](#whats-new-in-124)
- [What's new in 1.2.3](#whats-new-in-123)
- [What's new in 1.2.2](#whats-new-in-122)
- [What's new in 1.2.1](#whats-new-in-121)
- [What's new in ApexSenseBridge Extended 1.2.0](#whats-new-in-apexsensebridge-extended-120)
- [What's new in 1.2.0](#whats-new-in-120)
- [What's new in 1.1.0](#whats-new-in-110)
- [2 kHz haptics (APEX 6 Pro)](#2-khz-haptics-on-the-apex-6-pro)
- [Stable 1.0.0 highlights](#stable-100-highlights)
- [Supported controllers](#supported-controllers)
- [Game compatibility](#game-compatibility)
- [How it works](#how-it-works)
- [Installation and first session](#installation--getting-started)
- [Standalone and Playnite usage](#usage-modes)
- [App settings and disconnection recovery](#app-settings--recovery)
- [Dual-bridge mode (experimental)](#dual-bridge-mode-experimental)
- [Touchpad shortcuts](#touchpad-shortcuts)
- [Touchpad from the sticks (APEX 5 / 6 / 6 Pro)](#touchpad-from-the-sticks-apex-5--6--6-pro)
- [Security and recovery](#security-signing--crash-recovery)
- [Code signing policy](#code-signing-policy)
- [Privacy policy](#privacy-policy)
- [Diagnostics](#diagnostics--cli)
- [Reporting a problem](#reporting-a-problem)
- [Building from source](#building-from-source)
- [License and notices](#license--third-party-notices)

---

## What's New in 1.2.7

- Redesigned Trigger Effect Studio with personal presets, editable travel ranges,
  per-zone rhythm and frequency, global matching and press-only effects.
- Transfer trigger profiles between games by executable name or EXE selection.
- Redesigned charging-dock editor with gradient and frame tools, plus a live
  image/GIF import preview with positioning, zoom and sampling filters.
- Automatic two-color game RGB gradients and a peak-based trigger vibration
  limit on APEX 6 Pro, including per-game tuning and preview.
- Improved trigger profile matching, effect timing and compatibility with
  existing presets.

See [the full 1.2.7 release notes](RELEASE_NOTES_1.2.7.md).

## What's New in 1.2.6

**1.2.6** fixes Trigger Effect Studio: after opening and closing
the «Пресеты» window, vibration sections can again be dragged, resized, clicked and
deleted on the timeline. The preset drag cleanup used to set the timeline Canvas
background to `null`, while all timeline children are `IsHitTestVisible=false`, so
the Canvas stopped receiving mouse input. The transparent hit surface is now
restored on every popup close path (✕, Esc, toggle, implicit close) and before
timeline mouse handling.

It also adds **gamepad firmware updates without exiting the Tray**: when Flydigi’s
desktop Space Station launches `FirmwareConsole.exe`, the Tray automatically stops
the bridge, the idle-RGB/dock helpers and controller polling, suppresses automatic
bridge starts and the manual-stop reconnect, and stays running in the notification
area. A firmware update can restart `FirmwareConsole.exe` once per chip, possibly
with gaps between stages, so the pause is **not** dropped when the first process
exits: once a flasher was seen with the desktop Space Station app open, the hold
lasts while that app stays open (covering arbitrary gaps, prompts and relaunches),
then 10 seconds after the app closes; a headless flasher gets a 60-second restart
grace. Afterwards helpers and detection resume automatically and a running game is
checked again. For the web/PWA Space Station (WebHID flashing inside the browser)
or other tools, the tray menu has a manual **«Пауза для прошивки геймпада»** toggle
that uses the same safe pause and is unticked after flashing — the Tray still does
not need to be closed. Simply keeping a Space Station window open in the background
does not pause anything.

It also adds a **Firmware update…** entry to the Tray menu, a button in
Settings → Controller diagnostics, and a compact pill in the top-right corner
of the main window header (between the controller badge and the clock) that
shows the installed main firmware version — for example **7.0.4.5** for
APEX 5 or **9.0.8.6** for APEX 6 Pro — and opens the same update check when
clicked. The version is read from the controller (no cloud request) when the
dashboard opens, the controller connects or its status changes, throttled to at
most once per 15 seconds; there is no 15-second timer and no background cloud
request — the Flydigi update check runs only when the pill is clicked. It shows
«—» while no APEX 5 / APEX 6 Pro or version is available.

Next to the version pill is a clickable **battery pill** (battery icon + charge,
for example `100%`; green/amber/red fill, blue while charging, plus a white
lightning-bolt charging icon with a thin **0.625 px black outline inside the
battery icon** whenever the controller reports charging; the tooltip shows
charging/full state). Battery and charging state are read locally from the
controller **only while the main window is active**: when the window gains
focus, when an APEX 5 or APEX 6 Pro is connected while the window is active,
every 15 minutes while the window stays active, and when the battery pill is
clicked. The 15-minute timer is stopped on deactivation, so there are no battery
reads in the background, when minimized or when the window is not focused. It
shows «—» if no supported controller or no battery reading is available.

The update check reads the main firmware through the new
`firmware-info --json` engine command — APEX 5 GetInfo bytes 16..17
(0x7045 → **7.0.4.5**), APEX 6 Pro multi-chip report (0x9086 → **9.0.8.6**) —
and asks Flydigi’s own `/pc/Update/firmware` service for the available version:
`device_code=k5` for APEX 5 (current latest is 7.0.4.5) or `k6` for APEX 6 Pro
(current latest 9.0.8.6), with the same `main_chip` comparison Space Station’s
Firmware page uses. If an update exists, the dialog shows the current → latest
versions and Flydigi’s release notes, and offers **Close ASB and open Space
Station** or **Close ASB and open in browser**. ApexSenseBridge is then closed
completely — bridge, idle-RGB and dock helpers, controller detection, Tray icon
and hidden engine children — before Space Station / the Space Station website is
launched. If the bridge is running, the dialog asks to turn it off first.
Supported controllers for this check: **Flydigi APEX 5 and APEX 6 Pro**; the
firmware upgrade itself is still performed by Flydigi’s utility.

The build includes the full 1.2.5 feature set listed below; see
[`RELEASE_NOTES_1.2.6.md`](RELEASE_NOTES_1.2.6.md).

## What's New in 1.2.5

**1.2.5** is an unreleased main-branch update; the latest public GitHub release
remains 1.2.4. Full notes are in [`RELEASE_NOTES_1.2.5.md`](RELEASE_NOTES_1.2.5.md).

- **Edit settings directly from Learned executables.** Clicking a learned file
  opens the same detail panel as in Certified games: its linked game's APEX
  profile, per-game trigger strength / vibration strength / haptic threshold,
  exclusion, manual-fix and executable-association settings. The settings
  belong to the linked certified game, so they also appear and change in the
  **Certified games** tab. The learned file list keeps its search, bulk
  selection, export and delete actions.
- **Add your own game.** The new **Добавить свою игру** (`Add your own game`)
  button in Learned executables (and in Certified games) opens a dialog for a
  game title and its `.exe`. The game appears in Certified games with a
  **Своя игра** (`Custom game`) badge, is detected by its exact executable path
  and gets the same per-game settings panel. Custom games are listed **first**
  in Certified games, and the new **Мои игры** (`My games`) filter shows only
  them. As soon as the game is added, its executable also appears in
  **Изученные файлы** (`Learned executables`) as a manually added entry.
  Custom games can be removed with **Удалить свою игру**.
- **Default RGB and per-game RGB lighting.** Under
  **Settings → RGB sync** there is now an **RGB по умолчанию** toggle and a
  color picker: the lightbar stays lit in that color when a game sends no
  lightbar color or sends black (black always falls back to the default while
  it is enabled). Each game's detail panel has a **Свой
  цвет RGB для этой игры** toggle and color picker; a per-game color is the
  fallback for that game: it overrides the default there, while non-black game
  RGB feedback still drives the lightbar (black or missing feedback returns to
  the per-game color). Both colors use the Lightbar brightness slider and
  work in a bridge session and outside it (a background helper applies them to
  the physical APEX 5 / APEX 6 Pro while no bridge is running). The idle helper
  does not blink on the periodic controller identity probes and re-applies a
  static color if another app (Flydigi Space Station) changes the lighting.
  A live policy snapshot also drives a running bridge: a per-game color is
  applied when its game starts even if the manual bridge was already running,
  and color changes apply without restarting the bridge. When the game exits
  or no override remains, the bridge restores the original Space Station
  lighting (Gradient, Streaming, Breathing, etc.) instead of keeping the last
  game color. With **RGB по умолчанию** off, that Space Station mode is the
  baseline outside a per-game color. The APEX 6 Pro stored-write budget was
  raised from 300 to 20,000 per session so dynamic game effects (for example
  police red/blue lights) keep following the game; the old cap froze the last
  color after about ten minutes. The Lightbar brightness slider applies to the
  default RGB, the color selected for a game and game feedback, and changes
  take effect immediately, including in a running bridge. The default color can
  be turned off.
- **Learned files Delete button.** Ticking learned-file checkboxes now enables
  **Удалить** immediately (previously the button could stay disabled after the
  row-click/detail change).

## What's New in 1.2.4

**1.2.4** is the latest public feature release. Full notes are in
[`RELEASE_NOTES_1.2.4.md`](RELEASE_NOTES_1.2.4.md).

- **Controller model change during a forced manual bridge.** If the running
  controller is replaced by another supported APEX model (for example Apex 6 Pro
  → Apex 5), the engine ends the stale session cleanly and the Tray automatically
  starts a fresh manual bridge for the new model instead of waiting ten minutes
  for the old one. Same-model reconnect behaviour and ordinary error recovery are
  unchanged.
- **Two sticks at once in the centre touchpad mode.** **По центру** (default) now
  drives **touch 1** from the left stick and **touch 2** from the right stick:
  both contacts start at the centre, can travel over the whole pad and work
  simultaneously. L3/R3 anchor their own contact; **По сторонам** and per-model
  APEX 5 / APEX 6 settings are unchanged.
- **Move all pixels of a frame in the charging-dock editor.** The new
  **Сдвинуть всё** (`Move all`) tool drags every lit pixel of the current frame
  together in one snapped, clamped block — for example to move a digit 1 up.
  One undo step, no effect on other frames, and the separate GIF Move mode is
  untouched.
- **Dock animation no longer flickers after the preset editor.** While the
  preset editor is open the in-bridge dock sync pauses (just like the helper).
  A successful **Показать на доке** preview leaves a content-checked receipt;
  if the active profile still maps to that unchanged previewed preset when the
  editor closes, the sync skips the redundant re-upload so the animation keeps
  looping instead of restarting. Any other preview or changed preset restores
  the active preset as before.

## What's New in 1.2.3

**1.2.3** is a feature release centered on updates, startup options and the
dual-bridge / controller-reconnect experience. Full notes, hashes and test
details are in [`RELEASE_NOTES_1.2.3.md`](RELEASE_NOTES_1.2.3.md).

- **Automatic portable updates with progress.** When you accept an update, a
  temporary helper copy of the Tray downloads `ApexSenseBridge-Portable.zip`,
  verifies its SHA-256 against the release's `SHA256SUMS.txt`, validates and
  extracts the archive, backs up replaced files, applies them with a dark
  progress window in the app style and restarts the Tray. A checksum mismatch or
  copy error cancels the update (with rollback); signed Update.zip / setup assets,
  if a future release provides them, still take priority.
- **App-themed update and error dialogs.** All update-check message boxes —
  error, up-to-date, update available (Update now / Later), active session,
  cancellation, download/install failures — use the dark `UpdateDialogWindow`
  with the application logo. Manual bridge, prepared-launch and recovery errors
  use the same themed dialog and are localized.
- **Startup update check, autostart and Start bridge.** Settings → System adds
  **Check for updates at startup** (on by default), **Start with Windows**
  (per-user HKCU Run entry) and, below it, **Start bridge**: when the Tray starts
  (including at Windows sign-in) it enables Force continuous activation and
  starts the bridge. The Start bridge option defaults off.
- **Dual bridge waits for the second controller.** With Dual bridge enabled and
  fewer than two controllers connected, the dashboard shows a yellow **Waiting
  for a 2nd controller** status and does not start a one-controller bridge or
  hide the physical gamepad; the bridge starts automatically when the second
  controller appears. Turning Dual bridge off preserves a forced activation that
  was already enabled, while an activation that Dual bridge enabled implicitly is
  turned back off. Disabling forced activation during startup now cancels the
  start cleanly, and a stale manual session behind switched-off toggles can be
  stopped from the Force tile.
- **Localized error and status text.** Engine errors (APEX identity, missing
  controller, several controllers, enumeration, reattach/isolation and recovery
  failures) are translated. Normal start/stop reasons are no longer shown as red
  errors; red text is reserved for real failures. Status colours now match the
  state: green = ready, yellow = waiting, blue = starting/stopping.
- **Controller reconnect fix.** Login-time `RunOnce restore-controller-visibility`
  no longer clears the recovery marker of a live bridge that started via Start
  bridge; reconnecting the gamepad during an active session no longer fails with
  "controller recovery marker no longer belongs to this session".
- **Hover-only descriptions.** The Dock profile, Gain and Recording device
  descriptions moved from visible card text to tooltips.

---

## What's New in 1.2.2

**1.2.2** fixes the **«Не удалось проверить обновления в данный момент.
Проверьте подключение к Интернету»** error that could appear in 1.2.0 and 1.2.1.

- **Cause:** GitHub's unauthenticated API allows only 60 requests per hour per IP
  address. When that quota was exhausted, GitHub returned HTTP 403 and the Tray
  treated it as a missing internet connection. This was confirmed during the
  report: the API reported `remaining=0`.
- **Fix:** the update checker still tries the GitHub API first. If it fails,
  times out or is rate-limited, it reads GitHub's public **`releases/latest`**
  redirect (to get the latest stable tag) and **`releases/expanded_assets/<tag>`**
  (to find release assets). These pages have no 60-requests-per-hour quota. The
  update prompt works again and its “Yes” button opens the release page.
- The fallback also detects `ApexSenseBridge-Update.zip` / `ApexSenseBridge-Setup.exe`
  if a future release provides them; this fork still ships a portable ZIP, so the
  update goes through the release page.
- **1.2.0 and 1.2.1 do not contain the fallback:** during an exhausted quota they
  still show that error. It clears when the hourly GitHub limit resets; or update
  to 1.2.2 manually from the release page.
- All changes from 1.2.1 remain: working “Apply to both triggers”, the Trigger
  Effect Editor rename, БЕТА/«Два моста», moved stick-touchpad block, wrapped
  tooltips, redesigned charging-dock editor and the GitHub bug-report check.

---

## What's New in 1.2.1

**1.2.1** is a maintenance release on top of 1.2.0. It focuses on trigger-effect
previews, clearer settings and a redesigned charging-dock editor.

- **“Apply to both triggers” now works in the live preview.** With the checkbox
  off, «Воспроизвести на контроллере» plays only on the recorded/edited trigger
  side (L or R); with it on, it plays on both. The header badge shows the active
  side (`APEX 6 Pro · L`, `· R` or `· L + R`). The 9.0.7.6+ single-trigger
  behaviour is respected: the other trigger is parked while a one-trigger effect
  plays; both signals are blended only when both triggers are pressed together.
- **Trigger Effect Editor.** «Студия эффекта триггера» is now called
  **«Редактор эффектов триггера»** everywhere (button, window title, navigation,
  English UI).
- **Settings.** The **«Эксперимент»** section is now **«БЕТА»**, and
  **«Два моста (эксперимент)»** is now simply **«Два моста»**. Hints follow the
  new name.
- **Stick touchpad moved to Controller feel.** **«Тачпад стиками (APEX 5 / 6)»**
  now lives in **Параметры → Отдача геймпада**. Its inline explanations were
  removed; hover the row or the activation buttons to see the description.
- **Wrapped hover descriptions.** Tooltips now wrap onto several lines in a
  compact dark card instead of stretching into one long strip.
- **Charging-dock preset editor redesigned** in the visual language of the main
  menu: PlayStation-blue halo, rounded cards, pill buttons and a cleaner palette.
  All controls and presets are unchanged.
- **Bug reports** open a GitHub issue draft in
  `flippo2kk/ApexSenseBridge-Extended` with the report text, diagnostics,
  screenshots/logs attached by the dialog; the upstream project is not contacted.

---

## What's New in ApexSenseBridge Extended 1.2.0

This is the first full, non-preview release of the fork. It includes everything
from the `v1.2.0-9`–`v1.2.0-11` preview builds and adds the changes below.

### Touchpad from the sticks (APEX 5 / 6 / 6 Pro)

**APEX 5, APEX 6 and APEX 6 Pro** expose these expansion buttons in their raw
operator report. **APEX 4 has no such stream:** its stick-touchpad block is
hidden and inactive. Settings are stored separately for APEX 5 and APEX 6 and
follow the connected model. On APEX 5 the firmware reports **TURBO** as a
one-frame pulse: press it and immediately move a stick; the press is latched for
1.5 s and stays active while the stick is deflected.

- **Hold a selected expansion button and move a stick.** The raw APEX 5 and APEX 6 operator
  reports carry **LM, RM, M1–M4, FN** (quick profile switch) and **TURBO**, which
  the ordinary mapped HID collection does not expose separately.
- **Two-finger pinch on the GTA 6 map (zoom in and zoom out).**
  *Outward strokes / zoom in:* a contact starts at its anchor when its stick
  leaves the deadzone and follows the stick outward. As soon as the stick begins
  returning toward the centre — its magnitude drops by 3% of full travel from the
  peak reached during this stroke — that finger is treated as lifted immediately:
  the inward motion does **not** drag the contact back across the pad. The stick
  is then disarmed until it returns to the centre (≤10%); pushing it outward
  again without centring does nothing, and a new outward stroke can start a fresh
  touch only after the stick has been centred. The two sticks are independent, so
  pushing both sticks out from the centre (left stick left, right stick right)
  spreads the two touches from the centre to the edges. Small sensor jitter below
  3% does not lift the finger. Holding a button alone does not touch the pad.
  *Inward pinch / zoom out — at any angle:* when **both sticks are pushed toward
  each other** — left stick pointing right, right stick pointing left (both with
  an inward horizontal component of at least 5% and beyond the 18% engage
  deadzone) — each contact starts on the **outer boundary of the pad opposite
  its own stick tilt** and travels straight **toward the centre at that same
  angle** as the sticks converge. At full inward deflection both contacts meet at
  the centre (960, 540). Pure horizontal: touch 1 starts at the left edge
  (80, 540), touch 2 at the right edge (1840, 540). Angled examples: both sticks
  tilted up-and-inward → both contacts start on the bottom edge (Y = 920), left
  and right of centre, and converge upward; both tilted down-and-inward → they
  start on the top edge (Y = 160) and converge downward; left stick up-right with
  right stick down-left → touch 1 starts at the bottom-left area (580, 920),
  touch 2 at the top-right area (1340, 160), and both travel diagonally inward.
  The boundary point is the intersection of the ray opposite the stick tilt with
  the centre-mode travel rectangle (X 80–1840, Y 160–920), so any diagonal or
  steep angle is supported. Outward spread works at any angle too: the contacts
  start at the centre and spread in the sticks' own directions (zoom in).
  *Centered zoom (no sideways map drift):* in both zoom gestures the two X
  coordinates are mirrored around X = 960 (one rounded half-distance is applied
  with opposite signs) and the paired contacts share a progress derived from
  both sticks. If one stick is deflected more strongly or at a slightly
  different angle, the contacts still spread/converge symmetrically, so the
  pinch midpoint stays exactly at the pad centre and the game does not pan the
  map left or right. Outward spread starts both contacts together at the centre
  and spreads them with a shared progress; the inward pinch symmetrises both its
  starting boundary anchors and every following position. Rotation contact
  offsets are mirrored too, so the rotation centre is fixed.
  *Clean pinch-out onset:* while both sticks are heading inward but one is still
  inside the engage deadzone, no contact is started; if one stick had already
  begun a normal centre-anchored touch in that gap, it is lifted immediately.
  The two edge-anchored fingers therefore appear together only once both sticks
  engage, so the map does not twitch in briefly before zooming out.
  Moving the sticks back toward neutral lifts both contacts and, like an outward
  stroke, requires the sticks to return to the centre before the next touch can
  start. The paired inward mapping is used in **По центру** mode (default); a
  single stick pointing inward alone still acts as the ordinary centre-anchored
  contact, so other single-stick uses are unchanged. **По сторонам** keeps its
  half-pad anchors.
- **Two-finger rotation of the map (GTA 6).** Tilt both sticks mainly vertically
  in opposite directions: **left stick up + right stick down** places two
  contacts opposite each other on a circle around the centre (X = 660 and 1260,
  Y = 540) and orbits them **clockwise**; **left stick down + right stick up**
  orbits them **counter-clockwise**. The rotation is continuous while the pose
  is held, speeds up smoothly with the weaker vertical deflection (up to
  180°/s at full tilt), and reversing both sticks reverses the spin without
  lifting the fingers. Rotation applies when each stick is predominantly
  vertical (|y| ≥ 2×|x|, vertical ≥ 0.20, both beyond the engage deadzone);
  flatter inward pairs stay pinch-in and the same-side vertical pairs keep the
  ordinary stick mapping. Returning either stick toward neutral or losing the
  opposing vertical pose lifts both contacts and requires the sticks to be
  centred (≤10%) before the next touch. Works in **По центру** mode.
- **Smoother touchpad movement.** The coordinates produced by the stick
  touchpad pass through a time-based exponential low-pass filter (40 ms time
  constant) before reaching the virtual DualSense, so panning, pinch and
  rotation move without raw stick jitter. Touch-down anchors and finger lifts
  are immediate (no lag on activation); rotation additionally smooths its
  angular velocity (70 ms ramp) for gradual spin-up, spin-down and reversal.
- **Choose one or several activation buttons.** **Параметры → Отдача геймпада →
  Тачпад стиками (APEX 5 / 6)** has toggle chips for **LM, RM, M1–M4, FN, TURBO**
  (all selected by default); at least one stays selected while the mode is not
  **Выкл**. Changes apply immediately to the running bridge. CLI:
  `--touchpad-stick-buttons M1,M2,LM,RM,FN,TURBO` or `all` / `none`.
- **Two activation modes — Hold and Press (toggle).** The new **Активация тачпада**
  row in the same settings card switches between:
  **Удержание** (default, legacy): the touchpad is armed only while at least one
  selected button is held down; releasing it lifts the contacts and restores the
  sticks at once.
  **Нажатие**: a fresh press of a selected button arms the touchpad and it stays
  armed after the button is released; press a selected button again to disarm it
  (holding the button does not auto-repeat). While armed, the stick axes and
  L3/R3 stay hidden from the game even though no button is held; disarming
  restores normal sticks immediately. Changes apply live to the running bridge.
  CLI: `--touchpad-stick-activation hold|toggle`.
- **Center or split layout.** **По центру** (default) gives the left stick
  **touch 1** and the right stick **touch 2** as two independent contacts that
  both start at the centre; each can travel across the whole pad, and both sticks
  can be used at the same time. **По сторонам** gives the left stick the left
  half and the right stick the right half as two independent contacts.
  Switching the mode also applies immediately without restarting the bridge.
  CLI: `--touchpad-stick-mode off|center|split`.
- **Press the stick to click the touchpad.** While the touchpad is armed (a
  selected button held in Hold mode, or toggled on in Press mode), **L3 / R3**
  emits the virtual DualSense touchpad click and anchors **touch 1 / touch 2**
  at their starting point (the centre in **По центру**, or the side anchor in
  **По сторонам**); both stick clicks can be held at once. Releasing them removes
  the click. Without an armed touchpad, L3/R3 behave normally.
- **No camera or stick-click conflict.** While the touchpad is armed and the
  mode is not off, the game receives **centred stick axes and no L3/R3** — the
  sticks control only the touchpad. Other buttons are unaffected. In Hold mode
  releasing the button restores normal sticks and L3/R3 at once; in Press mode
  they stay hidden until the touchpad is toggled off with another fresh press.
- **Live diagnostics.** **Тест геймпада** decodes both touch contacts from the
  virtual DualSense report and draws warm/cyan dots over the touchpad artwork,
  with live X/Y coordinates. While pressed, the touchpad artwork itself lights
  up (blue glow); at rest it stays plain. The full-up stick visual overflow that
  made the stick dot jump down was also fixed.
- See [Touchpad from the Sticks (APEX 5 / 6 / 6 Pro)](#touchpad-from-the-sticks-apex-5--6--6-pro)
  for every setting, CLI option and troubleshooting step.

### Extended identity and updates

- **ApexSenseBridge Extended everywhere it is visible:** window titles, tray
  tooltips, notifications, dialogs, installer display name, Playnite extension
  name, widget name, documentation and file metadata. Executable, folder,
  registry and package identifiers stay `ApexSenseBridge` so existing settings,
  drivers and update pipelines keep working.
- **PlayStation-blue theme preserved.** The original blue palette stays across
  the Tray, game list, diagnostics and editors. The new identity is a two-tone
  header wordmark: **ApexSenseBridge** stays white and **Extended** is highlighted
  with a luminous PlayStation-blue gradient.
- **The “Support the author” button is hidden** for now, together with its
  first-run callout and gamepad shortcut.
- **Updates come from this fork.** The Tray, the Playnite extension and
  `scripts\update-app.ps1` check `flippo2kk/ApexSenseBridge-Extended` releases directly;
  the upstream ReynArts update relay is not contacted. The catalogue refresh
  also uses this repository's branch.

### Included from the preview builds

Dual bridge for two controllers (experimental), DualSense speaker and microphone
routing, Trigger Effect Editor for APEX 6 Pro, charging-dock presets and editor,
the fifth **«Выкл»** dock profile, gamepad diagnostics through an active bridge,
the audio test tab, and all fixes from `v1.2.0-9`–`v1.2.0-11`. See
[Changelog](CHANGELOG.md) for the complete history.

---

## What's New in 1.2.0

1.2.0 follows 1.1.0 by six weeks. These are the changes you will notice; the
[changelog](CHANGELOG.md) has the complete list, with measurements and issue links.

### APEX 6 Pro

- **🆕 New editions accepted.** Controllers that report DeviceType `0x99` (the Zenless Zone Zero edition) were refused with "unsupported APEX 6 DeviceType" and never bridged ([#124](https://github.com/ReynArts/ApexSenseBridge/issues/124), [#125](https://github.com/ReynArts/ApexSenseBridge/issues/125), [#126](https://github.com/ReynArts/ApexSenseBridge/issues/126)). They now take the same path as the other APEX 6 Pro, with their own gyroscope axes. Contributed by Cormor ([#113](https://github.com/ReynArts/ApexSenseBridge/pull/113)); **not checked on a real `0x99` controller by the maintainer**. If your edition is still refused, open an issue with the logs.
- **🔊 Vibration up to 200 %.** The vibration slider goes beyond 100 %, behind a Continue / Cancel warning each time you cross 100 %. See [Controller Feel & Per-Model Settings](#controller-feel--per-model-settings).
- **🐞 Fixes.** RGB sync no longer stops the bridge ([#87](https://github.com/ReynArts/ApexSenseBridge/issues/87)); the motors no longer buzz while the bridge is idle; a bow shot's trigger vibration stops even when the game repeats "off" ([#90](https://github.com/ReynArts/ApexSenseBridge/issues/90)); LT and RT work in the Xbox Full Screen Experience; on firmware 9.0.7.6 a one-trigger effect no longer plays on both triggers.

### All controllers

- **⚡ Lower input latency.** The virtual-controller backend is now VIIPER v0.9.0: a new controller state reaches Windows as soon as the bridge sends it, instead of waiting for the next 1 ms tick.
- **🎚️ Change settings during a game.** Trigger strength, vibration strength, grip mute and the touchpad profile apply at once from the Tray sliders. A first version of an [Xbox Game Bar widget](#3-xbox-game-bar-widget-optional) does the same with the controller alone.
- **🔒 Privacy at install time.** The installer shows the [privacy policy](#privacy-policy) and lets you turn off the anonymous version statistics during setup. The README also has a [code signing policy](#code-signing-policy).
- **🖼️ New logo.**

### Good to know when upgrading

- **Releases are still signed with a self-signed certificate** until the SignPath Foundation certificate is issued. Windows does not trust it, so SmartScreen may warn on first launch; verify the download against `SHA256SUMS.txt`.
- **Not in upstream 1.2.0:** DualSense speaker and microphone routing to a Windows audio device, and free-form touchpad input, are planned (see the [roadmap](ROADMAP.md)). This fork adds speaker and microphone routing, the Trigger Effect Editor, the charging-dock presets/editor and an experimental [dual-bridge mode](#dual-bridge-mode-experimental) (fork-only, not part of upstream 1.2.0); see [Audio Routing](#audio-routing), [Trigger Effect Editor](#trigger-effect-editor-apex-6-pro) and [Charging Dock Presets](#charging-dock-presets-flydigi-charging-dock-2-pro).

---

## What's New in 1.1.0

1.1.0 is a major update. These are the changes you will notice; the
[changelog](CHANGELOG.md) has the complete list, with measurements and issue links.

### 🔊 Flagship: 2 kHz haptics on the APEX 6 Pro, on by default

Native game haptics now reach the grip voice coils at the full 2000 samples per second the controller can play, instead of 1000, with a proper low-pass filter in between. Their 500 to 1000 Hz content keeps its pitch instead of folding down into low tones, which brings the APEX 6 Pro noticeably closer to the way a DualSense renders haptic effects. It is on by default and can be turned off. **It has not been tested over the long term, so the stability of the controller hardware under long sessions is not validated.** Details, checks and limits: [2 kHz haptics](#2-khz-haptics-on-the-apex-6-pro).

### Reworked trigger effects (APEX 6 Pro and APEX 5)

- **APEX 6 Pro:** each DualSense effect is translated into a vibration that follows its meaning (see below), with twelve weapon presets.
- **APEX 5:** the bridge follows DualSense per-zone force curves and rhythms (graded or gapped profiles, Galloping, Machine) instead of one constant resistance, and the Bow effect releases at its end zone. On by default; the **Trigger effect emulation** switch turns it off.
- **APEX 4:** trigger behaviour is unchanged in 1.1.0.

### Trigger Effect Editor (APEX 6 Pro)

The Tray can record the actual trigger effects a game sends and turn them into
per-game, editable trigger profiles. Open **Редактор эффектов триггера** from a
game's **Параметры** page in the game list.

- **Record from the game.** **Записать** starts the bridge if needed.
  Reproduce the action in the game and stop. Only trigger effects on the
  trigger(s) physically pressed during the recording are listed, with the game
  process, effect ID bytes, type, zone range and strength. The history contains
  only recorded effects; saved triggers live in **Игры и триггеры**.
- **Every recorded type is editable and keeps its type.** Feedback uses a
  vibration band plus up to eight click effects (twelve presets); Weapon is a
  list of shots at trigger positions with strength and character; Bow keeps its
  draw from start to end and release snap; Vibration and Rhythm keep their
  native vibration or pulse train, with editable range, strength level and
  frequency taken from the recording. Moving the start or end by a percent
  shifts the band/range instead of changing the effect's character.
- **Preview on one trigger or both.** **Воспроизвести**
  plays the raw recorded bytes while nothing is edited, and the edited custom
  effect after an edit or with a saved profile. With **Оба триггера** off,
  the preview plays only on the recorded/edited trigger side.
  With it on, it plays on L + R. Playing stops an active bridge. **Стоп** leaves
  it off.
- **Timeline, tracks and multi-track playback.** **Редактировать все записанные
  эффекты** opens the recording timeline in order with each effect's checkbox
  and its own timeline track on the right. Check several effects and press
  **Воспроизвести выбранные** to mix them as separate tracks (each keeps its
  type, range, strength and frequency); **Сохранить все изменения** saves
  profiles for every recorded effect of the game.
- **Per-game profiles and import/export.** Profiles are matched by game,
  trigger side, effect mode and raw effect ID (or to both triggers of the game
  with **Оба триггера**), and apply after the bridge restarts.
  **Вернуть исходные эффекты** removes the game's profiles.
  Under **Игры и триггеры**, **Экспорт игры** lets you change the process
  name in the exported INI while keeping the original profiles intact.
  **Импорт в игру** suggests the process from the file. Enter a new process
  name or choose an EXE to add a game without recording. For a multi-game INI,
  choose the source game first. Replacing an existing game replaces its whole
  set of effects. **Экспорт всех** and **Импорт всех** preserve game names.

The engine options behind the studio are `--trigger-log`,
`--trigger-profiles`, `--trigger-game`, `--bytes`, `--trigger-profile` and
`--mix-profiles`.

### APEX 6 Pro

- **💡 Lightbar sync** is now available on the APEX 6 Pro and the onboard profile selector is unlocked.
- **🔌 Active onboard profile on the Flydigi Charging Dock 2 Pro.** A connected CD2 dock (USB `37D7:6001`) shows the active APEX 5 / APEX 6 Pro onboard profile (1–4) as a preset, or the dedicated **«Выкл»** profile when the gamepad is powered off / not connected. Five standard presets draw the digits 1–4 and the Off power symbol; each can be edited (brightness, lit LEDs, per-LED colour), animated with its own frames or an imported GIF/PNG/JPG/BMP, and custom presets can be added and assigned to profiles 1–4 or «Выкл». If no preset is assigned to «Выкл», the dock keeps the last preset shown. A hidden helper updates the preset within about a second while no bridge is running; during a bridge session the engine follows profile changes within a few seconds, including temporary per-game slots, and switches to the Off profile while it waits for a powered-off controller. Turn automatic display off in **Параметры → Зарядная док-станция → Показывать активный профиль на зарядной док-станции** (on by default) or open **Редактор пресетов…** to edit, import animations and preview presets. The dock is driven over its vendor HID interface and can be used while Space Station is open; choosing another dock lighting effect in Space Station replaces the preset until the next profile change, preset save/preview, bridge start or Tray restart. See [Charging dock presets](#charging-dock-presets-flydigi-charging-dock-2-pro).
- **🎯 Weapon snaps that no longer get cut.** Games set and clear a trigger effect about sixteen times a second; a clear used to cut a snap in progress and the trigger position was forgotten, so many presses never crossed the break point. A clear no longer cuts a snap, and the position memory survives a new effect.
- **🧭 Gyroscope and accelerometer.** A bridge session now forwards the motion sensors to the virtual DualSense. The session switches on the controller's raw-data routing when it starts, waits up to 1.5 s for the first motion report and restores the routing when it ends; if no report arrives, it starts without motion and prints a warning. `test-gyro` works on the APEX 6 Pro.
- **🖐️ Touchpad from the sticks (APEX 5 / 6 / 6 Pro).** Choose one or several modifier buttons (**LM**, **RM**, **M1–M4**, **FN** quick profile switch, **TURBO**; all are selected by default), hold a selected button and move the left or right stick to drive a virtual DualSense touchpad contact. Pressing the stick (L3/R3) while holding a selected button also presses the touchpad. **По центру** (default) gives the left stick **touch 1** and the right stick **touch 2**: two independent contacts that both start at the centre, can travel across the whole pad and work at the same time; **По сторонам** gives the left stick the left half and the right stick the right half. While the touchpad is active, the same stick is hidden from the game: its axes are centred and L3/R3 are not reported, so the camera does not move and a stick press only clicks the touchpad. Configure in **Параметры → Отдача геймпада → Тачпад стиками (APEX 5 / 6)** or with `--touchpad-stick-mode off|center|split` and `--touchpad-stick-buttons LIST|all|none`. The gamepad test window draws the live contacts and X/Y coordinates and lights up the touchpad artwork itself while it is pressed. Holding a modifier alone does not touch the pad.
- **🔋 Real battery level and charge state** reach the virtual DualSense instead of a fixed 100 %, refreshed every 15 seconds with self-timing safeguards. A controller that reports nothing keeps showing 100 %.
- **🗂️ Onboard profile slots 1–4** (`bridge-triggers --apex-profile`, `test-profile-switch`). The original slot is restored and verified when the session ends, and after a crash by the watchdog. `test-profile-switch` compares the slot checksums before and after and fails if they changed.
- **🎯 Trigger effects translated into vibration by meaning.** The APEX 6 Pro triggers only vibrate, so each DualSense effect becomes a vibration that follows what the effect means instead of a flat buzz: one burst when the trigger crosses the break point for weapon effects, a draw that builds up to a release burst for Bow, smooth transitions between zones for progressive resistance and vibration, and a rhythm for Machine and Galloping. They are tuned by feel, not calibrated against a real DualSense, and they reproduce vibration rather than mechanical resistance.
- **🔫 Twelve weapon presets** (machine gun, rifle, submachine gun, light machine gun, pistol, shotgun, sniper rifle, sword, blade, dagger, axe, club) to try from the Tray trigger test or with `test-trigger --mode <preset>`. `test-trigger` now plays the real native effect and follows your trigger.
- **Cleaner trigger release.** The trigger hum that newer firmware kept playing after a release is stopped ([#74](https://github.com/ReynArts/ApexSenseBridge/issues/74)). When only the triggers are driven, the grip motors stay in the controller's own mode.

### All controllers

- **🎛️ Choose between several APEX controllers.** With two or more APEX controllers or receivers connected, the Tray identifies each one and shows the selected model followed by the number of the others in the top bar, for example "Apex 6 Pro + 1". Click it, or press View on a gamepad outside the Games tab, to pick the controller: the home picture, the settings and the next bridge session follow your choice. The choice is saved, and locked while a session runs. The engine still bridges one controller at a time; bridging two at once (couch co-op) is not supported. Sessions no longer fail outright with several controllers connected ([#70](https://github.com/ReynArts/ApexSenseBridge/issues/70)).
- **🔁 The virtual DualSense survives a controller power cycle (APEX 4 and APEX 5).** Switching the controller off, letting it sleep or unplugging it no longer ends the session: the game keeps a connected DualSense with neutral input and its button prompts do not flip. Validated on real hardware on the APEX 5; not yet validated on the APEX 4. See [Disconnection Recovery](#disconnection-recovery).
- **🛠️ Far more robust automatic activation.** Elevated and anti-cheat protected games are no longer taken for closed, which made the virtual DualSense reconnect in a loop ([#67](https://github.com/ReynArts/ApexSenseBridge/issues/67)). Repeated start failures of the same game pause automatic starts instead of looping, an engine that stops unexpectedly after becoming ready is retried after 10 s and paused the same way ([#53](https://github.com/ReynArts/ApexSenseBridge/issues/53), [#54](https://github.com/ReynArts/ApexSenseBridge/issues/54), [#55](https://github.com/ReynArts/ApexSenseBridge/issues/55), [#59](https://github.com/ReynArts/ApexSenseBridge/issues/59)), and Grand Theft Auto V Enhanced is no longer matched to the original game.
- **🎚️ Per-game tuning and reset buttons.** Every tuning slider has a reset button, and a game's detail pane can override trigger strength, vibration strength and (APEX 4/5) the haptic threshold for that game only. The running game is resolved even in a manual bridge, so its tuning applies live when the game starts; nonzero per-game trigger/vibration strength enables that channel even when the global sliders are 0 or the global vibration switch is off.
- **Vibration strength.** Set zone strength from 0 to 100%. A 100% step at full strength reaches the continuous drive limit (96) before controller calibration. A 50% step at full strength reaches 48. New settings include the percent sign in the profile, for example `medium=100%`. Older bare numbers retain their exact original gain until you edit that strength. Changing other parameters does not convert them. Clicks and weapon effects keep their separate controls. Below 85 Hz, Feedback and Bow use an 85 Hz carrier modulated at the selected rate.
- **🎯 Full-press band and multi-stage recordings.** A custom band whose end is 100% stays active at the fully pressed position (255) for Feedback and Bow draw; a band ending below 100% still stops before the end. GTA 6 braking sends two distinct Feedback effects on the left trigger (zones 7–9 strength 2, then zones 6–9 strength 3) — the recorder keeps both stages separately and the status notes that they are not duplicates; a right-trigger entry is the gas effect if that trigger was pressed during recording.
- **🎚️ Click strength 0–200%: above 100% extends the pulse.** At 100% a custom click already hits the 127 amplitude ceiling (drive 127). Instead of flattening 200% to the same waveform, custom Feedback/Weapon/Bow clicks with drive >127 now stretch hold/release timing up to 2×: 100% is the old maximum with normal length, 200% has the same 127 peak but a ~2× longer pulse (energy ≥1.5×) — so the current 200% is actually stronger than the old 200%. Native presets are unchanged. Per-game trigger strength >100% boosts the continuous band towards 127 (was capped at 96): GTA 6 GAS medium 85% + boost 150% → 25.5 at strength 100%, 51 at 200%; its click at 127 stays at the hardware maximum.
- **🧩 Multiple vibration sections on the trigger travel (Feedback profiles).** Trigger Effect Studio now has a **«Участки вибрации» / Vibration sections** row with a section picker, **«+ Участок» / "+ Section"** and **«Удалить» / "Remove"** (up to 16 sections, 16-colour palette; >4 sections use compact `start–end%` labels). Each section has its own colour, its **number centred inside the segment** on the trigger bar and mini timeline, and coloured labels; the dropdown shows a coloured dot and text in the same colour as the timeline segment. **Drag a section on the trigger timeline**: click to select, drag its middle to move it left/right keeping its width, drag the white edge handles to change start/end (sliders sync; after release sections re-sort left-to-right). **+ Section copies the previous section's length**: 30–60 → 60–90, 60–100 → 20–60 (placed before if there is no room after). A boundary belongs to the following section and 100% includes full press (255); overlapping sections play the stronger one. Saved as `vibration_segments=30:60:100:100;60:100:180:130` (`start:end:medium:frequency`); profiles without the key keep the legacy single band. Requires Tray restart for the new UI; save the profile and restart the bridge for the game.
- **📣 Update prompt shows the release highlights from GitHub.** The update check reads the new template at the start of the release (API body, or the `/releases/latest` HTML when the API is unavailable): `Новое:` bullets get a blue **NEW!** badge, `Исправления:` bullets a yellow **FIX!** badge; the body text stays light and uncoloured, rows have no coloured background, and the list scrolls (max height 240, wheel + scrollbar; up to 12). Also supports `## Новое` / `## Исправления`, `New:`/`Fixes:`, and the old `## Главное в обновлении` + `- NEW!`/`- FIX!` format. Use `RELEASE_TEMPLATE.md`; the update icon is now a download arrow. The main-window update banner opens this prompt before downloading.
- **🎛️ Trigger presets in Trigger Effect Studio.** Open **Presets** on an editable trigger. The built-in tab contains twelve weapons and four additional modes. Tune strength (25–150%), weapon start position and automatic fire rate. A single click on a built-in card previews it on the controller and stops the bridge. Double-click or use **Add to timeline** to add it at the configured position, or drag it to the desired point.
- **Edit travel ranges.** Drag either edge to resize a lane, or its middle to move it. Select a lane to adjust its strength, change its click shape or remove it. Select a machine gun, light machine gun, rifle or SMG to change the firing rate between low, medium and high. Single impacts fire once at the start on a press. Moving past a custom end stops the impact. Resistance, pulsation and bow use separate lanes with adjustable frequency (1–180 Hz). Snap uses a single click. Adding a mode preserves existing vibration zones. Overlapping vibration sections use the stronger drive, and a custom rhythm controls only ordinary vibration zones. Save the profile and restart the bridge after editing.
- **Personal presets.** Choose **Create preset** to save one tuned effect or the entire trigger from the editor, including vibration sections, clicks, weapons and gain. **My presets** lets you preview, edit or delete saved items. To update a whole trigger, edit the timeline and check the replacement option when editing the preset. Applying a whole trigger replaces the draft effects and keeps the destination game, trigger side and matching keys. Save the profile to keep changes. Presets are shared between games in `%LOCALAPPDATA%\ApexSenseBridge\trigger_presets.json`. Deleting a preset leaves existing profiles intact.
- **Press only / Только при нажатии.** Select an individual vibration zone or a preset on the timeline and enable this checkbox to suppress it on the return stroke. Holding within the zone keeps continuous effects playing. Release the trigger fully before pressing again. The option is off by default. The profile stores a trailing `:down` on each marked zone, click or weapon. Use the ± buttons or arrow keys for fine adjustments.
- **Global / Глобально.** Select a recording or saved profile, enable Global, save and restart the bridge. Only an identical 11-byte trigger command on the recorded side can activate this mapping. With both triggers selected, either side can receive the same command. A matching local game profile takes priority. Automatic sessions use the detected executable, and manual sessions use the editor selection. Clear Global, save and restart to return to a game-specific mapping.
- **Custom vibration for APEX 6 Pro.** Select a Feedback zone on the timeline and drag its handles to set the travel range. Draw strength and frequency separately on the graph. Right-click a bar to select it for precise adjustment. Each zone can have 2–16 steps of 24–480 ms, with optional repeat and smoothing. Zero strength inserts a pause. Choose **Templates → Steady** to return to a fixed vibration. Try **Engine** for a repeating eight-step pattern. Full presets and profile transfers keep independent zone rhythms. Existing profiles with a shared rhythm still use their original timing until you change an individual zone. Save the profile and restart the bridge to apply in game.
- The optional INI entry `vibration_rhythm=88:1:0;100:74;0:52;68:94;0:65` stores step duration in milliseconds, loop and smooth flags, followed by pairs of level (0–100% of zone strength) and frequency (1–180 Hz). Both the tray and the bridge must support this entry for timed effects.
- **🐞 New report window.** **Settings** > **Send a report** offers Bug, Feature or improvement, Unsupported game and Download the logs. Reports can attach the full logs, and be sent anonymously without a GitHub account.
- **📚 Manual-fix notes in the Tray.** The game catalogue (over 225 games) keeps each manual-fix game's PCGamingWiki workaround note, with the tools and links it names, shown in the interface language. See [What does "Manual fix" mean?](#what-does-manual-fix-mean).
- **⚠️ Competing engine warning.** The bridge prints a warning at startup when Flydigi X-Haptics (`XHaptics.exe`, `x-haptic-engine-fusion.exe`) is running, because it can write haptic frames to the same controller. Nothing is stopped or blocked.
- **🕹️ Alan Wake 2 touchpad profile** and a detailed **Touchpad remapping** panel in the Tray.
- **🚀 `ApexSenseBridgeTray.exe --force-always-on`** starts the Tray with Force continuous activation already on, for that run only.

### APEX 5 and APEX 4

- **APEX 5, per-zone and rhythmic trigger emulation, on by default.** The bridge follows DualSense trigger curves and rhythms (graded or gapped profiles, Galloping, Machine) from the PC, and the Bow effect now releases at its end zone. The lightbar sync keeps the brightness saved in Space Station, with a **Lightbar max brightness** slider.
- **APEX 4, faster rumble cadence** (10 ms instead of 25 ms) so short haptic bursts are no longer replaced by the next stop; the identity exchange sends far fewer requests.

### Good to know when upgrading

- **APEX 5:** the per-zone and rhythmic trigger emulation is on by default. Turn it off with the **Trigger effect emulation** switch in the Tray settings, or `--no-zone-emulation`, if you prefer the previous single-resistance behaviour.
- **APEX 6 Pro:** triggers now feel different, because each effect is translated by meaning instead of played as a flat vibration.
- **APEX 6 Pro:** the 2 kHz haptics mode is on by default. Turn it off with the **2 kHz grip haptics** switch in the Tray settings, or pass `--apex6-rate 1000`, if you prefer the previous 1 kHz stream.
- **APEX 4:** `ASB_APEX4_RUMBLE_MS=25` restores the previous rumble spacing without rebuilding.
- **APEX 6 Pro trigger sides (firmware 9.0.7.6+):** a one-trigger effect now plays only on the selected trigger: the bridge parks the other trigger while that effect is active (see the changelog for details). When a game plays two different effects while **both triggers are pressed at the same time**, the firmware still blends both signals and the bridge plays the sum on both triggers; that remaining limitation is on the [roadmap](ROADMAP.md).
- **APEX 6 Pro:** the virtual DualSense now survives a controller power cycle (added in 1.2.0): the bridge reattaches the same controller and the game keeps its virtual DualSense. See [Disconnection Recovery](#disconnection-recovery).

---

## 2 kHz Haptics on the APEX 6 Pro

The APEX 6 Pro plays its haptic stream at 2000 samples per second, but until
1.1.0 the bridge fed it 1000 and the controller interpolated the rest, losing
everything between 500 and 1000 Hz. In 1.1.0 the bridge sends the real 2 kHz
data: the virtual DualSense filters the game's 48 kHz haptic channels with a
low-pass filter (flat within 0.25 dB up to 800 Hz, at least 48 dB down from
1150 Hz) and the engine sends two raw eight-sample reports every 8 ms. It is on
by default for the APEX 6 Pro with grip vibration on; with any other controller,
or with an older libVIIPER or the sidecar backend, the engine falls back to the
previous behaviour automatically.

> [!CAUTION]
> **Not tested over the long term.** The stability of the controller hardware
> (voice-coil actuators, firmware and radio link) under long sessions at 2 kHz is
> **not validated**. The software is provided as is, under the MIT license.

**What has been checked, and what has not.**

- Checked on a single APEX 6 Pro over the 2.4 GHz receiver (firmware 9.0.6.8), by ear: tones of 700 and 900 Hz were heard an octave above their 350 and 450 Hz references in 5 trials out of 5, and a 700 Hz tone and a short fanfare through the real bridge were judged clearly better at 2000 than at 1000.
- Nothing was measured with a sensor. The wired connection, long sessions, other firmware versions and other units have not been tested.
- Light stutters can appear during long continuous effects. In a side-by-side test they were heard identically at 1000 and 2000, so they are not specific to this mode; the cause is not isolated.
- The motors give little sensation above roughly 300 Hz, the two triggers still share one signal, and how much of the 500 to 1000 Hz band real games actually use has not been measured.

**Turning it off.** Switch off **2 kHz grip haptics** in the Tray settings, or pass
`--apex6-rate 1000` to `bridge-triggers`. If you report a problem, say whether
the 2 kHz mode was on and attach the logs.

---

## Stable 1.0.0 Highlights

1.0.0 was the first stable release and everything below is still part of the app.

- **🎮 Console Interface Refresh:** Complete console-grade interface for the Tray app, controller diagnostic, and language picker. Full gamepad navigation (D-pad/stick, Cross/A, Circle/B, Options/Menu, bumpers/triggers) and keyboard shortcuts (arrows, Enter, Escape, Ctrl+Tab, Ctrl+F).
- **🌍 9 Supported Languages:** English, French, Spanish, Simplified Chinese, Russian, Korean, Vietnamese, Japanese, and Brazilian Portuguese, with automatic Windows language detection and in-app language switching.
- **✨ Recently Added Games & 215+ Titles:** The home screen features a curated shelf of newly added games with "New" badges (last 30 days) and date tracking, backed by an automated daily PCGamingWiki sync.
- **🕹️ Controller-Specific Calibration & Hot-Plug Safety:** Independent calibration profiles for APEX 4, APEX 5, and APEX 6 Pro. Settings controls lock when no supported pad is connected, preventing misconfiguration. Engine selects calibration only after verified hardware identity.
- **🔊 Grip Vibration Amplification (0–200%):** Conventional grip vibration strength can be boosted up to 200% on APEX 4 and APEX 5 with saturation at the motor-command limit, without changing trigger resistance.
- **🎯 APEX 6 Pro Native Voice-Coil Haptics:** Full support for the APEX 6 Pro and official Phantom Blade Zero `0x98` variant. Features synchronized 1 kHz trigger carrier clocks, native Bow effect `0x22`, preserved quiet native PCM, experimental companding gain (`--apex6-haptic-gain 100..200`), and an opt-in 2 kHz grip stream (`--apex6-rate 2000` or the Tray switch).
- **🧭 APEX 4 Native Gyroscope Decoding:** Direct 16-bit hardware gyro parsing with customizable sensitivity (25–400%) and independent yaw correction slider.
- **🛡️ Intelligent HidHide Diagnostics:** Diagnoses access conflicts when DSX, DS4Windows, or BetterJoy hold the HidHide driver open and explicitly lists conflicting processes.
- **🛡️ Pre-existing HidHide configuration is taken over safely:** if cloaking is already enabled (for example a manual setup in HidHide Client) or inverse mode is active, the bridge snapshots that configuration, uses its own isolation for the session and restores the original active/inverse state and lists on stop, rollback, watchdog recovery or the next start after a crash or reboot. A manual cloak that hides the physical controller is preserved after the session, so turn cloaking off or unhide the controller in HidHide Client if the physical APEX should work outside bridge sessions.
- **🌐 Space Station web app during a bridge:** WebHID-capable browsers (Firefox, Edge, Chrome, Brave, Opera, Vivaldi, Chromium, LibreWolf, Waterfox, Floorp and standard installs including Yandex Browser) are added to HidHide's temporary whitelist for the session, so the Flydigi Space Station web app still sees the controller while the bridge hides it from games. Refresh the page after starting the bridge; the whitelist is restored on stop. A reboot or logoff with the bridge active now stops the bridge synchronously so HidHide and the temporary APEX profile are restored before Windows shuts down. Details: [Space Station web app cannot see the controller during a bridge](TROUBLESHOOTING.md#space-station-web-app-cannot-see-the-controller-during-a-bridge) and [XInput Code 28 after rebooting with the bridge active](TROUBLESHOOTING.md#xinput-device-shows-a-problem-code-code-28-after-rebooting-with-the-bridge-active).
- **🔌 Charging-dock presets:** the active APEX 5 / APEX 6 Pro onboard profile (1–4) selects a preset on a Flydigi Charging Dock 2 Pro, both outside and inside bridge sessions; when the gamepad is powered off or absent, the fifth **«Выкл»** profile is shown (or the last preset is kept if «Выкл» has none assigned). The five standard presets (digits 1–4 and the Off power symbol) and custom presets are editable (brightness, pixels, per-pixel colours, animation in any preset) in **Параметры → Зарядная док-станция → Редактор пресетов…**; the automatic-display toggle is in the same card.
- **🕹️ Death Stranding 2 Touchpad Remapping:** Dedicated profile mapping `View/Back` to right-touchpad click (Likes, Communication) and `LB + Menu` to left-touchpad click (Photo Mode).
- **🛡️ Guided Disconnection Recovery & Zombie Reaper:** Automatic bridge recovery guidance on controller disconnect or sleep, plus automatic orphan child process termination on startup timeout.
- **🏎️ Built-In libVIIPER v0.9.0 Backend & Kernel USBip 0.9.8.0:** Attestation-signed Microsoft kernel driver with loopback-only communication and measured sub-2 ms report forwarding.

See the [changelog](CHANGELOG.md) for the development history and the
[release checklist](RELEASE_CHECKLIST.md) for packaging and validation requirements.

---

## Supported Controllers

| Controller | Connection Modes | Hardware Verification Status | Special Features |
|---|---|---|---|
| **Flydigi APEX 6 Pro** | 2.4 GHz Dongle / Wired USB | ✅ Verified in Hardware (Standard & PBZ `0x98`), including the 1.1.0 additions | Four voice-coil actuators, native DualSense PCM haptics & companding gain, trigger effects translated into vibration by meaning, 12 weapon presets, gyroscope & accelerometer, battery level, onboard profile slots 1–4 |
| **Flydigi APEX 5** | 2.4 GHz Dongle / Wired USB | ✅ Fully Verified in Hardware & Gameplay | Full FORCEADAPT Trigger Resistance with per-zone & rhythmic emulation, Audio Haptics, 0–200% Grip Rumble Gain, Onboard Profiles 1–4 switching, survives a controller power cycle |
| **Flydigi APEX 4** | 2.4 GHz Dongle / Wired USB (DInput) | ✅ Fully Verified in Hardware & Gameplay | Direct 16-bit Native Gyroscope with 25–400% sensitivity & yaw correction, FORCEADAPT Resistance, 0–200% Grip Rumble Gain, 32-byte/64-byte interface auto-detection |

The APEX 6 Pro recovery path was hardware-tested with the 2.4 GHz receiver left connected on the fork's v1.1.0-based branch.

---

## Game Compatibility

### ✅ Hardware Verified in Active Gameplay

Hardware-tested titles include the following. Features depend on the game and controller:
- **Call of Duty: Modern Warfare 4 Beta:** dynamic per-weapon trigger stops (semi-auto wall, full-auto recoil kick, bolt-action reset) and audio haptics (footsteps, slides, explosions).
- **Marvel's Spider-Man 2:** dynamic web-swing tension, web-shooter click feedback, alternating D-pad Up camera gestures, and full FNSM touch swipes.
- **Grand Theft Auto V Enhanced:** throttle resistance, ABS brake pulses, terrain rumble, and engine rev vibrations.
- **Death Stranding 2:** terrain/cargo load trigger resistance, full DualSense controls, and immersive haptics.
- **Ghost of Tsushima Director's Cut:** combat clash resistance, wind guidance swipe gestures (D-pad Right + Stick), and textured haptics.
- **Marvel's Spider-Man: Miles Morales:** venom charge triggers, web-swing tension, and FNSM gestures.
- **Warframe:** instant ability swipe gestures and dynamic weapon trigger resistance.

### 📚 225+ Automatically Detected DualSense Games

The catalogue tracks native PlayStation 5 DualSense support using PCGamingWiki. Catalogue detection does not certify every effect on every APEX model. The Standalone Tray App and Playnite extension automatically recognize and engage the bridge when any supported title launches.

**[🎮 Browse the full game catalogue](GAMES.md)** — an alphabetical list with adaptive-trigger and haptic-feedback support, manual-fix links, and recent additions with cover art. Updated automatically with the daily catalogue refresh.

### What Does "Manual fix" Mean?

A **Manual fix** badge in the game list means the game does not provide the listed DualSense feature by itself: PCGamingWiki classes it as "hackable", so it needs a third-party modification or setting that **you** apply. ApexSenseBridge Extended does not install, run or check these fixes. By default the bridge therefore stays off for such games and leaves your physical controller available.

**Allow automatic activation** only records that you applied the fix: the bridge then starts for that game like for any other and hides the physical controller. It does not make the game accept the virtual DualSense and does not replace a community utility such as the Forza Horizon DualSense scripts, which have their own requirements. Leave it off unless you applied the fix and it is documented to work with a DualSense; if the game shows no controller after enabling it, turn it off again. Details and an example are in [Troubleshooting](TROUBLESHOOTING.md#8-what-does-manual-fix-mean).

---

## How It Works

```text
Non-DualSense / Standard Game:
APEX Controller ──► Native XInput ──► Game (ApexSenseBridge is completely idle)

Supported DualSense Game:
APEX Controller ──► ApexSenseBridge (C++20 Engine) ──► Virtual DualSense ──► Game
                      └── HidHide isolates every physical Apex HID interface
                          (Space Station M/K macros remain whitelisted)
```

- **Zero In-Game Injection:** No process injection, DLL hijacking, or memory tampering. All translation operates strictly via OS-level HID/controller interfaces and standard Windows APIs.
- **Sub-2 ms Latency:** Measured 0.67–1.54 ms p99 report forwarding on the validated APEX 5 setup at ~800–900 Hz. This measures bridge forwarding, not total input-to-display latency.
- **Fail-Closed Isolation:** If physical controller isolation cannot be guaranteed, the session halts safely to prevent confusing dual-input states.
- **Single-controller handoff:** When the bridge starts in **Force continuous activation** after a game or Steam already opened the physical controller, HidHide hides all of its HID collections and an elevated helper reconnects the controller's USB port. Steam drops the old physical controller cleanly and opens the virtual DualSense as controller 0; the bridge waits for the physical pad to return under isolation before creating the virtual controller, so feedback and vibration start cleanly. When the bridge stops, HidHide is restored first. For a manual bridge the engine leaves the shutdown USB reconnect to the Tray: once the game is foreground and has settled, the Tray runs the elevated `reconnect-physical-controller` helper once so the running game receives a single clean physical-controller arrival. The Tray does not minimize the game. Once the game window is foreground after a manual bridge start, it replays a window-size minimize/restore message pair and briefly pulses focus through an off-screen transparent helper window (the game is held topmost during the pulse so a fullscreen or borderless game does not reveal windows behind it), then returns focus to the game; this rebinds DualSense haptic audio without a visible minimize or window switch. The helper asks for administrator approval at start and once for the Tray's deferred stop reconnect, unless the Tray is already elevated.

---

## Installation & Getting Started

> [!TIP]
> For common diagnostic questions, minidump analysis, or setup help, consult the [Knowledge Base & Troubleshooting Guide](TROUBLESHOOTING.md).
>
> **Windows 11 Smart App Control blocked the installer or `ApexSenseBridgeTray.exe`?** A Defender exclusion does not help. See [Troubleshooting](TROUBLESHOOTING.md#windows-11-smart-app-control-blocks-the-app).

### Requirements

- Windows 10 or 11 **x64**.
- A supported controller connected by **USB or its 2.4 GHz receiver**. For APEX 4, use **DInput mode**.
- Administrator access for the one-time USBip and HidHide driver installation.
- For Steam games, **disable Steam Input for that game** so native DualSense input and feedback reach the virtual controller. A few games, such as Monster Hunter Wilds, accept controllers only through Steam Input; see [Troubleshooting](TROUBLESHOOTING.md#issue-h-games-that-only-accept-controllers-through-steam-input-monster-hunter-wilds).

### Install ApexSenseBridge Extended (portable ZIP)

ApexSenseBridge Extended 1.2.4 is distributed as a portable package. The
upstream `ApexSenseBridge-Setup.exe` installer is not part of this fork's
release assets.

1. Download **`ApexSenseBridge-Portable.zip`**, `SHA256SUMS.txt` and
   `RELEASE_NOTES_1.2.4.md` from the
   [Latest Release](https://github.com/flippo2kk/ApexSenseBridge-Extended/releases/latest).
   Verify the ZIP hash (`Get-FileHash .\ApexSenseBridge-Portable.zip -Algorithm SHA256`)
   against `SHA256SUMS.txt`.
2. Extract the archive anywhere on your PC.
3. Run `Install-Drivers.cmd` as Administrator once to install the required
   kernel drivers, then restart Windows.
4. Launch `Start-ApexSenseBridge.cmd` or `ApexSenseBridgeTray.exe`.

### Updating from 1.2.2 and earlier

The **v1.2.0**, **v1.2.1**, **v1.2.2** and **v1.2.3** releases stay published. Their Tray
checks the latest GitHub release and offers **1.2.4**. The 1.2.0–1.2.2 builds do
not contain the new automatic portable updater, so the update prompt opens the
release page. Download `ApexSenseBridge-Portable.zip` and `SHA256SUMS.txt`, verify
the hash, close the Tray and extract the new archive over your existing
`ApexSenseBridge-Portable` folder (or into a new folder). Settings, profiles and
logs in `%LOCALAPPDATA%\ApexSenseBridge` survive the update.

**From 1.2.3 onward updates are automatic.** After you confirm the prompt, the
Tray downloads `ApexSenseBridge-Portable.zip`, verifies its SHA-256 against
`SHA256SUMS.txt` from the same release, extracts and applies it with a progress
window, and restarts the new version. If anything fails, the old files are kept
or restored. This replaces manual ZIP replacement for future releases.

If 1.2.0 or 1.2.1 shows the update-check error, the shared GitHub API quota is
exhausted: retry after its hourly reset or download 1.2.2 / 1.2.3 / 1.2.4 manually —
1.2.2 no longer depends on that quota.

Settings, logs, profiles and learned associations live in
`%LOCALAPPDATA%\ApexSenseBridge` and survive an in-place portable update. File,
folder and registry names stay `ApexSenseBridge` for compatibility; only the
visible product name is **ApexSenseBridge Extended**. To uninstall, stop the
Tray, delete the extracted folder, and remove USBip/HidHide separately from
Windows Settings if you no longer need them.

### Your First Session

1. Open **`ApexSenseBridgeTray.exe`**, the main app for games, settings and diagnostics.
2. Connect one supported controller and wait for its verified model to appear.
3. Launch a supported game. Tray starts the bridge automatically and displays its status; closing the game ends the session.
4. If the game only detects controllers at startup, close it, enable **Force continuous activation**, wait for **Bridge active**, then launch it again. Turn continuous activation off when finished.

> [!TIP]
> **Steam shows two controllers or double inputs?** Steam or the game may have opened the physical controller before the bridge hid it. In **Force continuous activation** the bridge reconnects the physical USB port before creating the virtual DualSense and again when stopping, so a running game switches to the virtual controller and back to the physical pad after a short reconnect. For a manual bridge, vibration is initialized without a visible minimize: once the game is foreground after starting the bridge, the Tray replays a window-size transition and a brief masked focus pulse; after stopping it performs one reconnect when the game returns to the foreground. A fullscreen game stays above other windows during the pulse. Keep Steam Input disabled for the game. If the game still keeps the old Xbox layout, exit Steam completely, start **Force continuous activation**, wait for **Bridge ready**, then reopen Steam. See [Troubleshooting](TROUBLESHOOTING.md#issue-e-steam-shows-both-the-physical-controller-and-the-virtual-dualsense).

`ApexSenseBridge.exe` is the engine and CLI diagnostic tool. Opening it without
a command also opens the Tray app.

---

## Usage Modes

### 1. Standalone System Tray App (Steam, Epic, EA, Game Pass, etc.)

- Launch **`ApexSenseBridgeTray.exe`** (or enable *Launch at Windows startup*).
- Sits silently in the System Tray with a modern console-style interface.
- **Automatic Detection:** Launches and closes the DualSense bridge automatically when any of the 225+ supported games start.
- **Dynamic Executable Learning:** Detects renamed, modded, elevated or multi-process game executables after 30 seconds of a stable automatically detected session while filtering out game launchers (Steam, Epic, EA, Ubisoft). Force Continuous Activation alone cannot identify which game should own an executable.
- **Dashboard & Per-Game Profiles:** Right-click the Tray icon to open the game list, force a specific profile, or assign a dedicated APEX 5 or APEX 6 Pro hardware slot (1–4) for each game.
- **Start with Force Continuous Activation (`--force-always-on`):** `ApexSenseBridgeTray.exe --force-always-on` (for example in a shortcut or a scheduled task) starts the Tray with **Force continuous activation** already on, exactly as if you had switched it on from the home screen: the bridge starts at once and automatic detection no longer starts or stops it. It applies to that run only and is never written to the settings file, so launching the Tray without the argument is back to automatic detection. The argument is read only by the launch that becomes the running Tray: if the Tray is already running, the new launch just brings up its window and the argument is ignored, so close the Tray first. If the bridge cannot start (for example no APEX connected), the option is dropped for that run and automatic detection resumes.

### 2. Playnite Integration

- Seamlessly integrated with Playnite Desktop and Fullscreen modes.
- Game launches automatically initiate the bridge, isolate the physical pad, and apply profile mappings.
- Right-click any game in Playnite > **ApexSenseBridge Extended** to customize trigger remapping, touchpad gesture profiles, onboard APEX 5 or APEX 6 Pro hardware slots, or 0–200% grip rumble gain.
- Do not run the Tray and Playnite automation for the same game. ApexSenseBridge Extended protects the active session from being killed, but selecting one owner avoids duplicate notifications and ambiguous start/stop events.

### 3. Xbox Game Bar widget (optional)

- A widget for Xbox Game Bar (Win+G) shows the bridge state and, in game and with the controller alone, changes the trigger and grip strength, grip mute, trigger effects and the touchpad profile, listing the profile's gestures with the Tray's glyphs. **Remember for this game** stores the strengths as that game's tuning. It follows the Tray language. It needs the Tray running or, in the Xbox full-screen experience through Playnite (where the Tray is not started), the Playnite extension, which then answers the widget itself; in that case **Remember for this game** is not offered.
- It is a separate MSIX package, not in the installer or the release assets yet. `scripts\build-widget.ps1` (with `-TestCertificate`, `-CertificatePath` and `-CertificatePassword`, or `-Unsigned`) builds it into `dist\widget` and writes `ApexSenseBridgeWidget-<version>-x64.zip`: the package, its framework dependencies and `Install-ApexSenseBridgeWidget.ps1`. Building needs the Visual Studio *Universal Windows Platform build tools* component.
- Install it as the normal user with `Install-ApexSenseBridgeWidget.ps1` (Windows 10 1809 or later, Xbox Game Bar installed). A package signed with the test certificate also needs `-TrustCertificate`; `-Uninstall` removes it. Then open Game Bar and pick **ApexSenseBridge Extended** in the widget menu.

---

## App Settings & Recovery

### Main App & Navigation

Open **ApexSenseBridgeTray.exe**, the main application (console interface, system tray, games,
controller settings and diagnostics). **ApexSenseBridge.exe** is the engine;
opening it without a command now opens the Tray application. Named commands
remain available for command-line diagnostics.

The Tray application features a modern console interface with full
gamepad navigation (D-pad/analog sticks, Cross/A, Circle/B, Options/Menu, bumpers/triggers)
and keyboard navigation (arrows, Enter, Escape, Ctrl+Tab, Ctrl+F). It automatically
detects the Windows display language among 9 supported localizations (English, French,
Spanish, Simplified Chinese, Russian, Korean, Vietnamese, Japanese, Brazilian Portuguese),
with on-the-fly switching via the language picker.

Each game has an optional executable selector in its details. A configured full
path takes priority over learned paths and catalogue detection; learned executables
are offered in that selector too. Leaving it empty preserves automatic detection.
The home screen features a curated shelf of newly added games with "New" badges
(for titles added within the last 30 days). The diagnostic panel contains the
prepared `.exe` launch tool, which waits for bridge readiness before starting the game.
Its manual session can be stopped from the home toggle or tray.

### Controller Feel & Per-Model Settings

The home page shows session phase, owner (Tray or Playnite), game, controller,
profile and refusal/stop reason. Per-model controller-feel settings live in Tray
preferences. Trigger strength ranges from 0 to 200% on APEX 6 Pro and 0 to 100% on APEX 4/5, grip vibration from 0 to
200% and audio-haptic threshold from 0 to 95%. Trigger and grip settings apply
immediately to a running Tray session.

On APEX 6 Pro the trigger slider limits vibration peaks. With a 50% limit, a
40% effect stays at 40% and a 90% effect plays at 50%. The limit also applies
to recorded effects, previews and mixed triggers. A game's setting in Learned
executables replaces the global limit even when higher. Returning the game to
default settings restores the global limit. Zero mutes trigger vibration.
At 100% the peak matches the editor’s full continuous drive (96). Above 100%
gain increases and the peak limit rises linearly to 127 at 200%. Both trigger
channels share the same limit after mixing. Grip gain is independent.
Standard rumble is not gated by the audio threshold.
On APEX 4/5, values above 100% amplify existing rumble and audio-derived grip
vibrations, saturating at the existing 255 motor-command limit. Gain does not
restore audio removed by the threshold or alter trigger resistance, timing or
frequency. Start with a modest increase; Space Station's saved motor intensity
still influences the result. Playnite exposes the same grip-strength setting;
without the Tray's per-model profile, the engine still caps an APEX 6 identity
at 100%.
On the APEX 6 Pro the grip slider also reaches 200%, but only after you accept a
warning: each time you move it from 100% or less to above 100%, the Tray asks
you to Continue or Cancel. Above 100% the bridge applies a linear digital gain
to the grip signal and clips it at the protocol's ±127 limit, so high levels add
energy and distortion rather than a cleaner, stronger sensation. Intensities
that are too high can, over time, wear out the motors or reduce the precision of
the vibrations: start with a modest increase and stop if the grips get hot or
noisy. The vibration gain applies to the grip signal only; it does not change
trigger strength. The Game Bar widget uses the same trigger and vibration ranges
as the Tray; the Continue / Cancel warning is shown in the Tray.
Connect a single supported controller and wait for its verified identity before
editing hardware settings. Controls lock on disconnect, failed identification
or ambiguous detection. APEX 4, APEX 5 and APEX 6 profiles are saved separately
in the settings file; the engine selects the matching profile after
verifying the actual hardware, not from the last model displayed in the UI.
Gyro tuning is APEX 4-only (25–400% sensitivity and separate yaw correction);
for APEX 4 gyro to work, the gyro must be enabled in the active Flydigi Space
Station profile (Gyro tab). The RGB lightbar sync is available on the APEX 5 and
the APEX 6 Pro (off by default): it writes the game color at the brightness set
by the "Lightbar brightness" slider (0–100%, default 100%). The Space Station
brightness is still read and reported for diagnostics, but it no longer caps the
slider; previously a dimmed profile (for example 28% on the APEX 5) made the
synced color look almost unlit at a 100% slider. In 1.2.5 the RGB section also
offers **RGB по умолчанию** (enabled/disabled separately; used when a game
sends no color or black) and a per-game fallback RGB color in each game's
detail panel. Both work during a bridge session and outside it via a small
`lightbar-idle` helper; it pauses while a bridge or diagnostic command owns
the controller and restores the original lighting when disabled. It ignores
the short periodic identity probes (so the idle color does not blink off and
on) and re-applies a static target if Space Station changes the lighting
during the session. With **RGB по умолчанию** enabled, black game feedback is
treated as "no color" and the default is shown; disable the default to follow
the game's black feedback instead. While a bridge is running, a small live
policy snapshot written by the Tray (`lightbar_idle_state.txt`) tells it which
game is running and which per-game color applies; manual bridges therefore
pick up a per-game color when the game starts and apply changed colors without
restart, and on game exit restore the original Space Station lighting mode
instead of leaving the last game color. Outside a bridge the helper applies
the per-game color while its game runs and restores the Space Station mode
after it exits. With SyncLightbar on, a per-game color is the fallback for
that game: non-black colors transmitted by the game still drive the lightbar,
and black or missing feedback returns to the per-game color instead of the
global default. Disable SyncLightbar to keep a per-game color static. The APEX 6 Pro keeps what is
written to its lighting setting after a power cycle, so the bridge first saves
your Space Station lighting in
`%LOCALAPPDATA%\ApexSenseBridge\apex6_led_backup.bin`, coalesces color changes
with a short 50 ms gap and caps writes at 20,000 per session. The previous
300-write cap was exhausted by dynamic game effects (for example GTA 6 police
red/blue lights) after about ten minutes and silently froze the last color;
20,000 covers long sessions, and reaching the cap now writes a diagnostic line
to `tray_bridge.log` instead of freezing without explanation. A bridge-mode
RGB test (or "Reset all effects") sends a temporary PlayStation-blue lightbar
report; after the test the Tray asks the engine to re-apply the active
per-game/default fallback or restore the original Space Station lighting, so
the test's blue does not stay on the desktop. The stored Apex 6
write uses 60 ms spacing between its begin/chunk/commit frames instead of the
conservative 220 ms used for profile/RAM reads, so a color update takes roughly
0.3–0.5 s instead of about a second. The summary reports
`lightbar_last_write_ms` / `lightbar_max_write_ms`. It restores your lighting
when the session ends,
and restores it at the next start if a session was killed. The APEX 6 haptic
threshold is fixed at 0. General Tray preferences remain editable without a
controller. Existing strength/rumble preferences migrate without being reset;
subsequent edits affect only the selected model. Playnite keeps its independent
settings.

#### Apex 6 Pro automatic game gradients

With DualSense RGB sync enabled, three alternating non-black game colors
(A → B → A, less than two seconds between changes) start a two-color
gradient on the controller. The first color stays solid until the repeat
confirms the pair, avoiding a flash of the second color. If the second
color is a single change, it appears after a two-second wait. A third
distinct color takes effect immediately. The effect uses the Tray brightness
and firmware speed 100. The firmware controls the timing and blends the colors.
Continued alternation requires no further color writes. A third color or
black ends the gradient immediately, with normal fallback rules for black.
After two seconds without a transition, the last game color stays solid.
Repeated reports of the same color do not extend the timer. The bridge log
records `Apex 6 Pro game gradient on` and `off` when switching modes.

#### Apex 6 Pro two-color gradient test

An Apex 6 Pro (device type 150) accepted a red/blue
LGHT gradient at speed 0 and returned the exact bytes. The colors still
faded into each other over time. Speed 0 did not freeze a red left half and
a blue right half on this unit.

To reproduce on Windows, build the optional `Apex6GradientPreview` target
and run `Apex6GradientPreview.exe --preview` from a writable directory.
Keep the controller connected and on the same profile for 60 seconds.
The tool saves the original lighting in `apex6-gradient-slot-N.bin`,
writes the gradient, then restores the original and checks the result.
If interrupted, use `--restore` in the same directory with the
same controller and profile. It only replaces the matching test effect.
Use `--read` to inspect the current mode without writing a lighting block.

### Audio Routing

Tray preferences include an **Audio routing** card for the virtual DualSense
audio endpoints:

- **Speaker audio routing** captures the virtual DualSense speaker with Windows
  WASAPI loopback and plays it on a selected playback device (or the Windows
  default at session start). Gain runs from 0 to 2x; 0 mutes the route. The game
  must send audio to the DualSense speaker/headphone endpoint for this route to
  carry sound; the normal game output device is not redirected.
- **Microphone routing** sends a selected recording device (or the Windows
  default at session start) to the virtual DualSense microphone. The real
  microphone is opened only while an application is capturing from the virtual
  controller microphone. Microphone routing requires the integrated libVIIPER
  backend.
- The selectors exclude the virtual DualSense endpoints. **Refresh** reloads the
  lists. Settings are saved and take effect on the next bridge session. If a
  selected device is disconnected, that route waits for the same device instead
  of silently choosing another one.
- The command-line equivalents are `--audio-routing`, `--audio-output <endpoint id>`,
  `--audio-gain 0..200`, `--microphone-routing` and
  `--microphone-device <endpoint id>`. `ApexSenseBridge.exe audio-devices --json`
  lists usable playback and recording endpoints.

### Gamepad Diagnostics: Bridge Mode and Audio Tests

**Тест геймпада…** opens the controller diagnostic window (**Триггеры**,
**Вибрация**, **RGB**, **6 осей**, **Задержка**, **Маппинг**, **Звук**).
Previously the whole window refused to work while the Tray bridge was running.
Now it works in the background too:

- **Live preview, triggers, vibration, RGB, 6-axis motion and reset work in
  bridge mode.** The window reads the virtual DualSense HID input reports and
  sends ordinary DualSense feedback reports to it. The running bridge translates
  them exactly as it translates a game's feedback, so the test exercises the
  real bridge path. Trigger tests use the same base DualSense effects as the
  direct test; in bridge mode weapon presets use the standard DualSense
  translation (train presets → vibration, other presets → weapon effect). RGB
  tests return to the standard PlayStation blue afterwards, like **Сброс**.
  The experimental dual-bridge mode has two virtual DualSense devices; the
  diagnostic window follows the first one.
  If the bridge is stopped and started while this window is open, the HID
  reader is replaced in the background, opens the new virtual controller and
  the tests resume automatically.
- **Latency tests need the bridge stopped.** They start their own bridge or
  call XInput directly, so in an active bridge session the window explains that
  launch-latency measurement is unavailable while the other tests keep working.
- **Звук → Вывод звука.** With an active bridge and **Speaker audio routing**
  enabled, **Проиграть тестовый сигнал** sends a short stereo chime (left, then
  right, then both channels) into the virtual DualSense speaker. If you hear it
  on the selected playback device, virtual speaker → bridge → output works.
  Without a bridge, or with speaker routing disabled in settings, the same
  button plays the chime directly on the selected Windows playback device.
- **Звук → Микрофон.** With an active bridge and **Microphone routing**
  enabled, **Проверить микрофон (4 с)** captures the virtual DualSense
  microphone while displaying a live level meter and peak dBFS. This tests the
  whole physical microphone → bridge → virtual DualSense microphone chain. Speak
  during the test: a peak below about −54 dBFS is reported as no signal. Without
  a bridge or with microphone routing disabled, the selected Windows microphone
  is captured directly. Both paths use the same selected endpoints as the audio
  routing settings.
- **Disconnected selections are reported.** If the saved playback or recording
  device is missing, the card says **выбранное устройство не найдено** and the
  tone test explains that routing is waiting for it. Reconnect it or choose an
  available device in **Параметры → Аудио**; routing changes take effect on the
  next bridge start.
- The engine commands behind the audio tab are
  `ApexSenseBridge.exe audio-test-tone [--virtual] [--device <id>] [--seconds 1..10] [--json]`
  and `audio-test-mic [--virtual] [--device <id>] [--seconds 1..15] [--json]`.
  `--virtual` targets the virtual DualSense speaker or microphone (which
  exercises audio routing); without it the selected/default Windows endpoint is
  tested directly.

<a id="charging-dock-profile-digit-flydigi-charging-dock-2-pro"></a>

### Charging Dock Presets (Flydigi Charging Dock 2 Pro)

With a Flydigi Charging Dock 2 Pro connected (USB `37D7:6001`), the dock's 162
LEDs show a preset for the active APEX 5 / APEX 6 Pro onboard profile
(profile 1–4), or the dedicated **«Выкл»** profile when the gamepad is powered
off / not connected. Five standard presets show the profile digits 1–4 as
large cyan-to-blue digits on a dark background and **Выкл** as an amber-to-red
power symbol; each standard preset can be edited (brightness, which LEDs are
lit and each LED's colour), animated with its own frames or a loaded
GIF/image, and custom presets can be added, duplicated, renamed and assigned
to a profile.

Open **Параметры → Зарядная док-станция → Редактор пресетов…**. The card is
visible for APEX 5 / APEX 6 Pro and the editor can be opened even when automatic
display is turned off. In the editor:

- **Пресеты:** the first five are standard (digits 1–4 and «Выкл») and cannot
  be deleted; **Добавить**,
  **Дублировать** and **Удалить** manage custom presets (up to 64 in total).
  **Сбросить** restores a standard digit or the Off power symbol, or clears a
  custom preset to one empty frame; **Название** renames the selected preset.
- **Показывать для профиля:** assign the selected preset to onboard profile
  1–4, to the **«Выкл»** profile (shown when the gamepad is off or absent), or
  leave it unassigned. The active profile selects exactly one preset; assigning
  a preset to a profile replaces the previous preset there, and one preset can
  be assigned to several profiles. Standard presets are mapped to profiles
  1–4 and «Выкл» by default. An onboard profile with no assigned preset leaves
  the dock dark. For **«Выкл»**, if no preset is assigned (or the active
  profile cannot be read), the dock keeps the last preset it was showing
  instead of going dark. If an unassigned standard preset receives an imported
  animation and its own profile is free, it is assigned to that profile
  automatically; an existing custom assignment is never replaced.
- **Пиксели:** the 162-LED triangle is paintable. Left click/drag paints the
  selected brush colour, right click/drag erases; each LED stores its own RGB
  colour. The brush has a 24-colour palette and **RGB sliders + editable R/G/B
  fields (0–255)** — visible sRGB colour, no HEX field; the palette red is pure
  `#FF0000`. The dock drives its LEDs from linear values, so the editor converts
  the visible sRGB colour into linear drive bytes when painting and converts
  the stored bytes back to sRGB for the preview; a raw `255,31,31` (`#FF1F1F`)
  looks pink on the dock and is therefore shown pink in the preview, while
  pure red `#FF0000` stays red. Existing frames painted with the old raw
  colours are shown as the dock renders them; **Заменить цвет** can recolour
  them in one step.
  **Заполнить кадр**, **Очистить кадр**, the digit buttons (`1`–`4`) and the
  **Выкл** power-symbol button speed up editing. **Заменить цвет** switches the
  matrix into colour-replacement mode:
  click an LED to select its whole colour group (within the **Допуск цвета**
  tolerance; right click removes the group), add more groups with further
  clicks, or use **Все цветные** to select every lit LED in the current frame.
  **Заменить на цвет кисти** turns all selected LEDs into the current brush
  colour without repainting them one by one; **Снять выделение** clears the
  selection. Selected LEDs are outlined in amber.
- **Яркость:** per-preset physical brightness 1–100 % (default 100 %); the
  dock's protocol brightness byte tops out at 60, which is the physical
  maximum. The editor maps 100 % ↔ 60 and stores the byte; the canvas applies
  the same linear-light dimming as the dock and shows the result in sRGB, so
  100 % is full brightness and 60 % looks like 60 % of the dock's maximum.
  Changing the brightness slider immediately redraws the preview. The note
  under the matrix explains this; the brush swatch/RGB fields show the visible
  colour you are painting, not the dimmed preview.
- **Инструменты рисования:** below the palette choose **Кисть**, **Линия**,
  **Прямоуг.** or **Овал**. **Толщина** (1–5) sets the brush size and line
  thickness and expands rectangles/ovals; shapes are filled with the visible
  brush colour, and right-drag draws the shape in black (erases). **↶** /
  **↷** (or **Ctrl+Z** / **Ctrl+Y** outside text fields) undo and redo up to
  40 actions: brush strokes, fill/clear, digit insertion, colour replacement,
  shape drawing, frame add/delete, GIF import and reset;
  the frame, brightness and delay are restored too. Colour groups and selection
  obey the same undo history.
- **Анимация:** every preset, including the five standard ones, can hold up to
  48 frames. The animation card has clearly visible **Загрузить анимацию…**,
  **Добавить кадр**, **Удалить кадр** and **Проиграть** buttons, plus the frame
  delay slider (20–1000 ms, default 100 ms). **Добавить кадр** adds a **copy of
  the current frame** (so you can tweak it into the next animation frame);
  delete frames, paint each one, and preview in the editor with **Проиграть**;
  the dock loops all frames while the preset is shown. **Показывать предыдущий
  кадр** (English UI: **Onion Skin**) shows the previous frame as a dim ghost
  in the LEDs that are off in the current frame — helpful when drawing the
  next frame. A standard preset can be animated directly and **Сбросить** still
  restores its default digit.
- **Загрузить анимацию…** imports an animated **GIF** (or a still
  **PNG/JPG/JPEG/BMP**) into the selected preset. Each frame is fitted
  (cover, centred) into the 162-LED triangle and sampled per LED; transparent
  or near-black pixels leave the LED off. GIF frame delays are read (constant
  delays map directly; varying delays are averaged) and rounded to the dock's
  20 ms grid; the imported preset gets brightness 100 %
  (adjustable afterwards). A GIF longer than the 48-frame dock limit is
  shortened while keeping its total loop duration (for example, 60 frames ×
  40 ms becomes 40 frames × 60 ms), and the status line reports the result.
  After loading, the **Положение GIF** row appears under the frame toolbar:
  **Перемещать GIF** toggles drag mode on the LED matrix (left-drag moves the
  picture), X/Y sliders shift it by up to ±100 % of its size, **Масштаб**
  zooms 50–300 %, and **Центр** restores the centred cover fit. The source
  path and placement are saved with the preset, so reopening the editor
  reloads the GIF with the same position; if the source file has moved, the
  saved frames are shown and the position controls are unavailable. Painting
  a pixel, filling/clearing a frame, inserting a digit or adding/deleting a
  frame returns the preset to manual LED editing (the GIF source link is
  dropped).
  This is the quickest way to give profile 1–4 its own Space Station-style
  animation: select its preset (1–4) and import the GIF; for a custom preset,
  assign it to the profile slot afterwards.
- **Показать на доке** saves and uploads the selected preset immediately
  (including its animation); **Сохранить** writes the presets; **Закрыть**
  returns to the active profile's assigned preset. The editor pauses both the
  dock helper and the in-bridge dock sync while open. If **Показать на доке**
  successfully showed the active profile's preset and the preset content has
  not changed since, closing the editor keeps that preview on the dock without
  re-uploading it, so an animated preset keeps looping without a restart or
  flicker; otherwise the active slot's preset is restored when the editor closes.
  While the **wireless controller is charging** on the dock (and Space Station's
  **Дисплей батареи / Battery display** is enabled), the automatic dock sync
  pauses its uploads and does not touch the dock, so the dock's own charging
  animation plays without a profile digit flashing over it. When charging ends,
  the active profile's preset is shown again automatically. An explicit
  **Показать на доке** still uploads on demand.
- **Экспорт профиля…** saves the selected preset (whatever it is assigned to)
  to a shareable file, by default `<name>.asbdockpreset` (JSON). The file
  contains the preset name, the first assigned profile (1–4, 5 for «Выкл», or
  0 if unassigned),
  brightness, frame delay and all rendered LED frames (base64, 486 bytes each);
  the local GIF source path/position is not included. **Импорт профиля…**
  reads such a file (or a compatible `.json`) and adds it as a **new custom
  preset** — existing presets are never overwritten. If the file carries a
  profile 1–4 or «Выкл» (5), a question offers to assign the imported preset
  to that profile (the previous preset of that profile stays in the list but
  stops being shown on the dock); choose **No** to import it unassigned and
  assign it manually. A name clash gets an `(импорт)` suffix. Imported presets
  contain
  rendered frames only, so the GIF position row is available for them only
  after reloading the original GIF file.

Presets live in `%LOCALAPPDATA%\ApexSenseBridge\dock_presets.bin` (shared with
the helper and engine, written by the Tray editor). If the file is missing or
malformed, the helper and engine fall back to the five built-in presets. Old
version-1 files with four standard presets are migrated automatically: the
«Выкл» preset is inserted after digit 4, existing custom presets keep their
mapping, and the new «Выкл» profile is mapped to the inserted preset. The
setting **Параметры → Зарядная док-станция → Показывать активный профиль на
зарядной док-станции** is enabled by default, saved in `tray_settings.json` and
hidden when the detected controller has no profile slots (APEX 4 or no
controller); it controls automatic display for the active profile. Turning it
off stops the helper and the in-bridge updates, while **Показать на доке** in
the editor still works. No setup is needed beyond a working dock and
controller; the helper and bridge upload custom lighting frames (with optional
animation) over the dock's vendor HID interface and do not require Space
Station or the Flydigi service to be closed.

Outside a bridge session, a hidden `ApexSenseBridge.exe dock-profile-sync`
helper started by the Tray polls the active profile about once a second and
updates the preset. **On APEX 5, while the Flydigi Space Station 4 desktop app is
running**, the helper does not query the controller periodically, because Space
Station's service reflects every `0xA1` profile-status reply in its UI and the
page keeps showing its loading spinner. Instead it watches
`C:\Program Files\Flydigi Space Station\Logs\service_log_*.txt` for
`ApplyOnboardConfig` entries and takes the applied `cfgId` as the profile slot; an
apply without `cfgId` or the initial helper start triggers one read, and a
10 s fallback read is used only when the log cannot be found. With the web
Space Station in a browser, or when profiles are switched on the controller
itself, the normal 1 s polling applies. On **APEX 6 Pro** the helper keeps the
normal 1 s polling even when Space Station 4 is open: APEX 6 profile replies do
not make the service refresh the page (measured 0 % spinner) and its slot
switches are not written to the `ApplyOnboardConfig` log. This keeps the Space
Station desktop page stable on APEX 5 while still following profile changes
made in it (hardware profile switches with the APEX 5 desktop app open update
when the app closes or the helper is restarted).

During a bridge session the helper releases the controller and the engine
syncs the active profile itself. On **APEX 5 while the Flydigi Space Station 4
desktop app is running**, the in-bridge sync uses the same event-driven mode as
the helper: it follows `ApplyOnboardConfig` entries in Space Station's service
log instead of reading the profile status every 4 s, because each `0xA1` reply
makes Space Station flash its loading spinner/reload (a larger bug than the
spinner itself, since Space Station's own probe commands time out while the
bridge owns the vendor interface). On entry it performs one read to learn the
current slot (or uses the applied `cfgId` from a fresh event); an apply without
`cfgId` triggers one read; if the service log cannot be found a 10 s fallback
read is used. With the web Space Station in a browser, or on **APEX 6 Pro**, the
engine keeps its normal 4 s profile polling (APEX 6 replies do not refresh the
desktop page). This keeps the dock preset following the active profile
(including temporary per-game slots) without periodic page refreshes during a
bridge. The helper also pauses briefly while Tray runs an identity probe, while
the preset editor is open, or while another diagnostic command uses the
controller, so those commands keep working. A dock that is unplugged and
replugged gets the active preset again when it returns; editing and saving
presets redraws the active slot's preset within about a second (outside a
bridge) or within about four seconds during a bridge (sooner on APEX 5 while
Space Station is driving profile switches via its log events).

When the controller is powered off, out of range, or not connected, both the
helper and the bridge sync show the preset assigned to **«Выкл»** instead of
the last onboard profile. During a bridge, the switch happens while the engine
is waiting for the physical controller to return (within a few seconds); when
the controller reconnects, the active profile's preset is shown again. If the
«Выкл» profile has no preset assigned, the last preset stays on the dock.

If you choose another lighting effect or custom material for the dock in
Flydigi Space Station, Space Station replaces the preset; the next profile
change, preset save/preview, bridge start or Tray restart brings the preset
back. Toggle the setting off and on to redraw the active preset immediately.
The helper writes
`%LOCALAPPDATA%\ApexSenseBridge\logs\dock_profile.log` (`Space Station desktop
detected; watching its service log...` confirms the event-driven mode);
engine-side updates also appear in `tray_bridge.log` as `dock_profile:
bridge: ...`. The CLI command `ApexSenseBridge.exe dock-show-preset <1..N>`
uploads one stored preset (used by **Показать на доке**).

<a id="dual-bridge-mode-experimental"></a>

### Dual-Bridge Mode (Experimental)

This fork can bridge **two connected APEX controllers at once**. Each bridged
controller gets its own virtual DualSense, so Windows and games see two
PlayStation controllers (for example for local multiplayer or a two-player
setup). This is an experimental fork-only path: it is not part of upstream
1.2.0; ApexSenseBridge Extended 1.2.0 includes it as a full release, and it does not
have the normal recovery and long-session guarantees. Dual mode is **on by default in
this experimental build**; turn the toggle off to return to a single bridge.

**How to start two bridges**

1. Connect **two supported APEX controllers** (for example an APEX 5 and an
   APEX 6 Pro) over USB or their 2.4 GHz receivers. The mode accepts one or two
   controllers: with **one** connected controller it falls back to a single
   bridge, and with **more than two** the engine refuses to start (unplug the
   extra controller(s) or turn the mode off).
   Any supported pair works: **APEX 5 + APEX 5**, **APEX 6 Pro + APEX 6 Pro**,
   or **APEX 5 + APEX 6 Pro**. When both controllers have the same USB identity,
   the two virtual DualSenses get distinct serial/MACs derived from their HID
   instance paths (identical models rarely expose a HID serial number), and
   each child uses its own mapped HID/vendor trigger input because XInput slot
   matching is ambiguous for identical models. On an APEX 6 Pro pair the log
   therefore shows `apex6-hid+vendor-triggers+vendor-imu` and a warning that
   XInput triggers are unavailable (`LT/RT come from the mapped HID and vendor
   streams`); on an APEX 5 pair triggers come from the mapped HID and the
   independent vendor stream. Steam names for identical models are tied to the
   HID instance path, so moving one pad to a different port can reset its name;
   the mixed APEX 5 + APEX 6 Pro pair keeps the model-based stable identity.
2. Check the toggle: it is on by default in this experimental build. It lives
   in **Settings → BETA → Dual bridge**
   (*Настройки → БЕТА → Два моста*) and on the Home page as
   the **Dual bridge** (*Два моста*) tile next to
   the manual bridge tile; turn it off to return to a single bridge.
   - The Settings toggle changes the mode for the next session only.
   - Clicking the Home tile turns dual mode on and immediately starts a forced
     manual dual session, or restarts a running forced manual session so it
     runs dual. Clicking it again turns dual mode off and stops a forced manual
     session; an automatic game session that is already running is left alone.
3. While dual mode is on, any manual bridge start (the **Force continuous
   activation** tile, the Home dual tile, or `--force-always-on`) and any
   automatic game launch start both controllers through the engine command
   `bridge-dual`. The normal `bridge-triggers` path is used again as soon as
   the toggle is off.

`bridge-dual` accepts the same options as `bridge-triggers` except the
positional device index, which the supervisor chooses itself. The Tray passes
its normal option set, including all per-model calibration profiles; each
child selects the profile matching its own verified controller. The Tray log
`tray_bridge.log` records `Starting dual bridge: ...`; the engine logs
`[C0 ...]` / `[C1 ...]` child output and `Dual bridge ready: ...` when the
controllers are bridged. Because the children start one after the other, the
Tray adds 30 seconds to the startup timeout in dual mode.

**What to expect**

- With two controllers, Windows and the game see **two separate virtual
  DualSense controllers** (check `joy.cpl`). The Tray status shows the combined
  model names (for example `Apex 5 + Apex 6 Pro`).
- Each virtual DualSense gets its **own pairing MAC and serial number**, so
  Steam no longer treats the second pad as a duplicate serial and merges it
  into the first. Start the dual bridge **before** Steam (or restart Steam once
  the bridge reports ready): if Steam was already open with the physical
  controllers, it may keep those old entries beside the two virtual DualSense
  controllers until Steam restarts.
  The identity is **stable per physical controller** (serial when exposed,
  otherwise model/USB ID), so names and per-controller settings saved in Steam
  survive bridge restarts and reconnects.
- **One game, one rumble source.** Many games (for example Fortnite) accept
  input from both controllers but send rumble only to the first one. In a
  two-controller session the first child publishes the rumble it receives, and
  the second child mirrors it whenever its own virtual DualSense received no
  rumble. Both physical controllers therefore vibrate in single-player games
  where the game rumbles only controller 1. Mirrored values are never
  published back, so the two children cannot echo each other. In a local
  two-player game, if player 2's controller receives no rumble of its own, it
  also mirrors player 1's rumble; pass `--no-rumble-mirror` to `bridge-dual`
  to disable mirroring. The Tray exposes the same switch as **Mirror rumble to
  both controllers (dual)** (*Зеркальная вибрация (dual)*) in **Settings →
  BETA**, on by default and passed as `--no-rumble-mirror` when off.
- With one controller, you get one virtual DualSense as in single-bridge mode.
  The single-controller fallback keeps audio routing, dock sync, APEX profile
  switching, RGB lightbar sync and trigger trace logging; physical reconnect
  and live tuning stay unavailable in `bridge-dual`.
- Startup takes longer than a single bridge because the second child starts
  only after the first one is ready.
- If only one controller is visible at bridge start, the supervisor waits up to
  8 seconds for the second one to finish re-enumerating (for example after a
  power cycle or a dongle reconnect) before falling back to a single bridge.
  If the second pad is still off after that window, restart the bridge once
  both controllers are on.
- Some games only use the first controller or only support one local player.
  In that case turn dual mode off and use the controller badge in the top bar
  to choose the controller you want.

**Experimental limitations**

Physical controller reconnect/reattach around bridge start/stop
(`--release-physical-controller`, `--defer-physical-controller-stop`) is
disabled for every `bridge-dual` session, including the single-controller
fallback. Live controller-feel tuning is also unavailable in `bridge-dual`:
Tray sliders are saved and apply to the next session.

When two controllers are bridged, the engine strips options that two children
cannot share safely. The following are **disabled** in that mode:

- Speaker and microphone audio routing.
- Flydigi Charging Dock 2 Pro profile sync and presets.
- APEX onboard profile switching (`--apex-profile`); the controller's current
  onboard profile is used as-is, and the per-game APEX profile slot is ignored.
- The trigger-effect trace log.

RGB lightbar sync is still active per model: the Tray passes each model's
calibration (including its Lightbar sync setting) to both children, and each
controller synchronises its own LEDs. Only the global `--sync-lightbar` CLI
flag is stripped in two-controller mode.

Flydigi **X-Haptics** (`xHaptics Engine.exe`) competes with the bridge for the
APEX 6 Pro voice coils, and the engine logs a warning when it is running. Close
X-Haptics (or Space Station) before a dual session. If a controller keeps
vibrating after a session, stop the bridge, close X-Haptics/Space Station, run
`ApexSenseBridge.exe clear 1` (APEX 6 Pro; `0` for APEX 5) and, if needed,
switch the controller off and on again. See
[Dual-bridge mode troubleshooting](TROUBLESHOOTING.md#dual-bridge-mode-experimental-both-controllers-or-only-one).
`clear` also sends zero XInput rumble to all four XInput slots, and a new
`bridge-dual` session clears latched Apex 6 voice-coil state before enabling
haptics. Steam's own "send vibration test" for the APEX 6 Pro is the known
trigger for a stuck coil in the experimental dual path: stop the bridge, close
Steam/X-Haptics, run `clear 1`, and power-cycle the controller if it keeps
vibrating.

Steam's controller page **Identify / "Send signal"** button is unreliable for
these virtual DualSense controllers: Steam does not send a rumble report for it,
so nothing vibrates even though the bridge and web DualSense testers work. Test
vibration in a game (or on the website); "Vibration in game" must be on in
Steam. The Apex 5's own vibration strength is whatever the Tray calibration
says (for example 20% by default in some setups); raise it in the Tray's APEX 5
settings if it feels much weaker than the Apex 6 Pro.

There is no per-controller watchdog and no Tray mid-session recovery for a
`bridge-dual` session. When two controllers are bridged, in-session reattach is
disabled too: if one controller is switched off, unplugged or falls asleep, its
child exits, the supervisor stops the other bridge and the session ends; the
virtual DualSense controllers disappear. Stop and restart the bridge (and the
game, if it cannot reacquire a controller) to try again. With the
single-controller fallback, the normal single-bridge reconnect/reattach
behavior applies. If a dual session was killed, the next `bridge-dual`
start recovers the stale dual-isolation snapshot, and
`ApexSenseBridge.exe bridge-dual --restore` can restore controller visibility
manually; the installer/updater recovery command
`restore-controller-visibility` also checks the dual snapshot.

**Going back to a single bridge**

Turn **Dual bridge** off in **Settings → BETA**, or click
the Home tile (which also stops a forced manual dual session). Stop a running
manual dual session if one is active. The next session uses the normal
single-bridge path with the controller chosen by the controller badge. An
automatic game session that was already running in dual mode continues until
the game exits.

See [Dual-bridge mode troubleshooting](TROUBLESHOOTING.md#dual-bridge-mode-experimental-both-controllers-or-only-one)
for what to try if only one controller is bridged or the second virtual
DualSense is missing.

### Disconnection Recovery

**Switching the controller off and on.** On an APEX 4, APEX 5 or APEX 6 Pro, turning the
controller off, letting it fall asleep or unplugging it during a session does
not end the session. The virtual DualSense stays connected with neutral input,
so the game never sees a controller disappear, does not need to be restarted
and does not change its button prompts. The bridge waits up to 10 minutes (the
`--reattach-seconds` option of `bridge-triggers`; `0` turns it off) for the same
controller, then re-checks it, hides it again if Windows gave it new device
identifiers (another USB port, cable instead of receiver), restores the profile
and input routing the session needs. On APEX 4/5, it replays the game's last
trigger effect and RGB colour. On the APEX 6 Pro, it verifies the returning
model and input stream, then restarts the voice-coil output with the current
trigger positions. Only fresh trigger and vibration effects are delivered. The Tray shows
"Waiting for controller" meanwhile. If the controller does not return in time,
or is lost more than six times within 10 minutes, the bridge
stops as before and the voluntary recovery below applies.

After a confirmed runtime disconnection that the bridge cannot ride out, Tray pauses automatic activation for
the interrupted session. The home page offers a voluntary **Resume bridge**
action and shows real controller, virtual-device, isolation and runtime checks.
Recovery retains the game/profile/APEX slot and never closes or relaunches the
game. A game that cannot reacquire the recreated DualSense must be restarted.
Playnite-owned sessions show guidance to resume from Playnite; Tray does not
take over. Dismissing the notice keeps detection paused for that game until it
closes; a fresh manual activation can also clear the pause.

For APEX 6 Pro audio configuration and model-specific limits, see
[APEX 6 setup and validation](APEX6_DUALSENSE_VALIDATION.md). Its voice-coil
trigger effects reproduce vibration rather than DualSense mechanical resistance.

---

## Touchpad Shortcuts

For games that use DualSense touchpad regions or swipes, ApexSenseBridge Extended translates physical controller shortcuts:

| Game Profile | Controller Action | Virtual DualSense Touch Output |
|---|---|---|
| **Spider-Man 2** | Hold `View` / Hold `D-pad Up` | Swipe Left (FNSM App) / Swipe Up/Down (Camera) |
| **Miles Morales** | Hold `View` | Swipe Left (FNSM App) |
| **Ghost of Tsushima** | Hold `D-pad Right` + Flick Right Stick | Directional Wind Swipe in flick direction |
| **Warframe** | Hold `RB` + Press `A/B/X/Y` | Ability Swipes (Up / Down / Left / Right) |
| **Death Stranding 2** | Press/hold `View/Back` / `LB + Menu` | Right-side Click/Hold (Likes, Communication, Like Icon) / Left-side Click (Photo Mode) |
| **Alan Wake 2** | Press `View` / Hold `View` | Right-side Click (Mind Place / Writer's Room) / Left-side Click while held (Map) |
| **Standard DualSense** | Press `View` | Touchpad Click (no directional swipe) |

Death Stranding 2 uses the default Xbox layout: `View/Back` is forwarded without
an artificial hold delay, and the Photo Mode chord is consumed until both
buttons are released. `LB` and `Menu` alone retain their ordinary actions.
The left-side Photo Mode gesture is documented in the
[PlayStation guide](https://www.playstation.com/en-id/games/death-stranding-2-on-the-beach/death-stranding-2-on-the-beach-guide/);
the Xbox `LB + Menu` shortcut is corroborated by
[players on Steam](https://steamcommunity.com/app/3280350/discussions/1/809097865497552734/).

Rear buttons M1–M4 are not independent controls in a standard DualSense input
report. Assign them in Flydigi Space Station to a standard controller button
(forwarded to the game like any other button) or to a keyboard/mouse input
(produced by Space Station itself, which must then be running).
ApexSenseBridge Extended keeps the verified mapping service authorized through HidHide
during an active session. A game, emulator or PC port that reads only the
DualSense ignores keyboard/mouse mappings, so use a gamepad-button mapping
there. A step-by-step check is in
[Troubleshooting](TROUBLESHOOTING.md#rear-buttons-m1m4-do-nothing-in-an-emulator-or-pc-port).

### Touchpad from the Sticks (APEX 5 / 6 / 6 Pro)

The APEX 5 and APEX 6 raw operator reports carry the six expansion buttons and the
**FN** / **TURBO** keys, which the ordinary mapped HID collection does not
expose separately. ApexSenseBridge Extended can use them as a temporary touchpad:

**APEX 5, APEX 6 и APEX 6 Pro** передают эти expansion-кнопки в сыром
operator-отчёте. **У APEX 4 такого потока нет:** блок настроек тачпада стиками
для него скрыт и не действует. Настройки хранятся отдельно для APEX 5 и APEX 6
и следуют за подключённой моделью. На APEX 5 прошивка присылает **TURBO** одним
кадром: зажми его и сразу двигай стик; импульс удерживается 1,5 с и продлевается,
пока стик отклонён.

- **Щипок двумя пальцами на карте GTA 6 (приближение и отдаление).**
  *Движение наружу / приближение:* касание начинается в якоре, когда стик
  выходит из мёртвой зоны, и следует за стиком наружу. Как только стик
  **начинает возвращаться к центру** (амплитуда упала на 3% полного хода от
  максимума этого движения), «палец» считается поднятым немедленно: движение
  внутрь **не** тянет точку касания обратно по панели. Стик «разоружается», пока
  не вернётся к середине (≤10%): толкать его наружу без возврата в центр
  бесполезно, новое касание возможно только после возврата стика к середине.
  Стики независимы: выведи оба из центра (левый стик влево, правый вправо) —
  два пальца разъезжаются от центра к краям. Мелкий джиттер меньше 3% палец не
  поднимает. Удержание кнопки без движения стика касания не даёт.
  *Движение навстречу / отдаление — под любым углом:* когда **оба стика
  движутся навстречу друг другу** — левый стик направлен вправо, правый влево
  (у обоих горизонтальная составляющая внутрь не меньше 5%, и оба дальше
  мёртвой зоны 18%) — каждое касание стартует на **внешней границе тачпада
  напротив наклона своего стика** и идёт прямо **к центру под тем же углом**,
  пока стики сходятся. При полном сведении оба касания встречаются в центре
  (960, 540). Чисто горизонтальный щипок: касание 1 стартует у левого края
  (80, 540), касание 2 — у правого (1840, 540). Под углом: оба стика вверх и
  навстречу → оба касания стартуют с нижнего края (Y = 920) слева и справа от
  центра и сходятся вверх; оба вниз и навстречу → стартуют с верхнего края
  (Y = 160) и сходятся вниз; левый стик вверх-вправо, правый вниз-влево →
  касание 1 стартует в районе нижнего левого угла (580, 920), касание 2 — в
  районе верхнего правого (1340, 160), оба идут по диагонали к центру. Точка
  старта — пересечение луча, противоположного наклону стика, с прямоугольником
  хода режима «По центру» (X 80–1840, Y 160–920), поэтому поддержаны любые
  диагональные и крутые углы. Движение наружу тоже работает под любым углом:
  касания стартуют из центра и расходятся по направлениям стиков (приближение).
  *Центрированный зум (карта не уезжает вбок):* в обоих жестах зума X-координаты
  двух касаний зеркальны относительно X = 960 (округлённая один раз половина
  расстояния прибавляется/вычитается), а парные касания используют общий
  прогресс от обоих стиков. Если один стик отклонён сильнее или чуть под другим
  углом, касания всё равно расходятся/сходятся симметрично — середина щипка
  остаётся точно в центре тачпада, и игра не сдвигает карту влево/вправо.
  Разведение наружу стартует оба касания вместе из центра и разводит их с общим
  прогрессом; у обратного щипка симметризуются и стартовые якоря на границе, и
  каждая следующая позиция. Смещения контактов при вращении тоже зеркальны —
  центр вращения неподвижен.
  *Чистое начало отдаления:* пока оба стика уже движутся навстречу, но один ещё
  внутри мёртвой зоны захвата, касание не начинается; если один стик уже успел
  начать обычное касание из центра, оно немедленно снимается. Поэтому два
  «пальца» с якорями на краях появляются вместе только когда оба стика вошли в
  рабочую зону — карта не дёргается в приближение перед отдалением.
  Если потянуть стики обратно к нейтрали, оба касания снимаются и, как для
  движения наружу, требуется вернуть стики к середине перед следующим касанием.
  Парное движение навстречу работает в режиме **«По центру»** (по умолчанию);
  один стик, направленный внутрь, по-прежнему ведёт обычное касание из центра,
  так что одиночное использование не меняется. **«По сторонам»** сохраняет якоря
  половин.
- **Вращение карты двумя пальцами (GTA 6).** Наклони оба стика преимущественно
  вертикально в противоположные стороны: **левый стик вверх + правый вниз** —
  два касания встают напротив друг друга на окружности вокруг центра
  (X = 660 и 1260, Y = 540) и вращаются **по часовой стрелке**; **левый стик
  вниз + правый вверх** — вращаются **против часовой стрелки**. Вращение
  непрерывное, пока удерживается поза; скорость плавно растёт с меньшим
  вертикальным отклонением (до 180°/с при полном наклоне), а смена наклона
  обоих стиков на противоположный меняет направление вращения без снятия
  пальцев. Вращение включается, когда каждый стик преимущественно вертикален
  (|y| ≥ 2×|x|, вертикальная составляющая ≥ 0.20, оба дальше мёртвой зоны);
  более пологие пары «навстречу» остаются щипком, а одинаково направленные
  вертикальные стики ведут себя как раньше. Если один стик возвращается к
  нейтрали или поза «один вверх, другой вниз» теряется, оба касания снимаются
  и стики нужно вернуть к середине (≤10%) перед следующим касанием. Работает в
  режиме **«По центру»**.
- **Более плавное движение по тачпаду.** Координаты, которые строит тачпад
  стиками, проходят через экспоненциальный сглаживающий фильтр (постоянная
  времени 40 мс) перед отправкой в виртуальный DualSense — панорамирование,
  щипок и вращение идут без дёрганья от сырых стиков. Начальные точки касания
  и подъём пальцев применяются сразу (без задержки на нажатие); у вращения
  дополнительно сглаживается угловая скорость (разгон 70 мс) — плавный старт,
  остановка и смена направления.
- **Кнопки активации:** in the same settings card, choose **one or several**
  buttons from **LM, RM, M1, M2, M3, M4, FN, TURBO** with the toggle chips.
  All eight are selected by default; at least one stays selected while the
  mode is not **Выкл**. Click a chip again to exclude that button. The
  equivalent CLI option is
  `--touchpad-stick-buttons M1,M2,M3,M4,LM,RM,FN,TURBO` (any subset, or
  `all` / `none`); the selection is passed to both children in `bridge-dual`.
- **Два режима активации — «Удержание» и «Нажатие».** В той же карточке появилась
  строка **«Активация тачпада»** (клик переключает режим, применяется сразу):
  **Удержание** (по умолчанию, как раньше): тачпад активен, только пока зажата
  хотя бы одна выбранная кнопка; отпустил кнопку — касания сняты, стики снова
  обычные.
  **Нажатие**: короткое нажатие выбранной кнопки включает тачпад, и он остаётся
  активен после отпускания кнопки; повторное нажатие выключает (удержание кнопки
  не автоповторяет переключение). Пока тачпад включён, оси стиков и L3/R3 скрыты
  от игры, даже если кнопка отпущена; после выключения стики сразу работают как
  обычно. CLI: `--touchpad-stick-activation hold|toggle`.
- **Нажатие тачпада:** while the touchpad is armed (a selected button held in
  Hold mode, or toggled on in Press mode), press a stick (**L3** or **R3**). The
  virtual DualSense receives a touchpad click (`TouchpadClick`) for as long as
  the stick is pressed. If the stick is centred, a contact is placed at the anchor
  (centre; in **По сторонам** L3 belongs to the left contact and R3 to the right);
  if the stick is already deflected, the click happens at the current contact.
  While armed, the normal L3/R3 press is not reported to the game (see below).
  Without an armed touchpad, pressing a stick never clicks the touchpad.
- **Без конфликта со стиком:** while the touchpad is armed and the mode is not
  **Выкл**, the same sticks belong to the touchpad, so the game receives
  **centred stick axes** (`lx/ly/rx/ry = 128`) and **no L3/R3**. Moving the stick
  drives the touchpad without turning the camera, and pressing it clicks the
  touchpad without triggering a normal stick click. Other buttons (face,
  shoulders, d-pad, etc.) are still reported normally. In Hold mode releasing the
  button returns the raw stick axes and L3/R3 at once; in Press mode they stay
  hidden until the touchpad is toggled off. The stick visualisation in
  **Тест геймпада** shows the game-facing view, so the stick pads stay centred
  while you drive the touchpad.
- **Визуальная проверка:** open **Тест геймпада** while the bridge is active.
  The live DualSense view draws a warm dot for touch 1 and a cyan dot for touch
  2 on the touchpad artwork, and shows the same X/Y coordinates (0–1920 ×
  0–943) in the line below the controller. Hold a modifier and move a stick:
  the dot should start at its anchor (center or side), follow the stick and
  disappear on release. No dot means the game receives no touchpad contact.
  Pressing L3/R3 while holding a modifier lights up the touchpad artwork itself
  (the panel's blue glow) and adds **«нажатие тачпада»** to the readout line;
  releasing it turns the highlight off. At rest the touchpad stays plain.
- APEX 5 and APEX 6 / 6 Pro expose this raw expansion-button stream; APEX 4
  does not, so the stick-touchpad settings are hidden for APEX 4 (which keeps
  its existing inputs and touchpad gesture profiles). Per-game
  **touchpad gesture profiles** still work independently; while a stick
  contact is active, its touch fields take precedence for that frame.

---

## Security, Signing & Crash Recovery

- **Authenticode status:** the SignPath Foundation application described in the [code signing policy](#code-signing-policy) is pending. The current **1.2.4** portable release is distributed **without an Authenticode signature**. Verify the download against `SHA256SUMS.txt`; the automatic updater verifies the archive SHA-256 before applying it. A checksum protects integrity but does not replace a trusted publisher signature, and Windows may show SmartScreen prompts on first launch.
- **Auto-Recovery Watchdog & RunOnce:** If a game crashes or power is lost, controller visibility and original APEX onboard profiles are automatically restored via an armed watchdog and HKCU RunOnce registry protection.
- **Manual Visibility Restoration:** Should you ever need to manually unhide your controller, open the Control Panel or run:
  ```powershell
  ApexSenseBridge.exe restore-controller-visibility
  ```

---

## Code Signing Policy

**Status: the application to the [SignPath Foundation](https://signpath.org) free certificate programme for open source projects is pending.** Until the certificate is issued, the portable release binaries are distributed without an Authenticode signature — verify downloads against `SHA256SUMS.txt`. Once it is issued, releases will carry this notice:

> Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org).

- **What will be signed once the certificate is issued:** `ApexSenseBridge.exe`, `ApexSenseBridgeTray.exe`, `ApexSenseBridgeControl.exe`, `ApexSenseBridgeUpdater.exe`, `viiper.exe`, `libVIIPER.dll`, `ApexSenseBridge.Playnite.dll`, the installer's uninstaller and `ApexSenseBridge-Setup.exe`. The files inside `ApexSenseBridge-Update.zip` are the same signed files.
- **What is not signed by this project:** the USBip (usbip-win2) and HidHide installers are bundled unmodified, with their own upstream signatures. `viiper.exe` and `libVIIPER.dll` are built from this repository's patched fork of VIIPER, whose source and patch are published with each release.
- **How builds are verified:** binaries are built from this repository by the GitHub Actions workflow [`release.yml`](.github/workflows/release.yml) and sent to SignPath from that same run, so a signature means the file is the automated build of the tagged source. Build scripts and CI configuration are part of the source and go through the same review. The signed file lists are in [`signpath/`](signpath/).
- **Manual approval:** every signing request of a release (payload, uninstaller, installer) must be approved by hand before anything is signed or published.

| Role | Who |
|---|---|
| Authors (commit directly) | [ReynArts](https://github.com/ReynArts), maintainer and repository owner |
| Reviewers (every contribution from anyone else, such as a pull request) | [ReynArts](https://github.com/ReynArts) |
| Approvers (every signing request) | [ReynArts](https://github.com/ReynArts) |

All team members use multi-factor authentication on SignPath and on GitHub. To check a download yourself, compare its SHA-256 with the checksum file in the release and read its signature with `Get-AuthenticodeSignature .\ApexSenseBridge-Setup.exe`. Report anything suspicious through a [GitHub issue](https://github.com/ReynArts/ApexSenseBridge/issues).

---

## Privacy Policy

ApexSenseBridge Extended runs on your PC. The engine and the virtual DualSense talk to each other over loopback only. The only network connections are the ones below. The two automatic ones (version check and catalogue refresh) carry no name, account, hardware identifier, game list or controller input; everything else happens only when you ask for it.

| When | Where to | What is sent | How to stop it |
|---|---|---|---|
| The Tray starts, or you check for updates in Playnite | GitHub Releases API (`api.github.com/repos/flippo2kk/ApexSenseBridge-Extended`) | No name, account, hardware identifier, game list or controller input; no installation ID. The upstream ReynArts relay (`asb-reports.reynarts.workers.dev`) is **not** contacted. | Block GitHub; updates are the only feature affected |
| The Tray refreshes the game catalogue | `raw.githubusercontent.com`, then `cdn.jsdelivr.net` (the `flippo2kk/ApexSenseBridge-Extended` branch) | A plain download of `supported_games.json`, with no identifier | Block it in your firewall; the catalogue bundled with the app keeps working |
| You send a report from **Settings** > **Send a report** | A GitHub issue draft you open and submit yourself | The text you wrote and, if you ticked them, diagnostics and logs, shown in a preview first. The app does not upload the report; your browser submits it to GitHub only when you press **Submit new issue**. | Do not submit the issue |
| You accept an update | The fork's GitHub Releases | Downloads `ApexSenseBridge-Portable.zip` and `SHA256SUMS.txt` for the release, verifies the archive SHA-256, then replaces the app files and restarts the Tray. Signed installers/update packages, if provided, are still checked before running (Authenticode, product name, version, publisher and file hashes). | Decline the update |

- **No anonymous version statistics:** Extended does not contact the upstream ReynArts relay or send a statistics ID. The legacy **Anonymous version statistics** toggle is hidden and unused; for transparency it remains in old settings files only.
- **Updates:** from 1.2.3 the Tray automatically downloads the release's portable ZIP, verifies its SHA-256 against `SHA256SUMS.txt` and applies it with a progress window. Signed `ApexSenseBridge-Update.zip` (applied through `ApexSenseBridgeUpdater.exe` after Authenticode, product-name, version and hash checks) and signed installers remain supported and take priority if a release provides them. Earlier official builds open the release page for a manual update.
- **Third-party components:** usbip-win2 and HidHide are local drivers and VIIPER is a local USB/IP server. ApexSenseBridge Extended uses them over loopback and does not configure them to contact any remote system. GitHub and jsDelivr apply their own privacy policies to the requests they receive.
- **Local data:** settings, logs and learned game associations stay in `%LOCALAPPDATA%\ApexSenseBridge`. They leave your PC only inside a report you choose to submit yourself.

---

## Diagnostics & CLI

```text
ApexSenseBridge.exe list
ApexSenseBridge.exe diagnose [--all-hid] [--json]
ApexSenseBridge.exe identify [index]
ApexSenseBridge.exe input-status [index] [--seconds N] [--json]
ApexSenseBridge.exe audio-devices [--json]
ApexSenseBridge.exe test-rt [index]
ApexSenseBridge.exe test-trigger [index] [--side lt|rt|both] [--seconds N]
ApexSenseBridge.exe test-rumble [index] [--left 0..255] [--right 0..255] [--seconds N]
ApexSenseBridge.exe test-gyro [index] [--stream] [--seconds N]
ApexSenseBridge.exe test-profile-switch [index] [--target 1..4]
ApexSenseBridge.exe restore-controller-visibility
```

---

## Reporting a Problem

In the Tray, open **Settings** > **Send a report** and pick Bug, Feature or improvement, Unsupported game or Download the logs. The report opens a GitHub issue draft in this fork's repository (`flippo2kk/ApexSenseBridge-Extended`); you can preview diagnostics and logs before submitting. Please also attach:

- `tray_bridge.log` and `tray_detection.log` from `%LocalAppData%\ApexSenseBridge\logs\` (the report only holds the latest lines).
- Whether the controller is on the USB cable or the 2.4 GHz receiver.
- Whether Flydigi Space Station is running or fully closed.
- The game, its executable, and whether Steam Input is disabled for it.

The full checklist is in [Troubleshooting](TROUBLESHOOTING.md#9-what-to-attach-to-a-bug-report).

---

## Building from Source

### Build Requirements

- Windows 10 / 11 x64
- Visual Studio 2022 or 2026 Build Tools (Desktop C++ & Windows SDK)
- MSBuild and .NET Framework 4.6.2 targeting tools for Tray and Playnite
- CMake 3.25+
- Go 1.27.2 on `PATH` for the VIIPER sidecar
- Inno Setup 6 (for packaging)

```powershell
# 1. Build native engine and tests
.\scripts\build-windows.ps1
ctest --test-dir .\build-win -C Release --output-on-failure

# 2. Build both VIIPER backends and package the release
.\scripts\build-viiper-windows.ps1
.\scripts\build-libviiper-windows.ps1
.\scripts\build-installer.ps1
.\scripts\verify-version-consistency.ps1 -CheckArtifacts
```

There is one canonical local Tray executable:
`build-win\Release\ApexSenseBridgeTray.exe`. Files below `obj` are compiler
intermediates and must not be launched; the Tray build removes its intermediate
executable automatically. The repository root never contains runnable copies,
and `dist` is reserved for packaged release artifacts. The portable build
removes its expanded staging directory after creating the ZIP.

Before publishing a tag, follow the clean-VM matrix in
[`RELEASE_CHECKLIST.md`](RELEASE_CHECKLIST.md). The release workflow rejects a
tag/version mismatch, a stale package, a bad checksum or an unsigned payload.

---

## License & Third-Party Notices

- Distributed under the MIT License. See [LICENSE](LICENSE) for details.
- Uses patched components from VIIPER, usbip-win2, and HidHide. See [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
