using ApexSenseBridge.Common;
using ApexSenseBridgeTray.Services;
using System;
using System.Collections.Generic;
using System.IO;
using System.Web.Script.Serialization;

namespace ApexSenseBridgeTray.Models
{
    public sealed class ControllerCalibration
    {
        public int TriggerStrengthPercent { get; set; } = 100;
        public int VibrationStrengthPercent { get; set; } = 100;
        public int HapticThresholdPercent { get; set; } = 12;
        public bool EnableRumble { get; set; } = true;
        public bool SyncLightbar { get; set; }
        // Upper limit for the synchronized lightbar. The engine uses the lower
        // of this and the brightness saved in Flydigi Space Station.
        public int LightbarBrightnessPercent { get; set; } = 100;
        public int GyroStrengthPercent { get; set; } = 100;
        public int GyroYawStrengthPercent { get; set; } = 100;

        internal void Normalize(string model, int vibrationMaximum)
        {
            TriggerStrengthPercent = Math.Max(0, Math.Min(TraySettings.MaximumTriggerStrength(model), TriggerStrengthPercent));
            VibrationStrengthPercent = Math.Max(0, Math.Min(vibrationMaximum, VibrationStrengthPercent));
            HapticThresholdPercent = model == "apex6" ? 0 : Math.Max(0, Math.Min(95, HapticThresholdPercent));
            SyncLightbar = (model == "apex5" || model == "apex6") && SyncLightbar;
            LightbarBrightnessPercent = model == "apex5" || model == "apex6" ? Math.Max(0, Math.Min(100, LightbarBrightnessPercent)) : 100;
            GyroStrengthPercent = model == "apex4" ? Math.Max(25, Math.Min(400, GyroStrengthPercent)) : 100;
            GyroYawStrengthPercent = model == "apex4" ? Math.Max(25, Math.Min(400, GyroYawStrengthPercent)) : 100;
        }
    }

    public sealed class GameTuning
    {
        public int TriggerStrengthPercent { get; set; }
        public int VibrationStrengthPercent { get; set; }
        public int HapticThresholdPercent { get; set; }

        public GameTuning()
        {
            TriggerStrengthPercent = 100;
            VibrationStrengthPercent = 100;
            HapticThresholdPercent = 12;
        }

        public GameTuning Clone()
        {
            return new GameTuning
            {
                TriggerStrengthPercent = Math.Max(0, Math.Min(TraySettings.Apex6MaximumTriggerStrength, TriggerStrengthPercent)),
                VibrationStrengthPercent = Math.Max(0, Math.Min(200, VibrationStrengthPercent)),
                HapticThresholdPercent = Math.Max(0, Math.Min(95, HapticThresholdPercent))
            };
        }
    }

    public class TraySettings
    {
        internal const int Apex6MaximumTriggerStrength = 200;
        public const string DefaultRgbColorHex = "#003791";

        public bool AutoDetectGames { get; set; }
        public bool TriggerOnAdaptiveTriggers { get; set; }
        public bool TriggerOnHapticFeedback { get; set; }
        public bool EnableNotifications { get; set; }
        public string SeasonalTheme { get; set; } = "Auto";
        public bool HideRecentGames { get; set; }
        // Check GitHub for a newer release silently when the Tray starts.
        public bool CheckUpdatesOnStartup { get; set; }
        // Keep a per-user HKCU Run entry that starts the Tray in the notification area.
        public bool LaunchAtStartup { get; set; }
        // Enable forced manual activation automatically when the Tray starts.
        public bool StartBridgeAtStartup { get; set; }
        public bool EnableRumble { get; set; }
        public bool SyncLightbar { get; set; }
        // Default RGB color for the APEX 5 / APEX 6 Pro lightbar. It is used by
        // the idle helper when no bridge runs and as the bridge's fallback
        // color; per-game overrides below are independent of SyncLightbar.
        public bool DefaultRgbEnabled { get; set; }
        public string DefaultRgbColor { get; set; }
        // Per-game RGB overrides keyed by normalized title and/or display title.
        public Dictionary<string, string> GameRgbColors { get; set; }
        // Show the active onboard Apex profile (1..4) as one large digit on a
        // connected Flydigi Charging Dock 2 Pro.
        public bool DockProfileSyncEnabled { get; set; }
        public bool ZoneEmulation { get; set; }
        public bool Apex6Rate2kHz { get; set; }
        // Experimental: when on, every bridge session uses the engine's
        // bridge-dual command so two connected APEX controllers are bridged at
        // once (one falls back to a single bridge). On by default in the
        // experimental dual-bridge build; the user can turn it off.
        public bool DualBridgeEnabled { get; set; }
        // Experimental dual bridge: mirror rumble from one virtual DualSense to
        // the other when only one controller receives it (games such as
        // Fortnite rumble only the primary pad). On by default.
        public bool DualRumbleMirrorEnabled { get; set; }
        // APEX 6: hold LM/RM, M1-M4, FN (quick profile switch) or TURBO and
        // move a stick to drive the virtual DualSense touchpad.
        // "center" = one touch from the centre, "split" = left stick left side
        // and right stick right side, "off" = disabled.
        public string TouchpadStickMode { get; set; }
        // Which expansion buttons arm the stick touchpad: one or several of
        // M1..M4, LM, RM, FN, TURBO. Canonical comma-separated list; "none"
        // means no button arms it (the mode "off" is preferred for disabling).
        public string TouchpadStickButtons { get; set; }
        // How the selected modifier button(s) activate the stick touchpad:
        // "hold" = active only while a selected button is held (default),
        // "toggle" = a fresh press switches it on/off; the button can be
        // released and the touchpad stays armed until pressed again.
        public string TouchpadStickActivation { get; set; }
        // Per-model stick-touchpad preferences, keyed by verified model
        // ("apex5", "apex6"). The legacy scalar fields above remain for
        // migration and as the CLI fallback; the UI and live tuning read the
        // entry of the currently connected model.
        public Dictionary<string, string> TouchpadStickModesByModel { get; set; }
        public Dictionary<string, string> TouchpadStickButtonsByModel { get; set; }
        public Dictionary<string, string> TouchpadStickActivationsByModel { get; set; }
        public int HapticThresholdPercent { get; set; }
        public int TriggerStrengthPercent { get; set; }
        public int VibrationStrengthPercent { get; set; }
        public bool SpeakerAudioRoutingEnabled { get; set; }
        public string SpeakerAudioOutputDeviceId { get; set; }
        public int SpeakerAudioGainPercent { get; set; }
        public bool MicrophoneAudioRoutingEnabled { get; set; }
        public string MicrophoneAudioDeviceId { get; set; }
        public int Apex4GyroStrengthPercent { get; set; }
        public int Apex4GyroYawStrengthPercent { get; set; }
        public Dictionary<string, string> GameExecutables { get; set; }
        public int InitializationTimeoutSeconds { get; set; }
        // Manual bridge mode describes the current process session, not a
        // durable preference. Persisting it leaves automatic detection paused
        // after a Tray restart without recreating the manual engine session.
        [ScriptIgnore]
        public string ForcedProfile { get; set; }
        public string Language { get; set; }
        // Last game process selected in the Trigger Effect Studio. Passed to the
        // bridge so only that game's custom trigger profiles are applied.
        public string TriggerStudioGameProcess { get; set; }
        public bool SendVersionStats { get; set; }
        public string InstallId { get; set; }
        public string StatisticsOptOutApplied { get; set; }
        // The support callout is introduced once, then never again.
        public bool SupportHintShown { get; set; }
        public bool ExtendedVibrationAcknowledged { get; set; }
        public List<string> ExcludedGames { get; set; }
        public List<string> ManualFixAllowedGames { get; set; }
        public Dictionary<string, int> ApexProfileSlots { get; set; }
        public Dictionary<string, GameTuning> GameTunings { get; set; }
        // User-defined game entries. They are persisted with the settings and
        // overlaid onto the certified game list at startup.
        public List<CustomGame> CustomGames { get; set; }
        // Legacy scalar preferences remain for migration, not as an active
        // cross-model calibration. Never persist the last connected model.
        public Dictionary<string, ControllerCalibration> ControllerCalibrations { get; set; }
        public string SelectedControllerKey { get; set; }
        public string UpdateAttemptVersion { get; set; }
        public string UpdatePackageFailedVersion { get; set; }

