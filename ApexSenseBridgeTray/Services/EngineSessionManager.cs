using ApexSenseBridge.Common;
using ApexSenseBridgeTray.Common;
using ApexSenseBridgeTray.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Threading;

namespace ApexSenseBridgeTray.Services
{
    public class EngineSessionManager
    {
        private const string HidHideBusyMarker = "HidHide is busy: ";
        private const string HidHideFilterMissingMarker = "HidHide filter missing: ";
        private const string SpaceStationProxyUnverifiedMarker = "Space Station virtual gamepad unverified: ";
        // Engine waits up to 10 s for the HidHide control device on top of its normal startup.
        private const int MinimumInitializationSeconds = 30;
        private const int ManualBridgeReconnectAllowanceSeconds = 45;
        // bridge-dual starts its children one after the other so their virtual
        // DualSense readiness probes cannot claim each other's device.
        private const int DualBridgeStartupAllowanceSeconds = 30;
        private static readonly Regex ExecutableInParentheses =
            new Regex(@"\(([^()\s]+\.exe)\)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        // Recognizes the engine's "HidHide control device is held by another application" failure.
        internal static bool TryParseHidHideBusy(string reason, out string[] executables)
        {
            executables = new string[0];
            if (string.IsNullOrEmpty(reason)) return false;
            int marker = reason.IndexOf(HidHideBusyMarker, StringComparison.Ordinal);
            if (marker < 0) return false;
            var found = new List<string>();
            foreach (Match match in ExecutableInParentheses.Matches(reason.Substring(marker + HidHideBusyMarker.Length)))
                if (!found.Contains(match.Groups[1].Value)) found.Add(match.Groups[1].Value);
            executables = found.ToArray();
            return true;
        }

        internal static string IsolationFailureKey(string reason)
        {
            if (string.IsNullOrEmpty(reason)) return null;
            if (reason.IndexOf(HidHideFilterMissingMarker, StringComparison.Ordinal) >= 0) return "Loc_HidHideFilterMissing";
            if (reason.IndexOf(SpaceStationProxyUnverifiedMarker, StringComparison.Ordinal) >= 0) return "Loc_SpaceStationProxyUnverified";
            return null;
        }

        public bool CanRetryHidHideBusy
        {
            get
            {
                string[] ignored;
                lock (syncLock)
                    return failed && !isStarting && !isStopping && activeSession == null &&
                           activeGameTitle != null && activeProfileName != null &&
                           TryParseHidHideBusy(lastReason, out ignored);
            }
        }

        public bool RetryLastStart(TraySettings settings, out string error)
        {
            string game, profile, triggerProcess;
            int slot;
            lock (syncLock)
            {
                game = activeGameTitle; profile = activeProfileName; slot = activeApexSlot;
                triggerProcess = activeTriggerProcess;
            }
            if (game == null || profile == null) { error = "Loc_RecoveryBusy"; return false; }
            return StartSession(game, profile, settings, slot, out error, out _, triggerProcess);
        }

        private const string EngineSessionMutexName =
            @"Local\ApexSenseBridge.ActiveSession.Owner.v1";
        private readonly object syncLock = new object();
        private BridgeSession activeSession;
        private string activeGameTitle;
        private string activeTriggerProcess;
        private string activeProfile;
        private bool isStarting;
        private bool isStopping;
        private bool switchingController;
        private bool controllerSwitchCancelled;
        private string activeControllerKey;
        private bool activeDualBridge;
        private bool stopAfterStart;
        private string lastReason;
        private bool failed;
        private bool unexpectedExit;
        private bool modelChangeRestartPending;
        private bool controllerLost;
        private int unexpectedExitCode;
        private string controller;
        private readonly Timer healthTimer;
        private int checkingHealth;
        private Func<string> runningGameTitleProvider;
        private Func<string> manualGameTitleProvider;
        private TraySettings liveTuningSettings;
        private string lastLiveTuningGameKey;
        private long nextRunningGameTuningPollTicks;
        private string activeProfileName;
        private int activeApexSlot;
        private readonly SessionRecoveryState recovery = new SessionRecoveryState();
        private BridgeSession.SessionInfo observedExternalSession;
        private readonly Func<string> engineLocator;
        private readonly Func<bool> externalSessionProbe;
        private readonly string sessionDiscoveryName;
        public SessionRecoveryState Recovery { get { lock (syncLock) return recovery.Snapshot(); } }
        public bool AutomaticActivationBlocked { get { lock (syncLock) return switchingController || recovery.BlocksAutomaticActivation; } }
        public string ActiveControllerKey { get { lock (syncLock) return activeControllerKey; } }
        public bool ActiveDualBridge { get { lock (syncLock) return activeDualBridge; } }
        public void UpdateRecoveryController(bool available) { lock (syncLock) recovery.ControllerDetected(available); }
        public void DismissRecovery() { lock (syncLock) recovery.Dismiss(); StateChanged?.Invoke(); }

        public bool ResumeSession(TraySettings settings, out string error)
        {
            string game, profile, triggerProcess;
            int slot;
            lock (syncLock)
            {
                if (activeSession != null || isStarting || isStopping || !recovery.Begin())
                { error = "Loc_RecoveryBusy"; return false; }
                game = recovery.Game; profile = recovery.Profile; slot = recovery.ApexSlot;
                triggerProcess = activeTriggerProcess;
            }
            StateChanged?.Invoke();
            bool success = false;
            int exitCode;
            try { success = StartSessionCore(game, profile, settings, slot, true, out error, out exitCode, triggerProcess); return success; }
            finally { lock (syncLock) { if (recovery.Resuming) recovery.Complete(success); } StateChanged?.Invoke(); }
        }

        public EngineSessionManager() : this(() => InstallLocator.ResolveEngine(),
            "Local\\ApexSenseBridge.ActiveSession.Info.v1", IsExternalSessionActive) { }

        internal EngineSessionManager(Func<string> engineLocator, string discoveryName, Func<bool> externalSessionProbe)
        {
            this.engineLocator = engineLocator;
            this.externalSessionProbe = externalSessionProbe;
            sessionDiscoveryName = discoveryName;
            healthTimer = new Timer(CheckHealth, null, 500, 500);
        }

        public string StateName { get { lock (syncLock) { return isStarting ? "Starting" : isStopping ? "Stopping" : activeSession != null ? activeSession.ReadStatus().Phase.ToString() : failed ? "Failed" : "Stopped"; } } }
        public string LastReason { get { lock (syncLock) { return lastReason; } } }
        public string ActiveController { get { lock (syncLock) { return controller; } } }
        public bool ControllerLost { get { lock (syncLock) { return controllerLost; } } }
        public bool HasExternalSession { get { return externalSessionProbe(); } }
        public event Action StateChanged;

        // Manual-bridge sessions use a generic session title. Resolve the game
        // that actually owns the screen so per-game tuning follows it live,
        // just like the lightbar's per-game RGB policy does.
        internal void SetRunningGameTitleProvider(Func<string> provider, Func<string> manualTitle = null)
        {
            runningGameTitleProvider = provider;
            manualGameTitleProvider = manualTitle;
        }

        internal static bool IsWaitingForController(string phase, bool controllerLost)
        {
            return controllerLost && phase == "Ready";
        }

        internal static string SessionStatusKey(string phase, bool controllerLost, bool interrupted)
        {
            if (interrupted) return "Loc_SessionInterrupted";
            return IsWaitingForController(phase, controllerLost) ? "Loc_SessionControllerLost" : "Loc_Session" + phase;
        }

        private bool SetControllerLost(bool lost)
        {
            if (controllerLost == lost) return false;
            controllerLost = lost;
            return true;
        }

        private static bool ReportsLostController(BridgeSession.SessionInfo info)
        {
            return info != null && info.Phase == SessionPhase.Ready && info.ControllerLost;
        }

        private void CheckHealth(object unused)
        {
            if (Interlocked.Exchange(ref checkingHealth, 1) != 0) return;
            try
            {
                string exitReason;
                bool lostToggled;
                bool stopped;
                lock (syncLock) stopped = ObserveHealth(out exitReason, out lostToggled);
                if (lostToggled) StateChanged?.Invoke();
                if (!stopped)
                {
                    PollRunningGameTuning();
                    return;
                }
                StateChanged?.Invoke();
                SessionStopped?.Invoke(exitReason);
            }
            catch (Exception ex) { RaiseLogMessage("Session health: " + ex.Message); }
            finally { Interlocked.Exchange(ref checkingHealth, 0); }
        }

        private bool ObserveHealth(out string exitReason, out bool lostToggled)
        {
            exitReason = null;
            lostToggled = false;
            if (activeSession == null)
            {
                if (isStarting || isStopping) return false;
                var external = BridgeSession.ReadActiveSession(sessionDiscoveryName);
                if (external != null && external.Owner != "Tray")
                {
                    observedExternalSession = external;
                    modelChangeRestartPending = false;
                    lostToggled = SetControllerLost(ReportsLostController(external));
                    if (external.Phase == SessionPhase.Ready) recovery.Clear();
                    return false;
                }
                lostToggled = SetControllerLost(false);
                if (observedExternalSession == null) return false;
                var previous = observedExternalSession;
                observedExternalSession = null;
                var final = BridgeSession.ReadSessionStatus(previous.Token);
                if (final == null || final.Phase != SessionPhase.Failed ||
                    !recovery.Offer(previous.Game, previous.Profile, 0, final.Interruption, final.Stages, previous.Owner)) return false;
                activeGameTitle = previous.Game;
                activeProfile = previous.Profile;
                controller = previous.Controller;
                failed = true;
                lastReason = final.Message;
                exitReason = lastReason;
                return true;
            }
            var status = activeSession.ReadStatus();
            if (activeSession.ProcessId != 0)
            {
                lostToggled = SetControllerLost(ReportsLostController(status));
                return false;
            }
            SetControllerLost(false);
            failed = status.Phase != SessionPhase.Stopped;
            lastReason = status.Message;
            if (string.IsNullOrWhiteSpace(lastReason) || status.Phase == SessionPhase.Ready || status.Phase == SessionPhase.Stopping)
                lastReason = "Loc_ErrEngineUnexpectedExit";
            exitReason = lastReason;
            unexpectedExit = true;
            unexpectedExitCode = status.ExitCode;
            // A model-change stop is a deliberate clean end of the stale
            // session; the game window can start a fresh forced-manual session
            // for the replacement controller. Ordinary failures never set
            // this flag and keep the recovery / automatic-activation block.
            modelChangeRestartPending =
                IsModelChangeInterruption(status.Interruption);
            if (!recovery.Offer(activeGameTitle, activeProfileName, activeApexSlot, status.Interruption, status.Stages)) recovery.Clear();
            // The Tray-owned engine already exited. Release its recovery
            // watchdog even if shutdown bypassed the normal stop command.
            // External Playnite sessions keep control of their own stop event.
            activeSession.StopAndWait(TimeSpan.Zero);
            activeSession.Dispose();
            activeSession = null;
            liveTuningSettings = null;
            lastLiveTuningGameKey = null;
            return true;
        }

        public void Dispose() { healthTimer.Dispose(); }

        public bool TryTakeUnexpectedExit(out int exitCode, out string reason)
        {
            lock (syncLock)
            {
                exitCode = unexpectedExitCode;
                reason = lastReason;
                if (!unexpectedExit || activeSession != null || isStarting || isStopping) return false;
                unexpectedExit = false;
                return true;
            }
        }

        internal static bool IsModelChangeInterruption(uint interruption)
        {
            return interruption == BridgeSession.ModelChangedInterruption;
        }

        // One-shot request raised when the engine reports that the physical
        // controller was replaced by a different supported APEX model. The
        // session itself is gone (the old model's state cannot be reused); the
        // game window starts the fresh forced-manual session for the new model.
        public bool ConsumeModelChangeRestart()
        {
            lock (syncLock)
            {
                if (!modelChangeRestartPending) return false;
                modelChangeRestartPending = false;
                return true;
            }
        }

        public void ReportActivationRefused(string gameTitle, string reason)
        {
            lock (syncLock)
            {
                if (activeSession != null || isStarting || isStopping || recovery.BlocksAutomaticActivation) return;
                activeGameTitle = gameTitle;
                activeProfile = null;
                lastReason = reason;
                failed = true;
            }
            StateChanged?.Invoke();
        }

        public bool IsSessionActive
        {
            get
            {
                lock (syncLock)
                {
                    return activeSession != null;
                }
            }
        }

        public bool IsBusy
        {
            get
            {
                lock (syncLock)
                {
                    return isStarting || isStopping || switchingController;
                }
            }
        }

        public bool ApplyLiveTuning(TraySettings settings)
        {
            if (settings == null) return false;
            int processId;
            string gameTitle;
            lock (syncLock)
            {
                if (activeSession == null || isStopping) return false;
                processId = activeSession.ProcessId;
                gameTitle = activeGameTitle;
            }
            if (processId == 0) return false;
            try
            {
                var discovered = BridgeSession.ReadActiveSession();
                if (discovered == null || discovered.EngineProcessId != processId) return false;
                using (var client = SessionTuningClient.Open(discovered.Token))
                {
                    if (client == null) return false;
                    var applied = client.ReadApplied();
                    if (applied == null) return false;
                    var model = applied.ControllerModel == 6 ? "apex6" : applied.ControllerModel == 4 ? "apex4" : "apex5";
                    string tuningGame = ResolveLiveTuningGameTitle(gameTitle);
                    var change = settings.BuildLiveTuning(tuningGame, model);
                    bool submitted = change != null && client.Submit(change);
                    if (submitted)
                    {
                        lock (syncLock)
                        {
                            lastLiveTuningGameKey = tuningGame ?? string.Empty;
                        }
                        try
                        {
                            AppLog.WriteLine("tray_detection.log",
                                "[LiveTuning] Applied: game='" + (tuningGame ?? string.Empty) +
                                "' model=" + model + " trigger=" + change.TriggerStrengthPercent +
                                " vibration=" + change.VibrationStrengthPercent +
                                " gripMute=" + change.GripMute +
                                " triggerEffectsOff=" + change.TriggerEffectsOff);
                        }
                        catch { }
                    }
                    return submitted;
                }
            }
            catch
            {
                return false;
            }
        }

        private string ResolveLiveTuningGameTitle(string sessionGameTitle)
        {
            var provider = runningGameTitleProvider;
            if (provider != null)
            {
                try
                {
                    string running = provider();
                    if (!string.IsNullOrWhiteSpace(running)) return running.Trim();
                }
                catch { }
            }
            return sessionGameTitle;
        }

        private void PollRunningGameTuning()
        {
            long now = Stopwatch.GetTimestamp();
            if (now < Interlocked.Read(ref nextRunningGameTuningPollTicks)) return;
            Interlocked.Exchange(ref nextRunningGameTuningPollTicks, now + Stopwatch.Frequency);

            TraySettings settings;
            string sessionTitle;
            int processId;
            lock (syncLock)
            {
                if (activeSession == null || isStopping || liveTuningSettings == null) return;
                settings = liveTuningSettings;
                sessionTitle = activeGameTitle;
                processId = activeSession.ProcessId;
            }
            if (processId == 0) return;
            if (settings.GameTunings == null || settings.GameTunings.Count == 0) return;

            string tuningGame = ResolveLiveTuningGameTitle(sessionTitle) ?? string.Empty;
            string lastApplied;
            lock (syncLock) lastApplied = lastLiveTuningGameKey;
            if (string.Equals(tuningGame, lastApplied, StringComparison.Ordinal)) return;
            ApplyLiveTuning(settings);
        }

        public bool IsSessionHealthy
        {
            get
            {
                lock (syncLock)
                {
                    return activeSession != null && activeSession.ProcessId != 0;
                }
            }
        }

        public string ActiveGameTitle
        {
            get
            {
                lock (syncLock)
                {
                    return activeGameTitle ?? "Aucun";
                }
            }
        }

        public string ActiveProfile
        {
            get
            {
                lock (syncLock)
                {
                    return activeProfile ?? "none";
                }
            }
        }

        public event Action<string, string> SessionStarted;
        public event Action<string> SessionStopped;
        public event Action<string> SessionError;
        public event Action<string> LogMessage;
        public event Action SteamAlreadyRunning;

        internal const string ControllerSwitchReason = "Switching bridge controller";

        // Keep the game, profile, slot and exact trigger-game executable during
        // the handover, while holding off automatic starts until it finishes.
        public bool SwitchController(string key, TraySettings settings, out string error)
        {
            string game, profile, triggerProcess;
            int slot;
            lock (syncLock)
            {
                if (string.IsNullOrEmpty(key) || activeSession == null ||
                    isStarting || isStopping || switchingController)
                { error = "Loc_RecoveryBusy"; return false; }
                switchingController = true;
                controllerSwitchCancelled = false;
                game = activeGameTitle;
                profile = activeProfileName;
                slot = activeApexSlot;
                triggerProcess = activeTriggerProcess;
            }
            try
            {
                StopSession(ControllerSwitchReason);
                if (StateName == "Failed")
                { error = LastReason; return false; }
                if (FirmwareUpdateGuard.IsActive)
                { error = "Loc_ErrStartCancelled"; return false; }
                return StartSessionCore(game, profile, settings, slot, false, out error, out _, triggerProcess, key);
            }
            finally
            {
                lock (syncLock) switchingController = false;
                StateChanged?.Invoke();
            }
        }

        public bool StartSession(string gameTitle, string profileName, TraySettings settings, out string error)
        {
            return StartSession(gameTitle, profileName, settings, 0, out error);
        }

        public bool StartSession(string gameTitle, string profileName, TraySettings settings,
                                 int apexProfileSlot, out string error)
        {
            int exitCode;
            return StartSession(gameTitle, profileName, settings, apexProfileSlot, out error, out exitCode);
        }

        public bool StartSession(string gameTitle, string profileName, TraySettings settings,
                                 int apexProfileSlot, out string error, out int exitCode, string triggerProcess = null)
        {
            return StartSessionCore(gameTitle, profileName, settings, apexProfileSlot, false, out error, out exitCode, triggerProcess);
        }

        private bool StartSessionCore(string gameTitle, string profileName, TraySettings settings,
                                 int apexProfileSlot, bool resuming, out string error, out int exitCode, string triggerProcess, string switchKey = null)
        {
            error = null;
            exitCode = 0;
            int engineExitCode = 0;

            lock (syncLock)
            {
                if (switchKey != null && controllerSwitchCancelled)
                { error = "Loc_ErrStartCancelled"; return false; }
                if (activeSession != null || isStarting || isStopping || (switchingController && switchKey == null))
                {
                    error = "Une session est déjà active ou en cours d'initialisation.";
                    return false;
                }
                if (!resuming && recovery.BlocksAutomaticActivation)
                { error = "Loc_RecoveryBusy"; return false; }
                if (!resuming) recovery.Clear();
                isStarting = true;
                stopAfterStart = false;
                activeGameTitle = gameTitle;
                activeTriggerProcess = triggerProcess;
                activeProfile = profileName + (apexProfileSlot > 0 ? " / APEX " + apexProfileSlot : "");
                lastReason = null;
                failed = false;
                unexpectedExit = false;
                controllerLost = false;
                controller = null;
                activeControllerKey = null;
                activeDualBridge = false;
                activeProfileName = profileName;
                activeApexSlot = apexProfileSlot;
            }
            StateChanged?.Invoke();

            try
            {
                if (externalSessionProbe())
                {
                    error = "Loc_ErrExternalSessionActive";
                    RaiseLogMessage(error);
                    RaiseSessionError(error);
                    return false;
                }

                var enginePath = engineLocator();
                if (string.IsNullOrWhiteSpace(enginePath))
                {
                    error = "Loc_ErrEngineMissing";
                    RaiseSessionError(error);
                    return false;
                }

                bool dualBridge = settings != null && settings.DualBridgeEnabled;
                // Apply the running game's limit before the first motor packet
                // when a manual session starts with the game already open.
                bool manual = manualGameTitleProvider != null &&
                    string.Equals(gameTitle, manualGameTitleProvider(), StringComparison.OrdinalIgnoreCase);
                var tuningTitle = manual ? ResolveLiveTuningGameTitle(gameTitle) : gameTitle;
                var args = BuildArguments(profileName, settings, apexProfileSlot, tuningTitle) +
                    TriggerGameArgument(settings, triggerProcess) +
                    (switchKey != null ? ControllerSelection.ExplicitDeviceArgument(switchKey) : DevicePathArgumentForSession(settings, ControllerDetectionService.ReadCandidate));
                RaiseLogMessage(string.Format(
                    dualBridge ? "Starting dual bridge: {0} {1}" : "Starting bridge: {0} {1}",
                    enginePath, args));

                // Forced manual sessions reconnect the physical controller before
                // creating the virtual DualSense and again when stopping. A UAC
                // prompt or a slow USB port reconnect can add delay, so keep the
                // startup watchdog clear of that window. Dual mode starts two
                // bridge children sequentially and gets its own allowance.
                int timeoutSec = StartupTimeoutSeconds(settings);
                var session = BridgeSession.TryStart(
                    enginePath,
                    args,
                    TimeSpan.FromSeconds(timeoutSec),
                    msg => RaiseLogMessage(msg),
                    err => RaiseLogMessage("[ERROR] " + err),
                    out error, gameTitle, activeProfile, sessionDiscoveryName, progressChanged: state =>
                    {
                        if (state.Phase == SessionPhase.Failed) engineExitCode = state.ExitCode;
                        lock (syncLock) recovery.Observe(state.Stages);
                    });

                if (session == null)
                {
                    exitCode = engineExitCode;
                    RaiseSessionError(error ?? "Loc_ErrBridgeStartFailed");
                    return false;
                }

                bool cancelled;
                lock (syncLock)
                {
                    cancelled = stopAfterStart;
                    if (!cancelled)
                    {
                            activeSession = session;
                            activeGameTitle = gameTitle;
                            liveTuningSettings = settings;
                            lastLiveTuningGameKey = null;
                            nextRunningGameTuningPollTicks = 0;
                            activeProfile = profileName + (apexProfileSlot > 0 ? " / APEX " + apexProfileSlot : "");
                        var status = session.ReadStatus();
                        controller = BridgeSession.ReadyController(status.Message);
                        activeControllerKey = BridgeSession.ReadyControllerKey(status.Message);
                        activeDualBridge = dualBridge;
                    }
                }
                if (cancelled)
                {
                    session.StopAndEnsureExit(TimeSpan.FromSeconds(15), TimeSpan.FromSeconds(5));
                    session.Dispose();
                    error = "Loc_ErrStartCancelled";
                    return false;
                }

                // The CLI uses the legacy fallback values. Once the engine has
                // verified the connected model, publish its own touchpad
                // settings (and the per-game calibration) via live tuning.
                ApplyLiveTuning(settings);

                try
                {
                    if (session.ProcessId != 0)
                    {
                        var engineStartTicks = ProcessLiveness.TryGetCreationTimeUtcTicks((uint)session.ProcessId);
                        if (engineStartTicks > 0 &&
                            SteamProcessChecker.ShouldWarn(new DateTime(engineStartTicks, DateTimeKind.Utc)))
                        {
                            var handler = SteamAlreadyRunning;
                            if (handler != null) handler();
                        }
                    }
                }
                catch { }

                var startHandler = SessionStarted;
                if (startHandler != null)
                {
                    startHandler(gameTitle, profileName);
                }
                return true;
            }
            finally
            {
                lock (syncLock)
                {
                    isStarting = false;
                }
                StateChanged?.Invoke();
            }
        }

        public void StopSession(string reason)
        {
            BridgeSession sessionToStop = null;
            lock (syncLock)
            {
                if (switchingController && reason != ControllerSwitchReason)
                    controllerSwitchCancelled = true;
                recovery.Clear();
                unexpectedExit = false;
                modelChangeRestartPending = false;
                if (isStarting && activeSession == null) stopAfterStart = true;
                if (activeSession == null) return;
                sessionToStop = activeSession;
                activeSession = null;
                isStopping = true;
                activeControllerKey = null;
                activeDualBridge = false;
                activeGameTitle = null;
                activeTriggerProcess = null;
                        activeProfile = null;
                        liveTuningSettings = null;
                        lastLiveTuningGameKey = null;
                        failed = false;
                controllerLost = false;
                lastReason = reason;
            }

            RaiseLogMessage(string.Format("Stopping session: {0}", reason));

            StateChanged?.Invoke();
            if (sessionToStop != null)
            {
                var clean = sessionToStop.StopAndEnsureExit(
                    TimeSpan.FromSeconds(15), TimeSpan.FromSeconds(5));
                var final = sessionToStop.ReadStatus();
                lock (syncLock)
                {
                    isStopping = false;
                    if (!clean || final.Phase == SessionPhase.Failed)
                    {
                        failed = true;
                        lastReason = !clean ? "Loc_ErrStopNotConfirmed" : final.Message;
                    }
                }
                sessionToStop.Dispose();
            }
            StateChanged?.Invoke();

            var stopHandler = SessionStopped;
            if (stopHandler != null)
            {
                stopHandler(reason);
            }
        }

        private void RaiseSessionError(string err)
        {
            lock (syncLock) { lastReason = err; failed = true; }
            StateChanged?.Invoke();
            var errHandler = SessionError;
            if (errHandler != null)
            {
                errHandler(err);
            }
        }

        internal static bool IsExternalSessionActive()
        {
            try
            {
                using (var sessionMutex = Mutex.OpenExisting(EngineSessionMutexName))
                {
                    try
                    {
                        if (!sessionMutex.WaitOne(0)) return true;
                        sessionMutex.ReleaseMutex();
                        return false;
                    }
                    catch (AbandonedMutexException)
                    {
                        // The previous engine crashed. This thread now owns the
                        // abandoned mutex; release it and let the engine's
                        // recovery marker perform its normal cleanup.
                        sessionMutex.ReleaseMutex();
                        return false;
                    }
                }
            }
            catch (WaitHandleCannotBeOpenedException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                // Fail closed: launching a second engine is unsafe if ownership
                // cannot be inspected.
                return true;
            }
        }

        private void RaiseLogMessage(string msg)
        {
            var logHandler = LogMessage;
            if (logHandler != null)
            {
                logHandler(msg);
            }
        }

        private static string TriggerGameArgument(TraySettings settings, string detectedProcess)
        {
            // Automatic sessions know the actual executable. Manual sessions
            // use the process selected in the editor.
            var game = string.IsNullOrWhiteSpace(detectedProcess)
                ? settings?.TriggerStudioGameProcess : detectedProcess;
            return string.IsNullOrWhiteSpace(game) ? string.Empty
                : " --trigger-game \"" + game.Replace("\"", "") + "\"";
        }

        private static string BuildArguments(string profileName, TraySettings settings,
                                             int apexProfileSlot, string gameTitle)
        {
            var arguments = BridgeArguments.Build(
                profileName, false, 12, false, apexProfileSlot,
                zoneEmulation: settings == null || settings.ZoneEmulation,
                apex6Rate2k: settings == null || settings.Apex6Rate2kHz,
                speakerAudioRouting: settings != null && settings.SpeakerAudioRoutingEnabled,
                speakerAudioOutputDeviceId: settings != null ? settings.SpeakerAudioOutputDeviceId : null,
                speakerAudioGainPercent: settings != null ? settings.SpeakerAudioGainPercent : 50,
                microphoneAudioRouting: settings != null && settings.MicrophoneAudioRoutingEnabled,
                microphoneAudioDeviceId: settings != null ? settings.MicrophoneAudioDeviceId : null);
            arguments = SelectBridgeCommand(arguments, settings != null && settings.DualBridgeEnabled);
            // Send all model profiles; only the engine's verified device selects
            // one. A stale UI label / hot swap can never select another model's data.
            // A manual bridge is commonly started after the game already opened
            // the physical controller. Let the engine release those handles once
            // isolation is active; the auto-game path starts before the game and
            // does not need the elevated reconnect.
            var releasePhysicalController = settings != null &&
                string.Equals(settings.ForcedProfile, "standard", StringComparison.OrdinalIgnoreCase);
            return arguments +
                (settings != null && settings.DualBridgeEnabled && !settings.DualRumbleMirrorEnabled
                    ? " --no-rumble-mirror"
                    : string.Empty) +
                (releasePhysicalController ? " --release-physical-controller" : string.Empty) +
                (releasePhysicalController ? " --defer-physical-controller-stop" : string.Empty) +
                " --trigger-log \"" + TriggerStudioPaths.EventLogPath + "\"" +
                " --trigger-profiles \"" + TriggerStudioPaths.ProfilesPath + "\"" +
                (settings == null || settings.DockProfileSyncEnabled
                    ? " --dock-profile-sync"
                    : string.Empty) +
                " --touchpad-stick-mode " +
                TraySettings.NormalizeTouchpadStickMode(settings != null
                    ? settings.TouchpadStickMode
                    : null) +
                " --touchpad-stick-buttons " +
                TraySettings.NormalizeTouchpadStickButtons(settings != null
                    ? settings.TouchpadStickButtons
                    : null) +
                " --touchpad-stick-activation " +
                TraySettings.NormalizeTouchpadStickActivation(settings != null
                    ? settings.TouchpadStickActivation
                    : null) +
                (settings != null
                ? settings.BuildControllerCalibrationArguments(settings.GetGameTuning(gameTitle))
                : string.Empty) +
                BuildLightbarColorArguments(settings, gameTitle);
        }

        // Default and per-game lightbar colors are independent of the
        // SyncLightbar toggle: the engine uses them as the bridge's fallback /
        // fixed color whenever a game has no usable lightbar feedback. The
        // shared idle state file is also passed when an RGB policy is
        // configured so the engine can follow the actually running game live
        // (a manual-bridge session title is not the game title).
        internal static string BuildLightbarColorArguments(TraySettings settings, string gameTitle)
        {
            if (settings == null) return string.Empty;
            var arguments = new System.Text.StringBuilder();
            if (settings.DefaultRgbEnabled)
            {
                string defaultColor = TraySettings.NormalizeRgbHex(settings.DefaultRgbColor);
                if (defaultColor.Length == 7)
                    arguments.Append(" --lightbar-default-color ").Append(defaultColor.Substring(1));
            }
            string gameColor = settings.GetGameRgbColor(gameTitle);
            if (gameColor.Length == 7)
                arguments.Append(" --lightbar-game-color ").Append(gameColor.Substring(1));
            if (settings.DefaultRgbEnabled ||
                (settings.GameRgbColors != null && settings.GameRgbColors.Count > 0))
            {
                arguments.Append(" --lightbar-state-file \"")
                    .Append(LightbarIdleService.StateFilePath)
                    .Append('"');
            }
            return arguments.ToString();
        }

        // bridge-dual accepts the same option surface as bridge-triggers (the
        // engine strips options that cannot be shared by two children). Only the
        // command token changes; no single-controller selection is appended in
        // dual mode because the supervisor selects both controllers itself.
        internal static string SelectBridgeCommand(string arguments, bool dualBridge)
        {
            if (!dualBridge || string.IsNullOrEmpty(arguments)) return arguments;
            const string singleCommand = "bridge-triggers";
            if (arguments == singleCommand) return "bridge-dual";
            if (arguments.StartsWith(singleCommand + " ", StringComparison.Ordinal))
                return "bridge-dual" + arguments.Substring(singleCommand.Length);
            return arguments;
        }

        internal static string DevicePathArgumentForSession(
            TraySettings settings, ControllerDetectionService.CandidateReader reader)
        {
            if (settings == null || settings.DualBridgeEnabled) return string.Empty;
            return ControllerSelection.DevicePathArgument(settings.SelectedControllerKey, reader);
        }

        internal static int StartupTimeoutSeconds(TraySettings settings)
        {
            bool manualBridge = settings != null &&
                string.Equals(settings.ForcedProfile, "standard", StringComparison.OrdinalIgnoreCase);
            bool dualBridge = settings != null && settings.DualBridgeEnabled;
            return Math.Max(MinimumInitializationSeconds,
                settings != null ? settings.InitializationTimeoutSeconds : 20) +
                (manualBridge ? ManualBridgeReconnectAllowanceSeconds : 0) +
                (dualBridge ? DualBridgeStartupAllowanceSeconds : 0);
        }
    }
}
