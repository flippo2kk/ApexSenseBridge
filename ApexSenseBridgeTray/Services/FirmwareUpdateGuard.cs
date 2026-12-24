using ApexSenseBridgeTray.Common;
using System;
using System.Diagnostics;
using System.Threading;

namespace ApexSenseBridgeTray.Services
{
    /// <summary>
    /// Keeps the controller free while a gamepad firmware updater runs, so the
    /// user does not have to fully exit the Tray. Flydigi's desktop Space Station
    /// spawns FirmwareConsole.exe for the actual flash; BurnTool and
    /// hid_boot_command are covered as well. Merely having the Space Station
    /// window open is deliberately NOT treated as firmware activity: the web
    /// app is allowed to run alongside a bridge and is often kept open in the
    /// background.
    ///
    /// Automatic mode starts when a known flasher process appears and ends when
    /// it exits. The web/PWA Space Station performs WebHID flashing inside the
    /// browser (there is no process to watch), so the tray menu also offers a
    /// manual "Pause for gamepad firmware update" hold that uses the same pause
    /// path and is released by the user after flashing.
    ///
    /// Firmware mode stops the bridge, the idle-RGB and dock helpers and
    /// controller scanning (see App.OnFirmwareUpdateModeChanged and the guarded
    /// services). The Tray itself stays running in the notification area.
    /// </summary>
    internal static class FirmwareUpdateGuard
    {
        private const int PollMilliseconds = 350;
        private static readonly object sync = new object();
        private static Timer monitorTimer;
        private static int started;
        private static volatile bool autoDetected;
        private static volatile bool manualHold;
        private static int lastActive;
        private static string detectedSource = string.Empty;

        public static bool IsActive { get { return autoDetected || manualHold; } }
        public static bool AutoDetected { get { return autoDetected; } }
        public static bool ManualHold { get { return manualHold; } }
        public static string DetectedSource { get { return detectedSource ?? string.Empty; } }

        /// <summary>Raised when the combined active state changes (not for every poll).</summary>
        public static event Action<bool> StateChanged;

        public static void Start()
        {
            if (Interlocked.Exchange(ref started, 1) != 0) return;
            try
            {
                monitorTimer = new Timer(Scan, null, 0, PollMilliseconds);
            }
            catch (Exception ex)
            {
                Interlocked.Exchange(ref started, 0);
                try { AppLog.WriteLine("tray_crash.log", "[FirmwareMode] Guard timer start failed: " + ex.Message); } catch { }
            }
        }

        public static void Stop()
        {
            if (Interlocked.Exchange(ref started, 0) == 0) return;
            Timer timer = monitorTimer;
            monitorTimer = null;
            try { if (timer != null) timer.Dispose(); } catch { }
        }

        /// <summary>Fallback pause toggle from the tray menu.</summary>
        public static void SetManualPause(bool value)
        {
            bool changed;
            lock (sync)
            {
                changed = manualHold != value;
                manualHold = value;
            }
            if (changed) Evaluate("manual");
        }

        private static void Scan(object state)
        {
            try
            {
                string source;
                bool found = DetectFirmwareActivity(out source);
                bool changed;
                lock (sync)
                {
                    changed = autoDetected != found ||
                              !string.Equals(detectedSource, source ?? string.Empty, StringComparison.Ordinal);
                    autoDetected = found;
                    detectedSource = source ?? string.Empty;
                }
                if (changed) Evaluate("auto");
            }
            catch
            {
                // A process can exit between enumeration and reading its name;
                // the next poll retries. Never let the guard crash the Tray.
            }
        }

        private static void Evaluate(string reason)
        {
            bool notify;
            bool now;
            lock (sync)
            {
                now = autoDetected || manualHold;
                int nowInt = now ? 1 : 0;
                notify = lastActive != nowInt;
                lastActive = nowInt;
            }
            if (!notify) return;

            try
            {
                AppLog.WriteLine("tray_detection.log",
                    "[FirmwareMode] Guard active=" + (now ? "true" : "false") +
                    " reason=" + reason +
                    " auto=" + autoDetected +
                    " manual=" + manualHold +
                    " source='" + detectedSource + "'.");
            }
            catch { }

            try
            {
                Action<bool> handler = StateChanged;
                if (handler != null) handler(now);
            }
            catch (Exception ex)
            {
                try { AppLog.WriteLine("tray_crash.log", "[FirmwareMode] StateChanged handler failed: " + ex); } catch { }
            }
        }

        private static bool DetectFirmwareActivity(out string source)
        {
            source = string.Empty;
            try
            {
                Process[] processes = Process.GetProcesses();
                try
                {
                    for (int i = 0; i < processes.Length; i++)
                    {
                        string name = null;
                        try { name = processes[i].ProcessName; } catch { }
                        if (IsFirmwareUtilityName(name))
                        {
                            source = "process:" + name;
                            return true;
                        }
                    }
                }
                finally
                {
                    for (int i = 0; i < processes.Length; i++)
                    {
                        try { processes[i].Dispose(); } catch { }
                    }
                }
            }
            catch { }
            return false;
        }

        /// <summary>
        /// Names of Flydigi's firmware/configuration utilities. The always-on
        /// SpaceStationService, xHaptics Engine and HidHideWatchdog are
        /// deliberately not matched: they normally run in the background.
        /// </summary>
        internal static bool IsFirmwareUtilityName(string processName)
        {
            if (string.IsNullOrWhiteSpace(processName)) return false;
            string name = processName.Trim();
            if (name.IndexOf("FirmwareConsole", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (name.IndexOf("BurnTool", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (name.IndexOf("hid_boot_command", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (name.StartsWith("Flydigi", StringComparison.OrdinalIgnoreCase) &&
                name.IndexOf("Space Station", StringComparison.OrdinalIgnoreCase) < 0 &&
                name.IndexOf("Service", StringComparison.OrdinalIgnoreCase) < 0 &&
                name.IndexOf("xHaptics", StringComparison.OrdinalIgnoreCase) < 0 &&
                name.IndexOf("HidHide", StringComparison.OrdinalIgnoreCase) < 0)
            {
                // Future Flydigi flasher/updater with a different executable name.
                return true;
            }
            return false;
        }
    }
}