        public static bool IsCalibrationModel(string model)
        {
            return model == "apex4" || model == "apex5" || model == "apex6";
        }

        internal static int MaximumTriggerStrength(string model)
        {
            return model == "apex6" ? Apex6MaximumTriggerStrength : 100;
        }

        public int MaxVibrationPercent(string model)
        {
            return model == "apex6" && !ExtendedVibrationAcknowledged ? 100 : 200;
        }

        internal static bool CrossesExtendedVibration(string model, double previous, double requested)
        {
            return model == "apex6" && previous <= 100 && requested > 100;
        }

        public ControllerCalibration GetControllerCalibration(string model)
        {
            if (!IsCalibrationModel(model)) return null;
            lock (this)
            {
                if (ControllerCalibrations == null)
                    ControllerCalibrations = new Dictionary<string, ControllerCalibration>();
                ControllerCalibration calibration;
                if (!ControllerCalibrations.TryGetValue(model, out calibration) || calibration == null)
                {
                    // Preserve existing users' strengths/rumble on first migration.
                    // Hardware-specific settings only migrate to their own model.
                    calibration = new ControllerCalibration
                    {
                        TriggerStrengthPercent = TriggerStrengthPercent,
                        VibrationStrengthPercent = VibrationStrengthPercent,
                        HapticThresholdPercent = HapticThresholdPercent,
                        EnableRumble = EnableRumble,
                        SyncLightbar = model == "apex5" && SyncLightbar,
                        GyroStrengthPercent = Apex4GyroStrengthPercent,
                        GyroYawStrengthPercent = Apex4GyroYawStrengthPercent
                    };
                    ControllerCalibrations[model] = calibration;
                }
                calibration.Normalize(model, MaxVibrationPercent(model));
                return calibration;
            }
        }

        internal string BuildControllerCalibrationArguments(GameTuning gameTuning = null)
        {
            lock (this)
            {
                var result = new System.Text.StringBuilder();
                var tuning = gameTuning != null ? gameTuning.Clone() : null;
                foreach (var model in new[] { "apex4", "apex5", "apex6" })
                {
                    var c = GetControllerCalibration(model);
                    int trigger = c.TriggerStrengthPercent;
                    int vibration = c.VibrationStrengthPercent;
                    int threshold = c.HapticThresholdPercent;
                    if (tuning != null)
                    {
                        trigger = Math.Min(MaximumTriggerStrength(model), tuning.TriggerStrengthPercent);
                        vibration = Math.Min(MaxVibrationPercent(model), tuning.VibrationStrengthPercent);
                        if (model != "apex6") threshold = tuning.HapticThresholdPercent;
                    }
                    // A per-game override with nonzero trigger/grip strength
                    // turns that channel on even when the global rumble switch
                    // is off. Conversely, the live tuning below mutes both
                    // channels when neither the global switch nor the game's
                    // tuning enables them.
                    bool perGameEnables = tuning != null &&
                        (tuning.TriggerStrengthPercent > 0 || tuning.VibrationStrengthPercent > 0);
                    // A manual bridge starts under a generic session title, so
                    // its tuning is applied live once the running game is
                    // resolved. Still route rumble when any per-game override
                    // exists so that enabling it for that game can work immediately;
                    // start at zero strength until live tuning arrives.
                    bool unknownGameRouting = tuning == null && !c.EnableRumble &&
                        AnyGameTuningEnablesRumble();
                    bool enableRumble = c.EnableRumble || perGameEnables || unknownGameRouting;
                    int initialTrigger = tuning == null && unknownGameRouting ? 0 : trigger;
                    int initialVibration = tuning == null && unknownGameRouting ? 0 : vibration;
                    result.AppendFormat(System.Globalization.CultureInfo.InvariantCulture,
                        " --controller-calibration {0}:{1}:{2}:{3}:{4}:{5}:{6}:{7}:{8}",
                        model, initialTrigger, initialVibration,
                        threshold, enableRumble ? 1 : 0, c.SyncLightbar ? 1 : 0,
                        c.GyroStrengthPercent, c.GyroYawStrengthPercent, c.LightbarBrightnessPercent);
                }
                return result.ToString();
            }
        }

        private bool AnyGameTuningEnablesRumble()
        {
            if (GameTunings == null) return false;
            foreach (var tuning in GameTunings.Values)
            {
                if (tuning != null &&
                    (tuning.TriggerStrengthPercent > 0 || tuning.VibrationStrengthPercent > 0))
                    return true;
            }
            return false;
        }

