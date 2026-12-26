param(
    [string]$TrayAssembly = (Join-Path (Split-Path -Parent $PSScriptRoot) "build-win\Release\ApexSenseBridgeTray.exe")
)

$ErrorActionPreference = "Stop"
if ([Threading.Thread]::CurrentThread.ApartmentState -ne "STA") {
    throw "Run this WPF regression test with Windows PowerShell -STA."
}
$TrayAssembly = (Resolve-Path -LiteralPath $TrayAssembly).Path
Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase
$trayResourceAssembly = [Reflection.Assembly]::LoadFrom($TrayAssembly)
[System.Windows.Application]::ResourceAssembly = $trayResourceAssembly
$app = New-Object ApexSenseBridgeTray.App
$app.InitializeComponent()
[ApexSenseBridgeTray.Common.LocalizationManager]::Initialize("en")
[ApexSenseBridgeTray.Common.ThemeManager]::Initialize()
$flags = [Reflection.BindingFlags]"Instance,NonPublic"
$windowType = [ApexSenseBridgeTray.GameListWindow]
$managerType = [ApexSenseBridgeTray.Services.EngineSessionManager]
$manager = New-Object ApexSenseBridgeTray.Services.EngineSessionManager
$settings = New-Object ApexSenseBridgeTray.Models.TraySettings
$window = $null
function Get-Control([string]$name) { $windowType.GetField($name, $flags).GetValue($window) }
function Call([string]$name, [object[]]$arguments = @()) { $windowType.GetMethod($name, $flags).Invoke($window, $arguments) }
function Get-Names($items) { @($items | ForEach-Object { $_.Name }) -join "," }
try {
    # The window is never shown: OnEffectSettingChanged ignores changes until IsLoaded,
    # so slider moves below never write user settings.
    $window = New-Object ApexSenseBridgeTray.GameListWindow -ArgumentList @(
        (New-Object ApexSenseBridgeTray.Services.CloudGameListService), $settings, $null, $manager, $null, $null, "settings")
    $windowType.GetField("controllerDetection", $flags).GetValue($window).Dispose()
    $windowType.GetField("gamepadNav", $flags).GetValue($window).Stop()
    $count = 0

    # Only the identified model's capabilities are reachable with the D-pad.
    $expected = @{
        "apex4" = "RowTriggerStrength,RowVibrationStrength,RowGyroStrength,RowGyroYawStrength,RowVibrationThreshold,RowGripVibrations,TileSpeakerAudioRouting,RowAudioGain,TileMicrophoneAudioRouting"
        "apex5" = "TileSettingSyncLightbar,RowLightbarBrightness,TileSettingDefaultRgb,BtnDefaultRgbColor,TileSettingZoneEmulation,RowTriggerStrength,RowVibrationStrength,RowVibrationThreshold,RowGripVibrations,TileSettingDockProfileSync,TileSpeakerAudioRouting,RowAudioGain,TileMicrophoneAudioRouting"
        "apex6" = "TileSettingSyncLightbar,RowLightbarBrightness,TileSettingDefaultRgb,BtnDefaultRgbColor,TileSettingApex6Rate2kHz,RowTriggerStrength,RowVibrationStrength,RowGripVibrations,TileSettingDockProfileSync,TileSpeakerAudioRouting,RowAudioGain,TileMicrophoneAudioRouting"
        "disconnected" = "TileSpeakerAudioRouting,RowAudioGain,TileMicrophoneAudioRouting"
    }
    foreach ($status in @("apex4", "apex5", "apex6", "disconnected")) {
        Call "UpdateControllerStatus" @($status)
        $names = Get-Names (Call "GetSettingsCol1Items" @($true))
        if ($names -ne $expected[$status]) { throw "Controller column for ${status}: $names" }
        $count++
    }

    # Without a controller the controller-only rows disappear, while audio
    # routing stays reachable.
    $names = Get-Names (Call "GetSettingsCol1Items" @($true))
    if ($names -match "TileSettingDockProfileSync|TileSettingSyncLightbar|RowTriggerStrength") {
        throw "Controller-only rows stayed navigable without a controller: $names"
    }
    if ($names -notmatch "TileSpeakerAudioRouting") { throw "Audio routing disappeared without a controller: $names" }
    $count++

    # D-pad left/right adjusts the focused slider by one tick, within bounds.
    Call "UpdateControllerStatus" @("apex5")
    $slider = Get-Control "SliderTriggerStrength"
    $row = [Array]::IndexOf((Call "GetSettingsCol1Items" @($true)), (Get-Control "RowTriggerStrength"))
    Call "SetSettingsNav" @([int]1, [int]$row)
    $start = $slider.Value
    Call "OnGamepadLeft"
    if ($slider.Value -ne [Math]::Max(0, $start - 5)) { throw "Left did not lower the slider" }
    Call "OnGamepadRight"; Call "OnGamepadRight"; Call "OnGamepadRight"
    if ($slider.Value -ne 100) { throw "Right did not raise/clamp the slider: $($slider.Value)" }
    if ($windowType.GetField("settingsCol", $flags).GetValue($window) -ne 1) { throw "Slider adjustment switched column" }
    $count++

    # Left on a non-slider row still moves between columns.
    $row = [Array]::IndexOf((Call "GetSettingsCol1Items" @($true)), (Get-Control "RowGripVibrations"))
    Call "SetSettingsNav" @([int]1, [int]$row)
    Call "OnGamepadLeft"
    if ($windowType.GetField("settingsCol", $flags).GetValue($window) -ne 0) { throw "Left did not leave the controller column" }
    $count++

    # Disabling detection removes its criteria from the D-pad path.
    $settings.AutoDetectGames = $false
    Call "UpdateSettingsView"
    $names = Get-Names (Call "GetSettingsCol0Items" @($true))
    if ($names -match "TileSettingAdaptive|TileSettingHaptic") { throw "Disabled criteria are navigable: $names" }
    if ($names -notmatch "BtnOpenControllerTest" -or $names -notmatch "BtnCheckUpdates") { throw "Missing general actions: $names" }
    if ($names -notmatch "TileSettingLanguage,TileSettingDualBridge,TileSettingDualRumbleMirror,BtnOpenControllerTest") {
        throw "Dual bridge toggle is missing from the general column: $names"
    }
    $count++

    # Exercise the title bar and both layouts without showing a window.
    $maximize = Get-Control "BtnMaximize"
    $chrome = [Windows.Shell.WindowChrome]::GetWindowChrome($window)
    if ($chrome.CaptionHeight -le 0 -or -not [Windows.Shell.WindowChrome]::GetIsHitTestVisibleInChrome($maximize)) {
        throw "The caption or the maximize button is not hit-testable"
    }
    $maximize.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent))
    if ($window.WindowState -ne "Maximized") { throw "Maximize button failed" }
    $maximize.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent))
    if ($window.WindowState -ne "Normal") { throw "Restore button failed" }
    $count++

    function Set-TestWidth([int]$width) {
        $root = $window.Content
        $root.Measure([Windows.Size]::new($width, 800))
        $root.Arrange([Windows.Rect]::new(0, 0, $width, 800))
        $root.UpdateLayout()
    }
    $row = [array]::IndexOf((Call "GetSettingsCol1Items" @($true)), (Get-Control "TileSpeakerAudioRouting"))
    Call "SetSettingsNav" @(1, $row)
    Set-TestWidth 1600
    if ([Windows.Controls.Grid]::GetColumn((Get-Control "SettingsDevices")) -ne 2 -or
        (Call "GetFocusedSettingsItem").Name -ne "TileSpeakerAudioRouting") { throw "Wide layout lost audio focus" }
    Call "OnGamepadLeft"
    if ((Get-Control "settingsCol") -ne 1) { throw "Left did not reach controller settings" }
    Call "OnGamepadRight"
    if ((Get-Control "settingsCol") -ne 2) { throw "Right did not reach device settings" }
    $count++
    $row = [array]::IndexOf((Call "GetDeviceItems" @($true)), (Get-Control "BtnCheckUpdates"))
    Call "SetSettingsNav" @(2, $row)
    Set-TestWidth 964
    if ([Windows.Controls.Grid]::GetColumn((Get-Control "SettingsDevices")) -ne 1 -or
        (Get-Control "settingsCol") -ne 0 -or (Call "GetFocusedSettingsItem").Name -ne "BtnCheckUpdates") {
        throw "Restoring the compact layout lost diagnostics focus"
    }
    if (-not (Get-Control "BtnCheckUpdates").Content) { throw "Resizing cleared localized button text" }
    $count++

    # Home row 0: action tiles, replaced by recovery buttons when a session awaits a decision.
    if ((Get-Names (Call "GetDashboardActionItems" @($true))) -ne "") { throw "Hidden home tab is navigable" }
    Call "SetCurrentTab" @([int]0)
    $names = Get-Names (Call "GetDashboardActionItems" @($true))
    if ($names -ne "TileManualBridge,TileDualBridge,TileJumpGames,TileJumpLearned") { throw "Home actions: $names" }
    if ((Get-Control "TileDualBridge") -eq $null -or (Get-Control "TileSettingDualBridge") -eq $null) {
        throw "Dual bridge tiles are missing"
    }
    (Get-Control "PnlSessionRecovery").Visibility = "Visible"
    $names = Get-Names (Call "GetDashboardActionItems" @($true))
    if ($names -ne "BtnResumeSession,BtnDismissRecovery") { throw "Recovery actions: $names" }
    (Get-Control "PnlSessionRecovery").Visibility = "Collapsed"
    $count++

    # View cycles the certified-games filter.
    Call "CycleGameFilter"
    if ((Get-Control "RadMyGames").IsChecked -ne $true) { throw "View did not advance the filter to My games" }
    Call "CycleGameFilter"
    if ((Get-Control "RadAdaptive").IsChecked -ne $true) { throw "View did not advance the filter" }
    Call "CycleGameFilter"; Call "CycleGameFilter"
    if ((Get-Control "RadExcluded").IsChecked -ne $true) { throw "View did not reach the Excluded filter" }
    Call "CycleGameFilter"
    if ((Get-Control "RadAll").IsChecked -ne $true) { throw "Filter cycle did not wrap" }
    $count++

    Write-Output "PASS: $count gamepad navigation scenarios; no user settings written."
} finally {
    if ($window) { $window.Close() }
    ([Threading.Timer]$managerType.GetField("healthTimer", $flags).GetValue($manager)).Dispose()
    $app.Shutdown()
}