        internal SessionTuningChange BuildLiveTuning(string gameTitle, string model)
        {
            if (!IsCalibrationModel(model)) return null;
            var calibration = GetControllerCalibration(model);
            var tuning = GetGameTuning(gameTitle);
            string touchpadModel = TouchpadStickModelKey(model);
            int trigger = tuning != null ? tuning.TriggerStrengthPercent : calibration.TriggerStrengthPercent;
            int vibration = tuning != null ? tuning.VibrationStrengthPercent : calibration.VibrationStrengthPercent;
            vibration = Math.Min(MaxVibrationPercent(model), vibration);
            // The engine starts every session with rumble routing when either
            // the global switch or a per-game setting asks for it. These flags
            // make the effective enable state live: changing the global switch
            // or a per-game override immediately mutes or unmutes the
            // trigger-effect and grip channels without restarting the bridge.
            bool triggerEnabled = calibration.EnableRumble ||
                (tuning != null && tuning.TriggerStrengthPercent > 0);
            bool gripEnabled = calibration.EnableRumble ||
                (tuning != null && tuning.VibrationStrengthPercent > 0);
            return new SessionTuningChange
            {
                TriggerStrengthPercent = (uint)Math.Max(0, Math.Min(MaximumTriggerStrength(model), trigger)),
                VibrationStrengthPercent = (uint)Math.Max(0, Math.Min(200, vibration)),
                TriggerEffectsOff = !triggerEnabled,
                GripMute = !gripEnabled,
                TouchpadStickMode = touchpadModel != null
                    ? TouchpadStickModeOrdinal(GetTouchpadStickMode(touchpadModel))
                    : 0u,
                TouchpadStickButtons = touchpadModel != null
                    ? TouchpadStickButtonBits(GetTouchpadStickButtons(touchpadModel))
                    : 0u,
                TouchpadStickToggle = touchpadModel != null &&
                    string.Equals(GetTouchpadStickActivation(touchpadModel), "toggle", StringComparison.Ordinal)
            };
        }

        public TraySettings()
        {
            AutoDetectGames = true;
            TriggerOnAdaptiveTriggers = true;
            TriggerOnHapticFeedback = true;
            EnableNotifications = true;
            CheckUpdatesOnStartup = true;
            LaunchAtStartup = false;
            StartBridgeAtStartup = false;
            EnableRumble = true;
            SyncLightbar = false;
            DefaultRgbEnabled = false;
            DefaultRgbColor = DefaultRgbColorHex;
            GameRgbColors = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            DockProfileSyncEnabled = true;
            ZoneEmulation = true;
            Apex6Rate2kHz = true;
            DualBridgeEnabled = true;
            DualRumbleMirrorEnabled = true;
            TouchpadStickMode = "center";
            TouchpadStickButtons = DefaultTouchpadStickButtons;
            TouchpadStickActivation = "hold";
            HapticThresholdPercent = 12;
            TriggerStrengthPercent = 100;
            VibrationStrengthPercent = 100;
            SpeakerAudioRoutingEnabled = false;
            SpeakerAudioOutputDeviceId = string.Empty;
            SpeakerAudioGainPercent = 50;
            MicrophoneAudioRoutingEnabled = false;
            MicrophoneAudioDeviceId = string.Empty;
            Apex4GyroStrengthPercent = 100;
            Apex4GyroYawStrengthPercent = 100;
            GameExecutables = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            InitializationTimeoutSeconds = 20;
            ForcedProfile = "none";
            Language = "auto";
            TriggerStudioGameProcess = string.Empty;
            SendVersionStats = true;
            ExcludedGames = new List<string>();
            ManualFixAllowedGames = new List<string>();
            ApexProfileSlots = new Dictionary<string, int>();
            GameTunings = new Dictionary<string, GameTuning>();
            CustomGames = new List<CustomGame>();
        }

        public GameTuning GetGameTuning(string normalizedOrTitle)
        {
            if (string.IsNullOrWhiteSpace(normalizedOrTitle)) return null;
            lock (this)
            {
                if (GameTunings == null) return null;
                foreach (var item in GameTunings)
                {
                    if (item.Value != null &&
                        string.Equals(item.Key, normalizedOrTitle.Trim(), StringComparison.OrdinalIgnoreCase))
                        return item.Value.Clone();
                }
                return null;
            }
        }

        public void SetGameTuning(string normalized, string title, GameTuning tuning)
        {
            lock (this)
            {
                if (GameTunings == null) GameTunings = new Dictionary<string, GameTuning>();
                foreach (var key in new[] { normalized, title })
                {
                    if (string.IsNullOrWhiteSpace(key)) continue;
                    var trimmed = key.Trim();
                    string existing = null;
                    foreach (var current in GameTunings.Keys)
                    {
                        if (string.Equals(current, trimmed, StringComparison.OrdinalIgnoreCase)) { existing = current; break; }
                    }
                    if (existing != null) GameTunings.Remove(existing);
                    if (tuning != null) GameTunings[trimmed] = tuning.Clone();
                }
            }
        }

        // Accepts "#RRGGBB" or "RRGGBB" (whitespace trimmed, hex
        // case-insensitive) and returns the canonical uppercase "#RRGGBB",
        // or an empty string for anything else.
        public static string NormalizeRgbHex(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return string.Empty;
            var trimmed = value.Trim();
            if (trimmed.Length > 0 && trimmed[0] == '#') trimmed = trimmed.Substring(1);
            if (trimmed.Length != 6) return string.Empty;
            for (int i = 0; i < trimmed.Length; i++)
            {
                if (!IsRgbHexDigit(trimmed[i])) return string.Empty;
            }
            return "#" + trimmed.ToUpperInvariant();
        }

        public static bool TryParseRgbHex(string value, out byte r, out byte g, out byte b)
        {
            r = 0;
            g = 0;
            b = 0;
            var normalized = NormalizeRgbHex(value);
            if (normalized.Length != 7) return false;
            r = (byte)((RgbHexValue(normalized[1]) << 4) | RgbHexValue(normalized[2]));
            g = (byte)((RgbHexValue(normalized[3]) << 4) | RgbHexValue(normalized[4]));
            b = (byte)((RgbHexValue(normalized[5]) << 4) | RgbHexValue(normalized[6]));
            return true;
        }

        private static bool IsRgbHexDigit(char value)
        {
            return (value >= '0' && value <= '9') ||
                   (value >= 'a' && value <= 'f') ||
                   (value >= 'A' && value <= 'F');
        }

        private static int RgbHexValue(char value)
        {
            if (value >= '0' && value <= '9') return value - '0';
            if (value >= 'a' && value <= 'f') return value - 'a' + 10;
            return value - 'A' + 10;
        }

        // Looks a game up by normalized identity or display title,
        // case-insensitively. Returns the canonical "#RRGGBB" color or an
        // empty string when no valid override exists.
        public string GetGameRgbColor(string normalizedOrTitle)
        {
            if (string.IsNullOrWhiteSpace(normalizedOrTitle)) return string.Empty;
            var requested = normalizedOrTitle.Trim();
            var normalizedRequest = CloudGameListService.Normalize(requested);
            lock (this)
            {
                if (GameRgbColors == null) return string.Empty;
                foreach (var item in GameRgbColors)
                {
                    if (!string.Equals(item.Key, requested, StringComparison.OrdinalIgnoreCase)) continue;
                    var direct = NormalizeRgbHex(item.Value);
                    if (direct.Length > 0) return direct;
                }
                if (normalizedRequest.Length == 0) return string.Empty;
                foreach (var item in GameRgbColors)
                {
                    if (!string.Equals(item.Key, normalizedRequest, StringComparison.OrdinalIgnoreCase) &&
                        !string.Equals(CloudGameListService.Normalize(item.Key), normalizedRequest,
                                       StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    var matched = NormalizeRgbHex(item.Value);
                    if (matched.Length > 0) return matched;
                }
                return string.Empty;
            }
        }

        // Mirrors SetGameTuning: removes the previous normalized/title aliases,
        // then stores the canonical color under both identities when valid.
        // An empty or invalid color removes the per-game override entirely.
        public void SetGameRgbColor(string normalized, string title, string color)
        {
            var canonical = NormalizeRgbHex(color);
            lock (this)
            {
                if (GameRgbColors == null)
                    GameRgbColors = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                var keys = new List<string>();
                AddRgbColorKey(keys, normalized);
                AddRgbColorKey(keys, title);
                foreach (var key in keys)
                {
                    string existing = null;
                    foreach (var current in GameRgbColors.Keys)
                    {
                        if (string.Equals(current, key, StringComparison.OrdinalIgnoreCase))
                        {
                            existing = current;
                            break;
                        }
                    }
                    if (existing != null) GameRgbColors.Remove(existing);
                }
                if (canonical.Length == 0 || keys.Count == 0) return;
                foreach (var key in keys) GameRgbColors[key] = canonical;
            }
        }

        private static void AddRgbColorKey(List<string> keys, string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return;
            var trimmed = value.Trim();
            foreach (var key in keys)
            {
                if (string.Equals(key, trimmed, StringComparison.OrdinalIgnoreCase)) return;
            }
            keys.Add(trimmed);
        }

        // Null-guards and canonicalizes the persisted RGB fields. Called by
        // Load(); malformed or missing values fall back to the defaults and
        // invalid per-game colors are dropped.
        internal void NormalizeRgbSettings()
        {
            DefaultRgbColor = NormalizeRgbHex(DefaultRgbColor);
            if (DefaultRgbColor.Length == 0) DefaultRgbColor = DefaultRgbColorHex;
            var normalizedGames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (GameRgbColors != null)
            {
                foreach (var item in GameRgbColors)
                {
                    if (string.IsNullOrWhiteSpace(item.Key)) continue;
                    var canonical = NormalizeRgbHex(item.Value);
                    if (canonical.Length == 0) continue;
                    normalizedGames[item.Key.Trim()] = canonical;
                }
            }
            GameRgbColors = normalizedGames;
        }

        public bool IsGameExcluded(string normalizedOrTitle)
        {
            if (string.IsNullOrWhiteSpace(normalizedOrTitle) || ExcludedGames == null) return false;
            foreach (var item in ExcludedGames)
            {
                if (string.Equals(item, normalizedOrTitle, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        public void SetGameExcluded(string normalizedOrTitle, bool excluded)
        {
            if (string.IsNullOrWhiteSpace(normalizedOrTitle)) return;
            if (ExcludedGames == null) ExcludedGames = new List<string>();

            for (int i = ExcludedGames.Count - 1; i >= 0; i--)
            {
                if (string.Equals(ExcludedGames[i], normalizedOrTitle, StringComparison.OrdinalIgnoreCase))
                {
                    if (!excluded)
                    {
                        ExcludedGames.RemoveAt(i);
                    }
                    else
                    {
                        return;
                    }
                }
            }

            if (excluded)
            {
                ExcludedGames.Add(normalizedOrTitle);
            }
        }

        public bool IsManualFixAllowed(string normalized)
        {
            if (string.IsNullOrWhiteSpace(normalized) || ManualFixAllowedGames == null) return false;
            foreach (var item in ManualFixAllowedGames)
            {
                if (string.Equals(item, normalized, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        public void SetManualFixAllowed(string normalized, bool allowed)
        {
            if (string.IsNullOrWhiteSpace(normalized)) return;
            if (ManualFixAllowedGames == null) ManualFixAllowedGames = new List<string>();
            ManualFixAllowedGames.RemoveAll(
                item => string.Equals(item, normalized, StringComparison.OrdinalIgnoreCase));
            if (allowed) ManualFixAllowedGames.Add(normalized);
        }

        public void SetGameExcludedAliases(string normalized, string title, bool excluded)
        {
            SetGameExcluded(normalized, excluded);
            SetGameExcluded(title, excluded);
        }

        public int GetApexProfileSlot(string normalizedOrTitle)
        {
            if (string.IsNullOrWhiteSpace(normalizedOrTitle) || ApexProfileSlots == null)
            {
                return 0;
            }

            foreach (var item in ApexProfileSlots)
            {
                if (string.Equals(item.Key, normalizedOrTitle, StringComparison.OrdinalIgnoreCase))
                {
                    return item.Value >= 1 && item.Value <= 4 ? item.Value : 0;
                }
            }
            return 0;
        }

        public void SetApexProfileSlot(string normalizedOrTitle, int slot)
        {
            if (string.IsNullOrWhiteSpace(normalizedOrTitle)) return;
            if (slot < 0 || slot > 4)
            {
                throw new ArgumentOutOfRangeException("slot", "The Apex profile slot must be between 0 and 4.");
            }
            if (ApexProfileSlots == null)
            {
                ApexProfileSlots = new Dictionary<string, int>();
            }

            string existingKey = null;
            foreach (var key in ApexProfileSlots.Keys)
            {
                if (string.Equals(key, normalizedOrTitle, StringComparison.OrdinalIgnoreCase))
                {
                    existingKey = key;
                    break;
                }
            }
            if (existingKey != null) ApexProfileSlots.Remove(existingKey);
            if (slot != 0) ApexProfileSlots[normalizedOrTitle.Trim()] = slot;
        }

        public string EnsureInstallId()
        {
            string id;
            bool created = false;
            lock (this)
            {
                Guid parsed;
                if (string.IsNullOrEmpty(InstallId) || InstallId.Length != 32 ||
                    !Guid.TryParseExact(InstallId, "N", out parsed))
                {
                    InstallId = Guid.NewGuid().ToString("N");
                    created = true;
                }
                id = InstallId;
            }
            if (created) Save();
            return id;
        }

        public void SetSendVersionStats(bool enabled)
        {
            lock (this)
            {
                SendVersionStats = enabled;
                if (!enabled) InstallId = null;
            }
        }

        public bool ApplyInstallerStatisticsChoice(string installerToken)
        {
            lock (this)
            {
                if (!InstallerChoices.ShouldApplyStatisticsOptOut(
                        installerToken, StatisticsOptOutApplied))
                {
                    return false;
                }
                SendVersionStats = false;
                InstallId = null;
                StatisticsOptOutApplied = installerToken.Trim();
                return true;
            }
        }

        public bool IsUpdatePackageBlocked(string version)
        {
            string normalized = UpdateLaunchPolicy.NormalizeVersion(version);
            lock (this)
            {
                return normalized != null && normalized == UpdateLaunchPolicy.NormalizeVersion(UpdatePackageFailedVersion);
            }
        }

        public void BeginUpdateAttempt(string version)
        {
            lock (this)
            {
                UpdateAttemptVersion = UpdateLaunchPolicy.NormalizeVersion(version);
            }
        }

        public void AbandonUpdateAttempt()
        {
            lock (this)
            {
                UpdateAttemptVersion = null;
            }
        }

        public string ResolveUpdateAttempt(string currentVersion)
        {
            string failed = null;
            lock (this)
            {
                string attempted = UpdateLaunchPolicy.NormalizeVersion(UpdateAttemptVersion);
                if (string.IsNullOrEmpty(UpdateAttemptVersion))
                {
                    return null;
                }
                UpdateAttemptVersion = null;
                if (attempted != null && !UpdateLaunchPolicy.IsSameOrNewer(currentVersion, attempted))
                {
                    UpdatePackageFailedVersion = attempted;
                    failed = attempted;
                }
                else if (attempted != null && IsUpdatePackageBlocked(attempted))
                {
                    UpdatePackageFailedVersion = null;
                }
            }
            return failed;
        }

        internal void ResetTransientState()
        {
            ForcedProfile = "none";
        }

        public string GetGameExecutable(string game)
        {
            var current = GameExecutables;
            if (current == null || string.IsNullOrWhiteSpace(game)) return string.Empty;
            foreach (var entry in current)
                if (string.Equals(entry.Key, game, StringComparison.OrdinalIgnoreCase)) return entry.Value ?? string.Empty;
            return string.Empty;
        }

        public void SetGameExecutable(string game, string executable)
        {
            if (string.IsNullOrWhiteSpace(game)) return;
            var path = string.IsNullOrWhiteSpace(executable) ? string.Empty : NormalizeExecutable(executable);
            if (!string.IsNullOrWhiteSpace(executable) && path == null)
                throw new ArgumentException("Select an absolute .exe path.", "executable");
            var next = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (GameExecutables != null)
                foreach (var item in GameExecutables) next[item.Key] = item.Value;
            next.Remove(game);
            if (path.Length > 0) next[game] = path;
            GameExecutables = next;
        }

        public bool TryGetGameForExecutable(string executable, out string game)
        {
            game = null;
            var path = NormalizeExecutable(executable);
            var current = GameExecutables;
            if (path == null || current == null) return false;
            foreach (var item in current)
            {
                if (!string.Equals(path, NormalizeExecutable(item.Value), StringComparison.OrdinalIgnoreCase)) continue;
                // A path assigned to several games is ambiguous.
                if (game != null) { game = null; return false; }
                game = item.Key;
            }
            return game != null;
        }

        public IReadOnlyList<CustomGame> GetCustomGames()
        {
            lock (this)
            {
                var result = new List<CustomGame>();
                if (CustomGames != null)
                {
                    foreach (var game in CustomGames)
                    {
                        if (game != null) result.Add(game.Clone());
                    }
                }
                result.Sort((left, right) =>
                {
                    int byTitle = string.Compare(left.Title, right.Title, StringComparison.OrdinalIgnoreCase);
                    return byTitle != 0
                        ? byTitle
                        : string.Compare(left.Normalized, right.Normalized, StringComparison.OrdinalIgnoreCase);
                });
                return result;
            }
        }

        public bool TryGetCustomGameForExecutable(string executablePath, out CustomGame game)
        {
            game = null;
            var path = NormalizeExecutable(executablePath);
            if (path == null) return false;
            lock (this)
            {
                if (CustomGames == null) return false;
                foreach (var candidate in CustomGames)
                {
                    if (candidate == null) continue;
                    var candidatePath = NormalizeExecutable(candidate.Executable);
                    if (candidatePath == null ||
                        !string.Equals(path, candidatePath, StringComparison.OrdinalIgnoreCase)) continue;
                    game = candidate.Clone();
                    return true;
                }
            }
            return false;
        }

        public bool AddCustomGame(CustomGame game)
        {
            if (game == null) return false;
            var title = (game.Title ?? string.Empty).Trim();
            var providedNormalized = (game.Normalized ?? string.Empty).Trim();
            var executable = NormalizeExecutable(game.Executable);
            if (title.Length == 0 || providedNormalized.Length == 0 || executable == null) return false;
            var normalized = CloudGameListService.Normalize(title);
            if (normalized.Length == 0) return false;

            lock (this)
            {
                if (CustomGames == null) CustomGames = new List<CustomGame>();
                foreach (var existing in CustomGames)
                {
                    if (existing == null) continue;
                    if (string.Equals(existing.Normalized, normalized, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(CloudGameListService.Normalize(existing.Title), normalized, StringComparison.OrdinalIgnoreCase))
                    {
                        return false;
                    }
                    var existingPath = NormalizeExecutable(existing.Executable);
                    if (existingPath != null &&
                        string.Equals(existingPath, executable, StringComparison.OrdinalIgnoreCase))
                    {
                        return false;
                    }
                }

                var createdUtc = (game.CreatedUtc ?? string.Empty).Trim();
                if (createdUtc.Length == 0)
                {
                    createdUtc = DateTime.UtcNow.ToString(
                        "o", System.Globalization.CultureInfo.InvariantCulture);
                }
                CustomGames.Add(new CustomGame
                {
                    Title = title,
                    Normalized = normalized,
                    Executable = executable,
                    CreatedUtc = createdUtc,
                    LearnedBindingSeeded = game.LearnedBindingSeeded
                });
                return true;
            }
        }

        // Marks that the learned-executable entry for this custom game was
        // seeded, so a binding the user later deletes is not recreated on every
        // dashboard open. Returns true only when the flag actually changed.
        public bool MarkCustomGameLearnedBindingSeeded(string normalized)
        {
            if (string.IsNullOrWhiteSpace(normalized)) return false;
            var requested = normalized.Trim();
            lock (this)
            {
                if (CustomGames == null) return false;
                foreach (var game in CustomGames)
                {
                    if (game == null) continue;
                    if (!string.Equals(game.Normalized, requested, StringComparison.OrdinalIgnoreCase) &&
                        !string.Equals(CloudGameListService.Normalize(game.Title), requested, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    if (game.LearnedBindingSeeded) return false;
                    game.LearnedBindingSeeded = true;
                    return true;
                }
            }
            return false;
        }

        public bool RemoveCustomGame(string normalized)
        {
            if (string.IsNullOrWhiteSpace(normalized)) return false;
            var requested = normalized.Trim();
            lock (this)
            {
                if (CustomGames == null) return false;
                var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { requested };
                AddCleanupKey(keys, CloudGameListService.Normalize(requested));
                bool removed = false;
                for (int i = CustomGames.Count - 1; i >= 0; i--)
                {
                    var game = CustomGames[i];
                    if (game == null) continue;
                    if (!string.Equals(game.Normalized, requested, StringComparison.OrdinalIgnoreCase) &&
                        !string.Equals(CloudGameListService.Normalize(game.Title), requested, StringComparison.OrdinalIgnoreCase) &&
                        !string.Equals(game.Title, requested, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    AddCleanupKey(keys, game.Normalized);
                    AddCleanupKey(keys, CloudGameListService.Normalize(game.Normalized));
                    AddCleanupKey(keys, game.Title);
                    AddCleanupKey(keys, CloudGameListService.Normalize(game.Title));
                    CustomGames.RemoveAt(i);
                    removed = true;
                }
                if (!removed) return false;

                if (GameTunings != null) RemoveDictionaryKeys(GameTunings, keys);
                if (ApexProfileSlots != null) RemoveDictionaryKeys(ApexProfileSlots, keys);
                if (ExcludedGames != null)
                    ExcludedGames.RemoveAll(item => item != null && keys.Contains(item.Trim()));
                if (ManualFixAllowedGames != null)
                    ManualFixAllowedGames.RemoveAll(item => item != null && keys.Contains(item.Trim()));
                if (GameExecutables != null) RemoveDictionaryKeys(GameExecutables, keys);
                if (GameRgbColors != null) RemoveDictionaryKeys(GameRgbColors, keys);
                return true;
            }
        }

        private static void AddCleanupKey(HashSet<string> keys, string value)
        {
            if (!string.IsNullOrWhiteSpace(value)) keys.Add(value.Trim());
        }

        private static void RemoveDictionaryKeys<TValue>(
            Dictionary<string, TValue> values, HashSet<string> keys)
        {
            var stale = new List<string>();
            foreach (var key in values.Keys)
            {
                if (keys.Contains(key)) stale.Add(key);
            }
            foreach (var key in stale) values.Remove(key);
        }

        private static string NormalizeExecutable(string path)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(path) || !Path.IsPathRooted(path) ||
                    !string.Equals(Path.GetExtension(path), ".exe", StringComparison.OrdinalIgnoreCase)) return null;
                return Path.GetFullPath(path.Trim());
            }
            catch { return null; }
        }

        // Drops malformed persisted entries and restores the canonical normalized
        // identity of custom games. Older settings files may lack CreatedUtc or
        // contain stray whitespace around user-edited values.
        internal static List<CustomGame> NormalizeCustomGames(IEnumerable<CustomGame> customGames)
        {
            var result = new List<CustomGame>();
            if (customGames == null) return result;
            var seenNormalized = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var seenExecutables = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var source in customGames)
            {
                if (source == null) continue;
                var title = (source.Title ?? string.Empty).Trim();
                var executable = NormalizeExecutable(source.Executable);
                var normalized = CloudGameListService.Normalize(title);
                if (title.Length == 0 || executable == null || normalized.Length == 0) continue;
                if (!seenNormalized.Add(normalized)) continue;
                if (!seenExecutables.Add(executable)) continue;
                result.Add(new CustomGame
                {
                    Title = title,
                    Normalized = normalized,
                    Executable = executable,
                    CreatedUtc = (source.CreatedUtc ?? string.Empty).Trim(),
                    LearnedBindingSeeded = source.LearnedBindingSeeded
                });
            }
            return result;
        }

        private static string SettingsFilePath
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                                    "ApexSenseBridge", "tray_settings.json");
            }
        }

        public static TraySettings Load()
        {
            try
            {
                var path = SettingsFilePath;
                if (File.Exists(path))
                {
                    var json = File.ReadAllText(path);
                    var serializer = new JavaScriptSerializer();
                    var settings = serializer.Deserialize<TraySettings>(json);
                    if (settings != null)
                    {
                        settings.ResetTransientState();
                        settings.TouchpadStickMode = NormalizeTouchpadStickMode(settings.TouchpadStickMode);
                        settings.TouchpadStickButtons = NormalizeTouchpadStickButtons(settings.TouchpadStickButtons);
                        settings.TouchpadStickActivation = NormalizeTouchpadStickActivation(settings.TouchpadStickActivation);
                        settings.EnsureTouchpadStickByModelDefaults();
                        settings.TriggerStrengthPercent = Math.Max(0, Math.Min(100, settings.TriggerStrengthPercent));
                        settings.VibrationStrengthPercent = Math.Max(0, Math.Min(200, settings.VibrationStrengthPercent));
                        settings.Apex4GyroStrengthPercent = Math.Max(25, Math.Min(400, settings.Apex4GyroStrengthPercent));
                        settings.Apex4GyroYawStrengthPercent = Math.Max(25, Math.Min(400, settings.Apex4GyroYawStrengthPercent));
                        settings.HapticThresholdPercent = Math.Max(0, Math.Min(95, settings.HapticThresholdPercent));
                        settings.SpeakerAudioGainPercent = Math.Max(0, Math.Min(200, settings.SpeakerAudioGainPercent));
                        if (settings.SpeakerAudioOutputDeviceId == null) settings.SpeakerAudioOutputDeviceId = string.Empty;
                        if (settings.MicrophoneAudioDeviceId == null) settings.MicrophoneAudioDeviceId = string.Empty;
                        if (settings.TriggerStudioGameProcess == null) settings.TriggerStudioGameProcess = string.Empty;
                        if (settings.GameExecutables == null) settings.GameExecutables = new Dictionary<string, string>();
                        if (settings.ExcludedGames == null) settings.ExcludedGames = new List<string>();
                        if (settings.ManualFixAllowedGames == null) settings.ManualFixAllowedGames = new List<string>();
                        if (settings.ApexProfileSlots == null)
                        {
                            settings.ApexProfileSlots = new Dictionary<string, int>();
                        }
                        if (settings.GameTunings == null) settings.GameTunings = new Dictionary<string, GameTuning>();
                        if (settings.CustomGames == null) settings.CustomGames = new List<CustomGame>();
                        settings.CustomGames = NormalizeCustomGames(settings.CustomGames);
                        settings.NormalizeRgbSettings();
                        return settings;
                    }
                }
            }
            catch
            {
            }
            return new TraySettings();
        }

        public void Save()
        {
            try
            {
                var path = SettingsFilePath;
                var dir = Path.GetDirectoryName(path);
                if (!Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                string json;
                lock (this) json = new JavaScriptSerializer().Serialize(this);
                File.WriteAllText(path, json);
            }
            catch
            {
            }
        }

        internal static string NormalizeTouchpadStickMode(string mode)
        {
            switch ((mode ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "off": return "off";
                case "split":
                case "sides": return "split";
                case "center":
                default: return "center";
            }
        }

        // "hold" keeps the legacy behavior (touchpad active only while a selected
        // modifier button is held). "toggle" makes a fresh press switch the
        // stick touchpad on/off until the next press.
        internal static string NormalizeTouchpadStickActivation(string value)
        {
            switch ((value ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "toggle":
                case "press":
                case "tap":
                case "click":
                case "switch":
                    return "toggle";
                case "hold":
                case "held":
                default:
                    return "hold";
            }
        }

        private static readonly string[] TouchpadStickButtonNames =
            { "M1", "M2", "M3", "M4", "LM", "RM", "FN", "TURBO" };

        internal static string DefaultTouchpadStickButtons
        {
            get { return string.Join(",", TouchpadStickButtonNames); }
        }

        // Accepts "all", "none" or a comma/semicolon/space/plus separated list
        // of button names (case-insensitive). Returns canonical order, "none"
        // when nothing is selected, or all buttons when the value is empty or
        // has no recognizable names (legacy settings used all buttons).
        internal static string NormalizeTouchpadStickButtons(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return DefaultTouchpadStickButtons;
            var tokens = value.Split(new[] { ',', ';', ' ', '\t', '\r', '\n', '+', '|' },
                StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length == 1 && string.Equals(tokens[0].Trim(), "all", StringComparison.OrdinalIgnoreCase))
                return DefaultTouchpadStickButtons;
            bool none = false;
            var selected = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string raw in tokens)
            {
                string token = raw.Trim();
                if (token.Length == 0) continue;
                if (string.Equals(token, "none", StringComparison.OrdinalIgnoreCase)) { none = true; continue; }
                if (string.Equals(token, "all", StringComparison.OrdinalIgnoreCase))
                {
                    foreach (string name in TouchpadStickButtonNames) selected.Add(name);
                    continue;
                }
                foreach (string name in TouchpadStickButtonNames)
                {
                    if (string.Equals(token, name, StringComparison.OrdinalIgnoreCase))
                    {
                        selected.Add(name);
                        break;
                    }
                }
            }
            if (selected.Count == 0) return none ? "none" : DefaultTouchpadStickButtons;
            var ordered = new List<string>();
            foreach (string name in TouchpadStickButtonNames)
            {
                if (selected.Contains(name)) ordered.Add(name);
            }
            return string.Join(",", ordered);
        }

        internal static bool TouchpadStickButtonSelected(string value, string buttonName)
        {
            string normalized = NormalizeTouchpadStickButtons(value);
            if (normalized == "none") return false;
            foreach (string name in normalized.Split(','))
            {
                if (string.Equals(name, buttonName, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        // Wire encoding shared with SessionTuning: 0 = Off, 1 = Center, 2 = Split.
        internal static uint TouchpadStickModeOrdinal(string mode)
        {
            switch (NormalizeTouchpadStickMode(mode))
            {
                case "off": return 0u;
                case "split": return 2u;
                default: return 1u;
            }
        }

        // Wire encoding shared with SessionTuning: bits 0..7 = M1,M2,M3,M4,LM,RM,FN,TURBO.
        internal static uint TouchpadStickButtonBits(string value)
        {
            uint bits = 0u;
            string normalized = NormalizeTouchpadStickButtons(value);
            if (normalized == "none") return 0u;
            foreach (string name in normalized.Split(','))
            {
                switch (name.Trim().ToUpperInvariant())
                {
                    case "M1": bits |= 1u << 0; break;
                    case "M2": bits |= 1u << 1; break;
                    case "M3": bits |= 1u << 2; break;
                    case "M4": bits |= 1u << 3; break;
                    case "LM": bits |= 1u << 4; break;
                    case "RM": bits |= 1u << 5; break;
                    case "FN": bits |= 1u << 6; break;
                    case "TURBO": bits |= 1u << 7; break;
                }
            }
            return bits;
        }

        // Only APEX 5 and APEX 6 / 6 Pro expose the expansion buttons used by
        // the stick touchpad. APEX 4 must not show (or apply) these settings.
        internal static string TouchpadStickModelKey(string model)
        {
            switch ((model ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "apex5": return "apex5";
                case "apex6": return "apex6";
                default: return null;
            }
        }

        internal void EnsureTouchpadStickByModelDefaults()
        {
            TouchpadStickMode = NormalizeTouchpadStickMode(TouchpadStickMode);
            TouchpadStickButtons = NormalizeTouchpadStickButtons(TouchpadStickButtons);
            TouchpadStickActivation = NormalizeTouchpadStickActivation(TouchpadStickActivation);
            if (TouchpadStickModesByModel == null)
                TouchpadStickModesByModel = new Dictionary<string, string>();
            if (TouchpadStickButtonsByModel == null)
                TouchpadStickButtonsByModel = new Dictionary<string, string>();
            if (TouchpadStickActivationsByModel == null)
                TouchpadStickActivationsByModel = new Dictionary<string, string>();
            foreach (string model in new[] { "apex5", "apex6" })
            {
                string mode;
                TouchpadStickModesByModel[model] =
                    TouchpadStickModesByModel.TryGetValue(model, out mode) && !string.IsNullOrWhiteSpace(mode)
                        ? NormalizeTouchpadStickMode(mode)
                        : TouchpadStickMode;
                string buttons;
                TouchpadStickButtonsByModel[model] =
                    TouchpadStickButtonsByModel.TryGetValue(model, out buttons) && !string.IsNullOrWhiteSpace(buttons)
                        ? NormalizeTouchpadStickButtons(buttons)
                        : TouchpadStickButtons;
                string activation;
                TouchpadStickActivationsByModel[model] =
                    TouchpadStickActivationsByModel.TryGetValue(model, out activation) && !string.IsNullOrWhiteSpace(activation)
                        ? NormalizeTouchpadStickActivation(activation)
                        : TouchpadStickActivation;
            }
        }

        internal string GetTouchpadStickMode(string model)
        {
            string key = TouchpadStickModelKey(model);
            string value;
            if (key != null && TouchpadStickModesByModel != null &&
                TouchpadStickModesByModel.TryGetValue(key, out value) &&
                !string.IsNullOrWhiteSpace(value))
            {
                return NormalizeTouchpadStickMode(value);
            }
            return NormalizeTouchpadStickMode(TouchpadStickMode);
        }

        internal string GetTouchpadStickButtons(string model)
        {
            string key = TouchpadStickModelKey(model);
            string value;
            if (key != null && TouchpadStickButtonsByModel != null &&
                TouchpadStickButtonsByModel.TryGetValue(key, out value) &&
                !string.IsNullOrWhiteSpace(value))
            {
                return NormalizeTouchpadStickButtons(value);
            }
            return NormalizeTouchpadStickButtons(TouchpadStickButtons);
        }

        internal void SetTouchpadStickMode(string model, string mode)
        {
            string key = TouchpadStickModelKey(model);
            if (key == null) return;
            EnsureTouchpadStickByModelDefaults();
            string normalized = NormalizeTouchpadStickMode(mode);
            TouchpadStickModesByModel[key] = normalized;
            TouchpadStickMode = normalized; // legacy / CLI fallback mirrors last edit
        }

        internal void SetTouchpadStickButtons(string model, string value)
        {
            string key = TouchpadStickModelKey(model);
            if (key == null) return;
            EnsureTouchpadStickByModelDefaults();
            string normalized = NormalizeTouchpadStickButtons(value);
            TouchpadStickButtonsByModel[key] = normalized;
            TouchpadStickButtons = normalized; // legacy / CLI fallback mirrors last edit
        }

        internal string GetTouchpadStickActivation(string model)
        {
            string key = TouchpadStickModelKey(model);
            string value;
            if (key != null && TouchpadStickActivationsByModel != null &&
                TouchpadStickActivationsByModel.TryGetValue(key, out value) &&
                !string.IsNullOrWhiteSpace(value))
            {
                return NormalizeTouchpadStickActivation(value);
            }
            return NormalizeTouchpadStickActivation(TouchpadStickActivation);
        }

        internal void SetTouchpadStickActivation(string model, string value)
        {
            string key = TouchpadStickModelKey(model);
            if (key == null) return;
            EnsureTouchpadStickByModelDefaults();
            string normalized = NormalizeTouchpadStickActivation(value);
            TouchpadStickActivationsByModel[key] = normalized;
            TouchpadStickActivation = normalized; // legacy / CLI fallback mirrors last edit
        }
    }

    internal static class UpdateLaunchPolicy
    {
        internal const string UpdaterFileName = "ApexSenseBridgeUpdater.exe";
        internal const long MaxPackageBytes = 200L * 1024 * 1024;

        internal static string NormalizeVersion(string version)
        {
            Version parsed;
            if (string.IsNullOrWhiteSpace(version) ||
                !Version.TryParse(version.Trim().TrimStart('v', 'V'), out parsed))
            {
                return null;
            }
            return string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "{0}.{1}.{2}", parsed.Major, parsed.Minor, Math.Max(parsed.Build, 0));
        }

        internal static bool IsSameOrNewer(string candidate, string reference)
        {
            Version left;
            Version right;
            return Version.TryParse(NormalizeVersion(candidate), out left) &&
                   Version.TryParse(NormalizeVersion(reference), out right) &&
                   left >= right;
        }

        internal static bool ShouldTryPackage(string packageUrl, string latestVersion,
            string failedVersion, bool updaterPresent, bool enginePresent)
        {
            string latest = NormalizeVersion(latestVersion);
            return !string.IsNullOrWhiteSpace(packageUrl) &&
                   latest != null &&
                   latest != NormalizeVersion(failedVersion) &&
                   updaterPresent &&
                   enginePresent;
        }

        internal static string BuildUpdaterArguments(string packagePath, string installDirectory,
            string version, int waitProcessId)
        {
            string expected = NormalizeVersion(version);
            if (expected == null || waitProcessId <= 0 ||
                !IsQuotablePath(packagePath) || !IsQuotablePath(installDirectory))
            {
                return null;
            }
            string trimmedDirectory = installDirectory.TrimEnd('\\', '/');
            if (trimmedDirectory.Length < 3)
            {
                return null;
            }
            return string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "--package \"{0}\" --install-dir \"{1}\" --expected-version {2} --wait-pid {3} --relaunch-tray",
                packagePath, trimmedDirectory, expected, waitProcessId);
        }

        private static bool IsQuotablePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return false;
            }
            foreach (char c in path)
            {
                if (c == '"' || c < ' ')
                {
                    return false;
                }
            }
            try
            {
                return Path.IsPathRooted(path);
            }
            catch (ArgumentException)
            {
                return false;
            }
        }
    }
}
