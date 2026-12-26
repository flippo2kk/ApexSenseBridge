using ApexSenseBridgeTray.Common;
using ApexSenseBridgeTray.Models;
using ApexSenseBridgeTray.Services;
using ApexSenseBridge.Common;
using ApexSenseBridge.Security;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;

internal static class TrayLearningTests
{
    private static int assertions;

    public static int Main(string[] args)
    {
        if (args.Length == 1 && args[0] == "--gyro-hardware") return TestGyroHardwareLifecycle();
        if (args.Length > 0 && (args[0] == "--fake-session" || args.Contains("--session-token"))) return RunFakeSession(args);
        if (args.Length == 1 && args[0] == "--show")
        {
            using (var shown = EventWaitHandle.OpenExisting(Environment.GetEnvironmentVariable("ASB_TEST_SHOW_EVENT"))) shown.Set();
            return 0;
        }
        var testRoot = Path.Combine(
            Path.GetTempPath(),
            "ApexSenseBridge-LearningTests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(testRoot);

        try
        {
            TestReleaseAssetPolicy();
            TestUpdateLaunchPolicy();
            TestUpdateAttemptMarker();
            TestUpdateFlowContractAndLocalization();
            TestLatencyStatisticsAndTelemetry();
            TestGyroStreamParsing();
            TestVirtualDualSenseBridgeProtocol();
            TestAudioTestProtocol();
            TestControllerTestRefusedDuringBridgeSession();
            TestColocatedEngineTakesPriority();
            TestStableLearningResolutionExportAndDeletion(testRoot);
            TestCancelledAndUnstableSessionsAreNotLearned(testRoot);
            TestConcurrentObservationsAreIndependent(testRoot);
            TestRepeatedObservationDoesNotRestartStabilityWindow(testRoot);
            TestImmediateShutdownFlushesValidatedBinding(testRoot);
            TestLimitedInformationProcessPathLookup();
            TestCorruptAndOversizedCaches(testRoot);
            TestAmbiguousSteamAppIdFallsBackToNormalizedIdentity(testRoot);
            TestDatabaseExecutableResolutionAndCollisions();
            TestShortGameNamesCannotFuzzyMatchUnrelatedProcesses();
            TestDatabaseExecutableMissPerformance();
            TestGeneratedDatabaseExecutableCoverage();
            TestCatalogAddedDates();
            TestCoverMemoryBudget();
            TestActivationPolicyStillAppliesAfterLearning();
            TestManualFixGamesPreservePhysicalInput();
            TestManualFixGuideEntries();
            TestPerGameApexProfileSettings();
            TestOnboardProfileSelectorLock();
            TestManualBridgeModeIsNotPersisted();
            TestTrayStartupOptions();
            TestSharedBridgeArguments();
            TestDualBridgeSettingsAndArguments();
            TestDualBridgeWaitingAndErrorLocalization();
            TestDualBridgeLocalization();
            TestBugReportTargetsFork();
            TestUpdateRateLimitFallback();
            TestStartupAndAutoUpdateWiring();
            TestStartBridgeAtStartupAndStatusPolish();
            TestReattachRecoveryLocalizationAndOwnerGuard();
            TestDockColorTools();
            TestDockEditorPreviewAndPauseContract();
            TestControllerCalibrations();
            TestLiveTuningResolution();
            TestPerGameVibrationEnable();
            TestExtendedVibrationGate();
            TestInstallerStatisticsChoice();
            TestExtendedVibrationLocalization();
            TestSessionTuningClientProtocol();
            TestAudioRoutingSettings();
            TestWidgetControlService();
            TestWidgetControlServer();
            TestWidgetPackageLocator();
            TestWidgetBrokerLease();
            TestWidgetBrokerYield();
            TestReportRelayClient();
            TestControllerCalibrationDetection();
            TestMultipleControllerDetection();
            TestControllerSelection();
            TestControllerBridgeHandover();
            TestGameExecutableSettings();
            TestCustomGamesSettings();
            TestCloudGameListCustomGamesOverlay();
            TestCustomGameActivationPolicy();
            TestProcessMonitorCustomGameResolution(testRoot);
            TestCustomGamesStartupWiring();
            TestManualCustomGameBindings(testRoot);
            TestLearnedSettingsAndCustomGameUiContract();
            TestApex6Rate2kHzSetting();
            TestApex6Rate2kHzLocalization();
            TestSessionStatusDiscovery();
            TestRecoveryPolicy();
            TestHidHideBusyDetection();
            TestInterruptedSessionRecovery();
            TestExternalRecoveryOwnership();
            TestControllerLostStatusMapping();
            TestControllerLostLocalization();
            TestControllerLostIsNotAFailure();
            TestControllerLostOnExternalSession();
            TestModelChangeRestart();
            TestRecoveryCancelledDuringStartup();
            TestRecoveryGameLifetimeTracking();
            TestStartRetryPolicy();
            TestAutomaticStartPause();
            TestIdentityFailureQuickRetry();
            TestPidChurningFailureLoopPauses();
            TestUnexpectedEngineExitBacksOff();
            TestLauncherHandoffGraceAndInstallFolder();
            TestForegroundSwitchesNeverRestartSession();
            TestPreparedLaunchLifecycle();
            TestProcessLivenessClassification();
            TestProtectedGameProcessStaysAttached(testRoot);
            TestEngineMainEntry(testRoot);
            TestGameProcessSessionPidHandoff();
            TestPlatformClientsNeverCountAsGameProcesses();
            TestPidTrackingFastPathPerformance();
            TestMissPerformance(testRoot);
            TestSteamAlreadyRunningDetection();
            TestInstallerIdentityIgnoresVersionResourcePadding(testRoot);
            TestStartupDiagnosticsReport();
            TestRgbSettings();
            TestRgbBridgeArguments();
            TestLightbarIdleStateText(testRoot);
            TestLightbarIdleWiringContract();
            TestRgbUiContract();
            assertions += UpdatePackageTests.Run(testRoot);
            Console.WriteLine("Tray executable learning tests passed ({0} assertions).", assertions);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.ToString());
            return 1;
        }
        finally
        {
            try { Directory.Delete(testRoot, true); } catch { }
        }
    }

    private static void TestReleaseAssetPolicy()
    {
        const string officialUrl =
            "https://github.com/flippo2kk/ApexSenseBridge-Extended/releases/download/v0.6.3/ApexSenseBridge-Setup.exe";
        Assert(ReleaseSecurity.IsExpectedSetupAsset(
            "ApexSenseBridge-Setup.exe", officialUrl),
            "the exact official setup asset should be accepted");
        Assert(!ReleaseSecurity.IsExpectedSetupAsset(
            "ApexSenseBridgeTray.exe", officialUrl),
            "a different release executable must be rejected");
        Assert(!ReleaseSecurity.IsExpectedSetupAsset(
            "ApexSenseBridge-Setup.exe",
            "https://github.com/SomeoneElse/ApexSenseBridge/releases/download/v0.6.3/ApexSenseBridge-Setup.exe"),
            "a setup asset from another repository must be rejected");
        Assert(!ReleaseSecurity.IsExpectedSetupAsset(
            "ApexSenseBridge-Setup.exe",
            "http://github.com/flippo2kk/ApexSenseBridge-Extended/releases/download/v0.6.3/ApexSenseBridge-Setup.exe"),
            "an insecure download URL must be rejected");
        Assert(!ReleaseSecurity.IsExpectedSetupAsset(
            "ApexSenseBridge-Setup.exe",
            "https://github.com.evil.example/flippo2kk/ApexSenseBridge-Extended/releases/download/v0.6.3/ApexSenseBridge-Setup.exe"),
            "a lookalike GitHub host must be rejected");
    }

    private static void TestUpdateLaunchPolicy()
    {
        Assert(UpdateLaunchPolicy.NormalizeVersion("v1.2.3") == "1.2.3" &&
               UpdateLaunchPolicy.NormalizeVersion("1.2.3.4") == "1.2.3" &&
               UpdateLaunchPolicy.NormalizeVersion("1.2") == "1.2.0" &&
               UpdateLaunchPolicy.NormalizeVersion(" V2.0.1 ") == "2.0.1",
            "release versions must normalize to Major.Minor.Build");
        Assert(UpdateLaunchPolicy.NormalizeVersion(null) == null &&
               UpdateLaunchPolicy.NormalizeVersion("") == null &&
               UpdateLaunchPolicy.NormalizeVersion("latest") == null &&
               UpdateLaunchPolicy.NormalizeVersion("1.2.3-beta") == null,
            "unparsable versions must not normalize");
        Assert(UpdateLaunchPolicy.IsSameOrNewer("1.2.0.0", "1.2.0") &&
               UpdateLaunchPolicy.IsSameOrNewer("1.3.0", "1.2.9") &&
               !UpdateLaunchPolicy.IsSameOrNewer("1.1.9", "1.2.0") &&
               !UpdateLaunchPolicy.IsSameOrNewer("garbage", "1.2.0"),
            "version ordering for the update marker is wrong");

        const string url = "https://github.com/flippo2kk/ApexSenseBridge-Extended/releases/download/v1.2.0/ApexSenseBridge-Update.zip";
        Assert(UpdateLaunchPolicy.ShouldTryPackage(url, "1.2.0", null, true, true),
            "a usable package with the updater and engine present must be tried");
        Assert(!UpdateLaunchPolicy.ShouldTryPackage(null, "1.2.0", null, true, true) &&
               !UpdateLaunchPolicy.ShouldTryPackage("", "1.2.0", null, true, true),
            "a release without a package asset must use the full setup");
        Assert(!UpdateLaunchPolicy.ShouldTryPackage(url, "1.2.0", null, false, true),
            "a portable copy without the updater must use the full setup");
        Assert(!UpdateLaunchPolicy.ShouldTryPackage(url, "1.2.0", null, true, false),
            "an install without a co-located engine must use the full setup");
        Assert(!UpdateLaunchPolicy.ShouldTryPackage(url, "not-a-version", null, true, true),
            "an unparsable release version must use the full setup");
        Assert(!UpdateLaunchPolicy.ShouldTryPackage(url, "v1.2.0", "1.2.0", true, true),
            "a version whose package updater failed must use the full setup");
        Assert(UpdateLaunchPolicy.ShouldTryPackage(url, "1.3.0", "1.2.0", true, true),
            "a failure on one version must not block the next release");

        Assert(UpdateLaunchPolicy.BuildUpdaterArguments(
                   @"C:\Temp\ApexSenseBridge-Update-abc.zip", @"C:\Program Files\ApexSenseBridge", "v1.2.0", 4321) ==
               "--package \"C:\\Temp\\ApexSenseBridge-Update-abc.zip\" --install-dir \"C:\\Program Files\\ApexSenseBridge\" " +
               "--expected-version 1.2.0 --wait-pid 4321 --relaunch-tray",
            "the updater command line does not match the shared contract");
        var trailing = UpdateLaunchPolicy.BuildUpdaterArguments(
            @"C:\Temp\u.zip", @"C:\Program Files\ApexSenseBridge\", "1.2.0", 7);
        Assert(trailing != null && trailing.Contains("--install-dir \"C:\\Program Files\\ApexSenseBridge\" "),
            "a trailing backslash would escape the closing quote of the install directory");
        Assert(!UpdateLaunchPolicy.BuildUpdaterArguments(@"C:\Temp\u.zip", @"C:\Program Files\ApexSenseBridge", "1.2.0", 7)
                   .Contains("--force") &&
               !UpdateLaunchPolicy.BuildUpdaterArguments(@"C:\Temp\u.zip", @"C:\Program Files\ApexSenseBridge", "1.2.0", 7)
                   .Contains("--silent"),
            "the Tray must never force the updater past an active session");
        Assert(UpdateLaunchPolicy.BuildUpdaterArguments(@"C:\Temp\u"".zip", @"C:\App", "1.2.0", 7) == null &&
               UpdateLaunchPolicy.BuildUpdaterArguments(@"C:\Temp\u.zip", @"C:\App""x", "1.2.0", 7) == null &&
               UpdateLaunchPolicy.BuildUpdaterArguments(@"u.zip", @"C:\App", "1.2.0", 7) == null &&
               UpdateLaunchPolicy.BuildUpdaterArguments(@"C:\Temp\u.zip", @"C:\", "1.2.0", 7) == null &&
               UpdateLaunchPolicy.BuildUpdaterArguments(@"C:\Temp\u.zip", @"C:\App", "bogus", 7) == null &&
               UpdateLaunchPolicy.BuildUpdaterArguments(@"C:\Temp\u.zip", @"C:\App", "1.2.0", 0) == null &&
               UpdateLaunchPolicy.BuildUpdaterArguments("C:\\Temp\\u\r\n.zip", @"C:\App", "1.2.0", 7) == null,
            "unsafe or incomplete updater arguments must be refused");
    }

    private static void TestUpdateAttemptMarker()
    {
        var settings = new TraySettings();
        Assert(string.IsNullOrEmpty(settings.UpdateAttemptVersion) &&
               string.IsNullOrEmpty(settings.UpdatePackageFailedVersion) &&
               !settings.IsUpdatePackageBlocked("1.2.0") &&
               settings.ResolveUpdateAttempt("1.1.0") == null,
            "a fresh profile must have no update marker");

        settings.BeginUpdateAttempt("v1.2.0");
        Assert(settings.UpdateAttemptVersion == "1.2.0", "the attempted version was not recorded normalized");
        Assert(settings.ResolveUpdateAttempt("1.2.0.0") == null &&
               string.IsNullOrEmpty(settings.UpdateAttemptVersion) &&
               !settings.IsUpdatePackageBlocked("1.2.0"),
            "a start on the attempted version is a success and must clear the marker");

        settings.BeginUpdateAttempt("1.2.0");
        Assert(settings.ResolveUpdateAttempt("1.1.0") == "1.2.0",
            "a start on the old version after an attempt is a failed update");
        Assert(string.IsNullOrEmpty(settings.UpdateAttemptVersion) &&
               settings.IsUpdatePackageBlocked("1.2.0") && settings.IsUpdatePackageBlocked("v1.2.0.0") &&
               !settings.IsUpdatePackageBlocked("1.3.0"),
            "a failed attempt must block the package for that version only");
        Assert(settings.ResolveUpdateAttempt("1.1.0") == null && settings.IsUpdatePackageBlocked("1.2.0"),
            "the failure marker must survive later starts without a new attempt");

        settings.BeginUpdateAttempt("1.2.0");
        settings.AbandonUpdateAttempt();
        Assert(string.IsNullOrEmpty(settings.UpdateAttemptVersion) && settings.ResolveUpdateAttempt("1.1.0") == null,
            "an abandoned attempt (UAC cancelled, launch failure) must not count as a failure");

        settings.BeginUpdateAttempt("1.2.0");
        Assert(settings.ResolveUpdateAttempt("1.2.0") == null && !settings.IsUpdatePackageBlocked("1.2.0"),
            "a later successful update to the blocked version must lift the block");

        settings.BeginUpdateAttempt("1.4.0");
        Assert(settings.ResolveUpdateAttempt("1.3.0") == "1.4.0" && settings.IsUpdatePackageBlocked("1.4.0"),
            "a failed attempt on a newer version must be recorded");

        var serializer = new System.Web.Script.Serialization.JavaScriptSerializer();
        var restored = serializer.Deserialize<TraySettings>(serializer.Serialize(settings));
        Assert(restored.UpdatePackageFailedVersion == "1.4.0" && restored.IsUpdatePackageBlocked("1.4.0"),
            "the failure marker must survive a settings round trip");
    }

    private static void TestUpdateFlowContractAndLocalization()
    {
        var root = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", ".."));
        var service = File.ReadAllText(Path.Combine(root, "ApexSenseBridgeTray", "Services", "UpdateCheckerService.cs"), Encoding.UTF8);
        Assert(service.Contains("UpdatePackage.IsExpectedUpdateAsset(") &&
               service.Contains("psi.Verb = \"runas\";") &&
               service.Contains("UacCancelledErrorCode = 1223") &&
               service.Contains("UpdatePackage.ReadManifest(") &&
               service.Contains("UpdatePackage.DriversMatchInstalled(") &&
               service.Contains("ReleaseSecurity.VerifyInstaller("),
            "the Tray update flow lost one of its required steps");
        Assert(!service.Contains("--force") && !service.Contains("Process.GetProcessesByName"),
            "the Tray must not force the updater or kill processes itself");

        var directory = Path.Combine(root, "ApexSenseBridgeTray", "Resources", "Languages");
        var serializer = new System.Web.Script.Serialization.JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        var english = serializer.Deserialize<Dictionary<string, object>>(File.ReadAllText(Path.Combine(directory, "en.json"), Encoding.UTF8));
        var keys = new[]
        {
            "Loc_UpdateDownloadingPackage", "Loc_UpdateDownloadingSetup", "Loc_UpdateRestarting",
            "Loc_UpdateCancelled", "Loc_UpdateSessionActive", "Loc_UpdateAttemptFailedTitle", "Loc_UpdateAttemptFailedBody"
        };
        foreach (var language in new[] { "en", "es", "fr", "ja", "ko", "pt", "ru", "vi", "zh" })
        {
            var entries = serializer.Deserialize<Dictionary<string, object>>(
                File.ReadAllText(Path.Combine(directory, language + ".json"), Encoding.UTF8));
            foreach (var key in keys)
            {
                object value;
                Assert(entries.TryGetValue(key, out value) && !string.IsNullOrWhiteSpace(value as string),
                    language + " has no " + key + ".");
                Assert(language == "en" || (string)value != (string)english[key],
                    language + " reuses the English " + key + ".");
            }
            foreach (var key in new[] { "Loc_UpdateDownloadingPackage", "Loc_UpdateDownloadingSetup", "Loc_UpdateRestarting", "Loc_UpdateAttemptFailedBody" })
                Assert(((string)entries[key]).Contains("{0}"), language + " dropped the version placeholder of " + key + ".");
            Assert(((string)entries["Loc_UpdateRestarting"]).Contains("ApexSenseBridge"),
                language + " translated the product name in the restart text.");
        }
    }

    private static int TestGyroHardwareLifecycle()
    {
        try
        {
            using (var sensors = new ManualResetEventSlim())
            using (var service = new ControllerTestService())
            {
                Action<GyroMotionState> sample = state => {
                    if (!string.IsNullOrWhiteSpace(state.Error)) Console.Error.WriteLine(state.Error);
                    if (state.Connected &&
                        Math.Abs(state.AccelX) + Math.Abs(state.AccelY) + Math.Abs(state.AccelZ) > 5000)
                        sensors.Set();
                };
                service.StartGyroStream(sample);
                Assert(sensors.Wait(8000), "No physical IMU sample reached the Tray service.");
                var result = service.TestGyroAsync(1).GetAwaiter().GetResult();
                Assert(result.Connected && string.IsNullOrWhiteSpace(result.Error) && result.SamplesCount > 0,
                    "One-shot test overlapped the stream or failed: " + result.Error);
                sensors.Reset();
                service.StartGyroStream(sample);
                service.StopGyroStream();
                service.StartGyroStream(sample);
                Assert(sensors.Wait(8000), "The stream failed after rapid tab changes.");
                service.StopGyroStream();
                // Wait for the asynchronous worker's cooperative cleanup, then
                // ensure the next diagnostic can acquire the engine mutex.
                Thread.Sleep(1000);
                result = service.TestGyroAsync(1).GetAwaiter().GetResult();
                Assert(result.Connected && string.IsNullOrWhiteSpace(result.Error),
                    "The cooperative stop left an orphan engine: " + result.Error);
            }
            Console.WriteLine("APEX 5 hardware stream, one-shot transition, rapid restart and cooperative stop passed.");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }

    private static void TestControllerTestRefusedDuringBridgeSession()
    {
        Assert(ControllerTestService.UnavailableInputMessageKey(true) == "Loc_ControllerTestInputSessionActive" &&
               ControllerTestService.UnavailableInputMessageKey(false) == "Loc_ControllerTestInputXInputOnly",
            "the controller test must explain why an XInput-only preview shows no controller");
        bool createdNew;
        using (var owner = new Mutex(false, @"Local\ApexSenseBridge.ActiveSession.Owner.v1", out createdNew))
        {
            if (!createdNew)
            {
                Console.WriteLine("Controller test session guard skipped: a bridge session owner already exists.");
                return;
            }
            Assert(!ControllerTestService.IsBridgeSessionActive(),
                "an unowned session mutex must not block the controller test");
            using (var held = new ManualResetEventSlim())
            using (var release = new ManualResetEventSlim())
            {
                var holder = new Thread(() =>
                {
                    owner.WaitOne();
                    held.Set();
                    release.Wait();
                    owner.ReleaseMutex();
                });
                holder.Start();
                Assert(held.Wait(5000), "the simulated bridge session did not start");
                try
                {
                    Assert(ControllerTestService.IsBridgeSessionActive(),
                        "an owned session mutex must be reported as an active bridge session");
                    using (var service = new ControllerTestService())
                    {
                        bool ok = service.TestRumbleAsync(10, 10, 1).GetAwaiter().GetResult();
                        Assert(!ok && !service.LastFailureWasActiveSession,
                            "bridge-mode testing must try the virtual DualSense, not open the physical controller");
                        ok = service.ResetAllEffectsAsync().GetAwaiter().GetResult();
                        Assert(!ok && !service.LastFailureWasActiveSession,
                            "bridge-mode reset must use the virtual DualSense rather than resetting the physical controller");
                    }
                }
                finally
                {
                    release.Set();
                    holder.Join();
                }
            }
            Assert(!ControllerTestService.IsBridgeSessionActive(),
                "the controller test must be available again after the bridge session ends");
        }
    }

    private static void TestGyroStreamParsing()
    {
        var sample = ControllerTestService.ParseGyroStreamLine(
            "GYRO:-120,45,0 ACCEL:500,-2500,9600 PITCH:14 ROLL:-3");
        Assert(sample.Connected && sample.MotionDetected && sample.GyroX == -120 &&
            sample.GyroY == 45 && sample.AccelY == -2500 && sample.Pitch == 14 && sample.Roll == -3,
            "Gyro stream lost sensor values or signed orientation.");
        Assert(!ControllerTestService.ParseGyroStreamLine("Motion diagnostic ready").Connected,
            "Diagnostic status text was treated as a sensor sample.");
    }

    private static void WriteInt16(byte[] buffer, int offset, short value)
    {
        buffer[offset] = (byte)(value & 0xFF);
        buffer[offset + 1] = (byte)((value >> 8) & 0xFF);
    }

    private static int[] DecodeTriggerZoneStrengths(byte[] effect)
    {
        var strengths = new int[10];
        int mask = effect[1] | (effect[2] << 8);
        uint packed = (uint)(effect[3] | (effect[4] << 8) | (effect[5] << 16) | (effect[6] << 24));
        for (int zone = 0; zone < 10; zone++)
        {
            if ((mask & (1 << zone)) != 0)
                strengths[zone] = (int)((packed >> (zone * 3)) & 7) + 1;
        }
        return strengths;
    }

    private static byte[] SliceTriggerEffect(byte[] report, int offset)
    {
        var effect = new byte[11];
        Array.Copy(report, offset, effect, 0, 11);
        return effect;
    }

    private static void TestVirtualDualSenseBridgeProtocol()
    {
        var report = new byte[64];
        report[0] = 0x01;
        report[1] = 0x80;
        report[2] = 0x80;
        report[3] = 0xC0;
        report[4] = 0x40;
        report[5] = 200;
        report[6] = 20;
        report[8] = 0x33; // down-right d-pad, Square + Cross
        report[9] = 0xB3; // L1, R1, Create, Options, R3
        report[10] = 0x03; // PS, touchpad
        WriteInt16(report, 16, -300);
        WriteInt16(report, 18, 150);
        WriteInt16(report, 20, -25);
        WriteInt16(report, 22, 4096);
        WriteInt16(report, 24, 8192);
        WriteInt16(report, 26, 0);
        report[33] = 0x00; // touch 1 active
        report[34] = 0x40; report[35] = 0xC6; report[36] = 0x21; // 1600, 540
        report[37] = 0x00; // touch 2 active
        report[38] = 0x40; report[39] = 0x21; report[40] = 0x35; // 320, 850

        VirtualDualSenseSnapshot snapshot;
        Assert(VirtualDualSenseProtocol.TryParseInput(report, report.Length, out snapshot),
            "a valid virtual DualSense input report must be decoded");
        var visual = VirtualDualSenseProtocol.ToVisualState(snapshot);
        Assert(visual.Connected && visual.LeftTrigger == 200 && visual.RightTrigger == 20 &&
               visual.L2Btn && !visual.R2Btn,
            "virtual DualSense triggers were parsed incorrectly");
        Assert(visual.ThumbLX == 0 && visual.ThumbLY == 0 &&
               visual.ThumbRX == 16384 && visual.ThumbRY == 16384,
            "virtual DualSense sticks lost their axis signs or range");
        Assert(visual.DpadDown && visual.DpadRight && !visual.DpadUp && !visual.DpadLeft,
            "virtual DualSense d-pad hat was mapped incorrectly");
        Assert(visual.Square && visual.Cross && !visual.Circle && !visual.Triangle,
            "virtual DualSense face buttons were mapped incorrectly");
        Assert(visual.L1 && visual.R1 && !visual.L3 && visual.R3 &&
               visual.Create && visual.Options && visual.PsButton && visual.TouchpadClick,
            "virtual DualSense shoulder/system buttons were mapped incorrectly");
        Assert(visual.Touch1Active && visual.Touch1X == 1600 && visual.Touch1Y == 540 &&
               visual.Touch2Active && visual.Touch2X == 320 && visual.Touch2Y == 850,
            "virtual DualSense touchpad contacts were parsed incorrectly");

        var gyro = VirtualDualSenseProtocol.ToGyroState(snapshot);
        Assert(gyro.Connected && gyro.GyroX == -300 && gyro.GyroY == 150 && gyro.GyroZ == -25 &&
               gyro.AccelX == 4096 && gyro.AccelY == 8192 && gyro.AccelZ == 0,
            "virtual DualSense motion values were not parsed");
        Assert(Math.Abs(gyro.Pitch) < 0.01 && Math.Abs(gyro.Roll - 26.565) < 0.05,
            "virtual DualSense tilt must follow motionTilt, got roll " + gyro.Roll);

        report[33] = 0x80;
        report[37] = 0x80;
        Assert(VirtualDualSenseProtocol.TryParseInput(report, report.Length, out snapshot) &&
               !VirtualDualSenseProtocol.ToVisualState(snapshot).Touch1Active &&
               !VirtualDualSenseProtocol.ToVisualState(snapshot).Touch2Active,
            "inactive touchpad contacts were treated as touches");

        var extremes = new byte[64];
        extremes[0] = 0x01;
        extremes[1] = 0;   // left X full left
        extremes[2] = 0;   // left Y full up: +32768 used to wrap to -32768
        extremes[3] = 255; // right X full right
        extremes[4] = 255; // right Y full down
        Assert(VirtualDualSenseProtocol.TryParseInput(extremes, extremes.Length, out snapshot),
            "the full-deflection virtual report must be decoded");
        var extremeVisual = VirtualDualSenseProtocol.ToVisualState(snapshot);
        Assert(extremeVisual.ThumbLX == short.MinValue &&
               extremeVisual.ThumbLY == short.MaxValue &&
               extremeVisual.ThumbRX == 32512 &&
               extremeVisual.ThumbRY == -32512,
            "full stick deflection overflowed the signed visual axis (up must not jump down), got " +
            extremeVisual.ThumbLX + "," + extremeVisual.ThumbLY + "," +
            extremeVisual.ThumbRX + "," + extremeVisual.ThumbRY);

        report[0] = 0x02;
        Assert(!VirtualDualSenseProtocol.TryParseInput(report, report.Length, out snapshot),
            "output reports must not be treated as input reports");
        Assert(!VirtualDualSenseProtocol.TryParseInput(report, 20, out snapshot),
            "a short report must be rejected");

        string used;
        byte[] rightWeapon = VirtualDualSenseProtocol.BuildTriggerFeedback("rt", "weapon", 2, out used);
        Assert(used == "weapon" && rightWeapon.Length == 48 && rightWeapon[0] == 0x02,
            "trigger feedback must be a 48-byte DualSense output report");
        Assert((rightWeapon[1] & 0x04) != 0 && (rightWeapon[1] & 0x08) == 0,
            "right trigger feedback must enable only the right trigger");
        Assert(rightWeapon[11] == 0x25 && rightWeapon[12] == 0x44 && rightWeapon[13] == 0 &&
               rightWeapon[14] == 3 && rightWeapon[15] == 0,
            "right weapon trigger bytes do not match the standard test effect");
        Assert(rightWeapon[22] == 0 && rightWeapon[32] == 0,
            "right trigger feedback must leave the left effect empty");

        byte[] leftResistance = VirtualDualSenseProtocol.BuildTriggerFeedback("lt", "resistance", 2, out used);
        Assert(used == "resistance" && (leftResistance[1] & 0x08) != 0 &&
               (leftResistance[1] & 0x04) == 0,
            "left trigger feedback must enable only the left trigger");
        Assert(leftResistance[22] == 0x21 && leftResistance[23] == 0xFE && leftResistance[24] == 0x03,
            "left resistance zone mask was encoded incorrectly");
        var strengths = DecodeTriggerZoneStrengths(SliceTriggerEffect(leftResistance, 22));
        Assert(strengths[0] == 0 && strengths[1] == 1 && strengths[3] == 2 &&
               strengths[5] == 3 && strengths[9] == 4,
            "progressive resistance strengths were packed incorrectly");

        byte[] vibration = VirtualDualSenseProtocol.BuildTriggerFeedback("both", "vibration", 2, out used);
        Assert((vibration[1] & 0x0C) == 0x0C && vibration[11] == 0x26 &&
               vibration[22] == 0x26 && vibration[20] == 130 && vibration[31] == 130,
            "vibration effect was encoded incorrectly on both triggers");
        var vibrationStrength = DecodeTriggerZoneStrengths(SliceTriggerEffect(vibration, 22));
        for (int zone = 1; zone < 10; zone++)
            Assert(vibrationStrength[zone] == 4, "vibration strength must cover zones 1..9");

        byte[] bow = VirtualDualSenseProtocol.BuildTriggerFeedback("rt", "bow", 2, out used);
        Assert(used == "bow" && bow[11] == 0x22 && bow[12] == 0x82 && bow[13] == 0 &&
               bow[14] == 51 && bow[15] == 0,
            "bow trigger bytes were encoded incorrectly");

        Assert(VirtualDualSenseProtocol.NormalizeTriggerMode("machinegun") == "vibration" &&
               VirtualDualSenseProtocol.NormalizeTriggerMode("pistol") == "weapon" &&
               VirtualDualSenseProtocol.NormalizeTriggerMode("sniperrifle") == "weapon" &&
               VirtualDualSenseProtocol.NormalizeTriggerMode("bow") == "bow" &&
               VirtualDualSenseProtocol.NormalizeTriggerMode("unknown") == "resistance",
            "bridge-mode weapon presets must fall back to their base DualSense translation");
        Assert(VirtualDualSenseProtocol.IsTriggerPreset("machinegun") &&
               VirtualDualSenseProtocol.IsTriggerPreset("club") &&
               !VirtualDualSenseProtocol.IsTriggerPreset("weapon"),
            "weapon preset detection is inconsistent");

        byte[] rumble = VirtualDualSenseProtocol.BuildRumbleFeedback(300, 42);
        Assert((rumble[1] & 0x01) != 0 && rumble[3] == 42 && rumble[4] == 255,
            "rumble feedback must clamp motors and map left/right correctly");
        byte[] rumbleOff = VirtualDualSenseProtocol.BuildRumbleOffFeedback();
        Assert((rumbleOff[1] & 0x01) != 0 && rumbleOff[3] == 0 && rumbleOff[4] == 0,
            "rumble off feedback must still enable the rumble update");

        byte[] rgb = VirtualDualSenseProtocol.BuildRgbFeedback(12, 34, 56);
        Assert((rgb[2] & 0x04) != 0 && rgb[45] == 12 && rgb[46] == 34 && rgb[47] == 56,
            "RGB feedback must set the lightbar enable flag and channel bytes");
        byte[] reset = VirtualDualSenseProtocol.BuildResetFeedback();
        Assert((reset[1] & 0x0D) == 0x0D && (reset[2] & 0x04) != 0 &&
               reset[11] == 0x05 && reset[22] == 0x05 && reset[3] == 0 && reset[4] == 0 &&
               reset[45] == 0 && reset[46] == 55 && reset[47] == 145,
            "reset feedback must release triggers and rumble and restore PlayStation blue");
    }

    private static void TestAudioTestProtocol()
    {
        var level = AudioTestProtocol.ParseLine(
            "{\"type\": \"level\", \"rms\": 0.123, \"peak\": 0.5, \"elapsed_ms\": 200}");
        Assert(level != null && level.Kind == AudioTestLineKind.Level &&
               Math.Abs(level.Rms - 0.123) < 0.00001 && Math.Abs(level.Peak - 0.5) < 0.00001 &&
               level.ElapsedMilliseconds == 200,
            "microphone level JSON lines must be parsed");
        var summary = AudioTestProtocol.ParseLine(
            "{\"type\": \"summary\", \"ok\": true, \"device\": \"DualSense \\\"Mic\\\"\", " +
            "\"frames\": 12345, \"peak\": 0.25, \"rms\": 0.1}");
        Assert(summary != null && summary.Kind == AudioTestLineKind.Summary && summary.Ok &&
               summary.Device == "DualSense \"Mic\"" && summary.Frames == 12345 &&
               Math.Abs(summary.Peak - 0.25) < 0.00001 && Math.Abs(summary.Rms - 0.1) < 0.00001,
            "microphone summary JSON must be parsed including escaped device names");
        var error = AudioTestProtocol.ParseLine(
            "{\"type\": \"error\", \"ok\": false, \"error\": \"The microphone is offline.\"}");
        Assert(error != null && error.Kind == AudioTestLineKind.Error && !error.Ok &&
               error.Error == "The microphone is offline.",
            "microphone error JSON must be parsed");
        var tone = AudioTestProtocol.ParseLine(
            "{\"ok\": true, \"device\": \"Speakers\", \"frames\": 48000}");
        Assert(tone != null && tone.Kind == AudioTestLineKind.ToneResult && tone.Ok &&
               tone.Device == "Speakers" && tone.Frames == 48000,
            "tone result JSON must be parsed");
        Assert(AudioTestProtocol.ParseLine("not json") == null,
            "non-JSON diagnostics output must be ignored");

        string virtualTone = AudioTestProtocol.BuildArguments(false, true, null, 99);
        Assert(virtualTone.StartsWith("audio-test-tone --virtual ") &&
               virtualTone.Contains("--seconds 10 --json") && !virtualTone.Contains("--device"),
            "virtual tone arguments must select the virtual endpoint and clamp duration: " + virtualTone);
        string directMic = AudioTestProtocol.BuildArguments(true, false,
            "{0.0.1.00000000}.{8779ED62-3466-4DBB-A38E-17845E473279}", 4);
        Assert(directMic.StartsWith("audio-test-mic --device ") &&
               directMic.Contains("--seconds 4 --json") && !directMic.Contains("--virtual"),
            "direct microphone arguments must pass the selected endpoint: " + directMic);
        Assert(AudioTestProtocol.QuoteArgument("SimpleId") == "SimpleId" &&
               AudioTestProtocol.QuoteArgument("Mic \"Pro\"") == "\"Mic \\\"Pro\\\"\"",
            "engine audio-test argument quoting is incorrect");
    }

    private static void TestLatencyStatisticsAndTelemetry()
    {
        var samples = new List<double> { 0.1, 0.2, 0.3, 0.4, 2.0 };
        Assert(Math.Abs(ControllerTestService.Percentile(samples, 50) - 0.3) < 0.0001,
            "latency P50 should use the nearest-rank percentile");
        Assert(Math.Abs(ControllerTestService.Percentile(samples, 95) - 2.0) < 0.0001,
            "latency P95 should include the tail sample");

        const string telemetry = "{" +
            "\"forward_latency_us_p50\":671," +
            "\"forward_latency_us_p95\":1210," +
            "\"forward_latency_us_p99\":1545," +
            "\"forward_latency_samples\":4321," +
            "\"virtual_report_rate_hz\":812.5}";
        var result = ControllerTestService.ParseBridgeTelemetry(telemetry);
        Assert(result.Success && result.IsBridge && result.Samples == 4321,
            "valid bridge latency telemetry should produce a successful result");
        Assert(Math.Abs(result.P50Milliseconds - 0.671) < 0.0001 &&
               Math.Abs(result.P99Milliseconds - 1.545) < 0.0001,
            "bridge telemetry should convert microseconds to milliseconds");
        Assert(Math.Abs(result.UpdateRateHz - 812.5) < 0.0001,
            "bridge telemetry should preserve the virtual report rate");

        var empty = ControllerTestService.ParseBridgeTelemetry(
            "{\"forward_latency_samples\":0}");
        Assert(!empty.Success && !string.IsNullOrWhiteSpace(empty.Error),
            "zero-sample bridge telemetry should be rejected");
    }

    private static void TestColocatedEngineTakesPriority()
    {
        var colocatedEngine = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory, "ApexSenseBridge.exe");
        var existed = File.Exists(colocatedEngine);
        byte[] original = null;
        if (existed) original = File.ReadAllBytes(colocatedEngine);

        try
        {
            File.WriteAllBytes(colocatedEngine, new byte[] { 0x41, 0x53, 0x42 });
            Assert(string.Equals(
                       InstallLocator.ResolveEngine(),
                       Path.GetFullPath(colocatedEngine),
                       StringComparison.OrdinalIgnoreCase),
                "A portable Tray must prefer its colocated engine over an installed or registered copy.");
        }
        finally
        {
            if (existed)
                File.WriteAllBytes(colocatedEngine, original);
            else
                File.Delete(colocatedEngine);
        }
    }

    private static void TestStableLearningResolutionExportAndDeletion(string root)
    {
        var cachePath = Path.Combine(root, "stable.json");
        var exportOne = Path.Combine(root, "export-one.json");
        var exportTwo = Path.Combine(root, "export-two.json");
        var gameList = CreateGameList();
        var game = FindGame(gameList, "Alpha Game");
        var executablePath = @"C:\Users\PrivateName\Games\Alpha\AlphaGame.exe";

        using (var service = new ExecutableLearningService(cachePath, TimeSpan.FromMilliseconds(35)))
        {
            SupportedGame resolved;
            Assert(!service.TryResolve(executablePath, gameList, out resolved),
                "An empty cache must miss and leave the existing resolver available.");

            service.BeginObservation(
                42, executablePath, game, "fuzzy title 'Alpha Game'",
                (pid, path) => pid == 42 && path == executablePath);

            WaitUntil(() => service.Count == 1, TimeSpan.FromSeconds(2),
                "A stable observation was not validated.");
            WaitUntil(() => File.Exists(cachePath), TimeSpan.FromSeconds(2),
                "The validated cache was not persisted.");

            Assert(service.TryResolve(executablePath, gameList, out resolved),
                "The learned exact path did not resolve.");
            Assert(service.TryResolve(
                    @"C:\Users\PrivateName\Games\Alpha\..\Alpha\AlphaGame.exe",
                    gameList, out resolved),
                "A semantically identical path was not normalized for learned resolution.");
            Assert(resolved != null && resolved.SteamAppId == 123456,
                "Steam AppID resolution did not select the expected game.");

            service.BeginObservation(
                42, executablePath, game, "learned exact path",
                (pid, path) => true);
            WaitUntil(
                () => service.GetBindings().Single().SuccessfulSessions == 2,
                TimeSpan.FromSeconds(2),
                "A second stable session did not increment the counter.");
            Assert(service.GetBindings().Single().DetectionMethod == "fuzzy title 'Alpha Game'",
                "A learned lookup replaced the original discovery method.");

            string error;
            var selected = service.GetBindings();
            Assert(service.ExportBindings(selected, exportOne, out error),
                "The first sanitized export failed: " + error);
            Assert(service.ExportBindings(selected, exportTwo, out error),
                "The second sanitized export failed: " + error);

            var firstExport = File.ReadAllText(exportOne);
            var secondExport = File.ReadAllText(exportTwo);
            Assert(firstExport == secondExport, "Exports must be deterministic.");
            Assert(!firstExport.Contains("PrivateName") && !firstExport.Contains(@"C:\Users"),
                "The export leaked an absolute local path.");
            Assert(firstExport.Contains("AlphaGame.exe") && firstExport.Contains("123456"),
                "The export omitted the executable or Steam AppID.");

            Assert(service.DeleteBindings(new[] { executablePath }) == 1,
                "Deleting one learned association failed.");
            Assert(service.Count == 0, "The deleted association remained in memory.");
            WaitUntil(
                () => FileExistsWithoutText(cachePath, "AlphaGame.exe"),
                TimeSpan.FromSeconds(2),
                "The deletion was not persisted.");
            Assert(!File.Exists(cachePath + ".tmp"), "Atomic persistence left a temporary file behind.");
        }
    }

    private static void TestCancelledAndUnstableSessionsAreNotLearned(string root)
    {
        var gameList = CreateGameList();
        var game = FindGame(gameList, "Alpha Game");
        var cachePath = Path.Combine(root, "cancelled.json");

        using (var service = new ExecutableLearningService(cachePath, TimeSpan.FromMilliseconds(40)))
        {
            service.BeginObservation(
                50, @"D:\Games\Alpha\Cancelled.exe", game, "exact title",
                (pid, path) => true);
            service.CancelObservation(50);
            Thread.Sleep(100);
            Assert(service.Count == 0, "A cancelled session was learned.");

            service.BeginObservation(
                51, @"D:\Games\Alpha\ChangedPid.exe", game, "exact title",
                (pid, path) => pid == 999);
            Thread.Sleep(100);
            Assert(service.Count == 0, "A session with a changed PID was learned.");

            service.BeginObservation(
                52, @"D:\Games\Alpha\CancelledOne.exe", game, "exact title",
                (pid, path) => true);
            service.BeginObservation(
                53, @"D:\Games\Alpha\CancelledTwo.exe", game, "exact title",
                (pid, path) => true);
            Assert(service.PendingCount == 2,
                "The cancel-all setup did not retain both pending observations.");
            service.CancelObservation(0);
            Assert(service.PendingCount == 0,
                "Cancelling all observations left a pending executable.");
            Thread.Sleep(100);
            Assert(service.Count == 0, "A cancel-all observation was learned.");
            Assert(!File.Exists(cachePath), "An unstable session wrote a cache file.");
        }
    }

    private static void TestConcurrentObservationsAreIndependent(string root)
    {
        var gameList = CreateGameList();
        var game = FindGame(gameList, "Alpha Game");
        var cachePath = Path.Combine(root, "concurrent.json");

        using (var service = new ExecutableLearningService(
            cachePath, TimeSpan.FromMilliseconds(60)))
        {
            int stateChanges = 0;
            int bindingChanges = 0;
            service.StateChanged += () => Interlocked.Increment(ref stateChanges);
            service.BindingsChanged += () => Interlocked.Increment(ref bindingChanges);

            service.BeginObservation(
                60, @"D:\Games\Alpha\AlphaMain.exe", game, "database executable",
                (pid, path) => true);
            service.BeginObservation(
                61, @"D:\Games\Alpha\AlphaWorker.exe", game, "product name",
                (pid, path) => true);
            service.BeginObservation(
                62, @"D:\Games\Alpha\AlphaRender.exe", game, "file description",
                (pid, path) => true);

            Assert(service.PendingCount == 3,
                "Concurrent game processes did not retain independent learning observations.");

            service.CancelObservation(61);
            Assert(service.PendingCount == 2,
                "Cancelling one process also cancelled another process observation.");

            WaitUntil(() => service.Count == 2, TimeSpan.FromSeconds(2),
                "Independent stable observations were not both learned.");
            WaitUntil(() => Volatile.Read(ref stateChanges) >= 6,
                TimeSpan.FromSeconds(2),
                "Pending/validated state changes were not published to the UI.");
            Assert(Volatile.Read(ref bindingChanges) == 2,
                "Validated bindings did not each publish a binding change.");
            var learned = service.GetBindings();
            Assert(learned.Any(x => x.Executable == "AlphaMain.exe") &&
                   learned.Any(x => x.Executable == "AlphaRender.exe"),
                "The wrong concurrent executable observations were retained.");
            Assert(!learned.Any(x => x.Executable == "AlphaWorker.exe"),
                "A specifically cancelled executable observation was learned.");
        }
    }

    private static void TestRepeatedObservationDoesNotRestartStabilityWindow(string root)
    {
        var gameList = CreateGameList();
        var game = FindGame(gameList, "Alpha Game");
        var cachePath = Path.Combine(root, "repeated.json");
        var path = @"D:\Games\Alpha\AlphaRepeated.exe";

        using (var service = new ExecutableLearningService(
            cachePath, TimeSpan.FromMilliseconds(300)))
        {
            var started = Stopwatch.StartNew();
            service.BeginObservation(70, path, game, "database executable", (pid, exe) => true);
            Thread.Sleep(220);
            service.BeginObservation(70, path, game, "database executable", (pid, exe) => true);

            WaitUntil(() => service.Count == 1, TimeSpan.FromSeconds(2),
                "A repeated sighting never reached the stable state.");
            Assert(started.Elapsed < TimeSpan.FromMilliseconds(470),
                "A repeated sighting restarted the executable stability window.");
            Assert(service.PendingCount == 0,
                "A validated executable remained in the pending observation set.");
        }
    }

    private static void TestImmediateShutdownFlushesValidatedBinding(string root)
    {
        var gameList = CreateGameList();
        var game = FindGame(gameList, "Alpha Game");
        var cachePath = Path.Combine(root, "shutdown-flush.json");
        var service = new ExecutableLearningService(cachePath, TimeSpan.Zero);

        service.BeginObservation(
            71, @"D:\Games\Alpha\ShutdownFlush.exe", game, "database executable",
            (pid, path) => true);
        WaitUntil(() => service.Count == 1, TimeSpan.FromSeconds(2),
            "The shutdown-flush observation was not validated.");
        service.Dispose();

        Assert(File.Exists(cachePath),
            "Disposing immediately after validation lost the learned cache.");
        using (var reloaded = new ExecutableLearningService(cachePath, TimeSpan.Zero))
        {
            reloaded.InitializeAsync();
            WaitUntil(() => reloaded.Count == 1, TimeSpan.FromSeconds(2),
                "The synchronously flushed learned binding could not be reloaded.");
        }
    }

    private static void TestLimitedInformationProcessPathLookup()
    {
        using (var process = Process.GetCurrentProcess())
        {
            var path = NativeMethods.GetProcessPath((uint)process.Id);
            Assert(!string.IsNullOrWhiteSpace(path) && Path.IsPathRooted(path),
                "PROCESS_QUERY_LIMITED_INFORMATION did not return an absolute executable path.");
            Assert(string.Equals(
                    Path.GetFileName(path),
                    "ApexSenseBridgeTray.LearningTests.exe",
                    StringComparison.OrdinalIgnoreCase),
                "The limited-information process lookup returned the wrong executable.");
        }
    }

    private static void TestCorruptAndOversizedCaches(string root)
    {
        var corruptPath = Path.Combine(root, "corrupt.json");
        File.WriteAllText(corruptPath, "{ definitely not json");
        using (var corrupt = new ExecutableLearningService(corruptPath, TimeSpan.Zero))
        {
            corrupt.InitializeAsync();
            Thread.Sleep(100);
            Assert(corrupt.Count == 0, "A corrupt cache must be ignored.");
        }

        var oversizedPath = Path.Combine(root, "oversized.json");
        var now = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
        var sb = new StringBuilder();
        sb.Append("{\"version\":1,\"bindings\":[");
        for (int i = 0; i < 2100; i++)
        {
            if (i > 0) sb.Append(',');
            sb.Append("{\"path\":\"C:\\\\Games\\\\Game")
                .Append(i.ToString(CultureInfo.InvariantCulture))
                .Append(".exe\",\"gameTitle\":\"Alpha Game\",\"gameNormalized\":\"alphagame\",")
                .Append("\"steamAppId\":123456,\"detectionMethod\":\"test\",")
                .Append("\"firstSeenUtc\":\"").Append(now).Append("\",")
                .Append("\"lastSeenUtc\":\"").Append(now).Append("\",")
                .Append("\"successfulSessions\":1}");
        }
        sb.Append("]}");
        File.WriteAllText(oversizedPath, sb.ToString());

        using (var oversized = new ExecutableLearningService(oversizedPath, TimeSpan.Zero))
        {
            oversized.InitializeAsync();
            WaitUntil(() => oversized.Count > 0, TimeSpan.FromSeconds(2),
                "The oversized cache did not load.");
            Assert(oversized.Count == 2048, "The learned cache capacity was not enforced.");
        }
    }

    private static void TestMissPerformance(string root)
    {
        var service = new ExecutableLearningService(
            Path.Combine(root, "performance.json"), TimeSpan.Zero);
        var gameList = CreateGameList();
        SupportedGame ignored;
        const string missingPath = @"E:\Games\Missing\Missing.exe";

        for (int i = 0; i < 5000; i++) service.TryResolve(missingPath, gameList, out ignored);

        var samples = new long[20000];
        for (int i = 0; i < samples.Length; i++)
        {
            long started = Stopwatch.GetTimestamp();
            service.TryResolve(missingPath, gameList, out ignored);
            samples[i] = Stopwatch.GetTimestamp() - started;
        }
        Array.Sort(samples);
        double p99Milliseconds = samples[(samples.Length * 99) / 100] * 1000.0 / Stopwatch.Frequency;
        Console.WriteLine("Learned-cache miss p99: {0:F6} ms", p99Milliseconds);
        Assert(p99Milliseconds <= 0.05,
            "The learned-cache miss exceeded the 0.05 ms p99 budget.");
        service.Dispose();
    }

    private static void TestAmbiguousSteamAppIdFallsBackToNormalizedIdentity(string root)
    {
        const string json = "{\"games\":[" +
            "{\"title\":\"Alpha Game\",\"normalized\":\"alphagame\"," +
            "\"adaptiveTriggers\":true,\"hapticFeedback\":true,\"profile\":\"standard\",\"steamAppId\":777,\"steamAppIdVerified\":true}," +
            "{\"title\":\"Beta Game\",\"normalized\":\"betagame\"," +
            "\"adaptiveTriggers\":true,\"hapticFeedback\":true,\"profile\":\"standard\",\"steamAppId\":777,\"steamAppIdVerified\":true}]}";
        var gameList = CreateGameList(json);
        var alpha = FindGame(gameList, "Alpha Game");
        var path = @"F:\Games\Alpha\Alpha.exe";

        using (var service = new ExecutableLearningService(
            Path.Combine(root, "ambiguous.json"), TimeSpan.FromMilliseconds(25)))
        {
            service.BeginObservation(88, path, alpha, "exact title", (pid, executable) => true);
            WaitUntil(() => service.Count == 1, TimeSpan.FromSeconds(2),
                "The ambiguous-AppID test binding was not learned.");

            SupportedGame resolved;
            Assert(service.TryResolve(path, gameList, out resolved),
                "An ambiguous Steam AppID did not fall back to the normalized identity.");
            Assert(resolved != null && resolved.Title == "Alpha Game",
                "An ambiguous Steam AppID resolved to the wrong database entry.");
        }
    }

    private static void TestActivationPolicyStillAppliesAfterLearning()
    {
        var gameList = CreateGameList();
        var game = FindGame(gameList, "Alpha Game");
        var settings = new TraySettings();

        Assert(GameActivationPolicy.ShouldActivate(
                game, settings, "AlphaGame", "Alpha", "AlphaGame.exe"),
            "An eligible learned game was rejected by the shared activation policy.");

        settings.SetGameExcludedAliases(game.Normalized, game.Title, true);
        Assert(!GameActivationPolicy.ShouldActivate(
                game, settings, "AlphaGame", "Alpha", "AlphaGame.exe"),
            "A learned association bypassed the game exclusion policy.");
        Assert(settings.IsGameExcluded(game.Title),
            "The display-title exclusion alias was not recorded.");

        settings.SetGameExcludedAliases(game.Normalized, game.Title, false);
        Assert(!settings.IsGameExcluded(game.Normalized) &&
               !settings.IsGameExcluded(game.Title),
            "Re-adding a game left one of its exclusion aliases behind.");
        settings.TriggerOnAdaptiveTriggers = false;
        settings.TriggerOnHapticFeedback = false;
        Assert(!GameActivationPolicy.ShouldActivate(
                game, settings, "AlphaGame", "Alpha", "AlphaGame.exe"),
            "A learned association bypassed the disabled feature criteria.");

        settings.TriggerOnHapticFeedback = true;
        Assert(GameActivationPolicy.ShouldActivate(
                game, settings, "AlphaGame", "Alpha", "AlphaGame.exe"),
            "The haptic feature criterion did not activate the learned game.");
    }

    private static void TestManualFixGamesPreservePhysicalInput()
    {
        const string json = "{\"games\":[{" +
            "\"title\":\"Dying Light\",\"normalized\":\"dyinglight\"," +
            "\"adaptiveTriggers\":true,\"adaptiveTriggersManualFix\":true," +
            "\"hapticFeedback\":true,\"hapticFeedbackManualFix\":true," +
            "\"requiresManualFix\":true," +
            "\"manualFixUrl\":\"https://www.pcgamingwiki.com/wiki/Dying_Light\"," +
            "\"profile\":\"standard\",\"steamAppId\":239140," +
            "\"steamAppIdVerified\":true}]}";
        var game = FindGame(CreateGameList(json), "Dying Light");
        var settings = new TraySettings();

        Assert(game.RequiresManualFix &&
               game.AdaptiveTriggersManualFix &&
               game.HapticFeedbackManualFix,
            "The PCGamingWiki manual-fix flags were not loaded.");
        Assert(game.ManualFixUrl.EndsWith("/Dying_Light", StringComparison.Ordinal),
            "The PCGamingWiki help URL was not loaded.");
        Assert(!GameActivationPolicy.ShouldActivate(
                game, settings, "DyingLightGame", "Dying Light", "DyingLightGame.exe"),
            "A manual-fix-only game would still hide the working physical controller.");
        Assert(GameActivationPolicy.IsBlockedByManualFix(
                game, settings, "DyingLightGame", "Dying Light", "DyingLightGame.exe"),
            "The manual-fix block reason was not exposed to the notification path.");

        Assert(GameActivationPolicy.CanToggleManualFix(game, false) &&
               !GameActivationPolicy.CanToggleManualFix(game, true) &&
               !GameActivationPolicy.CanToggleManualFix(null, false),
            "The manual-fix allowance could be toggled on an excluded or missing game.");
        settings.SetManualFixAllowed(game.Normalized, true);
        Assert(GameActivationPolicy.ShouldActivate(
                game, settings, "DyingLightGame", "Dying Light", "DyingLightGame.exe") &&
               !GameActivationPolicy.IsBlockedByManualFix(
                game, settings, "DyingLightGame", "Dying Light", "DyingLightGame.exe"),
            "A manual-fix game the user allowed did not activate automatically.");
        settings.SetGameExcludedAliases(game.Normalized, game.Title, true);
        Assert(!GameActivationPolicy.ShouldActivate(
                game, settings, "DyingLightGame", "Dying Light", "DyingLightGame.exe"),
            "Allowing a manual-fix game bypassed its exclusion.");
        settings.SetGameExcludedAliases(game.Normalized, game.Title, false);
        settings.SetManualFixAllowed(game.Normalized, false);
        Assert(!GameActivationPolicy.ShouldActivate(
                game, settings, "DyingLightGame", "Dying Light", "DyingLightGame.exe"),
            "Revoking the manual-fix allowance left the game activating.");

        game.AdaptiveTriggersManualFix = false;
        Assert(GameActivationPolicy.ShouldActivate(
                game, settings, "DyingLightGame", "Dying Light", "DyingLightGame.exe"),
            "A native feature was incorrectly blocked by another feature's manual-fix state.");
        Assert(!GameActivationPolicy.IsBlockedByManualFix(
                game, settings, "DyingLightGame", "Dying Light", "DyingLightGame.exe"),
            "A game with a ready selected feature was incorrectly reported as fully blocked.");
    }

    private static void TestManualFixGuideEntries()
    {
        const string json = "{\"games\":[" +
            "{\"title\":\"Forza Horizon 5\",\"normalized\":\"forzahorizon5\"," +
            "\"adaptiveTriggers\":true,\"adaptiveTriggersManualFix\":true,\"requiresManualFix\":true," +
            "\"manualFixUrl\":\"https://www.pcgamingwiki.com/wiki/Forza_Horizon_5\"," +
            "\"manualFixDetails\":{\"adaptiveTriggers\":{\"note\":\"Requires DSX and RacingDSX.\"," +
            "\"links\":[{\"label\":\"RacingDSX\",\"url\":\"https://github.com/cosmii02/RacingDSX\"}," +
            "{\"label\":\"Local\",\"url\":\"file:///C:/Windows/System32/calc.exe\"}," +
            "{\"label\":\"Plain\",\"url\":\"http://example.com/fix\"}," +
            "{\"label\":\"Broken\"},\"text\"]," +
            "\"tools\":[\"DSX\",\"RacingDSX\"]}}}," +
            "{\"title\":\"Onimusha\",\"normalized\":\"onimusha\"," +
            "\"adaptiveTriggers\":true,\"adaptiveTriggersManualFix\":true," +
            "\"hapticFeedback\":true,\"hapticFeedbackManualFix\":true,\"requiresManualFix\":true," +
            "\"manualFixUrl\":\"https://www.pcgamingwiki.com/wiki/Onimusha\"," +
            "\"manualFixDetails\":{" +
            "\"adaptiveTriggers\":{\"note\":\"Use the mod.\",\"links\":[],\"tools\":[]}," +
            "\"hapticFeedback\":{\"note\":\"Use the mod.\",\"links\":[],\"tools\":[]}}}," +
            "{\"title\":\"Dying Light\",\"normalized\":\"dyinglight\"," +
            "\"hapticFeedback\":true,\"hapticFeedbackManualFix\":true,\"requiresManualFix\":true," +
            "\"manualFixUrl\":\"javascript:alert(1)\"," +
            "\"manualFixDetails\":{\"adaptiveTriggers\":{\"note\":\"Stale entry.\",\"links\":[],\"tools\":[]}}}," +
            "{\"title\":\"Native\",\"normalized\":\"native\",\"adaptiveTriggers\":true,\"manualFixDetails\":\"oops\"}" +
            "]}";
        var list = CreateGameList(json);

        var forza = FindGame(list, "Forza Horizon 5");
        Assert(forza.AdaptiveTriggersFix != null && forza.HapticFeedbackFix == null &&
               forza.AdaptiveTriggersFix.Links.Length == 3 &&
               forza.AdaptiveTriggersFix.Tools.SequenceEqual(new[] { "DSX", "RacingDSX" }),
            "The manual-fix notes of the catalogue were not loaded.");
        var forzaEntries = ManualFixGuide.BuildEntries(forza);
        Assert(forzaEntries.Count == 1 &&
               forzaEntries[0].Note == "Requires DSX and RacingDSX." &&
               forzaEntries[0].Links.Length == 1 &&
               forzaEntries[0].Links[0].Url == "https://github.com/cosmii02/RacingDSX" &&
               forzaEntries[0].FeatureKeys.SequenceEqual(new[] { "Loc_PillTriggers" }),
            "The guide kept a link that is not a plain HTTPS address.");
        Assert(ManualFixGuide.PageUrl(forza) == "https://www.pcgamingwiki.com/wiki/Forza_Horizon_5",
            "The PCGamingWiki page address was not exposed to the guide.");

        var onimusha = ManualFixGuide.BuildEntries(FindGame(list, "Onimusha"));
        Assert(onimusha.Count == 1 &&
               onimusha[0].FeatureKeys.SequenceEqual(new[] { "Loc_PillTriggers", "Loc_PillHaptics" }),
            "Identical notes for both features were not merged into one guide entry.");

        var dyingLight = FindGame(list, "Dying Light");
        Assert(ManualFixGuide.BuildEntries(dyingLight).All(entry =>
                   entry.Note != "Stale entry." && !entry.FeatureKeys.Contains("Loc_PillTriggers")),
            "A note of a feature that needs no manual fix reached the guide.");
        Assert(ManualFixGuide.PageUrl(dyingLight).Length == 0,
            "A non-HTTPS page address was exposed to the guide.");

        var staleCloud = CreateGameList("{\"games\":[" +
            "{\"title\":\"Forza Horizon 5\",\"normalized\":\"forzahorizon5\"," +
            "\"adaptiveTriggers\":true,\"adaptiveTriggersManualFix\":true,\"requiresManualFix\":true," +
            "\"manualFixUrl\":\"https://www.pcgamingwiki.com/wiki/Forza_Horizon_5\"}," +
            "{\"title\":\"Forza Motorsport 7\",\"normalized\":\"forzamotorsport7\"," +
            "\"adaptiveTriggers\":true,\"adaptiveTriggersManualFix\":true,\"requiresManualFix\":true," +
            "\"manualFixDetails\":{\"adaptiveTriggers\":{\"note\":\"Cloud note.\",\"links\":[],\"tools\":[]}}}," +
            "{\"title\":\"Forza Horizon 4\",\"normalized\":\"forzahorizon4\",\"adaptiveTriggers\":true}" +
            "]}");
        var filledFromEmbedded = ManualFixGuide.BuildEntries(FindGame(staleCloud, "Forza Horizon 5"));
        Assert(filledFromEmbedded.Count == 1 && filledFromEmbedded[0].Note.Length > 0,
            "A catalogue without manual-fix notes did not fall back to the notes embedded in the Tray.");
        var cloudWins = ManualFixGuide.BuildEntries(FindGame(staleCloud, "Forza Motorsport 7"));
        Assert(cloudWins.Count == 1 && cloudWins[0].Note == "Cloud note.",
            "The embedded notes replaced the notes of the up-to-date catalogue.");
        Assert(ManualFixGuide.BuildEntries(FindGame(staleCloud, "Forza Horizon 4")).Count == 0,
            "A game that needs no manual fix received the embedded notes.");

        var translated = CreateGameList("{\"games\":[" +
            "{\"title\":\"Forza Horizon 5\",\"normalized\":\"forzahorizon5\"," +
            "\"adaptiveTriggers\":true,\"adaptiveTriggersManualFix\":true,\"requiresManualFix\":true," +
            "\"manualFixDetails\":{\"adaptiveTriggers\":{\"note\":\"Requires DSX.\"," +
            "\"links\":[{\"label\":\"Custom config\",\"url\":\"https://example.com/a\"," +
            "\"translations\":{\"fr\":\"Configuration personnalisée\"}}]," +
            "\"tools\":[\"DSX\"],\"translations\":{\"fr\":\"Nécessite DSX.\",\"ja\":\"\",\"es\":5}}}}" +
            "]}");
        var translatedGame = FindGame(translated, "Forza Horizon 5");
        var french = ManualFixGuide.BuildEntries(translatedGame, "fr")[0];
        Assert(french.Note == "Nécessite DSX." && french.Links[0].Label == "Configuration personnalisée",
            "The note and link label were not shown in the selected language.");
        foreach (var language in new[] { "en", "ja", "es", "xx", "", null })
        {
            var fallback = ManualFixGuide.BuildEntries(translatedGame, language)[0];
            Assert(fallback.Note == "Requires DSX." && fallback.Links[0].Label == "Custom config",
                "A missing or empty translation did not fall back to the English text: " + language);
        }
        Assert(translatedGame.AdaptiveTriggersFix.Links[0].Translations["FR"] == "Configuration personnalisée",
            "Translation languages are not matched case-insensitively.");
        Assert(translatedGame.AdaptiveTriggersFix.Translations.Count == 1,
            "Empty or non-text translations were kept.");

        Assert(ManualFixGuide.BuildEntries(FindGame(staleCloud, "Forza Horizon 5"), "fr")[0].Note
                   .StartsWith("Nécessite DSX et RacingDSX", StringComparison.Ordinal),
            "The embedded fallback lost the translations of the notes.");

        var native = FindGame(list, "Native");
        Assert(native.AdaptiveTriggersFix == null && ManualFixGuide.BuildEntries(native).Count == 0,
            "A malformed manualFixDetails value produced guide entries.");
        Assert(ManualFixGuide.BuildEntries(null).Count == 0, "A missing game produced guide entries.");

        foreach (var url in new[] { "", "   ", "ftp://example.com/a", "http://example.com/a", "file:///C:/a.exe",
                     "javascript:alert(1)", "https://user:secret@example.com/a", "https://", "not a url" })
            Assert(!ManualFixGuide.IsOpenableUrl(url), "An unsafe address was accepted: " + url);
        Assert(ManualFixGuide.IsOpenableUrl("https://github.com/cosmii02/RacingDSX"),
            "A plain HTTPS address was rejected.");
    }

    private static void TestPerGameApexProfileSettings()
    {
        var settings = new TraySettings();
        Assert(settings.GetApexProfileSlot("spiderman2") == 0,
            "A game without an override did not keep the current Apex profile.");

        settings.SetApexProfileSlot("SpiderMan2", 3);
        Assert(settings.GetApexProfileSlot("spiderman2") == 3,
            "The per-game Apex profile was not resolved case-insensitively.");

        settings.SetApexProfileSlot("SPIDERMAN2", 4);
        Assert(settings.GetApexProfileSlot("spiderman2") == 4 &&
               settings.ApexProfileSlots.Count == 1,
            "Updating a per-game Apex profile created a duplicate key.");

        settings.SetApexProfileSlot("spiderman2", 0);
        Assert(settings.GetApexProfileSlot("spiderman2") == 0 &&
               settings.ApexProfileSlots.Count == 0,
            "Keeping the current profile did not remove the per-game override.");

        bool rejected = false;
        try { settings.SetApexProfileSlot("spiderman2", 5); }
        catch (ArgumentOutOfRangeException) { rejected = true; }
        Assert(rejected, "An invalid Apex profile slot was accepted.");
    }

    private static void TestOnboardProfileSelectorLock()
    {
        foreach (var model in new[] { "apex4", "unsupported" })
            Assert(ControllerDetectionService.LocksOnboardProfile(model),
                "The onboard profile selector stayed editable for " + model + ".");
        foreach (var status in new[] { "apex5", "Apex5", "apex6", "APEX6", "disconnected", "unavailable", ControllerDetectionService.Ambiguous, "", null })
            Assert(!ControllerDetectionService.LocksOnboardProfile(status),
                "The onboard profile selector was locked for " + (status ?? "null") + ".");
        Assert(ControllerDetectionService.LocksOnboardProfile(
                ControllerDetectionService.ParseVerifiedModel("Verified: Apex 4 (k2)")) &&
            !ControllerDetectionService.LocksOnboardProfile(
                ControllerDetectionService.ParseVerifiedModel("Verified: Apex 5 (k5)")),
            "The identified model did not drive the onboard profile lock.");
    }

    private static void TestManualBridgeModeIsNotPersisted()
    {
        var serializer = new System.Web.Script.Serialization.JavaScriptSerializer();
        var settings = new TraySettings { ForcedProfile = "standard" };
        var json = serializer.Serialize(settings);

        Assert(!json.Contains("ForcedProfile"),
            "The transient manual bridge mode was persisted as a durable setting.");

        var migrated = serializer.Deserialize<TraySettings>(
            "{\"ForcedProfile\":\"standard\",\"AutoDetectGames\":true}");
        migrated.ResetTransientState();
        Assert(migrated != null && migrated.ForcedProfile == "none",
            "A legacy persisted manual bridge mode still disables detection after restart.");
    }

    private static void TestTrayStartupOptions()
    {
        var empty = TrayStartupOptions.Parse(new string[0]);
        Assert(!empty.ShowDashboard && !empty.ForceAlwaysOn && !TrayStartupOptions.Parse(null).ForceAlwaysOn,
            "Launching the Tray without arguments requested a startup option.");

        var forced = TrayStartupOptions.Parse(new[] { "--FORCE-ALWAYS-ON", "--unknown" });
        Assert(forced.ForceAlwaysOn && !forced.ShowDashboard,
            "--force-always-on was not recognized, or it also requested the dashboard.");
        var both = TrayStartupOptions.Parse(new[] { "--show", "--force-always-on" });
        Assert(both.ForceAlwaysOn && both.ShowDashboard,
            "--show and --force-always-on did not combine.");
        Assert(TrayStartupOptions.Parse(new[] { "--show" }).ShowDashboard &&
               !TrayStartupOptions.Parse(new[] { "--show" }).ForceAlwaysOn,
            "--show alone requested continuous activation.");
        foreach (var near in new[] { "force-always-on", "--force-always-on=1", "--force-always-on-now", "-force-always-on", "" })
            Assert(!TrayStartupOptions.Parse(new[] { near }).ForceAlwaysOn,
                "A near-miss argument enabled continuous activation: '" + near + "'.");

        var settings = new TraySettings();
        Assert(settings.ForcedProfile == "none", "A new settings object started in manual bridge mode.");
        empty.ApplyTo(settings);
        Assert(settings.ForcedProfile == "none", "Starting without the option changed the manual bridge mode.");
        forced.ApplyTo(null);
        forced.ApplyTo(settings);
        Assert(settings.ForcedProfile == "standard", "--force-always-on did not enable the manual bridge mode.");

        var serializer = new System.Web.Script.Serialization.JavaScriptSerializer();
        var json = serializer.Serialize(settings);
        Assert(!json.Contains("ForcedProfile") && !json.Contains("standard"),
            "--force-always-on was written to the settings file.");
        var restarted = serializer.Deserialize<TraySettings>(json);
        restarted.ResetTransientState();
        Assert(restarted.ForcedProfile == "none",
            "--force-always-on survived a restart without the argument.");
    }

    private static void TestSharedBridgeArguments()
    {
        var cachedGames = CreateGameList("{\"games\":[{\"title\":\"Death Stranding 2: On the Beach\",\"profile\":\"standard\"}]}");
        Assert(FindGame(cachedGames, "Death Stranding 2: On the Beach").Profile == "death-stranding-2",
            "An older cached catalogue lost the embedded Death Stranding 2 remapping.");
        foreach (var explicitProfile in new[] { "none", "warframe" })
        {
            var explicitGames = CreateGameList("{\"games\":[{\"title\":\"Death Stranding 2: On the Beach\",\"profile\":\"" + explicitProfile + "\"}]}");
            Assert(FindGame(explicitGames, "Death Stranding 2: On the Beach").Profile == explicitProfile,
                "An explicit cloud profile was overwritten by the embedded fallback.");
        }
        var cachedAlanWake = CreateGameList("{\"games\":[{\"title\":\"Alan Wake II\",\"profile\":\"standard\"}]}");
        Assert(FindGame(cachedAlanWake, "Alan Wake II").Profile == "alan-wake-2",
            "An older cached catalogue lost the embedded Alan Wake 2 remapping.");
        Assert(BridgeArguments.Build("alan-wake-2", false, 12, false, 0).Contains(
            "--touchpad-profile alan-wake-2"),
            "The shared launcher dropped the Alan Wake 2 touchpad profile.");
        foreach (var profile in new[] { "spider-man-2", "miles-morales", "ghost-of-tsushima", "warframe", "death-stranding-2", "alan-wake-2" })
        {
            var entries = TouchpadRemapGuide.BuildEntries(profile);
            Assert(entries.Count > 0 && entries.All(entry =>
                    !string.IsNullOrEmpty(entry.ApexKey) && entry.ApexArguments.Length > 0 &&
                    !string.IsNullOrEmpty(entry.DualSenseKey)),
                "The touchpad remapping guide is incomplete for " + profile + ".");
        }
        Assert(TouchpadRemapGuide.BuildEntries("standard").Count == 0 && TouchpadRemapGuide.BuildEntries(null).Count == 0,
            "The touchpad remapping guide invented entries for a standard game.");
        var originalDeathStranding = CreateGameList("{\"games\":[{\"title\":\"Death Stranding Director's Cut\",\"profile\":\"standard\"}]}");
        Assert(FindGame(originalDeathStranding, "Death Stranding Director's Cut").Profile == "standard",
            "The Death Stranding 2 profile leaked into the original game.");
        Assert(BridgeArguments.Build("death-stranding-2", false, 12, false, 0).Contains(
            "--touchpad-profile death-stranding-2"),
            "The shared launcher dropped the Death Stranding 2 touchpad profile.");
        Assert(BridgeArguments.Build("Spider-Man-2", true, 12, true, 3) ==
               "bridge-triggers --touchpad-profile spider-man-2 --trigger-strength 100 --vibration-strength 100 " +
               "--apex4-gyro-strength 100 --apex4-gyro-yaw-strength 100 --rumble " +
               "--haptic-threshold 12 --sync-lightbar --apex-profile 3",
            "The shared bridge argument contract changed for a complete profile.");
        Assert(BridgeArguments.Build("unknown", true, 999, false, 9) ==
               "bridge-triggers --touchpad-profile none --trigger-strength 100 --vibration-strength 100 " +
               "--apex4-gyro-strength 100 --apex4-gyro-yaw-strength 100 --rumble --haptic-threshold 95",
            "The shared bridge argument contract did not normalize invalid settings.");
        Assert(BridgeArguments.Build(null, false, -1, false, 0) ==
               "bridge-triggers --touchpad-profile none --trigger-strength 100 --vibration-strength 100 " +
               "--apex4-gyro-strength 100 --apex4-gyro-yaw-strength 100",
            "The shared bridge argument contract did not preserve minimal defaults.");
    }

    private static void TestDualBridgeSettingsAndArguments()
    {
        var serializer = new System.Web.Script.Serialization.JavaScriptSerializer();
        var settings = new TraySettings();
        Assert(settings.DualBridgeEnabled, "Dual bridge mode must be on by default in the experimental build.");
        Assert(settings.DualRumbleMirrorEnabled,
            "Dual rumble mirroring must be on by default in the experimental dual bridge.");
        Assert(settings.TouchpadStickMode == "center",
            "Stick touchpad mode must default to center.");
        Assert(serializer.Deserialize<TraySettings>("{}").TouchpadStickMode == "center",
            "A legacy or empty settings file lost the touchpad-stick default.");
        Assert(TraySettings.NormalizeTouchpadStickMode(null) == "center" &&
               TraySettings.NormalizeTouchpadStickMode("SIDES") == "split" &&
               TraySettings.NormalizeTouchpadStickMode("off") == "off" &&
               TraySettings.NormalizeTouchpadStickMode("bogus") == "center",
            "Touchpad-stick mode name normalization is wrong.");
        Assert(settings.TouchpadStickButtons == "M1,M2,M3,M4,LM,RM,FN,TURBO",
            "All touchpad modifier buttons must be selected by default.");
        Assert(serializer.Deserialize<TraySettings>("{}").TouchpadStickButtons ==
               "M1,M2,M3,M4,LM,RM,FN,TURBO",
            "A legacy or empty settings file lost the default touchpad modifier buttons.");
        Assert(TraySettings.NormalizeTouchpadStickButtons(null) == "M1,M2,M3,M4,LM,RM,FN,TURBO" &&
               TraySettings.NormalizeTouchpadStickButtons("lm") == "LM" &&
               TraySettings.NormalizeTouchpadStickButtons("turbo; m1, LM, m1") == "M1,LM,TURBO" &&
               TraySettings.NormalizeTouchpadStickButtons("FN,unknown") == "FN" &&
               TraySettings.NormalizeTouchpadStickButtons("none") == "none" &&
               TraySettings.NormalizeTouchpadStickButtons("bogus") == "M1,M2,M3,M4,LM,RM,FN,TURBO",
            "Touchpad modifier-button normalization is wrong.");
        Assert(TraySettings.TouchpadStickButtonSelected("LM,TURBO", "TURBO") &&
               TraySettings.TouchpadStickButtonSelected("LM,TURBO", "lm") &&
               !TraySettings.TouchpadStickButtonSelected("LM,TURBO", "RM") &&
               !TraySettings.TouchpadStickButtonSelected("none", "LM"),
            "Selected touchpad modifier lookup is wrong.");
        Assert(serializer.Deserialize<TraySettings>("{}").DualRumbleMirrorEnabled,
            "A legacy or empty settings file disabled the dual rumble mirroring default.");
        Assert(!serializer.Deserialize<TraySettings>("{\"DualRumbleMirrorEnabled\":false}").DualRumbleMirrorEnabled,
            "A saved preference to turn dual rumble mirroring off was ignored.");
        Assert(serializer.Deserialize<TraySettings>("{\"AutoDetectGames\":true}").DualBridgeEnabled &&
               serializer.Deserialize<TraySettings>("{}").DualBridgeEnabled,
            "A legacy or empty settings file disabled the experimental dual bridge default.");
        Assert(!serializer.Deserialize<TraySettings>("{\"DualBridgeEnabled\":false}").DualBridgeEnabled,
            "A saved preference to turn dual bridge mode off was ignored.");
        var disabledSettings = new TraySettings { DualBridgeEnabled = false };
        Assert(serializer.Serialize(disabledSettings).Contains("\"DualBridgeEnabled\":false"),
            "A disabled dual bridge mode is not part of the persisted settings.");
        var restoredDisabled = serializer.Deserialize<TraySettings>(serializer.Serialize(disabledSettings));
        restoredDisabled.ResetTransientState();
        Assert(!restoredDisabled.DualBridgeEnabled && restoredDisabled.ForcedProfile == "none",
            "Restarting the Tray re-enabled dual bridge mode against the saved preference.");
        settings.DualBridgeEnabled = true;
        Assert(serializer.Serialize(settings).Contains("\"DualBridgeEnabled\":true"),
            "Dual bridge mode is not part of the persisted settings.");
        var restored = serializer.Deserialize<TraySettings>(serializer.Serialize(settings));
        Assert(restored.DualBridgeEnabled, "Dual bridge mode did not survive serialization.");
        settings.TouchpadStickButtons = "LM,TURBO";
        var restoredButtons = serializer.Deserialize<TraySettings>(serializer.Serialize(settings));
        Assert(restoredButtons.TouchpadStickButtons == "LM,TURBO",
            "Selected touchpad modifier buttons did not survive serialization.");
        var perModel = new TraySettings();
        perModel.SetTouchpadStickMode("apex5", "off");
        perModel.SetTouchpadStickButtons("apex5", "M2");
        perModel.SetTouchpadStickMode("apex6", "split");
        perModel.SetTouchpadStickButtons("apex6", "LM,TURBO");
        Assert(perModel.GetTouchpadStickMode("apex5") == "off" &&
               perModel.GetTouchpadStickButtons("apex5") == "M2" &&
               perModel.GetTouchpadStickMode("apex6") == "split" &&
               perModel.GetTouchpadStickButtons("apex6") == "LM,TURBO",
            "APEX 5 and APEX 6 did not keep separate touchpad settings.");
        var restoredPerModel = serializer.Deserialize<TraySettings>(serializer.Serialize(perModel));
        Assert(restoredPerModel.GetTouchpadStickMode("apex5") == "off" &&
               restoredPerModel.GetTouchpadStickButtons("apex5") == "M2" &&
               restoredPerModel.GetTouchpadStickMode("apex6") == "split" &&
               restoredPerModel.GetTouchpadStickButtons("apex6") == "LM,TURBO",
            "Per-model touchpad settings did not survive serialization.");
        var legacyOnly = serializer.Deserialize<TraySettings>(
            "{\"TouchpadStickMode\":\"split\",\"TouchpadStickButtons\":\"LM,RM\"}");
        legacyOnly.EnsureTouchpadStickByModelDefaults();
        Assert(legacyOnly.GetTouchpadStickMode("apex5") == "split" &&
               legacyOnly.GetTouchpadStickMode("apex6") == "split" &&
               legacyOnly.GetTouchpadStickButtons("apex5") == "LM,RM" &&
               legacyOnly.GetTouchpadStickButtons("apex6") == "LM,RM",
            "Legacy global touchpad settings were not migrated to both supported models.");
        restored.ResetTransientState();
        Assert(restored.DualBridgeEnabled && restored.ForcedProfile == "none",
            "Restarting the Tray lost the durable dual bridge preference or kept the transient manual mode.");

        // bridge-dual keeps the normal bridge-triggers option set; the engine
        // strips the options two children cannot share. Only the command token
        // and the (omitted) positional device index change in the Tray.
        var builder = typeof(EngineSessionManager).GetMethod("BuildArguments", BindingFlags.Static | BindingFlags.NonPublic);
        var dualSettings = new TraySettings
        {
            ForcedProfile = "standard",
            SpeakerAudioRoutingEnabled = true,
            SpeakerAudioOutputDeviceId = "{0.0.0.00000000}.{aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee}",
            SpeakerAudioGainPercent = 175,
            MicrophoneAudioRoutingEnabled = true,
            MicrophoneAudioDeviceId = "{0.0.1.00000000}.{11111111-2222-3333-4444-555555555555}",
            TriggerStudioGameProcess = "AlphaGame.exe"
        };
        dualSettings.GetControllerCalibration("apex5").TriggerStrengthPercent = 35;
        dualSettings.GetControllerCalibration("apex6").TriggerStrengthPercent = 180;
        dualSettings.GetControllerCalibration("apex6").VibrationStrengthPercent = 150;
        dualSettings.TouchpadStickMode = "split";
        dualSettings.TouchpadStickButtons = "LM, RM";

        dualSettings.DualBridgeEnabled = false;
        var single = (string)builder.Invoke(null, new object[] { "standard", dualSettings, 2, "Alpha" });
        dualSettings.DualBridgeEnabled = true;
        var dual = (string)builder.Invoke(null, new object[] { "standard", dualSettings, 2, "Alpha" });
        Assert(single.StartsWith("bridge-triggers ", StringComparison.Ordinal) &&
               dual.StartsWith("bridge-dual ", StringComparison.Ordinal),
            "Dual bridge mode did not select the bridge-dual command.");
        Assert(dual == "bridge-dual" + single.Substring("bridge-triggers".Length),
            "Dual bridge mode changed options other than the command token.");
        Assert(dual.Contains("--controller-calibration apex4:") &&
               dual.Contains("--controller-calibration apex5:") &&
               dual.Contains("--controller-calibration apex6:"),
            "Dual bridge mode dropped the per-model calibration arguments.");
        Assert(dual.Contains("--audio-routing") && dual.Contains("--microphone-routing") &&
               dual.Contains("--dock-profile-sync") && dual.Contains("--trigger-log") &&
               dual.Contains("--trigger-profiles") && dual.Contains("--release-physical-controller") &&
               dual.Contains("--defer-physical-controller-stop"),
            "Dual bridge mode should pass the normal Tray option set; the supervisor strips what two children cannot share.");
        Assert(single.Contains(" --touchpad-stick-mode split") &&
               dual.Contains(" --touchpad-stick-mode split"),
            "The Tray did not pass the configured touchpad-stick mode to the bridge.");
        Assert(single.Contains(" --touchpad-stick-buttons LM,RM") &&
               dual.Contains(" --touchpad-stick-buttons LM,RM"),
            "The Tray did not pass the selected touchpad modifier buttons to the bridge.");
        Assert(!dual.Contains("--no-rumble-mirror"),
            "Dual rumble mirroring is on by default, so the default dual command must not disable it.");
        dualSettings.DualRumbleMirrorEnabled = false;
        var dualNoMirror = (string)builder.Invoke(null, new object[] { "standard", dualSettings, 2, "Alpha" });
        Assert(dualNoMirror.Contains(" --no-rumble-mirror"),
            "Turning dual rumble mirroring off did not pass --no-rumble-mirror.");
        dualSettings.DualBridgeEnabled = false;
        var singleMirrorOff = (string)builder.Invoke(null, new object[] { "standard", dualSettings, 2, "Alpha" });
        Assert(!singleMirrorOff.Contains("--no-rumble-mirror"),
            "A single-bridge command unexpectedly contains the dual-only mirror flag.");
        dualSettings.DualBridgeEnabled = true;
        dualSettings.DualRumbleMirrorEnabled = true;
        dualSettings.TouchpadStickMode = "off";
        var touchpadOff = (string)builder.Invoke(null, new object[] { "standard", dualSettings, 2, "Alpha" });
        Assert(touchpadOff.Contains(" --touchpad-stick-mode off"),
            "Turning the stick touchpad off did not reach the bridge arguments.");
        dualSettings.TouchpadStickMode = "center";
        dualSettings.TouchpadStickButtons = "M2";
        var touchpadM2 = (string)builder.Invoke(null, new object[] { "standard", dualSettings, 2, "Alpha" });
        Assert(touchpadM2.Contains(" --touchpad-stick-buttons M2"),
            "Changing the touchpad modifier button did not reach the bridge arguments.");
        Assert(EngineSessionManager.SelectBridgeCommand("bridge-triggers --rumble", false) == "bridge-triggers --rumble" &&
               EngineSessionManager.SelectBridgeCommand("bridge-triggers --rumble", true) == "bridge-dual --rumble" &&
               EngineSessionManager.SelectBridgeCommand("bridge-triggers", true) == "bridge-dual" &&
               EngineSessionManager.SelectBridgeCommand("other --rumble", true) == "other --rumble" &&
               EngineSessionManager.SelectBridgeCommand(null, true) == null,
            "The bridge command token replacement is wrong.");

        string pathA = @"\\?\hid#vid_37d7&pid_2403&mi_02&col03#8&aaaa&0&0002#{4d1e55b2}";
        string pathB = @"\\?\hid#vid_37d7&pid_2401&mi_02&col03#8&bbbb&0&0002#{4d1e55b2}";
        string listing;
        string listingState = ControllerDetectionService.ParseCandidate(
            "Found 2 candidate(s):\r\n\r\n" +
            FabricatedCandidate(0, "Flydigi APEX 6 Pro", "0x37D7:0x2403", 64, pathA) +
            FabricatedCandidate(1, "Flydigi APEX 5", "0x37D7:0x2401", 33, pathB), out listing);
        Assert(listingState == ControllerDetectionService.Ambiguous, "The two-controller listing was not parsed.");
        var keys = ControllerDetectionService.SplitCandidates(listing).Select(ControllerDetectionService.KeyOf).ToArray();
        Func<string, string, ControllerDetectionService.CandidateReader> reader = (candidate, status) =>
            delegate(out string fingerprint) { fingerprint = candidate; return status; };
        var indexSettings = new TraySettings
        {
            SelectedControllerKey = keys.Length > 1 ? keys[1] : null,
            DualBridgeEnabled = false
        };
        var ambiguousReader = reader(listing, ControllerDetectionService.Ambiguous);
        Assert(EngineSessionManager.DevicePathArgumentForSession(indexSettings, ambiguousReader) ==
            " --device-path \"" + keys[1] + "\"",
            "Single-bridge selection lost its physical HID path.");
        indexSettings.DualBridgeEnabled = true;
        Assert(EngineSessionManager.DevicePathArgumentForSession(indexSettings, ambiguousReader) == "",
            "Dual bridge mode appended a positional controller index.");
        Assert(EngineSessionManager.DevicePathArgumentForSession(null, ambiguousReader) == "",
            "A session without settings appended a controller index.");

        var timeoutSettings = new TraySettings { DualBridgeEnabled = false };
        Assert(EngineSessionManager.StartupTimeoutSeconds(timeoutSettings) == 30 &&
               EngineSessionManager.StartupTimeoutSeconds(null) == 30,
            "The automatic single-bridge startup timeout changed.");
        timeoutSettings.InitializationTimeoutSeconds = 60;
        Assert(EngineSessionManager.StartupTimeoutSeconds(timeoutSettings) == 60,
            "The configured single-bridge startup timeout changed.");
        timeoutSettings.ForcedProfile = "standard";
        Assert(EngineSessionManager.StartupTimeoutSeconds(timeoutSettings) == 105,
            "The manual single-bridge reconnect allowance changed.");
        timeoutSettings.DualBridgeEnabled = true;
        Assert(EngineSessionManager.StartupTimeoutSeconds(timeoutSettings) == 135,
            "A manual dual bridge did not add the 30 s dual startup allowance.");
        timeoutSettings.ForcedProfile = "none";
        Assert(EngineSessionManager.StartupTimeoutSeconds(timeoutSettings) == 90,
            "An automatic dual bridge did not add the 30 s dual startup allowance.");
        Assert(EngineSessionManager.StartupTimeoutSeconds(new TraySettings()) == 60,
            "The experimental dual-by-default settings did not get the dual startup allowance.");
    }

    private static void TestDualBridgeWaitingAndErrorLocalization()
    {
        var root = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", ".."));
        var window = File.ReadAllText(Path.Combine(root, "ApexSenseBridgeTray", "GameListWindow.xaml.cs"), Encoding.UTF8);
        var xaml = File.ReadAllText(Path.Combine(root, "ApexSenseBridgeTray", "GameListWindow.xaml"), Encoding.UTF8);
        var localizer = File.ReadAllText(Path.Combine(root, "ApexSenseBridgeTray", "Common", "SessionErrorMessage.cs"), Encoding.UTF8);
        var manager = File.ReadAllText(Path.Combine(root, "ApexSenseBridgeTray", "Services", "EngineSessionManager.cs"), Encoding.UTF8);
        var app = File.ReadAllText(Path.Combine(root, "ApexSenseBridgeTray", "App.xaml.cs"), Encoding.UTF8);
        var ru = File.ReadAllText(Path.Combine(root, "ApexSenseBridgeTray", "Resources", "Languages", "ru.json"), Encoding.UTF8);
        Assert(window.Contains("manualWaitingForControllers") &&
               window.Contains("Loc_SessionWaitingSecondController") &&
               window.Contains("ConnectedControllerCount >= 2") &&
               window.Contains("StartForcedManualSessionAsync") &&
               window.Contains("TryStartForcedManualSessionWhenReadyAsync") &&
               window.Contains("dualBridgeImplicitManual = !manualWasForced") &&
               window.Contains("if (manualForced && implicitManual)") &&
               window.Contains("else if (manualForced)") &&
               window.Contains("SessionErrorMessage.Localize(reason)") &&
               window.Contains("SessionErrorMessage.Localize(error)"),
            "Dual bridge waiting, automatic start or explicit manual retention is not wired.");
        Assert(xaml.Contains("ToolTip=\"{DynamicResource Loc_DockProfileSyncHint}\"") &&
               xaml.Contains("ToolTip=\"{DynamicResource Loc_SpeakerAudioRoutingHint}\"") &&
               xaml.Contains("ToolTip=\"{DynamicResource Loc_MicrophoneRoutingHint}\"") &&
               !xaml.Contains("Text=\"{DynamicResource Loc_DockProfileSyncHint}\"") &&
               !xaml.Contains("Text=\"{DynamicResource Loc_SpeakerAudioRoutingHint}\"") &&
               !xaml.Contains("Text=\"{DynamicResource Loc_MicrophoneRoutingHint}\""),
            "Dock profile / audio gain / recording device descriptions must be hover-only tooltips.");
        Assert(localizer.Contains("Loc_ErrNoApexHid") &&
               localizer.Contains("Loc_ErrNoApexDualBridge") &&
               localizer.Contains("Loc_ErrSeveralApexControllers") &&
               manager.Contains("Loc_ErrEngineUnexpectedExit") &&
               manager.Contains("Loc_ErrExternalSessionActive") &&
               manager.Contains("Loc_ErrEngineMissing") &&
               manager.Contains("Loc_ErrStopNotConfirmed") &&
               !manager.Contains("Le moteur s'est arrêté") &&
               app.Contains("SessionErrorMessage.Localize(err)") &&
               ru.Contains("Ожидание 2 контроллера") &&
               ru.Contains("Не найден контроллер APEX 4/5/6 для двух мостов") &&
               ru.Contains("Не удалось определить APEX"),
            "Raw engine errors and red dashboard labels are not fully localized.");
    }

    private static void TestDualBridgeLocalization()
    {
        var root = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", ".."));
        var directory = Path.Combine(root, "ApexSenseBridgeTray", "Resources", "Languages");
        var serializer = new System.Web.Script.Serialization.JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        var english = serializer.Deserialize<Dictionary<string, object>>(
            File.ReadAllText(Path.Combine(directory, "en.json"), Encoding.UTF8));
        var keys = new[] { "Loc_SectionExperimental", "Loc_DualBridge", "Loc_DualBridgeTooltip", "Loc_DualBridgeHint" };
        Assert((string)english["Loc_DualBridge"] == "Dual bridge",
            "The English dual-bridge title changed.");
        Assert((string)english["Loc_SectionExperimental"] == "BETA" &&
               (string)english["Loc_BtnTriggerStudioOpen"] == "Trigger Effect Editor" &&
               (string)english["Loc_TriggerStudioTitle"] == "Trigger editor",
            "The English settings section or Trigger Effect Editor title changed.");
        Assert(((string)english["Loc_DualBridgeHint"]).Contains("two") &&
               ((string)english["Loc_DualBridgeHint"]).Contains("APEX 5") &&
               ((string)english["Loc_DualBridgeHint"]).Contains("APEX 6 Pro") &&
               ((string)english["Loc_DualBridgeHint"]).Contains("Audio routing") &&
               ((string)english["Loc_DualBridgeHint"]).Contains("dock") &&
               ((string)english["Loc_DualBridgeHint"]).Contains("profile") &&
               ((string)english["Loc_DualBridgeHint"]).Contains("On by default in this beta build"),
            "The English dual-bridge hint no longer explains the requirement, default and limitations.");
        foreach (var language in new[] { "en", "es", "fr", "ja", "ko", "pt", "ru", "vi", "zh" })
        {
            var entries = serializer.Deserialize<Dictionary<string, object>>(
                File.ReadAllText(Path.Combine(directory, language + ".json"), Encoding.UTF8));
            Assert(entries.Count == english.Count,
                language + " does not have the same localization key count as English.");
            foreach (var key in english.Keys)
                Assert(entries.ContainsKey(key), language + " is missing " + key + ".");
            foreach (var key in keys)
            {
                object value;
                Assert(entries.TryGetValue(key, out value) && !string.IsNullOrWhiteSpace(value as string),
                    language + " has no " + key + ".");
                Assert(!((string)value).Contains("\n") && !((string)value).Contains("\r"),
                    language + " has a multi-line " + key + ".");
                if (language == "ru")
                    Assert((string)value != (string)english[key], "Russian reuses the English " + key + ".");
                else
                    Assert((string)value == (string)english[key],
                        language + " should fall back to the English " + key + ".");
            }
        }
        var russian = serializer.Deserialize<Dictionary<string, object>>(
            File.ReadAllText(Path.Combine(directory, "ru.json"), Encoding.UTF8));
        Assert((string)russian["Loc_DualBridge"] == "Два моста",
            "The Russian dual-bridge title changed.");
        Assert((string)russian["Loc_SectionExperimental"] == "Два геймпада · Бета" &&
               (string)russian["Loc_BtnTriggerStudioOpen"] == "Редактор эффектов триггера" &&
               (string)russian["Loc_TriggerStudioTitle"] == "Редактор триггеров" &&
               (string)russian["Loc_NavTriggerStudioTitle"] == "Редактор эффектов триггера APEX 6 Pro",
            "The Russian BETA section or Trigger Effect Editor title changed.");
        Assert(((string)russian["Loc_DualBridgeHint"]).Contains("APEX 5") &&
               ((string)russian["Loc_DualBridgeHint"]).Contains("APEX 6 Pro") &&
               ((string)russian["Loc_DualBridgeHint"]).Contains("док-станции") &&
               ((string)russian["Loc_DualBridgeTooltip"]).Contains("по умолчанию") &&
               ((string)russian["Loc_DualBridgeHint"]).Contains("отдельный DualSense"),
             "The Russian dual-bridge hint dropped the controller example, default or dock limitation.");
        Assert((string)english["Loc_DockPresetOnion"] == "Onion Skin",
            "The English onion-skin toggle must be named Onion Skin.");
        Assert((string)russian["Loc_DockPresetOnion"] == "Показывать предыдущий кадр",
            "The Russian onion-skin toggle must be named Показывать предыдущий кадр.");
        foreach (var language in new[] { "en", "es", "fr", "ja", "ko", "pt", "ru", "vi", "zh" })
        {
            var entries = serializer.Deserialize<Dictionary<string, object>>(
                File.ReadAllText(Path.Combine(directory, language + ".json"), Encoding.UTF8));
            Assert(!entries.ContainsKey("Loc_DockPresetFireEffect") &&
                   !entries.ContainsKey("Loc_DockPresetFireConfirm") &&
                   !entries.ContainsKey("Loc_DockPresetFireDone"),
                language + " still contains removed campfire localization.");
            if (language != "ru")
                Assert((string)entries["Loc_DockPresetOnion"] == "Onion Skin",
                    language + " must fall back to the English Onion Skin label.");
        }

        var window = File.ReadAllText(Path.Combine(root, "ApexSenseBridgeTray", "GameListWindow.xaml"), Encoding.UTF8);
        Assert(window.Contains("x:Name=\"TileDualBridge\"") &&
               window.Contains("x:Name=\"TileSettingDualBridge\"") &&
               window.Contains("{DynamicResource Loc_DualBridgeHint}") &&
               window.Contains("{DynamicResource Loc_DualBridge}") &&
               window.Contains("{DynamicResource Loc_SectionExperimental}"),
            "The Tray does not expose the dual-bridge settings row and home tile.");
        var code = File.ReadAllText(Path.Combine(root, "ApexSenseBridgeTray", "GameListWindow.xaml.cs"), Encoding.UTF8);
        Assert(code.Contains("if (TileDualBridge != null) items.Add(TileDualBridge);") &&
               System.Text.RegularExpressions.Regex.IsMatch(code, @"TileSettingLanguage,\s*TileSettingDualBridge") &&
               code.Contains("OnToggleDualBridgeClick") &&
               code.Contains("OnSettingDualBridgeToggled"),
            "The dual-bridge tiles are not wired into navigation or handlers.");
    }

    private static void TestBugReportTargetsFork()
    {
        var root = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", ".."));
        var code = File.ReadAllText(
            Path.Combine(root, "ApexSenseBridgeTray", "BugReportWindow.xaml.cs"), Encoding.UTF8);
        Assert(code.Contains("https://github.com/flippo2kk/ApexSenseBridge-Extended/issues/new") &&
               !code.Contains("ReynArts/ApexSenseBridge/issues/new") &&
               code.Contains("GitHubNewIssueUrl +") &&
               code.Contains("BuildIssueTitle") && code.Contains("BuildIssueBody"),
            "Bug reports must open a draft issue in the fork's GitHub repository.");
        var xaml = File.ReadAllText(
            Path.Combine(root, "ApexSenseBridgeTray", "BugReportWindow.xaml"), Encoding.UTF8);
        Assert(xaml.Contains("x:Name=\"BtnSendAnonymous\"") &&
               xaml.Contains("Visibility=\"Collapsed\""),
            "The upstream anonymous relay button must stay hidden from users.");
    }

    private static void TestUpdateRateLimitFallback()
    {
        var root = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", ".."));
        var code = File.ReadAllText(
            Path.Combine(root, "ApexSenseBridgeTray", "Services", "UpdateCheckerService.cs"), Encoding.UTF8);
        Assert(code.Contains("releases/latest") &&
               code.Contains("releases/expanded_assets/") &&
               code.Contains("TryFetchLatestFromApiAsync") &&
               code.Contains("TryFetchLatestFromGitHubWebAsync") &&
               code.Contains("ExtractTagFromReleaseUri") &&
               code.Contains("ApplyAssetsFromReleasePageAsync") &&
               code.Contains("if (!checkSucceeded)"),
            "Update checks must fall back from the rate-limited GitHub API to the public release pages.");
    }

    private static void TestStartupAndAutoUpdateWiring()
    {
        var root = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", ".."));
        var settings = new TraySettings();
        Assert(settings.CheckUpdatesOnStartup && !settings.LaunchAtStartup,
            "Startup update check must default on and autostart must default off.");
        var xaml = File.ReadAllText(Path.Combine(root, "ApexSenseBridgeTray", "GameListWindow.xaml"), Encoding.UTF8);
        var window = File.ReadAllText(Path.Combine(root, "ApexSenseBridgeTray", "GameListWindow.xaml.cs"), Encoding.UTF8);
        var app = File.ReadAllText(Path.Combine(root, "ApexSenseBridgeTray", "App.xaml.cs"), Encoding.UTF8);
        Assert(xaml.Contains("x:Name=\"TileSettingStartupCheck\"") &&
               xaml.Contains("x:Name=\"TileSettingAutostart\"") &&
               window.Contains("OnSettingStartupCheckToggled") &&
               window.Contains("OnSettingAutostartToggled") &&
               window.Contains("StartupRegistrationService.TrySetEnabled") &&
               app.Contains("StartupRegistrationService.Reconcile(settings.LaunchAtStartup)") &&
               app.Contains("if (settings.CheckUpdatesOnStartup)") &&
               app.Contains("PromptForUpdateAsync(startupUpdate)"),
            "Startup update check / autostart settings are not wired into the Tray.");
        var checker = File.ReadAllText(Path.Combine(root, "ApexSenseBridgeTray", "Services", "UpdateCheckerService.cs"), Encoding.UTF8);
        var portable = File.ReadAllText(Path.Combine(root, "ApexSenseBridgeTray", "Services", "PortableUpdateService.cs"), Encoding.UTF8);
        var helper = File.ReadAllText(Path.Combine(root, "ApexSenseBridgeTray", "PortableUpdateWindow.xaml.cs"), Encoding.UTF8);
        Assert(checker.Contains("TryApplyPortableUpdateAsync") &&
               checker.Contains("PortableZipUrl") && checker.Contains("ChecksumUrl") &&
               portable.Contains("SHA256SUMS.txt") && portable.Contains("ComputeSha256") &&
               portable.Contains("ApexSenseBridge-Portable.zip") && portable.Contains("ApplyPayload") &&
               portable.Contains("Loc_PortableUpdateDownloading") &&
               helper.Contains("PortableUpdateService.ExecuteAsync") &&
               portable.Contains("HelperArgument"),
            "The automatic portable update flow is incomplete.");
        var appSource = File.ReadAllText(Path.Combine(root, "ApexSenseBridgeTray", "App.xaml.cs"), Encoding.UTF8);
        Assert(appSource.Contains("PortableUpdateService.HelperArgument") &&
               appSource.Contains("PortableUpdateHelper.Run(e.Args[1])"),
            "The Tray does not enter the update helper mode.");
    }

    private static void TestStartBridgeAtStartupAndStatusPolish()
    {
        var root = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", ".."));
        var settings = new TraySettings();
        Assert(!settings.StartBridgeAtStartup, "Start bridge at startup must default off.");
        var serializer = new System.Web.Script.Serialization.JavaScriptSerializer();
        Assert(serializer.Deserialize<TraySettings>("{\"StartBridgeAtStartup\":true}").StartBridgeAtStartup,
            "The durable Start bridge setting was not deserialized.");

        var xaml = File.ReadAllText(Path.Combine(root, "ApexSenseBridgeTray", "GameListWindow.xaml"), Encoding.UTF8);
        var window = File.ReadAllText(Path.Combine(root, "ApexSenseBridgeTray", "GameListWindow.xaml.cs"), Encoding.UTF8);
        var app = File.ReadAllText(Path.Combine(root, "ApexSenseBridgeTray", "App.xaml.cs"), Encoding.UTF8);
        var detection = File.ReadAllText(Path.Combine(root, "ApexSenseBridgeTray", "Services", "ControllerDetectionService.cs"), Encoding.UTF8);
        Assert(xaml.Contains("x:Name=\"TileSettingStartBridge\"") &&
               xaml.Contains("x:Name=\"BadgeSettingStartBridge\"") &&
               xaml.Contains("Loc_StartBridgeAtStartupHint") &&
               window.Contains("OnSettingStartBridgeToggled") &&
               window.Contains("StartBridgeAtStartup = !settings.StartBridgeAtStartup") &&
               window.Contains("UpdateSettingToggle(BadgeSettingStartBridge, DotSettingStartBridge, settings.StartBridgeAtStartup)") &&
               app.Contains("bool startBridgeOnLaunch = startupOptions.ForceAlwaysOn || settings.StartBridgeAtStartup") &&
               app.Contains("StartForcedAlwaysOnSession(startupOptions.ForceAlwaysOn)") &&
               app.Contains("ControllerDetectionService.ReadConnectedControllerCount()") &&
               app.Contains("int needed = settings.DualBridgeEnabled ? 2 : 1") &&
               detection.Contains("internal static int ReadConnectedControllerCount()"),
            "The Start bridge at Windows startup setting is not fully wired.");

        Assert(window.Contains("if (external.Phase == SessionPhase.Failed) reason = external.Message;") &&
               window.Contains("!unknownExternal && sessionManager != null && phase == \"Failed\"") &&
               window.Contains("bool activeStyle = anyActive && phase == \"Ready\"") &&
               !window.Contains("external.Phase == SessionPhase.Ready ? null : external.Message"),
            "Start/stop progress reasons can still be shown as red dashboard errors.");
        Assert(window.Contains("IsManualBridgeSessionActive()") &&
               window.Contains("if (started && !IsForcedManualStandard)") &&
               window.Contains("sessionManager.IsBusy || manualForcedStartPending") &&
               window.Contains("if (manualForced && !IsForcedManualStandard)"),
            "Disabling forced activation during startup or a stale manual session is not handled.");
        var localizer = File.ReadAllText(Path.Combine(root, "ApexSenseBridgeTray", "Common", "SessionErrorMessage.cs"), Encoding.UTF8);
        Assert(localizer.Contains("Bridge initialization started.") &&
               localizer.Contains("Bridge cleanup in progress.") &&
               localizer.Contains("Manual bridge disabled") &&
               localizer.Contains("Loc_ManualBridgeDisabled") &&
               localizer.Contains("Loc_ErrBridgeStartupInterrupted"),
            "Engine start/stop progress messages are not localized.");
        var dialogXaml = File.ReadAllText(Path.Combine(root, "ApexSenseBridgeTray", "UpdateDialogWindow.xaml"), Encoding.UTF8);
        Assert(dialogXaml.Contains("Source=\"Resources/logo.png\"") &&
               !dialogXaml.Contains("M 19,7 A 8,8 0 0 0 5.6,10.4"),
            "The update dialog header was not switched to the application logo.");
    }

    private static void TestReattachRecoveryLocalizationAndOwnerGuard()
    {
        var root = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", ".."));
        var engine = File.ReadAllText(Path.Combine(root, "src", "platform", "windows",
            "WindowsPhysicalControllerIsolation.cpp"), Encoding.UTF8);
        Assert(engine.Contains("Never tear down isolation that is still owned") &&
               engine.Contains("if (exists && mode == detail::ApexRecoveryMode::StaleSession &&") &&
               engine.Contains("processIsRunning(snapshot.ownerProcessId)") &&
               engine.Contains("Another ApexSenseBridge process owns the active controller isolation."),
            "Stale-session recovery must not take ownership away from a live bridge process.");

        var localizer = File.ReadAllText(Path.Combine(root, "ApexSenseBridgeTray", "Common", "SessionErrorMessage.cs"), Encoding.UTF8);
        var ru = File.ReadAllText(Path.Combine(root, "ApexSenseBridgeTray", "Resources", "Languages", "ru.json"), Encoding.UTF8);
        Assert(localizer.Contains("Loc_ErrPhysicalApexDidNotReturn") &&
               localizer.Contains("Loc_ErrIsolationRefreshFailed") &&
               localizer.Contains("Loc_ErrRecoveryMarkerMismatch") &&
               localizer.Contains("Loc_ErrIsolationOwnedByAnother") &&
               localizer.Contains("Loc_ErrControllerNotVisibleYet") &&
               localizer.Contains("Loc_ErrHidHideInactiveDuringReconnect") &&
               ru.Contains("Геймпад APEX не вернулся после переподключения") &&
               ru.Contains("маркер восстановления контроллера больше не принадлежит этому сеансу") &&
               ru.Contains("Активной изоляцией контроллера владеет другой процесс ApexSenseBridge"),
            "Controller reattach / isolation recovery errors are not localized.");
    }

    private static void TestGameExecutableSettings()
    {
        var settings = new TraySettings();
        string game;
        Assert(settings.TriggerStrengthPercent == 100 && settings.VibrationStrengthPercent == 100 &&
               settings.Apex4GyroStrengthPercent == 100 && settings.Apex4GyroYawStrengthPercent == 100,
            "Default strengths changed.");
        settings.SetGameExecutable("alpha", @"D:\Games\Alpha\game.EXE");
        Assert(settings.TryGetGameForExecutable(@"d:\games\alpha\GAME.exe", out game) && game == "alpha", "Configured absolute path did not resolve.");
        Assert(!settings.TryGetGameForExecutable(@"D:\Other\game.exe", out game), "Configured path matched by basename.");
        settings.SetGameExecutable("beta", @"D:\Games\Alpha\game.EXE");
        Assert(!settings.TryGetGameForExecutable(@"D:\Games\Alpha\game.exe", out game), "Ambiguous configured path resolved.");
        settings.SetGameExecutable("beta", null);
        Assert(settings.TryGetGameForExecutable(@"D:\Games\Alpha\game.exe", out game) && game == "alpha", "Clearing optional association failed.");
        var serializer = new System.Web.Script.Serialization.JavaScriptSerializer();
        var restored = serializer.Deserialize<TraySettings>(serializer.Serialize(settings));
        Assert(restored.GetGameExecutable("ALPHA") == @"D:\Games\Alpha\game.EXE", "Executable did not survive serialization.");
        var legacy = serializer.Deserialize<TraySettings>("{\"AutoDetectGames\":true}");
        Assert(legacy.TriggerStrengthPercent == 100 && legacy.VibrationStrengthPercent == 100 &&
               legacy.Apex4GyroStrengthPercent == 100 && legacy.Apex4GyroYawStrengthPercent == 100,
            "Legacy settings lost default strengths.");
        Assert(BridgeArguments.Build("none", true, 20, false, 0, 35, 60, 175, 225).Contains(
            "--trigger-strength 35 --vibration-strength 60 --apex4-gyro-strength 175 --apex4-gyro-yaw-strength 225"),
            "Strength values did not reach engine arguments.");
        Assert(BridgeArguments.Build("none", true, 12, false, 0, 100, 150).Contains("--vibration-strength 150"),
            "Vibration amplification was clamped before reaching the engine.");
        Assert(BridgeArguments.Build("none", true, 12, false, 0, 100, 999).Contains("--vibration-strength 200"),
            "Vibration amplification was not bounded.");
        Assert(settings.ZoneEmulation && restored.ZoneEmulation && legacy.ZoneEmulation,
            "Trigger emulation is not enabled by default or in legacy settings.");
        Assert(!BridgeArguments.Build("none", true, 12, false, 0).Contains("--no-zone-emulation"),
            "Default arguments disabled the trigger emulation.");
        Assert(BridgeArguments.Build("none", true, 12, false, 0, zoneEmulation: false).Contains("--no-zone-emulation"),
            "Disabling the trigger emulation did not reach the engine.");
        Assert(BridgeArguments.Build("none", false, 12, true, 0, lightbarBrightnessPercent: 40).Contains("--sync-lightbar --lightbar-brightness 40"),
            "The lightbar brightness limit did not reach the engine.");
        Assert(!BridgeArguments.Build("none", false, 12, true, 0, lightbarBrightnessPercent: 100).Contains("--lightbar-brightness"),
            "The default lightbar brightness limit changed the launch arguments.");
        Assert(!BridgeArguments.Build("none", false, 12, false, 0, lightbarBrightnessPercent: 40).Contains("--lightbar-brightness"),
            "The lightbar brightness limit was passed without the lightbar sync.");
        Assert(BridgeArguments.Build("none", false, 12, true, 0, lightbarBrightnessPercent: -5).Contains("--lightbar-brightness 0") &&
            !BridgeArguments.Build("none", false, 12, true, 0, lightbarBrightnessPercent: 999).Contains("--lightbar-brightness"),
            "The lightbar brightness limit was not bounded.");
        settings.ZoneEmulation = false;
        var disabledEmulation = serializer.Deserialize<TraySettings>(serializer.Serialize(settings));
        Assert(!disabledEmulation.ZoneEmulation, "Disabled trigger emulation did not survive serialization.");
    }

    private static void TestCustomGamesSettings()
    {
        var serializer = new System.Web.Script.Serialization.JavaScriptSerializer();
        var settings = new TraySettings();
        Assert(settings.CustomGames != null && settings.CustomGames.Count == 0 &&
               settings.GetCustomGames().Count == 0,
            "New settings did not start with an empty custom-game list.");

        var empty = new CustomGame();
        Assert(empty.Title == string.Empty && empty.Normalized == string.Empty &&
               empty.Executable == string.Empty && empty.CreatedUtc == string.Empty,
            "A new CustomGame did not initialize its strings to empty values.");
        var emptySupported = empty.ToSupportedGame();
        Assert(emptySupported.IsCustom && emptySupported.CustomExecutable == string.Empty &&
               emptySupported.Title == string.Empty && emptySupported.Normalized == string.Empty &&
               emptySupported.Profile == "standard" && emptySupported.IconUrl == string.Empty &&
               emptySupported.Executables != null && emptySupported.Executables.Length == 0 &&
               !emptySupported.AdaptiveTriggers && !emptySupported.HapticFeedback &&
               !emptySupported.AdaptiveTriggersManualFix && !emptySupported.HapticFeedbackManualFix &&
               emptySupported.SteamAppId == 0 && !emptySupported.SteamAppIdVerified &&
               !emptySupported.AddedAt.HasValue,
            "CustomGame.ToSupportedGame() did not produce an empty standard custom game.");

        const string firstPath = @"D:\Games\Custom\My Game.EXE";
        var first = new CustomGame
        {
            Title = "  My Game  ",
            Normalized = CloudGameListService.Normalize("My Game"),
            Executable = firstPath,
            CreatedUtc = "2026-12-23T12:00:00.0000000Z"
        };
        Assert(settings.AddCustomGame(first), "A valid custom game was rejected.");
        Assert(settings.CustomGames.Count == 1 && settings.CustomGames[0].Title == "My Game" &&
               settings.CustomGames[0].Normalized == "mygame" &&
               settings.CustomGames[0].Executable == firstPath &&
               settings.CustomGames[0].CreatedUtc == "2026-12-23T12:00:00.0000000Z",
            "The custom game was not stored in normalized form.");
        Assert(!ReferenceEquals(settings.CustomGames[0], first),
            "The custom game was stored by reference instead of cloned.");

        var supported = settings.CustomGames[0].ToSupportedGame();
        Assert(supported.IsCustom && supported.CustomExecutable == firstPath &&
               supported.Title == "My Game" && supported.Normalized == "mygame" &&
               supported.Profile == "standard" && supported.Executables.Length == 0 &&
               supported.IconUrl == string.Empty && !supported.AdaptiveTriggers && !supported.HapticFeedback,
            "The stored custom game did not project to a custom SupportedGame.");

        var listed = settings.GetCustomGames();
        listed[0].Title = "Mutated";
        Assert(settings.CustomGames[0].Title == "My Game", "GetCustomGames() did not return clones.");

        Assert(!settings.AddCustomGame(null), "A null custom game was accepted.");
        Assert(!settings.AddCustomGame(new CustomGame { Title = "Invalid", Normalized = "invalid", Executable = "" }),
            "A custom game without an executable was accepted.");
        Assert(!settings.AddCustomGame(new CustomGame { Title = "Invalid", Normalized = "invalid", Executable = "relative.exe" }),
            "A custom game with a relative executable path was accepted.");
        Assert(!settings.AddCustomGame(new CustomGame { Title = "Invalid", Normalized = "invalid", Executable = @"D:\Games\Invalid\note.txt" }),
            "A custom game with a non-.exe executable was accepted.");
        Assert(!settings.AddCustomGame(new CustomGame { Title = "No Normalized", Normalized = "", Executable = @"D:\Games\No\No.exe" }),
            "A custom game without a normalized identity was accepted.");
        Assert(!settings.AddCustomGame(new CustomGame { Title = " ", Normalized = "x", Executable = @"D:\Games\X\X.exe" }),
            "A custom game without a title was accepted.");
        Assert(!settings.AddCustomGame(new CustomGame
            {
                Title = "my  game!",
                Normalized = "mygame",
                Executable = @"D:\Other\Another.exe"
            }), "A duplicate normalized identity was accepted (case-insensitively).");
        Assert(!settings.AddCustomGame(new CustomGame
            {
                Title = "Other Game",
                Normalized = "othergame",
                Executable = @"d:\games\custom\MY GAME.exe"
            }), "A duplicate executable path was accepted (case-insensitively).");
        Assert(settings.CustomGames.Count == 1, "Rejected custom games changed the list.");

        var second = new CustomGame
        {
            Title = "Zeta Custom",
            Normalized = CloudGameListService.Normalize("Zeta Custom"),
            Executable = @"D:\Games\Zeta\Zeta.exe"
        };
        Assert(settings.AddCustomGame(second), "A second distinct custom game was rejected.");
        Assert(settings.GetCustomGames().Select(game => game.Title).SequenceEqual(new[] { "My Game", "Zeta Custom" }),
            "GetCustomGames() was not sorted by title (ordinal ignore case).");

        CustomGame lookedUp;
        Assert(settings.TryGetCustomGameForExecutable(@"d:\games\custom\my game.exe", out lookedUp) &&
               lookedUp != null && lookedUp.Title == "My Game" && lookedUp.Normalized == "mygame",
            "TryGetCustomGameForExecutable did not match a differently cased path.");
        Assert(settings.TryGetCustomGameForExecutable(@"D:\Games\Custom\..\Custom\My Game.exe", out lookedUp) &&
               lookedUp != null && lookedUp.Normalized == "mygame",
            "TryGetCustomGameForExecutable did not normalize a relative path segment.");
        lookedUp.Title = "Mutated";
        Assert(settings.CustomGames[0].Title == "My Game",
            "TryGetCustomGameForExecutable did not return a clone.");
        Assert(!settings.TryGetCustomGameForExecutable(@"D:\Games\Custom\My Game2.exe", out lookedUp) && lookedUp == null,
            "TryGetCustomGameForExecutable matched by prefix or basename.");
        Assert(!settings.TryGetCustomGameForExecutable("My Game.exe", out lookedUp) && lookedUp == null,
            "TryGetCustomGameForExecutable accepted a non-absolute path.");
        Assert(!settings.TryGetCustomGameForExecutable(null, out lookedUp) && lookedUp == null,
            "TryGetCustomGameForExecutable accepted a null path.");

        var restored = serializer.Deserialize<TraySettings>(serializer.Serialize(settings));
        Assert(restored != null && restored.CustomGames != null && restored.CustomGames.Count == 2,
            "Custom games did not survive the Save()/Load() serialization round-trip.");
        CustomGame roundTripped;
        Assert(restored.TryGetCustomGameForExecutable(@"D:\Games\Custom\My Game.exe", out roundTripped) &&
               roundTripped.Title == "My Game" && roundTripped.Normalized == "mygame" &&
               roundTripped.Executable == firstPath &&
               roundTripped.CreatedUtc == "2026-12-23T12:00:00.0000000Z",
            "A round-tripped custom game lost fields or executable matching.");
        Assert(restored.GetCustomGames().Select(game => game.Title)
                   .SequenceEqual(new[] { "My Game", "Zeta Custom" }),
            "Round-tripped custom games lost their sorted order.");

        // Load() migration: null list, malformed entries and non-canonical values.
        var legacy = serializer.Deserialize<TraySettings>("{\"AutoDetectGames\":true,\"CustomGames\":null}");
        Assert(legacy.CustomGames == null, "The migration fixture did not deserialize a null custom-game list.");
        legacy.CustomGames = TraySettings.NormalizeCustomGames(legacy.CustomGames);
        Assert(legacy.CustomGames != null && legacy.CustomGames.Count == 0,
            "The Load() custom-game migration did not replace a null list with an empty list.");
        var messy = TraySettings.NormalizeCustomGames(new List<CustomGame>
        {
            null,
            new CustomGame(),
            new CustomGame
            {
                Title = "  Messy Game ",
                Normalized = "not-the-canonical-id",
                Executable = @"d:\games\messy\messy.exe"
            },
            new CustomGame { Title = "Messy Game", Normalized = "messy", Executable = @"D:\Games\Messy\Messy.exe" },
            new CustomGame { Title = "Messy Game", Normalized = "messygame", Executable = @"D:\Games\Messy\Other.exe" },
            new CustomGame { Title = "Bad Exe", Normalized = "badexe", Executable = "Bad.exe" }
        });
        Assert(messy.Count == 1 && messy[0].Title == "Messy Game" &&
               messy[0].Normalized == "messygame" &&
               messy[0].Executable == @"d:\games\messy\messy.exe" &&
               messy[0].CreatedUtc == string.Empty,
            "The Load() custom-game migration did not canonicalize, deduplicate and drop invalid entries.");
        var root = Path.GetFullPath(Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory, "..", "..", ".."));
        var traySettingsSource = File.ReadAllText(Path.Combine(
            root, "ApexSenseBridgeTray", "Models", "TraySettings.cs"), Encoding.UTF8);
        Assert(traySettingsSource.Contains("if (settings.CustomGames == null) settings.CustomGames = new List<CustomGame>();") &&
               traySettingsSource.Contains("settings.CustomGames = NormalizeCustomGames(settings.CustomGames);"),
            "TraySettings.Load() does not null-guard and migrate the persisted custom games.");

        // RemoveCustomGame cleans the custom entry and all per-game settings keyed
        // by either its normalized identity or its display title.
        var cleanup = new TraySettings();
        Assert(cleanup.AddCustomGame(new CustomGame { Title = "Keep Me", Normalized = "keepme", Executable = @"D:\Games\Keep\Keep.exe" }) &&
               cleanup.AddCustomGame(new CustomGame { Title = "Remove Me", Normalized = "removeme", Executable = @"D:\Games\Remove\Remove.exe" }),
            "The custom-game cleanup fixture could not be added.");
        cleanup.SetGameTuning("removeme", "Remove Me", new GameTuning { TriggerStrengthPercent = 33 });
        cleanup.SetGameTuning("keepme", "Keep Me", new GameTuning { TriggerStrengthPercent = 77 });
        cleanup.SetGameTuning("certified", "Certified Game", new GameTuning { TriggerStrengthPercent = 88 });
        cleanup.SetApexProfileSlot("removeme", 2);
        cleanup.SetApexProfileSlot("Remove Me", 3);
        cleanup.SetApexProfileSlot("keepme", 4);
        cleanup.SetApexProfileSlot("certified", 1);
        cleanup.SetGameExcludedAliases("removeme", "Remove Me", true);
        cleanup.SetGameExcluded("keepme", true);
        cleanup.SetGameExcluded("certified", true);
        cleanup.SetManualFixAllowed("removeme", true);
        cleanup.SetManualFixAllowed("Remove Me", true);
        cleanup.SetManualFixAllowed("keepme", true);
        cleanup.SetManualFixAllowed("certified", true);
        cleanup.SetGameExecutable("removeme", @"D:\Games\Remove\Remove.exe");
        cleanup.SetGameExecutable("Remove Me", @"D:\Games\Remove\RemoveAlt.exe");
        cleanup.SetGameExecutable("keepme", @"D:\Games\Keep\Keep.exe");
        cleanup.SetGameExecutable("certified", @"D:\Games\Certified\Certified.exe");

        Assert(cleanup.GameTunings.ContainsKey("removeme") &&
               cleanup.GameTunings.ContainsKey("Remove Me") &&
               cleanup.ApexProfileSlots.ContainsKey("Remove Me") &&
               cleanup.GameExecutables.ContainsKey("Remove Me"),
            "The cleanup fixture did not store title-keyed aliases.");

        Assert(!cleanup.RemoveCustomGame("certified"),
            "RemoveCustomGame reported removing a certified game.");
        Assert(cleanup.GameTunings.ContainsKey("certified") &&
               cleanup.ApexProfileSlots.ContainsKey("certified") &&
               cleanup.IsGameExcluded("certified") &&
               cleanup.IsManualFixAllowed("certified") &&
               cleanup.GetGameExecutable("certified") == @"D:\Games\Certified\Certified.exe",
            "Trying to remove a non-custom game disturbed its per-game settings.");

        Assert(cleanup.RemoveCustomGame("REMOVEME"),
            "RemoveCustomGame did not accept a case-insensitive normalized identity.");
        Assert(cleanup.CustomGames.Count == 1 && cleanup.CustomGames[0].Normalized == "keepme",
            "RemoveCustomGame removed the wrong custom game.");
        Assert(!cleanup.RemoveCustomGame("removeme"),
            "Removing an already removed custom game returned true.");
        Assert(cleanup.GameTunings.Keys.All(key =>
                   !key.Equals("removeme", StringComparison.OrdinalIgnoreCase) &&
                   !key.Equals("Remove Me", StringComparison.OrdinalIgnoreCase)) &&
               cleanup.GameTunings.ContainsKey("keepme") &&
               cleanup.GameTunings.ContainsKey("certified"),
            "RemoveCustomGame did not clean GameTunings for the custom game's normalized identity and title.");
        Assert(cleanup.ApexProfileSlots.Keys.All(key =>
                   !key.Equals("removeme", StringComparison.OrdinalIgnoreCase) &&
                   !key.Equals("Remove Me", StringComparison.OrdinalIgnoreCase)) &&
               cleanup.ApexProfileSlots.ContainsKey("keepme") &&
               cleanup.ApexProfileSlots.ContainsKey("certified"),
            "RemoveCustomGame did not clean ApexProfileSlots for the custom game's normalized identity and title.");
        Assert(!cleanup.IsGameExcluded("removeme") && !cleanup.IsGameExcluded("Remove Me") &&
               cleanup.IsGameExcluded("keepme") && cleanup.IsGameExcluded("certified"),
            "RemoveCustomGame did not clean ExcludedGames for the custom game's normalized identity and title.");
        Assert(!cleanup.IsManualFixAllowed("removeme") && !cleanup.IsManualFixAllowed("Remove Me") &&
               cleanup.IsManualFixAllowed("keepme") && cleanup.IsManualFixAllowed("certified"),
            "RemoveCustomGame did not clean ManualFixAllowedGames for the custom game's normalized identity and title.");
        Assert(cleanup.GetGameExecutable("removeme") == string.Empty &&
               cleanup.GetGameExecutable("Remove Me") == string.Empty &&
               cleanup.GetGameExecutable("keepme") == @"D:\Games\Keep\Keep.exe" &&
               cleanup.GetGameExecutable("certified") == @"D:\Games\Certified\Certified.exe" &&
               cleanup.GameExecutables.Count == 2,
            "RemoveCustomGame did not clean GameExecutables for the custom game's normalized identity and title.");
        Assert(!cleanup.RemoveCustomGame(null) && !cleanup.RemoveCustomGame("") && !cleanup.RemoveCustomGame("unknown"),
            "RemoveCustomGame accepted an empty or unknown normalized identity.");
    }

    private static void TestCloudGameListCustomGamesOverlay()
    {
        const string catalogJson = "{\"games\":[" +
            "{\"title\":\"Alpha Game\",\"normalized\":\"alphagame\",\"adaptiveTriggers\":true,\"hapticFeedback\":true," +
            "\"profile\":\"standard\",\"steamAppId\":10,\"steamAppIdVerified\":true,\"executables\":[\"AlphaGame.exe\"]}," +
            "{\"title\":\"Gamma Game\",\"normalized\":\"gammagame\",\"hapticFeedback\":true," +
            "\"profile\":\"standard\",\"steamAppId\":30,\"steamAppIdVerified\":true,\"executables\":[\"GammaGame.exe\"]}]}";
        var service = CreateGameList(catalogJson);
        int updated = 0;
        service.GamesUpdated += () => updated++;

        var zeta = new CustomGame
        {
            Title = "Zeta Custom",
            Normalized = CloudGameListService.Normalize("Zeta Custom"),
            Executable = @"D:\Custom\Zeta\Zeta.exe",
            CreatedUtc = "2026-01-01T00:00:00Z"
        };
        var beta = new CustomGame
        {
            Title = "Beta Custom",
            Normalized = CloudGameListService.Normalize("Beta Custom"),
            Executable = @"D:\Custom\Beta\Beta.exe",
            CreatedUtc = "2026-01-02T00:00:00Z"
        };

        service.SetCustomGames(new[]
        {
            null, zeta,
            new CustomGame(),
            new CustomGame { Title = "No Executable", Normalized = "noexecutable" },
            new CustomGame { Title = "No Normalized", Executable = @"D:\Custom\No\No.exe" },
            beta
        });
        Assert(updated == 1, "Setting a new custom-game overlay did not raise GamesUpdated exactly once.");

        SupportedGame game;
        Assert(service.TryFindExactGame("Zeta Custom", out game) &&
               game != null && game.Title == "Zeta Custom" && game.Normalized == "zetacustom" &&
               game.IsCustom && game.CustomExecutable == zeta.Executable &&
               game.Profile == "standard" && !game.AdaptiveTriggers && !game.HapticFeedback &&
               game.Executables.Length == 0 && game.IconUrl == string.Empty,
            "TryFindExactGame did not see the custom game as a custom SupportedGame.");
        Assert(service.TryFindExactGame("beta custom", out game) && game.IsCustom && game.Title == "Beta Custom",
            "TryFindExactGame did not normalize the custom lookup.");
        Assert(service.TryFindGame("Zeta Custom", out game) && game.IsCustom && game.Title == "Zeta Custom",
            "TryFindGame did not see the custom game overlay.");
        Assert(service.TryFindGame("Beta Custom Deluxe Edition", out game) && game.IsCustom &&
               game.Title == "Beta Custom",
            "Fuzzy TryFindGame did not include custom games.");
        Assert(!service.TryFindByExecutable(zeta.Executable, out game) &&
               !service.TryFindByExecutable("Zeta.exe", out game),
            "A custom game was indexed by its bare executable name.");
        Assert(service.TryFindByExecutable("AlphaGame.exe", out game) && !game.IsCustom,
            "The certified executable index was disturbed by the custom overlay.");

        var titles = service.GetAllGames().Select(item => item.Title).ToArray();
        Assert(titles.SequenceEqual(new[] { "Alpha Game", "Beta Custom", "Gamma Game", "Zeta Custom" }),
            "GetAllGames() did not merge and sort custom games by title: " + string.Join(", ", titles));
        Assert(service.TotalGamesLoaded == 4 && service.GetAllGames().Count(item => item.IsCustom) == 2,
            "GetAllGames()/TotalGamesLoaded did not include the custom games.");

        service.SetCustomGames(new[] { beta, zeta });
        Assert(updated == 1, "Re-setting the same custom-game overlay raised GamesUpdated.");
        service.SetCustomGames(new[] { zeta, beta, new CustomGame(), null });
        Assert(updated == 1, "Invalid custom entries alone changed the effective overlay.");

        service.SetCustomGames(null);
        Assert(updated == 2, "Clearing the custom-game overlay did not raise GamesUpdated exactly once.");
        Assert(!service.TryFindExactGame("Zeta Custom", out game) &&
               service.GetAllGames().All(item => !item.IsCustom) &&
               service.GetAllGames().Count == 2,
            "Clearing the overlay left custom games in the lookups.");
        service.SetCustomGames(new CustomGame[0]);
        Assert(updated == 2, "Clearing an already empty overlay raised GamesUpdated.");

        service.SetCustomGames(new[] { zeta, beta });
        Assert(updated == 3, "Re-adding custom games after a clear did not raise GamesUpdated.");
        const string replacementJson = "{\"games\":[{" +
            "\"title\":\"Delta Game\",\"normalized\":\"deltagame\",\"hapticFeedback\":true," +
            "\"profile\":\"standard\",\"steamAppId\":40,\"steamAppIdVerified\":true," +
            "\"executables\":[\"DeltaGame.exe\"]}]}";
        ReloadGameList(service, replacementJson);
        Assert(service.TryFindExactGame("Zeta Custom", out game) && game.IsCustom &&
               service.TryFindExactGame("Beta Custom", out game) && game.IsCustom,
            "A custom game did not survive a catalogue reload.");
        Assert(service.GetAllGames().Select(item => item.Title)
                   .SequenceEqual(new[] { "Beta Custom", "Delta Game", "Zeta Custom" }),
            "GetAllGames() after a reload lost custom games or their title order.");
        Assert(service.TryFindByExecutable("DeltaGame.exe", out game) && game.Title == "Delta Game" &&
               !service.TryFindByExecutable("Zeta.exe", out game),
            "A reload published the wrong executable index alongside the custom overlay.");

        // A custom entry colliding with a certified normalized identity is skipped.
        var collisionService = CreateGameList(catalogJson);
        int collisionEvents = 0;
        collisionService.GamesUpdated += () => collisionEvents++;
        collisionService.SetCustomGames(new[]
        {
            new CustomGame
            {
                Title = "Alpha Game",
                Normalized = "alphagame",
                Executable = @"D:\Custom\Alpha\Alpha.exe"
            },
            zeta
        });
        Assert(collisionEvents == 1, "Adding a custom game beside a colliding entry did not raise GamesUpdated once.");
        Assert(collisionService.TryFindExactGame("Alpha Game", out game) &&
               !game.IsCustom && game.SteamAppId == 10,
            "A colliding custom game replaced the certified game.");
        Assert(collisionService.TotalGamesLoaded == 3 &&
               collisionService.GetAllGames().Count(item => item.Normalized == "alphagame") == 1,
            "A colliding custom game was added to GetAllGames().");
        Assert(collisionService.TryFindExactGame("Zeta Custom", out game) && game.IsCustom,
            "A non-colliding custom entry was lost while skipping a collision.");

        // A custom entry that starts colliding after a catalogue reload is hidden.
        collisionService.SetCustomGames(new[] { zeta, beta });
        ReloadGameList(collisionService,
            "{\"games\":[{\"title\":\"Beta Custom\",\"normalized\":\"betacustom\"," +
            "\"hapticFeedback\":true,\"profile\":\"standard\"}]}");
        Assert(collisionService.TryFindExactGame("Beta Custom", out game) && !game.IsCustom,
            "A custom game shadowed a newly certified game after a catalogue reload.");
        Assert(collisionService.GetAllGames().Select(item => item.Title)
                   .SequenceEqual(new[] { "Beta Custom", "Zeta Custom" }) &&
               collisionService.GetAllGames().Count(item => item.IsCustom) == 1,
            "A newly colliding custom game was duplicated or removed after a reload.");
    }

    private static void TestCustomGameActivationPolicy()
    {
        var settings = new TraySettings();
        var custom = new CustomGame
        {
            Title = "My Custom Game",
            Normalized = "mycustomgame",
            Executable = @"D:\Games\MyCustom\MyCustom.exe"
        }.ToSupportedGame();
        Assert(settings.TriggerOnAdaptiveTriggers && settings.TriggerOnHapticFeedback,
            "New settings must keep both trigger criteria enabled by default.");
        Assert(custom.IsCustom && !custom.AdaptiveTriggers && !custom.HapticFeedback,
            "The custom-game fixture unexpectedly carries certified feature flags.");
        Assert(GameActivationPolicy.ShouldActivate(custom, settings, "MyCustom", "MyCustom", "MyCustom.exe"),
            "A custom game did not activate with the default trigger criteria.");
        Assert(!GameActivationPolicy.IsBlockedByManualFix(custom, settings, "MyCustom", "MyCustom", "MyCustom.exe") &&
               !GameActivationPolicy.CanToggleManualFix(custom, false),
            "A custom game was blocked by the certified manual-fix gate.");

        settings.TriggerOnAdaptiveTriggers = false;
        Assert(GameActivationPolicy.ShouldActivate(custom, settings, "MyCustom", "MyCustom", "MyCustom.exe"),
            "A custom game stopped activating while haptic feedback was still enabled.");
        settings.TriggerOnHapticFeedback = false;
        Assert(!GameActivationPolicy.ShouldActivate(custom, settings, "MyCustom", "MyCustom", "MyCustom.exe"),
            "A custom game activated with both trigger criteria disabled.");
        settings.TriggerOnAdaptiveTriggers = true;
        Assert(GameActivationPolicy.ShouldActivate(custom, settings, "MyCustom", "MyCustom", "MyCustom.exe"),
            "A custom game did not activate when adaptive triggers alone was enabled.");

        settings.TriggerOnHapticFeedback = true;
        settings.SetGameExcluded(custom.Normalized, true);
        Assert(!GameActivationPolicy.ShouldActivate(custom, settings, "MyCustom", "MyCustom", "MyCustom.exe"),
            "An excluded custom game still activated.");
        settings.SetGameExcluded(custom.Normalized, false);
        settings.SetGameExcludedAliases(custom.Normalized, custom.Title, true);
        Assert(!GameActivationPolicy.ShouldActivate(custom, settings, "MyCustom", "MyCustom", "MyCustom.exe"),
            "A custom game excluded by its display title still activated.");
        settings.SetGameExcludedAliases(custom.Normalized, custom.Title, false);
        settings.SetGameExcluded("MyCustom", true);
        Assert(!GameActivationPolicy.ShouldActivate(custom, settings, "MyCustom", "MyCustom", "MyCustom.exe"),
            "A custom game excluded by its executable title still activated.");
        settings.SetGameExcluded("MyCustom", false);

        var certified = new SupportedGame
        {
            Title = "Certified Game",
            Normalized = "certifiedgame",
            AdaptiveTriggers = true,
            HapticFeedback = false
        };
        Assert(GameActivationPolicy.ShouldActivate(certified, settings, "Certified", "Certified", "Certified.exe"),
            "The certified activation behaviour changed.");
        settings.TriggerOnAdaptiveTriggers = false;
        Assert(!GameActivationPolicy.ShouldActivate(certified, settings, "Certified", "Certified", "Certified.exe"),
            "A certified game activated with its only enabled feature criterion turned off.");
        Assert(GameActivationPolicy.ShouldActivate(custom, settings, "MyCustom", "MyCustom", "MyCustom.exe"),
            "The custom game lost its independent activation criterion.");
    }

    private static void TestProcessMonitorCustomGameResolution(string root)
    {
        var exePath = Path.GetFullPath(Path.Combine(root, "Custom Games", "My Custom Game.exe"));
        var otherPath = Path.GetFullPath(Path.Combine(root, "Custom Games", "Unrelated.exe"));
        Directory.CreateDirectory(Path.GetDirectoryName(exePath));
        File.WriteAllText(exePath, "custom-game-test");
        File.WriteAllText(otherPath, "unrelated-test");

        var settings = new TraySettings();
        var custom = new CustomGame
        {
            Title = "My Custom Game",
            Normalized = CloudGameListService.Normalize("My Custom Game"),
            Executable = exePath
        };
        Assert(settings.AddCustomGame(custom), "The custom-game detection fixture was rejected.");
        Assert(settings.GetGameExecutable("mycustomgame") == string.Empty &&
               settings.GetGameExecutable("My Custom Game") == string.Empty,
            "The custom-game fixture unexpectedly uses the GameExecutables map.");

        var catalog = CreateGameList("{\"games\":[{\"title\":\"Alpha Game\",\"normalized\":\"alphagame\"," +
            "\"profile\":\"standard\",\"adaptiveTriggers\":true,\"hapticFeedback\":true}]}");
        catalog.SetCustomGames(settings.GetCustomGames());

        var manager = new EngineSessionManager(
            () => null, "Local\\ASB.CustomGameTest." + Guid.NewGuid().ToString("N"), () => false);
        try
        {
            using (var monitor = new ProcessMonitorService(catalog, manager, null, settings, false))
            {
                var flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var resolve = typeof(ProcessMonitorService).GetMethod("TryResolveGame", flags);
                Assert(resolve != null, "The private TryResolveGame method was not found.");

                var lookupPath = exePath.ToUpperInvariant();
                var args = new object[] { lookupPath, "My Custom Game", "Custom Games", "My Custom Game.exe", null, null };
                bool resolved = (bool)resolve.Invoke(monitor, args);
                var game = args[4] as SupportedGame;
                var matchedBy = args[5] as string;
                Assert(resolved && game != null && game.IsCustom && game.Title == "My Custom Game" &&
                       game.Normalized == "mycustomgame" && game.CustomExecutable == exePath,
                    "TryResolveGame did not resolve the custom game by its exact executable path.");
                Assert(matchedBy == "custom game exact path '" + lookupPath + "'",
                    "The custom-game match evidence changed: " + matchedBy);

                // A different executable must not resolve to the custom game by name.
                args = new object[] { otherPath, "Unrelated", "Custom Games", "Unrelated.exe", null, null };
                Assert(!(bool)resolve.Invoke(monitor, args),
                    "A different executable resolved to the custom game without a path match.");

                // The custom exact-path branch precedes the configured GameExecutables branch.
                settings.SetGameExecutable("alphagame", exePath);
                args = new object[] { exePath, "My Custom Game", "Custom Games", "My Custom Game.exe", null, null };
                resolved = (bool)resolve.Invoke(monitor, args);
                game = args[4] as SupportedGame;
                matchedBy = args[5] as string;
                Assert(resolved && game != null && game.IsCustom && game.Title == "My Custom Game" &&
                       matchedBy == "custom game exact path '" + exePath + "'",
                    "The configured GameExecutables mapping took priority over the custom exact path.");

                // The certified configured-exact-path branch still works when no custom game matches.
                settings.SetGameExecutable("alphagame", otherPath);
                args = new object[] { otherPath, "Unrelated", "Custom Games", "Unrelated.exe", null, null };
                resolved = (bool)resolve.Invoke(monitor, args);
                game = args[4] as SupportedGame;
                matchedBy = args[5] as string;
                Assert(resolved && game != null && !game.IsCustom && game.Title == "Alpha Game" &&
                       matchedBy == "configured exact path '" + otherPath + "'",
                    "The certified configured-exact-path resolution changed for non-custom games.");
            }
        }
        finally
        {
            manager.Dispose();
        }
    }

    private static void TestCustomGamesStartupWiring()
    {
        var root = Path.GetFullPath(Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory, "..", "..", ".."));
        var app = File.ReadAllText(Path.Combine(
            root, "ApexSenseBridgeTray", "App.xaml.cs"), Encoding.UTF8);
        const string initialize = "gameListService.Initialize();";
        const string overlay = "gameListService.SetCustomGames(settings.GetCustomGames());";
        int initializeIndex = app.IndexOf(initialize, StringComparison.Ordinal);
        int overlayIndex = app.IndexOf(overlay, StringComparison.Ordinal);
        Assert(initializeIndex >= 0 && overlayIndex > initializeIndex &&
               app.Substring(initializeIndex + initialize.Length,
                   overlayIndex - initializeIndex - initialize.Length).Trim().Length == 0,
            "The Tray does not apply the custom-game overlay right after initializing the game list.");

        var monitor = File.ReadAllText(Path.Combine(
            root, "ApexSenseBridgeTray", "Services", "ProcessMonitorService.cs"), Encoding.UTF8);
        Assert(monitor.Contains("settings.TryGetCustomGameForExecutable(exePath, out customGame)") &&
               monitor.Contains("matchedBy = \"custom game exact path '\" + exePath + \"'\";") &&
               monitor.Contains("gameListService.TryFindExactGame(customGame.Normalized, out game)"),
            "TryResolveGame does not contain the custom exact-path branch.");
    }

    private static void TestApex6Rate2kHzSetting()
    {
        const string prefix = "bridge-triggers --touchpad-profile none --trigger-strength 100 --vibration-strength 100 " +
                              "--apex4-gyro-strength 100 --apex4-gyro-yaw-strength 100";
        Assert(BridgeArguments.Build("none", true, 12, false, 0) == prefix + " --rumble --haptic-threshold 12",
            "The existing rumble arguments changed.");
        Assert(BridgeArguments.Build("none", true, 12, false, 0, apex6Rate2k: true) ==
               BridgeArguments.Build("none", true, 12, false, 0),
            "The 2 kHz rate is not the default of the launch arguments.");
        Assert(BridgeArguments.Build("none", true, 12, false, 0, apex6Rate2k: false) ==
               prefix + " --rumble --haptic-threshold 12 --apex6-rate 1000",
            "The 1 kHz rate did not follow the rumble arguments.");
        Assert(BridgeArguments.Build("none", false, 12, false, 0, apex6Rate2k: false) ==
               prefix + " --apex6-rate 1000",
            "The 1 kHz rate depended on the rumble switch.");
        Assert(BridgeArguments.Build("Spider-Man-2", true, 12, true, 3, 100, 100, 100, 100, false, 40, false) ==
               "bridge-triggers --touchpad-profile spider-man-2 --trigger-strength 100 --vibration-strength 100 " +
               "--apex4-gyro-strength 100 --apex4-gyro-yaw-strength 100 --rumble --haptic-threshold 12 " +
               "--apex6-rate 1000 --sync-lightbar --lightbar-brightness 40 --no-zone-emulation --apex-profile 3",
            "The 1 kHz rate moved relative to the other optional arguments.");
        Assert(BridgeArguments.Build("Spider-Man-2", true, 12, true, 3, 100, 100, 100, 100, false, 40, true) ==
               "bridge-triggers --touchpad-profile spider-man-2 --trigger-strength 100 --vibration-strength 100 " +
               "--apex4-gyro-strength 100 --apex4-gyro-yaw-strength 100 --rumble --haptic-threshold 12 " +
               "--sync-lightbar --lightbar-brightness 40 --no-zone-emulation --apex-profile 3",
            "Existing optional arguments changed when the 2 kHz rate is on.");

        var serializer = new System.Web.Script.Serialization.JavaScriptSerializer();
        var settings = new TraySettings();
        Assert(settings.Apex6Rate2kHz, "The 2 kHz rate is not enabled by default.");
        Assert(serializer.Deserialize<TraySettings>("{\"AutoDetectGames\":true}").Apex6Rate2kHz &&
               serializer.Deserialize<TraySettings>("{\"ZoneEmulation\":false}").Apex6Rate2kHz &&
               serializer.Deserialize<TraySettings>("{}").Apex6Rate2kHz,
            "A legacy settings file disabled the 2 kHz rate.");
        Assert(serializer.Serialize(settings).Contains("\"Apex6Rate2kHz\":true"),
            "The 2 kHz rate is not part of the persisted settings.");
        settings.Apex6Rate2kHz = false;
        var restored = serializer.Deserialize<TraySettings>(serializer.Serialize(settings));
        Assert(!restored.Apex6Rate2kHz, "The disabled 2 kHz rate did not survive serialization.");
        Assert(restored.ZoneEmulation && restored.EnableRumble && restored.AutoDetectGames,
            "Disabling the 2 kHz rate disturbed other settings.");
        Assert(new TraySettings().Apex6Rate2kHz, "Default settings disabled the 2 kHz rate.");
        Assert(!serializer.Deserialize<TraySettings>("{\"Apex6Rate2kHz\":false}").Apex6Rate2kHz,
            "A persisted disabled 2 kHz rate was ignored.");

        var builder = typeof(EngineSessionManager).GetMethod("BuildArguments", BindingFlags.Static | BindingFlags.NonPublic);
        var disabled = (string)builder.Invoke(null, new object[] { "standard", settings, 2, "Alpha" });
        Assert(disabled.Contains(" --rumble") == false && disabled.Contains(" --apex6-rate 1000 --apex-profile 2") &&
               disabled.IndexOf("--apex6-rate 1000", StringComparison.Ordinal) <
               disabled.IndexOf("--controller-calibration", StringComparison.Ordinal),
            "The session launch did not pass the disabled 2 kHz rate.");
        settings.Apex6Rate2kHz = true;
        var enabled = (string)builder.Invoke(null, new object[] { "standard", settings, 2, "Alpha" });
        Assert(!enabled.Contains("--apex6-rate"), "The session launch passed an explicit rate for the default 2 kHz.");
        var withoutSettings = (string)builder.Invoke(null, new object[] { "standard", null, 2, "Alpha" });
        Assert(!withoutSettings.Contains("--apex6-rate"), "A session without settings passed a rate.");
        Assert(disabled.Replace(" --apex6-rate 1000", string.Empty) == enabled,
            "Only the rate may differ between enabled and disabled session launches.");
    }

    private static void TestAudioRoutingSettings()
    {
        const string outputId = "{0.0.0.00000000}.{aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee}";
        const string microphoneId = "{0.0.1.00000000}.{11111111-2222-3333-4444-555555555555}";
        var serializer = new System.Web.Script.Serialization.JavaScriptSerializer();
        var settings = new TraySettings();
        Assert(!settings.SpeakerAudioRoutingEnabled && settings.SpeakerAudioOutputDeviceId == string.Empty &&
               settings.SpeakerAudioGainPercent == 50 && !settings.MicrophoneAudioRoutingEnabled &&
               settings.MicrophoneAudioDeviceId == string.Empty,
            "The audio routing defaults changed.");
        Assert(!BridgeArguments.Build("none", true, 12, false, 0).Contains("--audio-routing") &&
               !BridgeArguments.Build("none", true, 12, false, 0).Contains("--microphone-routing"),
            "Default arguments enabled audio routing.");

        var arguments = BridgeArguments.Build(
            "none", true, 12, false, 0, speakerAudioRouting: true,
            speakerAudioOutputDeviceId: outputId, speakerAudioGainPercent: 175,
            microphoneAudioRouting: true, microphoneAudioDeviceId: microphoneId);
        Assert(arguments.Contains("--audio-routing --audio-output " + outputId + " --audio-gain 175") &&
               arguments.Contains("--microphone-routing --microphone-device " + microphoneId),
            "Audio routing settings did not reach the engine arguments.");
        var defaultOutput = BridgeArguments.Build(
            "none", true, 12, false, 0, speakerAudioRouting: true, speakerAudioGainPercent: 50);
        Assert(defaultOutput.Contains("--audio-routing --audio-gain 50") &&
               !defaultOutput.Contains("--audio-output"),
            "Following the Windows default output added a concrete endpoint.");
        var defaultMicrophone = BridgeArguments.Build(
            "none", true, 12, false, 0, microphoneAudioRouting: true);
        Assert(defaultMicrophone.Contains("--microphone-routing") &&
               !defaultMicrophone.Contains("--microphone-device"),
            "Following the Windows default microphone added a concrete endpoint.");
        Assert(BridgeArguments.Build(
                   "none", true, 12, false, 0, speakerAudioRouting: true,
                   speakerAudioGainPercent: 999).Contains("--audio-gain 200"),
            "Audio gain was not bounded.");
        Assert(!BridgeArguments.Build(
                    "none", true, 12, false, 0, speakerAudioRouting: true,
                    speakerAudioOutputDeviceId: "bad endpoint id").Contains("--audio-output") &&
               !BridgeArguments.Build(
                    "none", true, 12, false, 0, microphoneAudioRouting: true,
                    microphoneAudioDeviceId: "bad\"endpoint").Contains("--microphone-device"),
            "An unsafe endpoint id reached the engine arguments.");

        settings.SpeakerAudioRoutingEnabled = true;
        settings.SpeakerAudioOutputDeviceId = outputId;
        settings.SpeakerAudioGainPercent = 175;
        settings.MicrophoneAudioRoutingEnabled = true;
        settings.MicrophoneAudioDeviceId = microphoneId;
        var restored = serializer.Deserialize<TraySettings>(serializer.Serialize(settings));
        Assert(restored.SpeakerAudioRoutingEnabled && restored.SpeakerAudioOutputDeviceId == outputId &&
               restored.SpeakerAudioGainPercent == 175 && restored.MicrophoneAudioRoutingEnabled &&
               restored.MicrophoneAudioDeviceId == microphoneId,
            "Audio routing settings did not survive serialization.");
        var legacy = serializer.Deserialize<TraySettings>("{\"AutoDetectGames\":true}");
        Assert(!legacy.SpeakerAudioRoutingEnabled && !legacy.MicrophoneAudioRoutingEnabled &&
               legacy.SpeakerAudioGainPercent == 50 &&
               legacy.SpeakerAudioOutputDeviceId == string.Empty &&
               legacy.MicrophoneAudioDeviceId == string.Empty,
            "Legacy settings changed the audio routing defaults.");

        var builder = typeof(EngineSessionManager).GetMethod("BuildArguments", BindingFlags.Static | BindingFlags.NonPublic);
        var launch = (string)builder.Invoke(null, new object[] { "standard", settings, 2, "Alpha" });
        Assert(launch.Contains("--audio-routing --audio-output " + outputId + " --audio-gain 175") &&
               launch.Contains("--microphone-routing --microphone-device " + microphoneId),
            "The Tray session launch dropped the audio routing settings.");
        settings.ForcedProfile = "standard";
        var manualLaunch = (string)builder.Invoke(null, new object[] { "standard", settings, 2, "Alpha" });
        Assert(manualLaunch.Contains("--release-physical-controller"),
            "A forced manual bridge did not request the physical-controller reconnect.");
        Assert(manualLaunch.Contains("--defer-physical-controller-stop"),
            "A forced manual bridge did not defer the shutdown reconnect to the Tray.");
        settings.ForcedProfile = "none";
        var automaticLaunch = (string)builder.Invoke(null, new object[] { "standard", settings, 2, "Alpha" });
        Assert(!automaticLaunch.Contains("--release-physical-controller"),
            "An automatic game launch requested the manual-bridge controller reconnect.");

        var snapshot = AudioDeviceService.Parse(
            "{\"playback\":[{\"id\":\"p1\",\"name\":\"Speakers\",\"is_default\":true}," +
            "{\"id\":\"p2\",\"name\":\"Headset\",\"is_default\":false}]," +
            "\"recording\":[{\"id\":\"m1\",\"name\":\"Microphone\",\"is_default\":true}]}");
        Assert(snapshot.Error == null && snapshot.Playback.Count == 2 && snapshot.Recording.Count == 1 &&
               snapshot.Playback[0].IsDefault && snapshot.Playback[1].Name == "Headset" &&
               snapshot.Recording[0].Id == "m1",
            "The audio device listing was not parsed.");
        var malformed = AudioDeviceService.Parse("not json");
        Assert(!string.IsNullOrEmpty(malformed.Error),
            "Malformed audio device JSON was accepted.");
    }

    private static void TestApex6Rate2kHzLocalization()
    {
        var root = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", ".."));
        var directory = Path.Combine(root, "ApexSenseBridgeTray", "Resources", "Languages");
        var serializer = new System.Web.Script.Serialization.JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        var english = serializer.Deserialize<Dictionary<string, object>>(File.ReadAllText(Path.Combine(directory, "en.json"), Encoding.UTF8));
        Assert((string)english["Loc_Apex6Rate2kHz"] == "2 kHz grip haptics (experimental)",
            "The English 2 kHz title changed.");
        Assert(((string)english["Loc_Apex6Rate2kHzHint"]).StartsWith("Sends APEX 6 Pro grip haptics at 2000 samples per second instead of 1000.", StringComparison.Ordinal),
            "The English 2 kHz description changed.");
        foreach (var language in new[] { "en", "es", "fr", "ja", "ko", "pt", "ru", "vi", "zh" })
        {
            var entries = serializer.Deserialize<Dictionary<string, object>>(
                File.ReadAllText(Path.Combine(directory, language + ".json"), Encoding.UTF8));
            object titleValue, hintValue;
            Assert(entries.TryGetValue("Loc_Apex6Rate2kHz", out titleValue) && !string.IsNullOrWhiteSpace(titleValue as string),
                language + " has no 2 kHz title.");
            Assert(entries.TryGetValue("Loc_Apex6Rate2kHzHint", out hintValue) && !string.IsNullOrWhiteSpace(hintValue as string),
                language + " has no 2 kHz description.");
            var title = (string)titleValue;
            var hint = (string)hintValue;
            Assert(title.Contains("2 kHz"), language + " translated the 2 kHz unit in the title.");
            Assert(hint.Contains("APEX 6 Pro") && hint.Contains("libVIIPER"),
                language + " translated a product name in the 2 kHz description.");
            Assert(language == "en" || (title != (string)english["Loc_Apex6Rate2kHz"] && hint != (string)english["Loc_Apex6Rate2kHzHint"]),
                language + " reuses the English 2 kHz text.");
            Assert(!hint.Contains("\n") && !hint.Contains("\r"), language + " has a multi-line 2 kHz description.");
        }
        var window = File.ReadAllText(Path.Combine(root, "ApexSenseBridgeTray", "GameListWindow.xaml"), Encoding.UTF8);
        Assert(window.Contains("{DynamicResource Loc_Apex6Rate2kHz}") && window.Contains("{DynamicResource Loc_Apex6Rate2kHzHint}"),
            "The settings window does not use the 2 kHz texts.");
    }

    private static void TestReportRelayClient()
    {
        var probe = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        probe.Start();
        int port = ((System.Net.IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();
        string endpoint = "http://localhost:" + port + "/v1/report";

        string bigImage = Path.Combine(Path.GetTempPath(), "asb-relay-big-" + Guid.NewGuid().ToString("N") + ".png");
        string smallImage = Path.Combine(Path.GetTempPath(), "asb-relay-shot-" + Guid.NewGuid().ToString("N") + ".png");
        File.WriteAllBytes(bigImage, new byte[9 * 1024 * 1024]);
        File.WriteAllBytes(smallImage, new byte[] { 0x89, 0x50, 0x4e, 0x47, 1, 2, 3, 4 });

        var listener = new System.Net.HttpListener();
        listener.Prefixes.Add("http://localhost:" + port + "/");
        listener.Start();
        string clientHeader = null;
        string firstBody = null;
        var server = System.Threading.Tasks.Task.Run(() =>
        {
            for (int i = 0; i < 2; i++)
            {
                var context = listener.GetContext();
                string body;
                using (var reader = new StreamReader(context.Request.InputStream, Encoding.UTF8))
                    body = reader.ReadToEnd();
                if (i == 0) { clientHeader = context.Request.Headers["X-ASB-Client"]; firstBody = body; }
                byte[] payload = Encoding.UTF8.GetBytes(i == 0
                    ? "{\"ok\":true,\"number\":7,\"url\":\"https://github.com/ReynArts/ApexSenseBridge/issues/7\"}"
                    : "{\"ok\":false,\"error\":\"rate_limited\"}");
                context.Response.StatusCode = i == 0 ? 200 : 429;
                context.Response.ContentType = "application/json";
                context.Response.OutputStream.Write(payload, 0, payload.Length);
                context.Response.Close();
            }
        });

        try
        {
            var sent = ReportRelayClient.Send(endpoint, "feature", "Per-game profiles", "A profile per game.",
                null, null, "ASB-TEST", null, new[] { smallImage, bigImage });
            Assert(sent.Success && sent.Url == "https://github.com/ReynArts/ApexSenseBridge/issues/7",
                "The relay answer was not turned into an issue address: " + sent.Error);
            Assert(sent.SkippedAttachments, "An image over the relay limit was not reported as skipped.");
            Assert(clientHeader != null && clientHeader.StartsWith("tray/", StringComparison.Ordinal),
                "The relay request did not identify the Tray.");
            Assert(firstBody.Contains("name=category") && firstBody.Contains("feature") &&
                   firstBody.Contains("Per-game profiles") && firstBody.Contains("name=screenshots"),
                "The relay request lost its report fields.");
            Assert(!firstBody.Contains(Path.GetFileName(bigImage)), "An image over the relay limit was uploaded.");

            var refused = ReportRelayClient.Send(endpoint, "bug", "Title", "Text", null, null, "ASB-TEST", null, null);
            Assert(!refused.Success && refused.Error == "rate_limited", "A refused report was reported as sent.");
            server.Wait(5000);
        }
        finally
        {
            listener.Close();
            File.Delete(bigImage);
            File.Delete(smallImage);
        }

        var unreachable = ReportRelayClient.Send(endpoint, "bug", "Title", "Text", null, null, "ASB-TEST", null, null);
        Assert(!unreachable.Success && !string.IsNullOrEmpty(unreachable.Error),
            "An unreachable relay was reported as sent.");
    }

    private static void TestControllerCalibrations()
    {
        var serializer = new System.Web.Script.Serialization.JavaScriptSerializer();
        var settings = serializer.Deserialize<TraySettings>(
            "{\"TriggerStrengthPercent\":35,\"VibrationStrengthPercent\":60,\"HapticThresholdPercent\":24," +
            "\"EnableRumble\":false,\"SyncLightbar\":true,\"Apex4GyroStrengthPercent\":175,\"Apex4GyroYawStrengthPercent\":225}");
        // These fork-origin expectations cover the post-warning extended range;
        // TestExtendedVibrationGate covers the unacknowledged gate itself.
        settings.ExtendedVibrationAcknowledged = true;
        foreach (var status in new[] { null, "", "disconnected", "unavailable", "unsupported", "APEX5" })
            Assert(settings.GetControllerCalibration(status) == null, "An unverified model unlocked calibration.");
        var a4 = settings.GetControllerCalibration("apex4");
        var a5 = settings.GetControllerCalibration("apex5");
        var a6 = settings.GetControllerCalibration("apex6");
        Assert(a4.TriggerStrengthPercent == 35 && a5.VibrationStrengthPercent == 60 && !a6.EnableRumble,
            "Migration lost existing common preferences.");
        Assert(a4.HapticThresholdPercent == 24 && a5.HapticThresholdPercent == 24 && a6.HapticThresholdPercent == 0,
            "Threshold migration crossed the APEX 6 hardware boundary.");
        Assert(!a4.SyncLightbar && a5.SyncLightbar && !a6.SyncLightbar,
            "RGB leaked to an unsupported controller.");
        Assert(a4.GyroStrengthPercent == 175 && a4.GyroYawStrengthPercent == 225 &&
            a5.GyroStrengthPercent == 100 && a6.GyroYawStrengthPercent == 100, "Gyro tuning crossed model boundary.");
        a6.TriggerStrengthPercent = 180;
        a6.VibrationStrengthPercent = 190;
        a6.EnableRumble = true;
        Assert(a4.TriggerStrengthPercent == 35 && a5.VibrationStrengthPercent == 60 &&
            settings.TriggerStrengthPercent == 35, "Editing APEX 6 changed another profile or migration source.");
        var restored = serializer.Deserialize<TraySettings>(serializer.Serialize(settings));
        Assert(restored.GetControllerCalibration("apex6").TriggerStrengthPercent == 180 &&
            restored.GetControllerCalibration("apex6").VibrationStrengthPercent == 190 &&
            restored.GetControllerCalibration("apex5").TriggerStrengthPercent == 35, "Per-model tuning did not survive serialization.");
        a4.TriggerStrengthPercent = -10;
        a4.GyroStrengthPercent = 900;
        a5.VibrationStrengthPercent = 999;
        a6.HapticThresholdPercent = 95;
        Assert(a4.LightbarBrightnessPercent == 100 && a5.LightbarBrightnessPercent == 100 && a6.LightbarBrightnessPercent == 100,
            "The lightbar brightness limit did not default to 100.");
        a4.LightbarBrightnessPercent = 40;
        a5.LightbarBrightnessPercent = 40;
        a6.LightbarBrightnessPercent = 999;
        var arguments = settings.BuildControllerCalibrationArguments();
        Assert(arguments.Contains("--controller-calibration apex4:0:60:24:0:0:400:225:100") &&
            arguments.Contains("--controller-calibration apex5:35:200:24:0:1:100:100:40") &&
            arguments.Contains("--controller-calibration apex6:180:190:0:1:0:100:100:100"),
            "Controller profiles were not bounded/serialized to the native protocol.");
        a6.SyncLightbar = true;
        a6.LightbarBrightnessPercent = 40;
        a4.SyncLightbar = true;
        var rgbArguments = settings.BuildControllerCalibrationArguments();
        Assert(rgbArguments.Contains("--controller-calibration apex6:180:190:0:1:1:100:100:40") &&
            rgbArguments.Contains("--controller-calibration apex4:0:60:24:0:0:400:225:100"),
            "RGB sync was not enabled for the APEX 6 Pro only, or it leaked to the APEX 4.");
        a6.SyncLightbar = false;
        a6.LightbarBrightnessPercent = 100;
        a4.SyncLightbar = false;
        Assert(a4.LightbarBrightnessPercent == 100 && a5.LightbarBrightnessPercent == 40 && a6.LightbarBrightnessPercent == 100,
            "The lightbar brightness limit crossed the APEX 5 boundary.");
        a5.LightbarBrightnessPercent = -5;
        settings.BuildControllerCalibrationArguments();
        Assert(a5.LightbarBrightnessPercent == 0, "The lightbar brightness limit was not bounded.");
        a5.LightbarBrightnessPercent = 40;
        Assert(serializer.Deserialize<TraySettings>(serializer.Serialize(settings))
                .GetControllerCalibration("apex5").LightbarBrightnessPercent == 40,
            "The lightbar brightness limit did not survive serialization.");
        Assert(serializer.Deserialize<TraySettings>(
                "{\"ControllerCalibrations\":{\"apex5\":{\"SyncLightbar\":true}}}")
                .GetControllerCalibration("apex5").LightbarBrightnessPercent == 100,
            "A settings file without the brightness limit did not keep the full brightness.");
        a4.VibrationStrengthPercent = 150;
        a5.VibrationStrengthPercent = 175;
        a6.TriggerStrengthPercent = 999;
        a6.VibrationStrengthPercent = 999;
        settings.BuildControllerCalibrationArguments();
        Assert(a4.VibrationStrengthPercent == 150 && a5.VibrationStrengthPercent == 175 &&
            a6.TriggerStrengthPercent == 200 && a6.VibrationStrengthPercent == 200,
            "The model gain limits were not applied.");
        restored = serializer.Deserialize<TraySettings>(serializer.Serialize(settings));
        Assert(restored.GetControllerCalibration("apex4").VibrationStrengthPercent == 150 &&
            restored.GetControllerCalibration("apex5").VibrationStrengthPercent == 175,
            "Model-specific amplification did not survive persistence.");
        arguments = settings.BuildControllerCalibrationArguments();
        var builder = typeof(EngineSessionManager).GetMethod("BuildArguments", BindingFlags.Static | BindingFlags.NonPublic);
        var sessionArguments = (string)builder.Invoke(null, new object[] { "standard", settings, 3, "Alpha" });
        Assert(sessionArguments.EndsWith(arguments, StringComparison.Ordinal) &&
            !sessionArguments.Contains("--sync-lightbar") && !sessionArguments.Contains("--haptic-threshold"),
            "Session launch used legacy global tuning instead of verified-model selection.");
        Assert(settings.GetGameTuning("alpha") == null, "A game had tuning it was never given.");
        settings.SetGameTuning("alpha", "Alpha", new GameTuning
        {
            TriggerStrengthPercent = 155, VibrationStrengthPercent = 160, HapticThresholdPercent = 40
        });
        var stored = settings.GetGameTuning("ALPHA");
        Assert(stored != null && stored.TriggerStrengthPercent == 155 && stored.VibrationStrengthPercent == 160 &&
            stored.HapticThresholdPercent == 40 && settings.GetGameTuning("Alpha") != null,
            "The per-game tuning was not stored under both the normalized name and the title.");
        sessionArguments = (string)builder.Invoke(null, new object[] { "standard", settings, 3, "Alpha" });
        Assert(sessionArguments.Contains("--controller-calibration apex4:100:160:40:1:0:400:225") &&
            sessionArguments.Contains("--controller-calibration apex5:100:160:40:1:1:100:100") &&
            sessionArguments.Contains("--controller-calibration apex6:155:160:0:1:0:100:100"),
            "The per-game tuning did not replace the three settings within each model's limits or enable rumble for that game.");
        sessionArguments = (string)builder.Invoke(null, new object[] { "standard", settings, 3, "Beta" });
        Assert(sessionArguments.Contains("--controller-calibration apex4:0:0:24:1:0:400:225:100") &&
            sessionArguments.Contains("--controller-calibration apex5:0:0:24:1:1:100:100:40") &&
            sessionArguments.Contains("--controller-calibration apex6:200:200:0:1:0:100:100:100") &&
            !sessionArguments.Contains("apex6:155:160:"),
            "A per-game tuning leaked to another game; another game must get its own/global strengths (muted where global rumble is off).");
        restored = serializer.Deserialize<TraySettings>(serializer.Serialize(settings));
        Assert(restored.GetGameTuning("alpha") != null && restored.GetGameTuning("alpha").HapticThresholdPercent == 40,
            "The per-game tuning did not survive serialization.");
        settings.SetGameTuning("alpha", "Alpha", new GameTuning
        {
            TriggerStrengthPercent = 500, VibrationStrengthPercent = 500, HapticThresholdPercent = 500
        });
        stored = settings.GetGameTuning("alpha");
        Assert(stored.TriggerStrengthPercent == 200 && stored.VibrationStrengthPercent == 200 && stored.HapticThresholdPercent == 95,
            "The per-game tuning was not bounded.");
        settings.SetGameTuning("alpha", "Alpha", null);
        Assert(settings.GetGameTuning("alpha") == null && settings.GetGameTuning("Alpha") == null &&
            settings.GameTunings.Count == 0, "Clearing the per-game tuning left an override behind.");
        sessionArguments = (string)builder.Invoke(null, new object[] { "standard", settings, 3, "Beta" });
        Assert(sessionArguments.EndsWith(arguments, StringComparison.Ordinal),
            "Removing the last per-game tuning did not restore the global calibration arguments.");
        Assert(ControllerDetectionService.ParseVerifiedModel("Verified: Apex 4 (k4)") == "apex4" &&
            ControllerDetectionService.ParseVerifiedModel("Verified: Apex 5 (k5)") == "apex5" &&
            ControllerDetectionService.ParseVerifiedModel("Verified: Apex 6 Pro (k6)") == "apex6",
            "Verified controller identities did not map to their profiles.");
        Assert(ControllerDetectionService.ParseVerifiedModel("Product: Apex 6 Pro") == "unsupported",
            "An unverified marketing name unlocked calibration.");
        string candidate;
        Assert(ControllerDetectionService.ParseCandidate("Found 2 candidate(s):\n[0] Apex 5\n[1] Apex 6", out candidate) == "unavailable" && candidate == "",
            "Multiple controller interfaces were accepted for calibration.");
        Assert(ControllerDetectionService.ParseCandidate("Found 1 candidate(s):\n[0] Apex 5\nPath A", out candidate) == null,
            "A unique candidate was rejected.");
        var first = candidate;
        ControllerDetectionService.ParseCandidate("Found 1 candidate(s):\n[0] Apex 5\nPath B", out candidate);
        Assert(candidate != first, "Hot swap of the vendor path left a stale identity fingerprint.");
        const string apex4Block = "    VID:PID      04B4:2412\r\n    Usage page   FFA0  usage 0001\r\n" +
            "    Reports      input=33 output=33 bytes\r\n    Path         \\\\?\\hid#vid_04b4&pid_2412&mi_02#7&1a2b&0&0000\r\n";
        Assert(ControllerDetectionService.ParseCandidate("Found 1 candidate(s):\r\n\r\n[0] Flydigi APEX 4\r\n" + apex4Block, out first) == null &&
            ControllerDetectionService.ParseCandidate("Found 1 candidate(s):\r\n\r\n[0] Flydigi controller\r\n" + apex4Block.Replace("      ", " "), out candidate) == null &&
            candidate == first && first.Contains("pid_2412&mi_02"),
            "A transient HID product string or spacing change altered the controller fingerprint.");
        ControllerDetectionService.ParseCandidate("Found 1 candidate(s):\r\n\r\n[0] Flydigi APEX 4\r\n" + apex4Block.Replace("output=33", "output=64"), out candidate);
        Assert(candidate != first, "A changed vendor report layout kept the old fingerprint.");
        Assert(ControllerDetectionService.ParseCandidate("Found 2 candidate(s):\r\n\r\n[0] Flydigi APEX 4\r\n" + apex4Block +
            "[1] Flydigi APEX 4\r\n" + apex4Block.Replace("&0&0000", "&0&0001"), out candidate) == ControllerDetectionService.Ambiguous &&
            candidate.StartsWith(first + "\n\n", StringComparison.Ordinal),
            "Two vendor interfaces were not reported as ambiguous with their fingerprints.");
        Assert(ControllerDetectionService.ParseCandidate("Found 2 candidate(s):\r\n\r\n[0] Flydigi APEX 4\r\n" + apex4Block, out candidate) == "unavailable" &&
            candidate == "", "A truncated candidate list was accepted.");
        Assert(ControllerDetectionService.ParseActiveModel(new BridgeSession.SessionInfo
            { Phase = SessionPhase.Ready, Controller = "Apex 6 Pro (k6)" }) == "apex6",
            "The active engine's verified model was not reused without a competing HID reader.");
        foreach (var phase in new[] { SessionPhase.Starting, SessionPhase.Failed, SessionPhase.Stopped })
            Assert(ControllerDetectionService.ParseActiveModel(new BridgeSession.SessionInfo
                { Phase = phase, Controller = "Apex 5 (k5)" }) == "unavailable",
                "A stale controller identity survived an inactive session phase.");
    }

    private static string FabricatedCandidate(int index, string product, string vidPid, int output, string path)
    {
        return "[" + index + "] " + product + "\r\n" +
               "    VID:PID      " + vidPid + "\r\n" +
               "    Usage page   0xFFA0  usage 0x0001\r\n" +
               "    Reports      input=33 output=" + output + " bytes\r\n" +
               "    Path         " + path + "\r\n";
    }

    private static void TestMultipleControllerDetection()
    {
        string dongleA = FabricatedCandidate(0, "Flydigi APEX 5", "0x37D7:0x2401", 33, @"\\?\hid#vid_37d7&pid_2401&mi_02&col03#8&1111&0&0002#{4d1e55b2}");
        string dongleB = FabricatedCandidate(1, "Flydigi APEX 5", "0x37D7:0x2401", 33, @"\\?\hid#vid_37d7&pid_2401&mi_02&col03#8&2222&0&0002#{4d1e55b2}");
        string wired = FabricatedCandidate(1, "Flydigi controller", "0x37D7:0x2402", 33, @"\\?\hid#vid_37d7&pid_2402&mi_02&col03#8&0aaa&0&0002#{4d1e55b2}");
        string apex4 = FabricatedCandidate(0, "Flydigi APEX 4", "0x04B4:0x2412", 64, @"\\?\hid#vid_04b4&pid_2412&mi_02#7&1a2b&0&0000#{4d1e55b2}");
        string third = FabricatedCandidate(2, "Flydigi APEX 5", "0x37D7:0x2401", 33, @"\\?\hid#vid_37d7&pid_2401&mi_02&col03#8&3333&0&0002#{4d1e55b2}");
        string candidate;
        Assert(ControllerDetectionService.ParseCandidate("No APEX 4/5/6 vendor HID interface found.\r\n", out candidate) == "unavailable" && candidate == "",
            "An empty controller list was not rejected.");
        Assert(ControllerDetectionService.ParseCandidate("Found 1 candidate(s):\r\n\r\n" + dongleA, out candidate) == null && candidate.Contains("&1111&"),
            "A single APEX 5 was not accepted.");
        var fabricated = new[]
        {
            new { Output = "Found 2 candidate(s):\r\n\r\n" + dongleA + dongleB, Count = 2, Name = "two APEX 5 on two dongles", Models = new[] { "apex5", "apex5" } },
            new { Output = "Found 2 candidate(s):\r\n\r\n" + dongleA + wired, Count = 2, Name = "APEX 5 on dongle plus APEX 5 wired", Models = new[] { "apex5", "apex5" } },
            new { Output = "Found 2 candidate(s):\r\n\r\n" + apex4 + dongleA.Replace("[0]", "[1]"), Count = 2, Name = "APEX 4 plus APEX 5", Models = new[] { "apex4", "apex5" } },
            new { Output = "Found 3 candidate(s):\r\n\r\n" + dongleA + dongleB + third, Count = 3, Name = "three APEX 5", Models = new[] { "apex5", "apex5", "apex5" } },
            new { Output = "Found 2 candidate(s):\r\n\r\n" + dongleA + dongleA.Replace("[0]", "[1]"), Count = 2, Name = "duplicate device path", Models = new[] { "apex5", "apex5" } }
        };
        foreach (var sample in fabricated)
        {
            Assert(ControllerDetectionService.ParseCandidate(sample.Output, out candidate) == ControllerDetectionService.Ambiguous &&
                candidate.Split(new[] { "\n\n" }, StringSplitOptions.None).Length == sample.Count,
                "Multiple controllers were not reported as ambiguous: " + sample.Name + ".");

            string fingerprints = candidate, published = null;
            int identityReads = 0, changes = 0;
            BridgeSession.SessionInfo active = null;
            var detector = new ControllerDetectionService(
                delegate(out string fingerprint) { fingerprint = fingerprints; return ControllerDetectionService.Ambiguous; },
                (int? index) => { identityReads++; return sample.Models[index.Value]; },
                () => active, () => false, () => 0, false);
            detector.StatusChanged += status => published = status;
            detector.ControllersChanged += () => changes++;
            try
            {
                var keys = ControllerDetectionService.SplitCandidates(candidate).Select(ControllerDetectionService.KeyOf).ToArray();
                detector.Scan(null);
                Assert(published == sample.Models[0] && detector.CandidateCount == sample.Count && identityReads == keys.Distinct().Count(),
                    "Several controllers were not identified one by one: " + sample.Name + ".");
                Assert(detector.Controllers.Count == sample.Count && detector.SelectedController.Key == keys[0] && changes > 0,
                    "The detected controllers were not exposed with the first one selected: " + sample.Name + ".");
                int reads = identityReads;
                detector.Scan(null);
                Assert(identityReads == reads, "A verified set of controllers was identified again on every scan: " + sample.Name + ".");

                int pick = Array.IndexOf(keys, keys[sample.Count - 1]);
                detector.Select(keys[sample.Count - 1]);
                Assert(published == sample.Models[pick] && detector.SelectedController.Key == keys[pick] && identityReads == reads,
                    "Choosing a controller did not publish its model without new identity reads: " + sample.Name + ".");

                active = new BridgeSession.SessionInfo { Phase = SessionPhase.Ready, Controller = "Apex 5 (k5, DeviceType 5)" };
                detector.Scan(null);
                Assert(published == "apex5" && identityReads == reads,
                    "An active bridge with several controllers did not report the controller the engine verified: " + sample.Name + ".");
                active = null;
                detector.Scan(null);
                Assert(published == sample.Models[pick] && identityReads == reads,
                    "Stopping the bridge did not restore the chosen controller: " + sample.Name + ".");
            }
            finally { detector.Dispose(); }
        }

        int count;
        Assert(ControllerDetectionService.TryParseSeveralControllers(
            "APEX identity check failed: Several APEX controllers are connected (2 vendor interfaces). ApexSenseBridge drives one controller at a time.", out count) && count == 2,
            "The engine's several-controllers failure was not recognised.");
        Assert(ControllerDetectionService.TryParseSeveralControllers(
            "Identity check failed: Several APEX controllers are connected (3 vendor interfaces).", out count) && count == 3,
            "The diagnostic several-controllers failure did not expose its count.");
        Assert(!ControllerDetectionService.TryParseSeveralControllers("No APEX 4/5/6 vendor HID interface found.", out count) &&
            !ControllerDetectionService.TryParseSeveralControllers(null, out count),
            "An unrelated engine failure was reported as several controllers.");
    }

    private static void TestControllerSelection()
    {
        string pathA = @"\\?\hid#vid_37d7&pid_2403&mi_02&col03#8&aaaa&0&0002#{4d1e55b2}";
        string pathB = @"\\?\hid#vid_37d7&pid_2401&mi_02&col03#8&bbbb&0&0002#{4d1e55b2}";
        string a0 = FabricatedCandidate(0, "Flydigi APEX 6 Pro", "0x37D7:0x2403", 64, pathA);
        string b1 = FabricatedCandidate(1, "Flydigi APEX 5", "0x37D7:0x2401", 33, pathB);
        string b0 = FabricatedCandidate(0, "Flydigi APEX 5", "0x37D7:0x2401", 33, pathB);
        string a1 = FabricatedCandidate(1, "Flydigi APEX 6 Pro", "0x37D7:0x2403", 64, pathA);
        string single, both, swapped;
        string singleState = ControllerDetectionService.ParseCandidate("Found 1 candidate(s):\r\n\r\n" + a0, out single);
        string bothState = ControllerDetectionService.ParseCandidate("Found 2 candidate(s):\r\n\r\n" + a0 + b1, out both);
        string swappedState = ControllerDetectionService.ParseCandidate("Found 2 candidate(s):\r\n\r\n" + b0 + a1, out swapped);
        Assert(singleState == null && bothState == ControllerDetectionService.Ambiguous && swappedState == ControllerDetectionService.Ambiguous,
            "The fabricated controller lists were not parsed.");
        var keys = ControllerDetectionService.SplitCandidates(both).Select(ControllerDetectionService.KeyOf).ToArray();
        Assert(keys.Length == 2 && keys[0] == pathA && keys[1] == pathB,
            "The controller identity was not the HID path.");

        Func<string, string, ControllerDetectionService.CandidateReader> reader = (listing, status) =>
            delegate(out string fingerprint) { fingerprint = listing; return status; };
        var ambiguous = ControllerDetectionService.Ambiguous;
        Assert(ControllerSelection.DeviceIndexArgument(keys[0], reader(both, ambiguous)) == " 0" &&
               ControllerSelection.DeviceIndexArgument(keys[1], reader(both, ambiguous)) == " 1" &&
               ControllerSelection.DeviceIndexArgument(keys[1], reader(swapped, ambiguous)) == " 0",
            "The chosen controller did not map to its current list position.");
        Assert(ControllerSelection.DeviceIndexArgument(null, reader(both, ambiguous)) == "" &&
               ControllerSelection.DeviceIndexArgument("", reader(both, ambiguous)) == "" &&
               ControllerSelection.DeviceIndexArgument("missing", reader(both, ambiguous)) == "" &&
               ControllerSelection.DeviceIndexArgument(keys[1], reader(single, null)) == "" &&
               ControllerSelection.DeviceIndexArgument(keys[1], reader("", "disconnected")) == "" &&
               ControllerSelection.DeviceIndexArgument(keys[1], reader("", "unavailable")) == "",
            "A missing, empty or single-controller selection produced a device index.");

        Assert(ControllerSelection.DevicePathArgument(pathB, reader(both, ambiguous)) ==
               ControllerSelection.DevicePathArgument(pathB, reader(swapped, ambiguous)) &&
               ControllerSelection.DevicePathArgument(pathB, reader(swapped, ambiguous)) ==
               " --device-path \"" + pathB + "\"",
               "The explicit HID selection changed when reordered.");
        Assert(ControllerSelection.DevicePathArgument(pathB, reader("", "unavailable")) ==
               " --device-path \"" + pathB + "\"",
               "An enumeration failure silently dropped the chosen target.");

        string listingNow = single, state = null, published = null;
        int reads = 0, changes = 0;
        long now = 0;
        bool swapOnce = false;
        var answers = new Dictionary<string, string> { { pathA, "apex6" }, { pathB, "apex5" } };
        var detector = new ControllerDetectionService(
            delegate(out string fingerprint) { fingerprint = listingNow; return state; },
            (int? index) =>
            {
                reads++;
                string key = ControllerDetectionService.KeyOf(
                    ControllerDetectionService.SplitCandidates(listingNow)[index.HasValue ? index.Value : 0]);
                string model = answers[key];
                if (swapOnce) { swapOnce = false; listingNow = swapped; }
                return model;
            },
            () => null, () => false, () => now, false);
        detector.StatusChanged += status => published = status;
        detector.ControllersChanged += () => changes++;
        Action<int> scan = n => { for (int i = 0; i < n; i++) detector.Scan(null); };
        try
        {
            scan(1);
            Assert(published == "apex6" && reads == 1 && detector.Controllers.Count == 1 && detector.Controllers[0].Model == "apex6",
                "A single controller was not identified and listed.");

            listingNow = both; state = ambiguous;
            changes = 0;
            scan(1);
            Assert(published == "apex6" && reads == 2 && detector.CandidateCount == 2 && changes > 0 &&
                   detector.Controllers.Count == 2 && detector.Controllers[0].Model == "apex6" && detector.Controllers[1].Model == "apex5" &&
                   detector.SelectedController.Key == pathA,
                "A second controller re-identified the first or hid the already selected one.");

            changes = 0;
            detector.Select(pathB);
            Assert(published == "apex5" && reads == 2 && changes > 0 && detector.SelectedController.Key == pathB,
                "Choosing the second controller did not publish its model.");
            scan(2);
            Assert(published == "apex5" && reads == 2 && detector.SelectedController.Key == pathB,
                "The chosen controller was not kept across scans.");

            now += ControllerDetectionService.ReverifyMilliseconds;
            scan(1);
            Assert(published == "apex5" && reads == 4, "Both controllers were not verified again after the cache expired.");

            now += ControllerDetectionService.ReverifyMilliseconds;
            answers[pathB] = "unavailable";
            scan(ControllerDetectionService.FailureScans - 1);
            Assert(published == "apex5" && detector.Controllers[1].Model == "apex5",
                "A chosen controller was downgraded before the failure threshold.");
            scan(1);
            Assert(published == "unavailable" && detector.Controllers[1].Model == "unavailable" &&
                   detector.Controllers[0].Model == "apex6" && detector.SelectedController.Key == pathB,
                "An unresponsive chosen controller did not lock its settings while the other stayed verified.");
            answers[pathB] = "apex5";
            scan(1);
            Assert(published == "apex5" && detector.Controllers[1].Model == "apex5", "A woken controller was not verified again.");

            detector.Select("missing");
            Assert(published == "apex6" && detector.SelectedController.Key == pathA,
                "A missing choice did not fall back to the first verified controller.");
            detector.Select(pathB);
            Assert(published == "apex5", "The choice could not be restored.");

            now += ControllerDetectionService.ReverifyMilliseconds;
            swapOnce = true;
            int before = reads;
            scan(1);
            Assert(published == "apex5" && reads == before + 2 && detector.SelectedController.Key == pathB,
                "A list that changed during identification altered the published state.");
            listingNow = swapped;
            scan(1);
            Assert(reads == before + 4 && published == "apex5" && detector.SelectedController.Key == pathB &&
                   detector.Controllers[0].Key == pathB && detector.Controllers[1].Key == pathA,
                "Results gathered against a changed list were cached.");

            listingNow = single; state = null;
            scan(1);
            Assert(published == "apex6" && detector.Controllers.Count == 1,
                "A single remaining controller did not become the active one.");
            Assert(detector.CandidateCount == 1, "The candidate count did not follow the list.");

            listingNow = both; state = ambiguous;
            detector.Select(pathB);
            scan(1);
            Assert(published == "apex5", "The remembered choice was lost after a controller left and returned.");
            state = "disconnected"; listingNow = string.Empty;
            scan(ControllerDetectionService.DisconnectScans - 1);
            Assert(published == "apex5", "A transient list failure flapped the chosen controller.");
            scan(1);
            Assert(published == "disconnected" && detector.Controllers.Count == 0, "Unplugging every controller was not reported.");
        }
        finally { detector.Dispose(); }
    }

    private static void TestControllerCalibrationDetection()
    {
        string candidate = "path-a", candidateState = null, model = "apex5", lastPublished = null, publishedAtIdentify = null;
        int identityReads = 0;
        long now = 0;
        bool owner = false, changeDuringIdentification = false;
        BridgeSession.SessionInfo active = null;
        var published = new List<string>();
        var detector = new ControllerDetectionService(
            delegate(out string fingerprint) { fingerprint = candidate; return candidateState; },
            () =>
            {
                identityReads++;
                publishedAtIdentify = lastPublished;
                if (changeDuringIdentification) candidate = "path-c";
                return model;
            },
            () => active, () => owner, () => now, false);
        detector.StatusChanged += status => { lastPublished = status; published.Add(status); };
        Action<int> scan = count => { for (int i = 0; i < count; i++) detector.Scan(null); };
        try
        {
            detector.Scan(null);
            Assert(lastPublished == "apex5" && identityReads == 1, "First connection was not verified.");
            now += 2000; scan(10);
            Assert(identityReads == 1 && lastPublished == "apex5", "An unchanged verified controller was re-identified every scan.");
            published.Clear();
            now += ControllerDetectionService.ReverifyMilliseconds; model = "unavailable";
            detector.Scan(null);
            model = "apex5";
            detector.Scan(null);
            Assert(identityReads == 3 && published.Count == 0, "One missed identity reply made the controller flap.");
            scan(3);
            Assert(identityReads == 3, "A recovered controller was not cached again.");
            now += ControllerDetectionService.ReverifyMilliseconds;
            model = "unavailable"; // Sleeping controller; receiver stays enumerated.
            scan(ControllerDetectionService.FailureScans - 1);
            Assert(lastPublished == "apex5", "A verified controller was downgraded before the failure threshold.");
            detector.Scan(null);
            Assert(lastPublished == "unavailable" && identityReads == 3 + ControllerDetectionService.FailureScans,
                "Unchanged dongle kept a stale connected controller.");
            model = "apex5";
            detector.Scan(null);
            Assert(lastPublished == "apex5", "A woken controller was not verified again.");
            published.Clear();
            var reads = identityReads;
            foreach (var glitch in new[] { "unavailable", "disconnected" })
            {
                candidateState = glitch;
                detector.Scan(null);
                candidateState = null;
                detector.Scan(null);
            }
            Assert(published.Count == 0 && identityReads == reads + 2, "A transient enumeration glitch flapped the controller.");
            candidateState = "disconnected";
            scan(ControllerDetectionService.DisconnectScans);
            Assert(lastPublished == "disconnected" && identityReads == reads + 2, "A real unplug was not reported.");
            candidateState = null;
            detector.Scan(null);
            Assert(lastPublished == "apex5" && identityReads == reads + 3, "Reconnecting did not verify the controller.");
            candidate = "path-b"; model = "apex6";
            detector.Scan(null);
            Assert(publishedAtIdentify == "unavailable" && lastPublished == "apex6",
                "A changed HID interface was not locked before identification.");
            published.Clear();
            candidateState = ControllerDetectionService.Ambiguous; candidate = "path-x\n\npath-b";
            scan(ControllerDetectionService.FailureScans - 1);
            Assert(published.Count == 0, "A transient second interface locked the verified controller.");
            detector.Scan(null);
            Assert(lastPublished == "apex6" && detector.CandidateCount == 2, "A second listed controller changed the verified controller's model.");
            candidateState = null; candidate = "path-b";
            detector.Scan(null);
            Assert(lastPublished == "apex6", "The remaining controller was not verified again.");
            candidateState = ControllerDetectionService.Ambiguous; candidate = "path-x\n\npath-y";
            detector.Scan(null);
            Assert(lastPublished == "apex6" && detector.Controllers.Count == 2, "Several controllers without the verified one were not identified.");
            candidateState = null; candidate = "path-b";
            detector.Scan(null);
            active = new BridgeSession.SessionInfo { Phase = SessionPhase.Ready, Controller = "Apex 6 Pro (k6)" };
            reads = identityReads;
            detector.Scan(null);
            Assert(identityReads == reads && lastPublished == "apex6", "An active session gained a competing HID identity reader.");
            int editionChanges = 0;
            detector.ControllersChanged += () => editionChanges++;
            foreach (int type in new[] { 152, 153 })
            {
                active.Controller = "Apex 6 Pro (k6, DeviceType " + type + ", features 0x9F)";
                detector.Scan(null);
                Assert(detector.CurrentDeviceType == type && detector.SelectedController.DeviceType == type &&
                       identityReads == reads, "The active edition did not follow the bridge identity.");
            }
            Assert(editionChanges == 2, "A same-model edition change was not published.");
            active.Phase = SessionPhase.Failed;
            detector.Scan(null);
            Assert(lastPublished == "unavailable" && identityReads == reads && detector.CurrentDeviceType == 0,
                "A failed session retained a stale model or edition.");
            active = null; owner = true;
            detector.Scan(null);
            Assert(lastPublished == "unavailable" && identityReads == reads, "An uninspectable owned engine triggered hardware identification.");
            owner = false;
            detector.Scan(null);
            Assert(lastPublished == "apex6" && identityReads == reads + 1, "Stopping a session did not reverify the hardware.");
            candidateState = null; changeDuringIdentification = true;
            now += ControllerDetectionService.ReverifyMilliseconds;
            detector.Scan(null);
            Assert(lastPublished == "unavailable", "A mid-identification hot swap published the wrong model.");
            candidateState = "disconnected";
            detector.Scan(null);
            Assert(lastPublished == "disconnected", "Disconnect failed to lock calibration.");
            detector.Dispose();
            candidateState = null;
            reads = identityReads;
            detector.Scan(null);
            Assert(identityReads == reads && lastPublished == "disconnected", "A disposed detector published stale identity.");
        }
        finally { detector.Dispose(); }
    }

    private static void TestControllerBridgeHandover()
    {
        string error;
        var executable = Assembly.GetExecutingAssembly().Location;
        var discovery = "Local\\ASB.ControllerHandover." + Guid.NewGuid().ToString("N");
        var manager = new EngineSessionManager(() => executable, discovery, () => false);
        var settings = new TraySettings { DualBridgeEnabled = false };
        const string target = @"\\?\hid#controllerB";
        try
        {
            Assert(manager.StartSession("Example Game", "standard", settings, 3, out error),
                "Initial bridge failed: " + error);
            var before = BridgeSession.ReadActiveSession(discovery);
            bool gapProtected = false;
            manager.SessionStopped += reason =>
            {
                if (reason == EngineSessionManager.ControllerSwitchReason)
                    gapProtected = manager.IsBusy && manager.AutomaticActivationBlocked;
            };
            settings.SelectedControllerKey = target;
            Assert(manager.SwitchController(target, settings, out error), "Handover failed: " + error);
            var after = BridgeSession.ReadActiveSession(discovery);
            Assert(before != null && after != null && before.Token != after.Token &&
                after.ControllerKey == target && manager.ActiveControllerKey == target &&
                manager.ActiveController == "APEX test USB" && after.Game == before.Game &&
                after.Profile == before.Profile && gapProtected && !manager.IsBusy,
                "Handover did not preserve the game/profile or use the chosen controller.");
            manager.StopSession("Test stop");
        }
        finally { manager.Dispose(); }
    }

    private static int RunFakeSession(string[] args)
    {
        var tokenIndex = Array.IndexOf(args, "--session-token");
        var prefix = "Local\\ApexSenseBridge.Session." + args[tokenIndex + 1];
        using (var mapping = System.IO.MemoryMappedFiles.MemoryMappedFile.OpenExisting(prefix + ".Status"))
        using (var view = mapping.CreateViewAccessor())
        using (var progressMap = System.IO.MemoryMappedFiles.MemoryMappedFile.OpenExisting(prefix + ".Progress"))
        using (var progress = progressMap.CreateViewAccessor())
        using (var ready = EventWaitHandle.OpenExisting(prefix + ".Ready"))
        using (var stop = EventWaitHandle.OpenExisting(prefix + ".Stop"))
        {
            if (Array.IndexOf(args, "--ignore-stop") >= 0)
            {
                Thread.Sleep(30000);
                return 0;
            }
            var injectedFailure = Environment.GetEnvironmentVariable("ASB_TEST_FAKE_FAILURE");
            bool fail = Array.IndexOf(args, "--fail") >= 0 || !string.IsNullOrEmpty(injectedFailure);
            int failureCode = 11;
            string failureMessage = "Isolation impossible (test).";
            if (!string.IsNullOrEmpty(injectedFailure))
            {
                var parts = injectedFailure.Split(new[] { '|' }, 2);
                failureCode = int.Parse(parts[0], CultureInfo.InvariantCulture);
                failureMessage = parts[1];
            }
            progress.Write(0, 0x50534241u);
            progress.Write(4, 1u);
            foreach (uint stages in new uint[] { 1, 3, 7 })
            {
                progress.Write(8, stages);
                Thread.Sleep(150);
            }
            progress.Write(8, fail ? 7u : 15u);
            int pathIndex = Array.IndexOf(args, "--device-path");
            string readyMessage = "ASB_READY|APEX test USB";
            if (pathIndex >= 0) readyMessage += "|" + args[pathIndex + 1];
            var bytes = Encoding.UTF8.GetBytes(fail ? failureMessage : readyMessage);
            view.Write(0, 0x53425341u);
            view.Write(4, (ushort)1);
            view.Write(6, (ushort)(fail ? 5 : 2));
            view.Write(8, fail ? failureCode : 0);
            view.Write(12, (uint)bytes.Length);
            view.WriteArray(16, bytes, 0, bytes.Length);
            ready.Set();
            if (fail) return failureCode;
            var runtimeFailure = Environment.GetEnvironmentVariable("ASB_TEST_FAKE_RUNTIME_FAILURE");
            if (!string.IsNullOrEmpty(runtimeFailure) && !stop.WaitOne(300))
            {
                var parts = runtimeFailure.Split(new[] { '|' }, 2);
                int runtimeCode = int.Parse(parts[0], CultureInfo.InvariantCulture);
                var runtimeMessage = Encoding.UTF8.GetBytes(parts[1]);
                view.Write(6, (ushort)5);
                view.Write(8, runtimeCode);
                view.Write(12, (uint)runtimeMessage.Length);
                view.WriteArray(16, runtimeMessage, 0, runtimeMessage.Length);
                return runtimeCode;
            }
            var modelChange = Environment.GetEnvironmentVariable("ASB_TEST_FAKE_MODEL_CHANGE");
            if (!string.IsNullOrEmpty(modelChange) && !stop.WaitOne(900))
            {
                // A different supported APEX model replaced the controller:
                // the engine ends the stale session cleanly (Phase Stopped,
                // exit 0, interruption 5, runtime-ready plus physical-lost).
                progress.Write(8, 31u);
                progress.Write(12, 5u);
                var modelChangeMessage = Encoding.UTF8.GetBytes(modelChange);
                view.Write(6, (ushort)4);
                view.Write(8, 0);
                view.Write(12, (uint)modelChangeMessage.Length);
                view.WriteArray(16, modelChangeMessage, 0, modelChangeMessage.Length);
                return 0;
            }
            if (Array.IndexOf(args, "--disconnect") >= 0 && !stop.WaitOne(900))
            {
                progress.Write(12, 1u);
                var failure = Encoding.UTF8.GetBytes("Controller disconnected; cleanup requires reconnect (test).");
                view.Write(6, (ushort)5);
                view.Write(8, 11); // Cleanup can fail after a real disconnect.
                view.Write(12, (uint)failure.Length);
                view.WriteArray(16, failure, 0, failure.Length);
                return 11;
            }
            var lossEvent = Environment.GetEnvironmentVariable("ASB_TEST_LOSS_EVENT");
            if (!string.IsNullOrEmpty(lossEvent))
            {
                using (var loss = EventWaitHandle.OpenExisting(lossEvent))
                {
                    var guard = Stopwatch.StartNew();
                    while (guard.Elapsed < TimeSpan.FromSeconds(30) && !stop.WaitOne(25))
                        progress.Write(8, loss.WaitOne(0) ? 31u : 15u);
                }
                view.Write(6, (ushort)4);
                return 0;
            }
            if (Array.IndexOf(args, "--disconnect") < 0) stop.WaitOne(10000);
            view.Write(6, (ushort)4);
            return 0;
        }
    }

    private static void TestEngineMainEntry(string testRoot)
    {
        var root = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", ".."));
        var engine = Path.Combine(root, "build-win", "Release", "ApexSenseBridge.exe");
        if (!File.Exists(engine)) return; // Standalone C# test runs may precede the native build.
        var fixture = Path.Combine(testRoot, "main-entry");
        Directory.CreateDirectory(fixture);
        File.Copy(engine, Path.Combine(fixture, "ApexSenseBridge.exe"));
        File.Copy(Assembly.GetExecutingAssembly().Location, Path.Combine(fixture, "ApexSenseBridgeTray.exe"));
        var eventName = "Local\\ASB.EntryTest." + Guid.NewGuid().ToString("N");
        using (var shown = new EventWaitHandle(false, EventResetMode.ManualReset, eventName))
        {
            var start = new ProcessStartInfo { FileName = Path.Combine(fixture, "ApexSenseBridge.exe"), UseShellExecute = false, CreateNoWindow = true };
            Environment.SetEnvironmentVariable("ASB_TEST_SHOW_EVENT", eventName);
            using (var process = Process.Start(start))
            {
                Assert(shown.WaitOne(3000), "Opening the engine without arguments did not forward to the main Tray.");
                Assert(process.WaitForExit(3000) && process.ExitCode == 0, "Main-entry forwarding did not exit successfully.");
            }
            Environment.SetEnvironmentVariable("ASB_TEST_SHOW_EVENT", null);
        }
    }

    private static void TestLiveTuningResolution()
    {
        var settings = new TraySettings();
        // Fork-origin boosted per-game expectations: accept the APEX 6 warning
        // first; the unacknowledged gate is covered by TestExtendedVibrationGate.
        settings.ExtendedVibrationAcknowledged = true;
        var a5 = settings.GetControllerCalibration("apex5");
        var a6 = settings.GetControllerCalibration("apex6");
        a6.TriggerStrengthPercent = 60;
        settings.SetGameTuning("testgame", "Test Game", new GameTuning { TriggerStrengthPercent = 80 });
        Assert(settings.BuildLiveTuning("Test Game", "apex6").TriggerStrengthPercent == 80u &&
            settings.BuildControllerCalibrationArguments(settings.GetGameTuning("testgame")).Contains("apex6:80:") &&
            settings.BuildLiveTuning("Other", "apex6").TriggerStrengthPercent == 60u,
            "The game limit must replace the global one only for the selected game.");
        settings.SetGameTuning("testgame", "Test Game", null);
        Assert(settings.BuildLiveTuning("Test Game", "apex6").TriggerStrengthPercent == 60u,
            "Removing an override must restore the global limit.");
        a6.TriggerStrengthPercent = 70;
        a6.VibrationStrengthPercent = 55;
        a5.TriggerStrengthPercent = 80;
        a5.VibrationStrengthPercent = 150;
        var change = settings.BuildLiveTuning("Alpha", "apex6");
        Assert(change != null && change.TriggerStrengthPercent == 70u && change.VibrationStrengthPercent == 55u,
            "Live tuning ignored the APEX 6 calibration.");
        Assert(change.GripMute == false && change.TriggerEffectsOff == false && change.TouchpadProfile == null &&
            change.ApexProfileSlot == null, "Live tuning changed fields the settings do not own.");
        Assert(change.TouchpadStickMode == 1u && change.TouchpadStickButtons == 0xFFu,
            "Live tuning did not include the default touchpad-stick settings.");
        change = settings.BuildLiveTuning("Alpha", "apex5");
        Assert(change.TriggerStrengthPercent == 80u && change.VibrationStrengthPercent == 150u,
            "Live tuning ignored the APEX 5 calibration.");
        Assert(settings.BuildLiveTuning("Alpha", "apex9") == null && settings.BuildLiveTuning("Alpha", null) == null &&
            settings.BuildLiveTuning("Alpha", "unavailable") == null, "An unverified model received live tuning.");
        settings.SetGameTuning("alpha", "Alpha", new GameTuning
        {
            TriggerStrengthPercent = 150, VibrationStrengthPercent = 180, HapticThresholdPercent = 5
        });
        change = settings.BuildLiveTuning("Alpha", "apex6");
        Assert(change.TriggerStrengthPercent == 150u && change.VibrationStrengthPercent == 180u,
            "A boosted APEX 6 per-game override did not apply.");
        change = settings.BuildLiveTuning("Alpha", "apex4");
        Assert(change.TriggerStrengthPercent == 100u && change.VibrationStrengthPercent == 180u,
            "A per-game override exceeded the APEX 4/5 trigger limit or lost vibration gain.");
        change = settings.BuildLiveTuning("Beta", "apex6");
        Assert(change.TriggerStrengthPercent == 70u && change.VibrationStrengthPercent == 55u,
            "A per-game override leaked to another game.");
        settings.SetTouchpadStickMode("apex6", "split");
        settings.SetTouchpadStickButtons("apex6", "LM,RM,FN,TURBO");
        change = settings.BuildLiveTuning("Beta", "apex6");
        Assert(change.TouchpadStickMode == 2u && change.TouchpadStickButtons == 0xF0u,
            "Live tuning did not encode the selected touchpad mode/buttons (split, LM+RM+FN+TURBO).");
        Assert(settings.GetTouchpadStickMode("apex5") == "center" &&
               settings.GetTouchpadStickButtons("apex5") == "M1,M2,M3,M4,LM,RM,FN,TURBO",
            "APEX 6 touchpad edits leaked into the APEX 5 profile.");
        settings.SetTouchpadStickMode("apex5", "split");
        settings.SetTouchpadStickButtons("apex5", "M2");
        change = settings.BuildLiveTuning("Beta", "apex5");
        Assert(change.TouchpadStickMode == 2u && change.TouchpadStickButtons == 2u,
            "APEX 5 live tuning did not use its own touchpad mode/buttons.");
        Assert(settings.GetTouchpadStickMode("apex6") == "split" &&
               settings.GetTouchpadStickButtons("apex6") == "LM,RM,FN,TURBO",
            "APEX 5 touchpad edits leaked into the APEX 6 profile.");
        Assert(TraySettings.TouchpadStickModelKey("apex4") == null &&
               TraySettings.TouchpadStickModelKey("apex5") == "apex5" &&
               TraySettings.TouchpadStickModelKey("apex6") == "apex6",
            "APEX 4 must not get a stick-touchpad profile.");
        change = settings.BuildLiveTuning("Beta", "apex4");
        Assert(change.TouchpadStickMode == 0u && change.TouchpadStickButtons == 0u,
            "APEX 4 live tuning still carried a stick-touchpad configuration.");
        settings.SetTouchpadStickMode("apex6", "off");
        settings.SetTouchpadStickButtons("apex6", "none");
        change = settings.BuildLiveTuning("Beta", "apex6");
        Assert(change.TouchpadStickMode == 0u && change.TouchpadStickButtons == 0u,
            "Turning the touchpad off did not encode an off/empty live configuration.");
        settings.SetTouchpadStickMode("apex6", "center");
        settings.SetTouchpadStickButtons("apex6", "M1");
        change = settings.BuildLiveTuning("Beta", "apex6");
        Assert(change.TouchpadStickMode == 1u && change.TouchpadStickButtons == 1u,
            "A single M1 touchpad modifier was not encoded as bit 0.");
        var manager = new EngineSessionManager();
        try
        {
            Assert(!manager.ApplyLiveTuning(settings) && !manager.ApplyLiveTuning(null),
                "Live tuning claimed success without an active Tray session.");
        }
        finally { manager.Dispose(); }
    }

    private static void TestInstallerStatisticsChoice()
    {
        var settings = new TraySettings();
        string firstId = Guid.NewGuid().ToString("N");
        settings.InstallId = firstId;
        Assert(settings.SendVersionStats,
            "A fresh profile did not start with statistics on.");

        Assert(!settings.ApplyInstallerStatisticsChoice(null) &&
            !settings.ApplyInstallerStatisticsChoice("") && !settings.ApplyInstallerStatisticsChoice("  "),
            "An absent installer choice changed the statistics setting.");
        Assert(settings.SendVersionStats && settings.InstallId == firstId,
            "An absent installer choice cleared the installation ID.");

        Assert(settings.ApplyInstallerStatisticsChoice("2026-12-19 10:30:00"),
            "The installer opt-out was not applied.");
        Assert(!settings.SendVersionStats && settings.InstallId == null &&
            settings.StatisticsOptOutApplied == "2026-12-19 10:30:00",
            "The installer opt-out did not turn statistics off and delete the installation ID.");

        settings.SetSendVersionStats(true);
        Assert(!settings.ApplyInstallerStatisticsChoice("2026-12-19 10:30:00") && settings.SendVersionStats,
            "The same installer choice was applied twice and overrode the user's later choice.");

        Assert(settings.ApplyInstallerStatisticsChoice("2027-01-02 08:00:00") && !settings.SendVersionStats,
            "A new installer opt-out was ignored.");

        var serializer = new System.Web.Script.Serialization.JavaScriptSerializer();
        var reloaded = serializer.Deserialize<TraySettings>(serializer.Serialize(settings));
        Assert(reloaded.StatisticsOptOutApplied == "2027-01-02 08:00:00" &&
            !reloaded.ApplyInstallerStatisticsChoice("2027-01-02 08:00:00"),
            "The applied installer choice was not persisted.");
    }

    private static void TestPerGameVibrationEnable()
    {
        var settings = new TraySettings();
        settings.ExtendedVibrationAcknowledged = true;
        foreach (var model in new[] { "apex4", "apex5", "apex6" })
        {
            var calibration = settings.GetControllerCalibration(model);
            calibration.EnableRumble = false;
            calibration.TriggerStrengthPercent = 0;
            calibration.VibrationStrengthPercent = 0;
            calibration.HapticThresholdPercent = 0;
        }

        var arguments = settings.BuildControllerCalibrationArguments();
        Assert(arguments.Contains("--controller-calibration apex4:0:0:0:0:") &&
            arguments.Contains("--controller-calibration apex5:0:0:0:0:") &&
            arguments.Contains("--controller-calibration apex6:0:0:0:0:"),
            "Disabled rumble still routed with nonzero strengths when no game override exists.");
        var change = settings.BuildLiveTuning("Some Other Game", "apex6");
        Assert(change.TriggerStrengthPercent == 0u && change.VibrationStrengthPercent == 0u &&
            change.GripMute == true && change.TriggerEffectsOff == true,
            "The global rumble-off state did not mute both live channels.");

        settings.SetGameTuning("gta6", "GTA 6", new GameTuning
        {
            TriggerStrengthPercent = 200, VibrationStrengthPercent = 200, HapticThresholdPercent = 0
        });
        var gameArguments = settings.BuildControllerCalibrationArguments(settings.GetGameTuning("gta6"));
        Assert(gameArguments.Contains("--controller-calibration apex6:200:200:0:1:") &&
            gameArguments.Contains("--controller-calibration apex5:100:200:0:1:") &&
            gameArguments.Contains("--controller-calibration apex4:100:200:0:1:"),
            "A per-game vibration override did not enable rumble routing when the global switch is off.");
        change = settings.BuildLiveTuning("GTA 6", "apex6");
        Assert(change.TriggerStrengthPercent == 200u && change.VibrationStrengthPercent == 200u &&
            change.GripMute == false && change.TriggerEffectsOff == false,
            "A per-game vibration override did not unmute trigger and grip channels live.");

        // A manual bridge is launched with a generic title: keep routing ready
        // when any game override exists, but start silent until live tuning
        // resolves the running game.
        var manualArguments = settings.BuildControllerCalibrationArguments();
        Assert(manualArguments.Contains("--controller-calibration apex6:0:0:0:1:") &&
            manualArguments.Contains("--controller-calibration apex5:0:0:0:1:") &&
            manualArguments.Contains("--controller-calibration apex4:0:0:0:1:"),
            "A manual bridge with a saved per-game override did not keep rumble routing ready at zero strength.");

        settings.SetGameTuning("gta6", "GTA 6", new GameTuning
        {
            TriggerStrengthPercent = 120, VibrationStrengthPercent = 0, HapticThresholdPercent = 0
        });
        change = settings.BuildLiveTuning("GTA 6", "apex6");
        Assert(change.TriggerStrengthPercent == 120u && change.VibrationStrengthPercent == 0u &&
            change.TriggerEffectsOff == false && change.GripMute == true,
            "A trigger-only per-game override did not enable only trigger effects.");

        settings.SetGameTuning("gta6", "GTA 6", new GameTuning
        {
            TriggerStrengthPercent = 0, VibrationStrengthPercent = 150, HapticThresholdPercent = 0
        });
        change = settings.BuildLiveTuning("GTA 6", "apex6");
        Assert(change.TriggerStrengthPercent == 0u && change.VibrationStrengthPercent == 150u &&
            change.TriggerEffectsOff == true && change.GripMute == false,
            "A grip-only per-game override did not enable only grip rumble.");

        settings.GetControllerCalibration("apex6").EnableRumble = true;
        settings.SetGameTuning("gta6", "GTA 6", new GameTuning
        {
            TriggerStrengthPercent = 0, VibrationStrengthPercent = 0, HapticThresholdPercent = 0
        });
        change = settings.BuildLiveTuning("GTA 6", "apex6");
        Assert(change.TriggerEffectsOff == false && change.GripMute == false,
            "The global rumble switch did not unmute channels even with zero per-game strengths.");

        settings.GetControllerCalibration("apex6").EnableRumble = false;
        settings.SetGameTuning("gta6", "GTA 6", null);
        change = settings.BuildLiveTuning("GTA 6", "apex6");
        Assert(change.GripMute == true && change.TriggerEffectsOff == true,
            "Removing the per-game override did not restore the global rumble-off mutes.");
    }

    private static void TestExtendedVibrationGate()
    {
        var serializer = new System.Web.Script.Serialization.JavaScriptSerializer();
        var settings = serializer.Deserialize<TraySettings>("{\"VibrationStrengthPercent\":150}");
        Assert(!settings.ExtendedVibrationAcknowledged && settings.MaxVibrationPercent("apex6") == 100 &&
            settings.MaxVibrationPercent("apex5") == 200 && settings.MaxVibrationPercent("apex4") == 200,
            "The extended vibration range was open before the warning was accepted.");
        Assert(settings.GetControllerCalibration("apex5").VibrationStrengthPercent == 150 &&
            settings.GetControllerCalibration("apex6").VibrationStrengthPercent == 100,
            "A legacy amplification reached the APEX 6 Pro before the warning was accepted.");
        settings.SetGameTuning("alpha", "Alpha", new GameTuning
        {
            TriggerStrengthPercent = 50, VibrationStrengthPercent = 160, HapticThresholdPercent = 0
        });
        Assert(settings.BuildLiveTuning("Alpha", "apex6").VibrationStrengthPercent == 100u &&
            settings.BuildControllerCalibrationArguments(settings.GetGameTuning("alpha")).Contains("apex6:50:100:"),
            "A per-game amplification reached the APEX 6 Pro before the warning was accepted.");

        settings.ExtendedVibrationAcknowledged = true;
        Assert(settings.MaxVibrationPercent("apex6") == 200, "Accepting the warning did not open the range.");
        Assert(settings.BuildLiveTuning("Alpha", "apex6").VibrationStrengthPercent == 160u &&
            settings.BuildControllerCalibrationArguments(settings.GetGameTuning("alpha")).Contains("apex6:50:160:"),
            "A per-game amplification was not applied to the APEX 6 Pro after the warning.");
        var a6 = settings.GetControllerCalibration("apex6");
        a6.VibrationStrengthPercent = 150;
        Assert(settings.BuildLiveTuning("Beta", "apex6").VibrationStrengthPercent == 150u &&
            settings.BuildControllerCalibrationArguments().Contains("apex6:100:150:"),
            "The extended APEX 6 Pro vibration did not reach the engine.");
        a6.VibrationStrengthPercent = 500;
        Assert(settings.GetControllerCalibration("apex6").VibrationStrengthPercent == 200,
            "The extended APEX 6 Pro vibration exceeded 200%.");

        var restored = serializer.Deserialize<TraySettings>(serializer.Serialize(settings));
        Assert(restored.ExtendedVibrationAcknowledged &&
            restored.GetControllerCalibration("apex6").VibrationStrengthPercent == 200,
            "The accepted warning did not survive persistence.");
        var edited = serializer.Deserialize<TraySettings>(
            "{\"ControllerCalibrations\":{\"apex6\":{\"VibrationStrengthPercent\":150}}}");
        Assert(!edited.ExtendedVibrationAcknowledged &&
            edited.GetControllerCalibration("apex6").VibrationStrengthPercent == 100,
            "A stored extended value applied although the warning was never accepted.");
        edited = serializer.Deserialize<TraySettings>(
            "{\"ExtendedVibrationAcknowledged\":true,\"ControllerCalibrations\":{\"apex6\":{\"VibrationStrengthPercent\":150}}}");
        Assert(edited.GetControllerCalibration("apex6").VibrationStrengthPercent == 150,
            "A stored extended value was dropped although the warning was accepted.");

        Assert(TraySettings.CrossesExtendedVibration("apex6", 100, 105) &&
            TraySettings.CrossesExtendedVibration("apex6", 30, 200) &&
            TraySettings.CrossesExtendedVibration("apex6", 80, 120) &&
            !TraySettings.CrossesExtendedVibration("apex6", 105, 110) &&
            !TraySettings.CrossesExtendedVibration("apex6", 150, 100) &&
            !TraySettings.CrossesExtendedVibration("apex6", 90, 100) &&
            !TraySettings.CrossesExtendedVibration("apex6", 150, 150) &&
            !TraySettings.CrossesExtendedVibration("apex5", 100, 150) &&
            !TraySettings.CrossesExtendedVibration("apex4", 100, 200) &&
            !TraySettings.CrossesExtendedVibration(null, 100, 150),
            "The confirmation did not appear exactly when the APEX 6 Pro slider goes above 100%.");
    }

    private static void TestExtendedVibrationLocalization()
    {
        var root = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", ".."));
        var directory = Path.Combine(root, "ApexSenseBridgeTray", "Resources", "Languages");
        var serializer = new System.Web.Script.Serialization.JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        var english = serializer.Deserialize<Dictionary<string, object>>(File.ReadAllText(Path.Combine(directory, "en.json"), Encoding.UTF8));
        var keys = new[] { "Loc_VibrationExtendedWarning", "Loc_VibrationExtendedConfirm", "Loc_Continue", "Loc_VibrationStrengthHint" };
        foreach (var language in new[] { "en", "es", "fr", "ja", "ko", "pt", "ru", "vi", "zh" })
        {
            var entries = serializer.Deserialize<Dictionary<string, object>>(
                File.ReadAllText(Path.Combine(directory, language + ".json"), Encoding.UTF8));
            foreach (var key in keys)
            {
                object value;
                Assert(entries.TryGetValue(key, out value) && !string.IsNullOrWhiteSpace(value as string),
                    language + " has no " + key + ".");
                Assert(!((string)value).Contains("\n") && !((string)value).Contains("\r"),
                    language + " has a multi-line " + key + ".");
                Assert(language == "en" || (string)value != (string)english[key],
                    language + " reuses the English " + key + ".");
            }
            Assert(((string)entries["Loc_VibrationStrengthHint"]).Contains("200"),
                language + " does not describe the extended range.");
            Assert(((string)entries["Loc_VibrationExtendedConfirm"]).Contains("100"),
                language + " does not name the 100% threshold in the confirmation.");
        }
        var window = File.ReadAllText(Path.Combine(root, "ApexSenseBridgeTray", "GameListWindow.xaml"), Encoding.UTF8);
        Assert(window.Contains("{DynamicResource Loc_VibrationExtendedWarning}") &&
            window.Contains("x:Name=\"TxtVibrationExtendedWarning\"") && window.Contains("x:Name=\"TxtGameVibrationWarning\""),
            "The settings window does not show the extended vibration warning.");
        var dialog = File.ReadAllText(Path.Combine(root, "ApexSenseBridgeTray", "ExtendedVibrationWindow.xaml"), Encoding.UTF8);
        Assert(dialog.Contains("{DynamicResource Loc_VibrationExtendedConfirm}") &&
            dialog.Contains("{DynamicResource Loc_Continue}") && dialog.Contains("{DynamicResource Loc_Cancel}"),
            "The confirmation window does not use the Continue and Cancel texts.");
        var project = File.ReadAllText(Path.Combine(root, "ApexSenseBridgeTray", "ApexSenseBridgeTray.csproj"), Encoding.UTF8);
        Assert(project.Contains("ExtendedVibrationWindow.xaml\"") && project.Contains("ExtendedVibrationWindow.xaml.cs\""),
            "The confirmation window is not part of the Tray project.");
    }

    private static void TestSessionTuningClientProtocol()
    {
        var token = Guid.NewGuid().ToString("N");
        Assert(SessionTuningClient.Open(token) == null && SessionTuningClient.Open("short") == null &&
            SessionTuningClient.Open(null) == null, "A missing tuning mapping was opened.");
        using (var mapping = System.IO.MemoryMappedFiles.MemoryMappedFile.CreateNew(
            SessionTuningClient.MappingName(token), 128))
        using (var view = mapping.CreateViewAccessor(0, 128))
        {
            Assert(SessionTuningClient.Open(token) == null, "A mapping without the engine magic was accepted.");
            view.Write(0, 0x54425341u);
            view.Write(4, 1u);
            using (var client = SessionTuningClient.Open(token))
            {
                Assert(client != null, "A valid tuning mapping was refused.");
                Assert(client.ReadApplied() == null, "Applied state appeared before the engine published it.");
                Assert(client.Submit(new SessionTuningChange { VibrationStrengthPercent = 42, GripMute = true }),
                    "The first tuning request was not written.");
                Assert(view.ReadUInt32(8) == 2u && view.ReadUInt32(12) == 0xFFFFFFFFu &&
                    view.ReadUInt32(16) == 42u && view.ReadUInt32(20) == 1u && view.ReadUInt32(24) == 0xFFFFFFFFu &&
                    view.ReadUInt32(28) == 0xFFFFFFFFu && view.ReadUInt32(32) == 0xFFFFFFFFu &&
                    view.ReadUInt32(36) == 0xFFFFFFFFu,
                    "The first request did not match the engine layout.");
                Assert(client.Submit(new SessionTuningChange
                {
                    TriggerStrengthPercent = 10, TriggerEffectsOff = false, TouchpadProfile = 3, ApexProfileSlot = 2
                }), "The second tuning request was not written.");
                Assert(view.ReadUInt32(8) == 4u && view.ReadUInt32(12) == 10u && view.ReadUInt32(16) == 0xFFFFFFFFu &&
                    view.ReadUInt32(20) == 0xFFFFFFFFu && view.ReadUInt32(24) == 0u &&
                    view.ReadUInt32(28) == 3u && view.ReadUInt32(32) == 2u && view.ReadUInt32(36) == 0xFFFFFFFFu,
                    "Unspecified fields were not left unchanged, or the sequence did not advance by two.");
                Assert(client.Submit(new SessionTuningChange
                {
                    TouchpadStickMode = 2, TouchpadStickButtons = 0xB1
                }), "The touchpad tuning request was not written.");
                Assert(view.ReadUInt32(8) == 6u && view.ReadUInt32(36) == 0x800200B1u,
                    "The touchpad live configuration did not match the packed engine layout.");
                view.Write(40, 1u);
                Assert(client.ReadApplied() == null, "A half-written applied state was returned.");
                view.Write(44, 6u);
                view.Write(48, 10u);
                view.Write(52, 42u);
                view.Write(56, 1u);
                view.Write(60, 0u);
                view.Write(64, 3u);
                view.Write(68, 2u);
                view.Write(72, 2000u);
                view.Write(76, 6u);
                view.Write(80, 2u);
                view.Write(84, 0xB1u);
                view.Write(40, 2u);
                var applied = client.ReadApplied();
                Assert(applied != null && applied.RequestSequence == 6u && applied.TriggerStrengthPercent == 10u &&
                    applied.VibrationStrengthPercent == 42u && applied.GripMute && !applied.TriggerEffectsOff &&
                    applied.TouchpadProfile == 3u && applied.ApexProfileSlot == 2u && applied.SampleRateHz == 2000u &&
                    applied.ControllerModel == 6u && applied.TouchpadStickMode == 2u &&
                    applied.TouchpadStickButtons == 0xB1u, "The applied state was not read back correctly.");
                view.Write(68, 0xFFu);
                Assert(client.ReadApplied().ApexProfileSlot == null, "An unset APEX slot was reported as a slot.");
            }
        }
    }

    private sealed class FakeWidgetBackend : IWidgetBackend
    {
        public BridgeSession.SessionInfo Session;
        public SessionTuningState Applied;
        public bool Acknowledge = true;
        public readonly List<SessionTuningChange> Submitted = new List<SessionTuningChange>();

        public BridgeSession.SessionInfo ReadSession() { return Session; }

        public SessionTuningState ReadApplied(string token)
        {
            if (Applied == null) return null;
            return new SessionTuningState
            {
                RequestSequence = Applied.RequestSequence, TriggerStrengthPercent = Applied.TriggerStrengthPercent,
                VibrationStrengthPercent = Applied.VibrationStrengthPercent, GripMute = Applied.GripMute,
                TriggerEffectsOff = Applied.TriggerEffectsOff, TouchpadProfile = Applied.TouchpadProfile,
                ApexProfileSlot = Applied.ApexProfileSlot, SampleRateHz = Applied.SampleRateHz,
                ControllerModel = Applied.ControllerModel
            };
        }

        public bool Submit(string token, SessionTuningChange change)
        {
            Submitted.Add(change);
            if (Acknowledge)
            {
                if (change.TriggerStrengthPercent.HasValue) Applied.TriggerStrengthPercent = change.TriggerStrengthPercent.Value;
                if (change.VibrationStrengthPercent.HasValue) Applied.VibrationStrengthPercent = change.VibrationStrengthPercent.Value;
                if (change.GripMute.HasValue) Applied.GripMute = change.GripMute.Value;
                if (change.TriggerEffectsOff.HasValue) Applied.TriggerEffectsOff = change.TriggerEffectsOff.Value;
                if (change.TouchpadProfile.HasValue) Applied.TouchpadProfile = change.TouchpadProfile.Value;
                Applied.RequestSequence += 2;
            }
            return true;
        }
    }

    private static Dictionary<string, object> WidgetReply(WidgetControlService service, string request)
    {
        return (Dictionary<string, object>)new System.Web.Script.Serialization.JavaScriptSerializer()
            .DeserializeObject(service.Handle(request));
    }

    private static FakeWidgetBackend NewWidgetBackend(string owner, uint model)
    {
        return new FakeWidgetBackend
        {
            Session = new BridgeSession.SessionInfo
            {
                Token = new string('a', 32), Owner = owner, Game = "Alpha", Profile = "standard / APEX 2",
                Controller = "Apex 6 Pro", Phase = SessionPhase.Ready
            },
            Applied = new SessionTuningState
            {
                RequestSequence = 2, TriggerStrengthPercent = 100, VibrationStrengthPercent = 100,
                ApexProfileSlot = null, SampleRateHz = 2000, ControllerModel = model
            }
        };
    }

    private static int widgetPersistCalls;

    private static void TestWidgetControlService()
    {
        widgetPersistCalls = 0;
        var settings = new TraySettings();
        var backend = new FakeWidgetBackend();
        var service = new WidgetControlService(backend, new TrayWidgetTuningStore(settings, title => "norm:" + title, () => widgetPersistCalls++),
            profile => profile == "spider-man-2" ? new object[] { new Dictionary<string, object> { { "buttons", new[] { "View" } }, { "hold", true }, { "output", "SwipeLeft" } } } : new object[0], null, () => "fr");

        var reply = WidgetReply(service, "{\"cmd\":\"status\"}");
        Assert((bool)reply["ok"] && !(bool)reply["active"] && (string)reply["phase"] == "Stopped",
            "A status without a session was not reported as stopped.");
        Assert(!(bool)WidgetReply(service, "not json")["ok"] && (string)WidgetReply(service, "not json")["error"] == "bad_request",
            "Garbage was accepted as a request.");
        Assert((string)WidgetReply(service, "{\"cmd\":\"explode\"}")["error"] == "unknown_command", "An unknown command was accepted.");
        Assert((string)WidgetReply(service, "{\"cmd\":\"set\",\"trigger\":10}")["error"] == "no_session",
            "A change without a session was accepted.");

        backend = NewWidgetBackend("Tray", 6);
        backend.Applied.TouchpadProfile = 2;
        service = new WidgetControlService(backend, new TrayWidgetTuningStore(settings, title => "norm:" + title, () => widgetPersistCalls++),
            profile => profile == "spider-man-2" ? new object[] { new Dictionary<string, object> { { "buttons", new[] { "View" } }, { "hold", true }, { "output", "SwipeLeft" } } } : new object[0], null, () => "fr");
        reply = WidgetReply(service, "{\"cmd\":\"status\"}");
        var tuning = (Dictionary<string, object>)reply["tuning"];
        Assert((string)reply["language"] == "fr", "The Tray language was not sent to the widget.");
        Assert((bool)reply["active"] && (string)reply["phase"] == "Ready" && (string)reply["owner"] == "Tray" &&
            (string)reply["game"] == "Alpha" && (bool)reply["canSave"], "The active session status was incomplete.");
        Assert((int)tuning["trigger"] == 100 && (int)tuning["maxTrigger"] == 200 &&
            (int)tuning["maxVibration"] == 200 && (int)tuning["model"] == 6 &&
            (string)tuning["touchpadProfileName"] == "spider-man-2" && tuning["slot"] == null, "The tuning state was wrong.");
        var remap = (Dictionary<string, object>)((object[])reply["remaps"])[0];
        Assert(((object[])reply["remaps"]).Length == 1 && (bool)remap["hold"] && (string)remap["output"] == "SwipeLeft" && ((object[])remap["buttons"])[0].ToString() == "View" && ((object[])reply["profiles"]).Length == 8,
            "The profile and remap lists were wrong.");

        reply = WidgetReply(service, "{\"cmd\":\"set\",\"trigger\":60,\"vibration\":50,\"gripMute\":true,\"touchpadProfile\":3}");
        Assert((bool)reply["ok"] && (bool)reply["acknowledged"] && !(bool)reply["saved"], "A valid change failed.");
        var change = backend.Submitted[backend.Submitted.Count - 1];
        Assert(change.TriggerStrengthPercent == 60u && change.VibrationStrengthPercent == 50u && change.GripMute == true &&
            change.TouchpadProfile == 3u && change.TriggerEffectsOff == null, "The submitted change did not match the request.");
        tuning = (Dictionary<string, object>)reply["tuning"];
        Assert((int)tuning["trigger"] == 60 && (bool)tuning["gripMute"] && (int)tuning["touchpadProfile"] == 3,
            "The reply did not carry the applied state.");

        var submittedBefore = backend.Submitted.Count;
        Assert((string)WidgetReply(service, "{\"cmd\":\"set\",\"trigger\":201,\"vibration\":201,\"touchpadProfile\":99,\"gripMute\":\"yes\"}")["error"] == "nothing_to_set" &&
            backend.Submitted.Count == submittedBefore, "Out-of-range or mistyped values were submitted.");
        reply = WidgetReply(service, "{\"cmd\":\"set\",\"trigger\":150,\"vibration\":200,\"triggerEffectsOff\":true}");
        change = backend.Submitted[backend.Submitted.Count - 1];
        Assert((bool)reply["acknowledged"] && change.TriggerStrengthPercent == 150u &&
            change.VibrationStrengthPercent == 200u && change.TriggerEffectsOff == true,
            "The widget lost the APEX 6 gain or the explicit mute request.");

        var calibration = settings.GetControllerCalibration("apex6");
        calibration.HapticThresholdPercent = 0;
        reply = WidgetReply(service, "{\"cmd\":\"set\",\"trigger\":40,\"vibration\":70,\"save\":true}");
        var saved = settings.GetGameTuning("norm:Alpha");
        Assert((bool)reply["saved"] && saved != null && saved.TriggerStrengthPercent == 40 && saved.VibrationStrengthPercent == 70 &&
            saved.HapticThresholdPercent == 0 && settings.GetGameTuning("Alpha") != null,
            "A saved change did not become the per-game tuning.");
        Assert(widgetPersistCalls == 1, "A saved change did not persist exactly once through the injected hook.");

        backend.Acknowledge = false;
        reply = WidgetReply(service, "{\"cmd\":\"set\",\"trigger\":30}");
        Assert((bool)reply["ok"] && !(bool)reply["acknowledged"], "A missing acknowledgement was reported as applied.");

        var other = NewWidgetBackend("Playnite", 5);
        var otherSettings = new TraySettings();
        var otherService = new WidgetControlService(other, new TrayWidgetTuningStore(otherSettings, title => title, () => widgetPersistCalls++), null, null, () => "fr");
        reply = WidgetReply(otherService, "{\"cmd\":\"status\"}");
        Assert(!(bool)reply["canSave"] && ((object[])reply["remaps"]).Length == 0, "A Playnite session was offered persistence.");
        reply = WidgetReply(otherService, "{\"cmd\":\"set\",\"trigger\":150,\"vibration\":180,\"save\":true}");
        Assert((bool)reply["ok"] && !(bool)reply["saved"] && otherSettings.GetGameTuning("Alpha") == null &&
            other.Submitted[0].TriggerStrengthPercent == null && other.Submitted[0].VibrationStrengthPercent == 180u && widgetPersistCalls == 1,
            "A Playnite session wrote Tray settings, or the APEX 5 limit was wrong.");
    }

    private static void TestWidgetControlServer()
    {
        var sid = WidgetControlServer.DeriveAppContainerSid("ReynArts.ApexSenseBridgeWidget_tcqvdfrmphh62");
        Assert(sid != null && sid.Value.StartsWith("S-1-15-2-"), "The widget package SID could not be derived.");
        Assert(WidgetControlServer.DeriveAppContainerSid(string.Empty) == null, "An empty package name produced a SID.");

        var backend = NewWidgetBackend("Tray", 6);
        var service = new WidgetControlService(backend, null, null, null, null);
        var pipeName = "ASB.Test." + Guid.NewGuid().ToString("N");
        using (var server = new WidgetControlServer(service, pipeName, WidgetControlServer.KnownPackageFamilies))
        {
            var rules = server.BuildSecurity().GetAccessRules(true, false, typeof(System.Security.Principal.SecurityIdentifier));
            Assert(rules.Count == 3, "The pipe access list should hold the user, the widget package and a network deny.");
            server.Start();
            for (var attempt = 0; attempt < 2; attempt++)
            {
                using (var client = new System.IO.Pipes.NamedPipeClientStream(".", pipeName, System.IO.Pipes.PipeDirection.InOut))
                {
                    client.Connect(3000);
                    var bytes = Encoding.UTF8.GetBytes("{\"cmd\":\"status\"}\n");
                    client.Write(bytes, 0, bytes.Length);
                    client.Flush();
                    var line = new System.IO.StreamReader(client, Encoding.UTF8).ReadLine();
                    var reply = (Dictionary<string, object>)new System.Web.Script.Serialization.JavaScriptSerializer().DeserializeObject(line);
                    Assert((bool)reply["ok"] && (bool)reply["active"] && (string)reply["game"] == "Alpha",
                        "The pipe server did not answer a status request.");
                }
            }
        }
    }

    private static void TestWidgetPackageLocator()
    {
        const string family = "ReynArts.ApexSenseBridgeWidget_tcqvdfrmphh62";
        Assert(WidgetPackageLocator.FamilyFromFullName("ReynArts.ApexSenseBridgeWidget_1.0.3.0_x64__tcqvdfrmphh62") == family,
            "A widget package full name did not give its family name.");
        Assert(WidgetPackageLocator.FamilyFromFullName("reynarts.apexsensebridgewidget_2.0.0.0_x64__abcdefghjkmnp") == "reynarts.apexsensebridgewidget_abcdefghjkmnp",
            "A package from another publisher was not recognized by its name.");
        foreach (var rejected in new[]
        {
            null, string.Empty, "garbage",
            "ReynArts.ApexSenseBridgeWidgetEvil_1.0.0.0_x64__tcqvdfrmphh62",
            "Other.App_1.0.0.0_x64__tcqvdfrmphh62",
            "ReynArts.ApexSenseBridgeWidget_1.0.0.0_x64_tcqvdfrmphh62",
            "ReynArts.ApexSenseBridgeWidget_1.0.0.0_x64__TCQVDFRMPHH62",
            "ReynArts.ApexSenseBridgeWidget_1.0.0.0_x64__short",
            "ReynArts.ApexSenseBridgeWidget_1.0.0.0_x64__tcqvdfrmphh62x"
        })
        {
            Assert(WidgetPackageLocator.FamilyFromFullName(rejected) == null, "A package full name was wrongly accepted: " + rejected);
        }
        var families = WidgetPackageLocator.FamiliesFromFullNames(new[]
        {
            "ReynArts.ApexSenseBridgeWidget_1.0.3.0_x64__tcqvdfrmphh62",
            "ReynArts.ApexSenseBridgeWidget_1.0.4.0_x64__tcqvdfrmphh62",
            "ReynArts.ApexSenseBridgeWidget_1.0.0.0_x64__abcdefghjkmnp",
            "Microsoft.Something_1.0.0.0_x64__8wekyb3d8bbwe"
        });
        Assert(families.Length == 2 && families[0] == family && families[1] == "ReynArts.ApexSenseBridgeWidget_abcdefghjkmnp",
            "Duplicate versions were not folded into one family each.");
        Assert(WidgetPackageLocator.FindFamilies() != null, "Reading the installed packages failed outright.");

        var service = new WidgetControlService(NewWidgetBackend("Tray", 6), null, null, null, null);
        using (var withKnownOnly = new WidgetControlServer(service, "ASB.Test." + Guid.NewGuid().ToString("N"), WidgetControlServer.KnownPackageFamilies))
        using (var withDiscovered = new WidgetControlServer(service, "ASB.Test." + Guid.NewGuid().ToString("N"),
            WidgetControlServer.KnownPackageFamilies, () => new[] { family, "ReynArts.ApexSenseBridgeWidget_abcdefghjkmnp" }))
        {
            var sidType = typeof(System.Security.Principal.SecurityIdentifier);
            Assert(withKnownOnly.BuildSecurity().GetAccessRules(true, false, sidType).Count == 3, "The fixed access list changed.");
            Assert(withDiscovered.BuildSecurity().GetAccessRules(true, false, sidType).Count == 4,
                "A discovered package family was not added once to the access list.");
        }
    }
    private static Dictionary<string, object> AskWidgetPipe(string pipeName, string request)
    {
        using (var client = new System.IO.Pipes.NamedPipeClientStream(".", pipeName, System.IO.Pipes.PipeDirection.InOut))
        {
            client.Connect(3000);
            var bytes = Encoding.UTF8.GetBytes(request + "\n");
            client.Write(bytes, 0, bytes.Length);
            client.Flush();
            var line = new System.IO.StreamReader(client, Encoding.UTF8).ReadLine();
            return (Dictionary<string, object>)new System.Web.Script.Serialization.JavaScriptSerializer().DeserializeObject(line);
        }
    }

    private static void TestWidgetBrokerLease()
    {
        var pipeName = "ASB.Test.Lease." + Guid.NewGuid().ToString("N");
        var first = new WidgetControlService(NewWidgetBackend("Playnite", 6), null, null, null, () => "first");
        var second = new WidgetControlService(NewWidgetBackend("Tray", 6), null, null, null, () => "second");
        using (var firstServer = new WidgetControlServer(first, pipeName, new string[0]))
        using (var secondServer = new WidgetControlServer(second, pipeName, new string[0]))
        {
            firstServer.Start();
            Assert((string)AskWidgetPipe(pipeName, "{\"cmd\":\"status\"}")["language"] == "first", "The first broker did not serve.");
            secondServer.Start();
            Thread.Sleep(1300);
            for (var attempt = 0; attempt < 3; attempt++)
            {
                Assert((string)AskWidgetPipe(pipeName, "{\"cmd\":\"status\"}")["language"] == "first",
                    "A second broker served while the first still held the lease.");
            }
            firstServer.Dispose();
            var tookOver = false;
            var deadline = DateTime.UtcNow.AddSeconds(6);
            while (DateTime.UtcNow < deadline && !tookOver)
            {
                try { tookOver = (string)AskWidgetPipe(pipeName, "{\"cmd\":\"status\"}")["language"] == "second"; }
                catch (Exception) { Thread.Sleep(200); }
            }
            Assert(tookOver, "The waiting broker did not take over after the first one stopped.");
        }

        var noStore = new WidgetControlService(NewWidgetBackend("Tray", 6), null, null, null, null);
        var reply = WidgetReply(noStore, "{\"cmd\":\"status\"}");
        Assert(!(bool)reply["canSave"], "A broker without a settings store offered persistence.");
        reply = WidgetReply(noStore, "{\"cmd\":\"set\",\"trigger\":20,\"save\":true}");
        Assert((bool)reply["ok"] && !(bool)reply["saved"], "A broker without a settings store reported a save.");
    }
    private static void TestWidgetBrokerYield()
    {
        var pipeName = "ASB.Test.Yield." + Guid.NewGuid().ToString("N");
        var guest = new WidgetControlService(NewWidgetBackend("Playnite", 6), null, null, null, () => "guest");
        var owner = new WidgetControlService(NewWidgetBackend("Tray", 6), null, null, null, () => "owner");
        using (var guestMayServe = new ManualResetEventSlim(true))
        using (var guestServer = new WidgetControlServer(guest, pipeName, new string[0], null, () => guestMayServe.IsSet))
        using (var ownerServer = new WidgetControlServer(owner, pipeName, new string[0]))
        {
            guestServer.Start();
            Assert((string)AskWidgetPipe(pipeName, "{\"cmd\":\"status\"}")["language"] == "guest", "The guest broker did not serve.");
            ownerServer.Start();
            Thread.Sleep(1300);
            Assert((string)AskWidgetPipe(pipeName, "{\"cmd\":\"status\"}")["language"] == "guest",
                "The owner served while the guest was still allowed to.");
            guestMayServe.Reset();
            var tookOver = false;
            var deadline = DateTime.UtcNow.AddSeconds(10);
            while (DateTime.UtcNow < deadline && !tookOver)
            {
                try { tookOver = (string)AskWidgetPipe(pipeName, "{\"cmd\":\"status\"}")["language"] == "owner"; }
                catch (Exception) { Thread.Sleep(200); }
            }
            Assert(tookOver, "The guest broker did not hand the pipe over when it was told to stop serving.");
            guestMayServe.Set();
            Thread.Sleep(1500);
            Assert((string)AskWidgetPipe(pipeName, "{\"cmd\":\"status\"}")["language"] == "owner",
                "The guest broker took the pipe back from a running owner.");
        }
    }
    private static void TestSessionStatusDiscovery()
    {
        // Real IPC with a child test process, never a controller/driver session.
        string error;
        var executable = Assembly.GetExecutingAssembly().Location;
        var discovery = "Local\\ASB.SessionTest." + Guid.NewGuid().ToString("N");
        var stages = new HashSet<uint>();
        using (var session = BridgeSession.TryStart(executable, "--fake-session", TimeSpan.FromSeconds(3), null, null, out error, "Alpha", "standard / APEX 2", discovery, status => stages.Add(status.Stages)))
        {
            Assert(session != null, "Fake IPC session failed: " + error);
            var info = BridgeSession.ReadActiveSession(discovery);
            Assert(info != null && info.Game == "Alpha" && info.Controller == "APEX test USB", "Active session discovery lost game/controller.");
            Assert(info.Phase == SessionPhase.Ready && info.Profile == "standard / APEX 2", "Active session phase/profile was wrong.");
            Assert(info.Stages == 15 && info.Interruption == 0, "External progress was not read from the token-scoped mapping.");
            Assert(stages.Contains(1) && stages.Contains(3) && stages.Contains(7) && stages.Contains(15), "Startup verification stages were lost.");
            Assert(session.StopAndWait(TimeSpan.FromSeconds(3)), "Graceful fake session shutdown failed.");
            Assert(session.ReadStatus().Phase == SessionPhase.Stopped, "Final session phase was lost.");
        }
        Assert(BridgeSession.ReadActiveSession(discovery) == null, "Disposed IPC session remained visible.");
        using (var failedSession = BridgeSession.TryStart(executable, "--fake-session --fail", TimeSpan.FromSeconds(3), null, null, out error))
            Assert(failedSession == null && error == "Isolation impossible (test).", "Initialization failure reason was lost.");
        var forcedCleanupLogged = false;
        using (var hungSession = BridgeSession.TryStart(
            executable, "--fake-session --ignore-stop", TimeSpan.FromMilliseconds(200),
            null, message => forcedCleanupLogged |= message.Contains("stale session"), out error))
        {
            Assert(hungSession == null, "A hung startup unexpectedly returned a session.");
        }
        Assert(forcedCleanupLogged,
            "A hung startup was not forcibly reaped after its cooperative stop timeout.");
    }

    private static void TestHidHideBusyDetection()
    {
        string[] executables;
        Assert(EngineSessionManager.TryParseHidHideBusy(
            "Temporary APEX isolation failed: HidHide is busy: DSX (DSX.exe), HidHide Configuration Client (HidHideClient.exe) are holding the HidHide control device. Close them or disable their HidHide integration, then retry.",
            out executables) && executables.Length == 2 && executables[0] == "DSX.exe" && executables[1] == "HidHideClient.exe",
            "The engine's HidHide busy error was not recognized.");
        Assert(EngineSessionManager.TryParseHidHideBusy("Temporary APEX isolation failed: HidHide is busy: another application is holding the HidHide control device (DSX, DS4Windows...).", out executables) && executables.Length == 0,
            "An unnamed HidHide busy error reported executables.");
        Assert(!EngineSessionManager.TryParseHidHideBusy("Temporary APEX isolation failed: HidHide is not installed.", out executables) && !EngineSessionManager.TryParseHidHideBusy(null, out executables),
            "An unrelated isolation failure was classified as HidHide busy.");

        const string filterMissing = "Temporary APEX isolation failed: HidHide filter missing: HidHide is not registered as an upper filter of the XnaComposite device class, so it cannot hide the APEX from games. Repair or reinstall HidHide, then restart Windows.";
        const string spaceStation = "Temporary APEX isolation failed: Space Station virtual gamepad unverified: driver service none, expected hidvirtualdriver, on ROOT\\GENITECH_VIRTUAL_GAMEPAD_DEVICE\\0001. Refusing temporary hiding: reinstall Flydigi Space Station, or remove that device in Device Manager, then retry.";
        Assert(EngineSessionManager.IsolationFailureKey(filterMissing) == "Loc_HidHideFilterMissing" &&
               !EngineSessionManager.TryParseHidHideBusy(filterMissing, out executables),
            "A missing HidHide class filter was not given its own message.");
        Assert(EngineSessionManager.IsolationFailureKey(spaceStation) == "Loc_SpaceStationProxyUnverified" &&
               !EngineSessionManager.TryParseHidHideBusy(spaceStation, out executables),
            "An unverified Space Station virtual gamepad was presented as a HidHide failure.");
        Assert(EngineSessionManager.IsolationFailureKey("Temporary APEX isolation failed: HidHide is busy: DSX (DSX.exe) is holding the HidHide control device.") == null &&
               EngineSessionManager.IsolationFailureKey("Temporary APEX isolation failed: HidHide is not installed.") == null &&
               EngineSessionManager.IsolationFailureKey(null) == null &&
               EngineSessionManager.IsolationFailureKey(string.Empty) == null,
            "An unrelated isolation failure received a specific isolation message.");
    }

    private static void TestRecoveryPolicy()
    {
        var recovery = new SessionRecoveryState();
        Assert(!recovery.Offer("Alpha", "standard", 2, 0, 15), "A deliberate stop/generic failure offered recovery.");
        Assert(!recovery.Offer("Alpha", "standard", 2, 1, 7), "A startup failure offered runtime recovery.");
        Assert(!recovery.Offer("Alpha", "standard", 2, 99, 15), "An unknown interruption offered recovery.");
        Assert(recovery.Offer("Alpha", "standard", 2, 1, 15), "A confirmed physical disconnect did not offer recovery.");
        Assert(recovery.Pending && recovery.BlocksAutomaticActivation && !recovery.Resuming, "Recovery restarted without consent.");
        Assert(recovery.Game == "Alpha" && recovery.Profile == "standard" && recovery.ApexSlot == 2, "Recovery lost its original session context.");
        recovery.ControllerDetected(true);
        Assert(recovery.ControllerAvailable && recovery.Stages == 0, "Presence was incorrectly presented as verified isolation/readiness.");
        Assert(recovery.Begin() && !recovery.Begin(), "Duplicate recovery was accepted.");
        recovery.Observe(1); recovery.Observe(2);
        Assert(recovery.Stages == 3, "Observed recovery stages are not cumulative.");
        recovery.Dismiss();
        Assert(recovery.Pending && recovery.Resuming, "A running recovery was dismissed.");
        recovery.Complete(false);
        Assert(recovery.Pending && recovery.BlocksAutomaticActivation && !recovery.Recovered, "A failed recovery resumed automation or claimed success.");
        Assert(recovery.Begin() && recovery.Stages == 0, "A retry reused verification results from the failed attempt.");
        recovery.Observe(15); recovery.Complete(true);
        Assert(recovery.Recovered && !recovery.Pending && !recovery.BlocksAutomaticActivation, "Successful recovery stayed blocked.");
        var snapshot = recovery.Snapshot(); recovery.Clear();
        Assert(snapshot.Recovered && !recovery.Recovered, "Recovery snapshots mutate with the service state.");
        Assert(recovery.Offer("Alpha", "standard", 0, 2, 15, "Playnite"), "Virtual disconnection was not recognized.");
        Assert(!recovery.Begin() && recovery.Pending, "Tray took ownership of a Playnite recovery.");
        recovery.Dismiss();
        Assert(!recovery.Pending && recovery.BlocksAutomaticActivation, "Dismissing the notice silently restarted the bridge.");
        recovery.Clear();
        Assert(!recovery.BlocksAutomaticActivation && recovery.Game == null, "Closing the game left a pending recovery.");
        Assert(recovery.Offer("Alpha", "standard", 0, 3, 15), "Loss of input while the dongle remains attached did not offer recovery.");
        recovery.Clear();
        Assert(recovery.Offer("Alpha", "standard", 0, 4, 15) && recovery.BlocksAutomaticActivation,
            "A runtime APEX feedback-writer loss restarted the bridge automatically instead of offering recovery.");
        recovery.Clear();
        Assert(!recovery.Offer("Alpha", "standard", 0, BridgeSession.ModelChangedInterruption, 31) &&
               !recovery.BlocksAutomaticActivation,
            "A clean model-change stop offered recovery or blocked automatic activation.");
        Assert(!recovery.Offer("Alpha", "standard", 0, 99, 15), "An unknown interruption offered recovery.");
        Assert(!recovery.Offer("Alpha", "standard", 0, 4, 7), "A startup failure offered runtime recovery.");
    }

    private static void TestInterruptedSessionRecovery()
    {
        string error;
        var executable = Assembly.GetExecutingAssembly().Location;
        var discovery = "Local\\ASB.RecoveryTest." + Guid.NewGuid().ToString("N");
        using (var session = BridgeSession.TryStart(executable, "--fake-session --disconnect", TimeSpan.FromSeconds(3), null, null, out error, "Alpha", "standard", discovery))
        {
            Assert(session != null, "Fake interrupted session did not start: " + error);
            var manager = new EngineSessionManager(() => executable, discovery, () => false);
            try
            {
                var flags = BindingFlags.Instance | BindingFlags.NonPublic;
                typeof(EngineSessionManager).GetField("activeSession", flags).SetValue(manager, session);
                typeof(EngineSessionManager).GetField("activeGameTitle", flags).SetValue(manager, "Alpha");
                typeof(EngineSessionManager).GetField("activeProfileName", flags).SetValue(manager, "standard");
                typeof(EngineSessionManager).GetField("activeApexSlot", flags).SetValue(manager, 3);
                WaitUntil(() => manager.Recovery.Pending, TimeSpan.FromSeconds(3), "Interrupted engine did not offer recovery.");
                Assert(!manager.IsSessionActive && manager.AutomaticActivationBlocked, "A dead session was retained or automatically retried.");
                Assert(!manager.ConsumeModelChangeRestart(),
                    "An ordinary runtime failure requested the model-change restart.");
                Assert(manager.Recovery.ApexSlot == 3 && manager.LastReason.Contains("cleanup"), "Recovery lost the slot or masked a cleanup failure.");
                Assert(!manager.StartSession("Alpha", "standard", new TraySettings(), out error), "Automatic startup bypassed recovery consent.");
                Assert(manager.ResumeSession(new TraySettings(), out error), "Controlled recovery failed: " + error);
                Assert(manager.IsSessionActive && manager.Recovery.Recovered && !manager.AutomaticActivationBlocked, "Recovered session was not ready or remained blocked.");
                Assert(manager.Recovery.Stages == 15 && manager.ActiveProfile == "standard / APEX 3", "Resume lost verified stages or the original APEX slot.");
                manager.StopSession("Recovery test stopped");
                var state = (SessionRecoveryState)typeof(EngineSessionManager).GetField("recovery", flags).GetValue(manager);
                state.Offer("Alpha", "standard", 3, 1, 15);
                manager.DismissRecovery();
                Assert(manager.AutomaticActivationBlocked, "Dismissing the recovery restarted automation.");
                manager.StopSession("Game closed");
                Assert(!manager.AutomaticActivationBlocked, "Game shutdown did not clear the recovery gate.");
            }
            finally { manager.Dispose(); }
        }
        Assert(BridgeSession.ReadSessionStatus("invalid") == null, "Invalid status token was accepted.");
    }

    private static void TestExternalRecoveryOwnership()
    {
        string error;
        var executable = Assembly.GetExecutingAssembly().Location;
        var discovery = "Local\\ASB.ExternalRecoveryTest." + Guid.NewGuid().ToString("N");
        using (var session = BridgeSession.TryStart(executable, "--fake-session --disconnect", TimeSpan.FromSeconds(3), null, null, out error, "Alpha", "standard", discovery))
        {
            Assert(session != null, "Fake external session did not start: " + error);
            var info = BridgeSession.ReadActiveSession(discovery);
            info.Owner = "Playnite";
            using (var mapping = System.IO.MemoryMappedFiles.MemoryMappedFile.OpenExisting(discovery))
            using (var view = mapping.CreateViewAccessor())
            {
                var bytes = Encoding.UTF8.GetBytes(new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(info));
                view.Write(0, 0); view.WriteArray(4, bytes, 0, bytes.Length); view.Write(0, bytes.Length);
            }
            var manager = new EngineSessionManager(() => executable, discovery, () => false);
            try
            {
                WaitUntil(() => manager.Recovery.Pending, TimeSpan.FromSeconds(3), "External interruption was not observed.");
                Assert(manager.Recovery.Owner == "Playnite" && manager.Recovery.Game == "Alpha", "External recovery lost its owner/game.");
                Assert(!manager.ResumeSession(new TraySettings(), out error) && !manager.IsSessionActive, "Tray took over a Playnite session.");
                Assert(manager.AutomaticActivationBlocked, "Automatic Tray activation took over an interrupted external session.");
            }
            finally { manager.Dispose(); }
        }
    }

    private static void TestControllerLostStatusMapping()
    {
        var lost = new BridgeSession.SessionInfo { Phase = SessionPhase.Ready, Stages = 31 };
        var steady = new BridgeSession.SessionInfo { Phase = SessionPhase.Ready, Stages = 15 };
        Assert(lost.ControllerLost && !steady.ControllerLost && !new BridgeSession.SessionInfo().ControllerLost,
            "The physical-lost progress bit was not exposed as ControllerLost.");
        var serializer = new System.Web.Script.Serialization.JavaScriptSerializer();
        var json = serializer.Serialize(lost);
        Assert(!json.Contains("ControllerLost") && serializer.Deserialize<BridgeSession.SessionInfo>(json).ControllerLost,
            "ControllerLost leaked into the discovery JSON or the stages no longer round-trip.");
        Assert(EngineSessionManager.SessionStatusKey("Ready", true, false) == "Loc_SessionControllerLost",
            "A ready session with a lost controller did not map to the waiting status.");
        Assert(EngineSessionManager.SessionStatusKey("Ready", false, false) == "Loc_SessionReady",
            "A ready session with its controller did not return to the normal status.");
        Assert(EngineSessionManager.SessionStatusKey("Stopping", true, false) == "Loc_SessionStopping" &&
               EngineSessionManager.SessionStatusKey("Failed", true, false) == "Loc_SessionFailed",
            "A stale lost bit overrode a session that is no longer ready.");
        Assert(EngineSessionManager.SessionStatusKey("Ready", true, true) == "Loc_SessionInterrupted",
            "A pending recovery was hidden by the waiting status.");
        Assert(EngineSessionManager.IsWaitingForController("Ready", true) && !EngineSessionManager.IsWaitingForController("Starting", true) &&
               !EngineSessionManager.IsWaitingForController("Ready", false),
            "The waiting-for-controller predicate is wrong.");

        var recovery = new SessionRecoveryState();
        Assert(recovery.Offer("Alpha", "standard", 2, 1, 31), "The lost bit changed which interruptions offer recovery.");
        Assert(recovery.Begin(), "Recovery could not begin.");
        recovery.Observe(16);
        Assert(recovery.Stages == 0, "Recovery observed the physical-lost bit as a verification stage.");
        recovery.Observe(31);
        Assert(recovery.Stages == 15, "Recovery stages no longer mask the physical-lost bit.");
        recovery.Clear();
        Assert(!recovery.Offer("Alpha", "standard", 2, 1, 23), "The lost bit stood in for the runtime-ready stage.");
    }

    private static void TestControllerLostLocalization()
    {
        var root = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", ".."));
        var directory = Path.Combine(root, "ApexSenseBridgeTray", "Resources", "Languages");
        Assert(Directory.Exists(directory), "The language resources were not found.");
        var serializer = new System.Web.Script.Serialization.JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        var english = serializer.Deserialize<Dictionary<string, object>>(File.ReadAllText(Path.Combine(directory, "en.json"), Encoding.UTF8));
        var languages = new[] { "en", "es", "fr", "ja", "ko", "pt", "ru", "vi", "zh" };
        foreach (var language in languages)
        {
            var path = Path.Combine(directory, language + ".json");
            Assert(File.Exists(path), language + ".json is missing.");
            var entries = serializer.Deserialize<Dictionary<string, object>>(File.ReadAllText(path, Encoding.UTF8));
            Assert(entries.Count == english.Count && english.Keys.All(entries.ContainsKey),
                language + ".json does not define exactly the English key set.");
            foreach (var key in new[] { "Loc_SessionControllerLost", "Loc_SessionControllerLostHint" })
            {
                var text = entries[key] as string;
                Assert(!string.IsNullOrWhiteSpace(text), language + " has an empty " + key + ".");
                Assert(language == "en" || text != (string)english[key], language + " reuses the English text for " + key + ".");
            }
        }
    }

    private static void TestControllerLostIsNotAFailure()
    {
        var executable = Assembly.GetExecutingAssembly().Location;
        var discovery = "Local\\ASB.ControllerLostTest." + Guid.NewGuid().ToString("N");
        var signalName = "Local\\ASB.ControllerLostSignal." + Guid.NewGuid().ToString("N");
        using (var signal = new EventWaitHandle(false, EventResetMode.ManualReset, signalName))
        {
            Environment.SetEnvironmentVariable("ASB_TEST_LOSS_EVENT", signalName);
            var manager = new EngineSessionManager(() => executable, discovery, () => false);
            try
            {
                int changes = 0, stops = 0, errors = 0;
                manager.StateChanged += () => Interlocked.Increment(ref changes);
                manager.SessionStopped += reason => Interlocked.Increment(ref stops);
                manager.SessionError += error => Interlocked.Increment(ref errors);
                string startError;
                Assert(manager.StartSession("Alpha", "standard", new TraySettings(), out startError), "Fake bridge session did not start: " + startError);
                Thread.Sleep(1200);
                Assert(manager.IsSessionActive && !manager.ControllerLost &&
                       EngineSessionManager.SessionStatusKey(manager.StateName, manager.ControllerLost, false) == "Loc_SessionReady",
                    "A healthy Tray-owned session was reported as waiting for its controller.");
                int baseline = Volatile.Read(ref changes);

                signal.Set();
                WaitUntil(() => manager.ControllerLost, TimeSpan.FromSeconds(3), "The Tray-owned session never reported the lost controller.");
                Thread.Sleep(1200);
                Assert(manager.IsSessionActive && manager.IsSessionHealthy && manager.StateName == "Ready",
                    "Losing the controller ended or degraded the still-running session.");
                Assert(EngineSessionManager.SessionStatusKey(manager.StateName, manager.ControllerLost, manager.Recovery.Pending && !manager.Recovery.Resuming) == "Loc_SessionControllerLost",
                    "The dashboard status for a lost controller is not the waiting status.");
                int unexpectedCode;
                string unexpectedReason;
                Assert(!manager.Recovery.Pending && !manager.AutomaticActivationBlocked && !manager.TryTakeUnexpectedExit(out unexpectedCode, out unexpectedReason),
                    "A lost controller was handled as a failure or offered recovery.");
                Assert(stops == 0 && errors == 0, "A lost controller raised a stop or error notification.");
                Assert(Volatile.Read(ref changes) == baseline + 1, "StateChanged did not fire exactly once when the flag was set.");

                signal.Reset();
                WaitUntil(() => !manager.ControllerLost, TimeSpan.FromSeconds(3), "The Tray-owned session never recovered from the lost controller.");
                Thread.Sleep(1200);
                Assert(EngineSessionManager.SessionStatusKey(manager.StateName, manager.ControllerLost, false) == "Loc_SessionReady" &&
                       manager.IsSessionActive && !manager.Recovery.Pending,
                    "The dashboard status did not return to normal when the controller came back.");
                Assert(Volatile.Read(ref changes) == baseline + 2, "StateChanged did not fire exactly once when the flag cleared.");
                Assert(stops == 0 && errors == 0, "Recovering the controller raised a stop or error notification.");

                signal.Set();
                WaitUntil(() => manager.ControllerLost, TimeSpan.FromSeconds(3), "A second loss was not reported.");
                manager.StopSession("Controller loss test stopped");
                Assert(!manager.ControllerLost && !manager.IsSessionActive, "Stopping a waiting session left the flag set.");
            }
            finally
            {
                manager.Dispose();
                Environment.SetEnvironmentVariable("ASB_TEST_LOSS_EVENT", null);
            }
        }
    }

    private static void TestControllerLostOnExternalSession()
    {
        string error;
        var executable = Assembly.GetExecutingAssembly().Location;
        var discovery = "Local\\ASB.ExternalControllerLostTest." + Guid.NewGuid().ToString("N");
        var signalName = "Local\\ASB.ExternalControllerLostSignal." + Guid.NewGuid().ToString("N");
        using (var signal = new EventWaitHandle(false, EventResetMode.ManualReset, signalName))
        {
            Environment.SetEnvironmentVariable("ASB_TEST_LOSS_EVENT", signalName);
            try
            {
                using (var session = BridgeSession.TryStart(executable, "--fake-session", TimeSpan.FromSeconds(3), null, null, out error, "Alpha", "standard", discovery))
                {
                    Assert(session != null, "Fake external session did not start: " + error);
                    var info = BridgeSession.ReadActiveSession(discovery);
                    info.Owner = "Playnite";
                    using (var mapping = System.IO.MemoryMappedFiles.MemoryMappedFile.OpenExisting(discovery))
                    using (var view = mapping.CreateViewAccessor())
                    {
                        var bytes = Encoding.UTF8.GetBytes(new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(info));
                        view.Write(0, 0); view.WriteArray(4, bytes, 0, bytes.Length); view.Write(0, bytes.Length);
                    }
                    var manager = new EngineSessionManager(() => executable, discovery, () => false);
                    try
                    {
                        int changes = 0, stops = 0, errors = 0;
                        manager.StateChanged += () => Interlocked.Increment(ref changes);
                        manager.SessionStopped += reason => Interlocked.Increment(ref stops);
                        manager.SessionError += err => Interlocked.Increment(ref errors);
                        Thread.Sleep(1200);
                        Assert(!manager.ControllerLost && BridgeSession.ReadActiveSession(discovery).ControllerLost == false,
                            "A healthy external session was reported as waiting for its controller.");
                        int baseline = Volatile.Read(ref changes);

                        signal.Set();
                        WaitUntil(() => manager.ControllerLost, TimeSpan.FromSeconds(3), "The external session never reported the lost controller.");
                        var read = BridgeSession.ReadActiveSession(discovery);
                        Assert(read != null && read.Phase == SessionPhase.Ready && read.ControllerLost && read.Interruption == 0,
                            "The external lost-controller state was not read from the shared progress block.");
                        Thread.Sleep(1200);
                        Assert(!manager.Recovery.Pending && !manager.AutomaticActivationBlocked && !manager.IsSessionActive && stops == 0 && errors == 0,
                            "A lost controller on an external session was handled as a failure or offered recovery.");
                        Assert(Volatile.Read(ref changes) == baseline + 1, "StateChanged did not fire exactly once for the external flag.");

                        signal.Reset();
                        WaitUntil(() => !manager.ControllerLost, TimeSpan.FromSeconds(3), "The external session never recovered from the lost controller.");
                        Thread.Sleep(1200);
                        Assert(Volatile.Read(ref changes) == baseline + 2 && !manager.Recovery.Pending && stops == 0 && errors == 0,
                            "The external flag clearing was not reported exactly once or raised a failure.");

                        signal.Set();
                        WaitUntil(() => manager.ControllerLost, TimeSpan.FromSeconds(3), "A second external loss was not reported.");
                        Assert(session.StopAndWait(TimeSpan.FromSeconds(3)), "The fake external session did not stop.");
                        WaitUntil(() => !manager.ControllerLost, TimeSpan.FromSeconds(3), "A finished external session kept the waiting flag.");
                        Assert(!manager.Recovery.Pending && stops == 0, "A cleanly stopped external session offered recovery.");
                    }
                    finally { manager.Dispose(); }
                }
            }
            finally { Environment.SetEnvironmentVariable("ASB_TEST_LOSS_EVENT", null); }
        }
    }

    private static void TestModelChangeRestart()
    {
        var executable = Assembly.GetExecutingAssembly().Location;
        var discovery = "Local\\ASB.ModelChangeTest." + Guid.NewGuid().ToString("N");
        const string reason =
            "Physical APEX model changed from Apex 6 Pro (k6, DeviceType 150, features 0xF) to " +
            "Apex 5 (k5, DeviceType 100); ending the stale session so a bridge can restart with the new controller.";
        Environment.SetEnvironmentVariable("ASB_TEST_FAKE_MODEL_CHANGE", reason);
        var manager = new EngineSessionManager(() => executable, discovery, () => false);
        try
        {
            int stops = 0, errors = 0;
            string stoppedReason = null;
            manager.SessionStopped += value =>
            {
                stoppedReason = value;
                Interlocked.Increment(ref stops);
            };
            manager.SessionError += value => Interlocked.Increment(ref errors);
            string error;
            var settings = new TraySettings { ForcedProfile = "standard" };
            Assert(manager.StartSession("Manual bridge", "standard", settings, out error),
                "The fake model-change session did not start: " + error);
            WaitUntil(() => !manager.IsSessionActive && Volatile.Read(ref stops) == 1,
                TimeSpan.FromSeconds(5), "The model-change stop was not observed.");
            Assert(stoppedReason == reason && manager.LastReason == reason,
                "The model-change stop did not publish the engine's reason: " + (stoppedReason ?? "<null>"));
            Assert(manager.StateName == "Stopped" && errors == 0,
                "A clean model-change stop was reported as a failure.");
            Assert(!manager.Recovery.Pending && !manager.AutomaticActivationBlocked &&
                   !manager.Recovery.Resuming,
                "A model-change stop offered crash recovery or blocked automatic activation.");
            Assert(EngineSessionManager.IsModelChangeInterruption(BridgeSession.ModelChangedInterruption) &&
                   !EngineSessionManager.IsModelChangeInterruption(1) &&
                   !EngineSessionManager.IsModelChangeInterruption(4) &&
                   BridgeSession.ModelChangedInterruption == 5,
                "The model-change interruption contract changed.");
            Assert(manager.ConsumeModelChangeRestart(),
                "The model-change stop did not request a forced-manual restart.");
            Assert(!manager.ConsumeModelChangeRestart(),
                "The model-change restart request was not one-shot.");
        }
        finally
        {
            Environment.SetEnvironmentVariable("ASB_TEST_FAKE_MODEL_CHANGE", null);
            manager.Dispose();
        }

        var root = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", ".."));
        var window = File.ReadAllText(Path.Combine(root, "ApexSenseBridgeTray", "GameListWindow.xaml.cs"), Encoding.UTF8);
        var managerSource = File.ReadAllText(Path.Combine(root, "ApexSenseBridgeTray", "Services", "EngineSessionManager.cs"), Encoding.UTF8);
        Assert(window.Contains("TryRestartForcedManualSessionAfterModelChangeAsync") &&
               window.Contains("sessionManager.ConsumeModelChangeRestart()") &&
               window.Contains("sessionManager.SessionStopped += OnSessionStopped") &&
               window.Contains("TryStartForcedManualSessionWhenReadyAsync") &&
               managerSource.Contains("ModelChangedInterruption") &&
               managerSource.Contains("ConsumeModelChangeRestart"),
            "The Tray does not re-arm the forced-manual start after a model-change stop.");
    }

    private static void TestRecoveryCancelledDuringStartup()
    {
        var executable = Assembly.GetExecutingAssembly().Location;
        var discovery = "Local\\ASB.CancelRecoveryTest." + Guid.NewGuid().ToString("N");
        var manager = new EngineSessionManager(() => executable, discovery, () => false);
        try
        {
            var state = (SessionRecoveryState)typeof(EngineSessionManager).GetField("recovery", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(manager);
            state.Offer("Alpha", "standard", 2, 1, 15);
            string error = null;
            var resume = System.Threading.Tasks.Task.Run(() => manager.ResumeSession(new TraySettings(), out error));
            WaitUntil(() => manager.StateName == "Starting", TimeSpan.FromSeconds(2), "Recovery never entered startup.");
            manager.StopSession("Game exited during recovery");
            Assert(resume.Wait(TimeSpan.FromSeconds(4)) && !resume.Result, "Recovery ignored cancellation during startup.");
            Assert(!manager.IsSessionActive && !manager.Recovery.Pending && !manager.AutomaticActivationBlocked, "Cancelled recovery left an active engine or a stale gate.");
        }
        finally { manager.Dispose(); }
    }

    private static void TestRecoveryGameLifetimeTracking()
    {
        var catalog = CreateGameList("{\"games\":[{\"title\":\"Alpha Game\",\"normalized\":\"alphagame\",\"profile\":\"standard\",\"adaptiveTriggers\":true}]}");
        var settings = new TraySettings();
        settings.SetGameExecutable("alphagame", @"C:\Fake\Alpha.exe");
        int launchAttempts = 0;
        var manager = new EngineSessionManager(() => { launchAttempts++; return null; }, "Local\\ASB.LifetimeTest." + Guid.NewGuid().ToString("N"), () => false);
        using (var monitor = new ProcessMonitorService(catalog, manager, null, settings, false))
        {
            try
            {
                var flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var recovery = (SessionRecoveryState)typeof(EngineSessionManager).GetField("recovery", flags).GetValue(manager);
                recovery.Offer("Alpha Game", "standard", 0, 1, 15, "Playnite");
                var check = typeof(ProcessMonitorService).GetMethod("CheckCandidateProcess", flags);
                check.Invoke(monitor, new object[] { 1001u, "Alpha.exe", @"C:\Fake\Alpha.exe", 0L, null, "test", false });
                var tracker = (GameProcessSessionTracker)typeof(ProcessMonitorService).GetField("processSession", flags).GetValue(monitor);
                Assert(tracker.Contains(1001) && launchAttempts == 0, "Interrupted external game was not tracked without taking ownership.");
                tracker.Remove(1001, DateTime.UtcNow, TimeSpan.FromSeconds(2));
                check.Invoke(monitor, new object[] { 1002u, "Alpha.exe", @"C:\Fake\Alpha.exe", 0L, null, "test", false });
                Assert(tracker.Contains(1002) && !tracker.IsAwaitingReplacement && launchAttempts == 0, "PID handoff during recovery restarted or lost the session.");
                manager.DismissRecovery();
                tracker.Remove(1002, DateTime.UtcNow.AddSeconds(-3), TimeSpan.FromSeconds(2));
                bool stopped = (bool)typeof(ProcessMonitorService).GetMethod("TryStopExpiredSession", flags).Invoke(monitor, null);
                Assert(stopped && !manager.AutomaticActivationBlocked && !manager.Recovery.Pending && launchAttempts == 0, "Closing the interrupted game failed to clear recovery without launching an engine.");
            }
            finally { manager.Dispose(); }
        }
    }

    private static void TestStartRetryPolicy()
    {
        var t0 = new DateTime(2026, 10, 19, 12, 0, 0, DateTimeKind.Utc);
        var policy = new StartRetryPolicy();
        Assert(policy.RecordFailure("alpha", 11, "Isolation failed", t0, 100) == StartRetryPolicy.RetryDelay && !policy.IsPaused("alpha"),
            "A first failure did not keep the normal retry delay.");
        Assert(policy.RecordFailure("alpha", 11, "Isolation failed", t0.AddSeconds(12), 101) == null &&
               policy.IsPaused("alpha") && policy.HasPausedGame,
            "Two identical failures of one game in two different processes did not stop automatic retries.");
        Assert(!policy.IsPaused("beta") && policy.RecordFailure("beta", 11, "Isolation failed", t0, 200) == StartRetryPolicy.RetryDelay,
            "A pause leaked to another game.");

        Assert(policy.RecordFailure("gamma", 11, "Isolation failed", t0, 300) == StartRetryPolicy.RetryDelay &&
               policy.RecordFailure("gamma", 11, "Isolation failed", t0.Add(StartRetryPolicy.IdenticalFailureWindow).AddSeconds(1), 301) ==
                   StartRetryPolicy.RetryDelay && !policy.IsPaused("gamma"),
            "Identical failures far apart counted as a restart loop.");

        Assert(policy.RecordFailure("delta", 11, "A", t0, 400) == StartRetryPolicy.RetryDelay &&
               policy.RecordFailure("delta", 11, "B", t0, 400) == StartRetryPolicy.RetryDelay &&
               policy.RecordFailure("delta", 12, "B", t0, 400) == StartRetryPolicy.RetryDelay && !policy.IsPaused("delta"),
            "Failures with a different message or exit code counted as identical.");
        Assert(policy.RecordFailure("delta", 12, "B", t0, 400) == null, "The latest identical failure pair did not pause.");

        Assert(policy.RecordFailure("eps", 3, "APEX identity check failed: asleep", t0, 500) == StartRetryPolicy.IdentityRetryDelay,
            "An identity check failure was not retried quickly.");
        Assert(policy.RecordFailure("eps", 3, "APEX identity check failed: busy", t0, 501) == StartRetryPolicy.RetryDelay,
            "An identity check failure got more than one quick retry.");
        Assert(policy.RecordFailure("eps", 3, "APEX identity check failed: busy", t0, 502) == StartRetryPolicy.RetryDelay && !policy.IsPaused("eps"),
            "Repeated identity check failures paused automatic starts.");
        Assert(policy.RecordFailure("zeta", 3, "APEX identity check failed: asleep", t0, 600) == StartRetryPolicy.IdentityRetryDelay,
            "An identity check failure was not retried quickly.");
        for (int i = 0; i < 10; i++)
            Assert(policy.RecordFailure("zeta", 3, "APEX identity check failed: asleep", t0, (uint)(601 + i)) == StartRetryPolicy.RetryDelay &&
                   !policy.IsPaused("zeta"),
                "Identical identity check failures paused automatic starts or repeated the quick retry.");
        Assert(policy.RecordFailure("zeta", 11, "Isolation failed", t0, 620) == StartRetryPolicy.RetryDelay &&
               policy.RecordFailure("zeta", 11, "Isolation failed", t0, 621) == null && policy.IsPaused("zeta"),
            "Other failures after an identity check failure did not pause.");
        Assert(policy.RecordFailure("zeta", 3, "APEX identity check failed: asleep", t0, 622) == StartRetryPolicy.RetryDelay && !policy.IsPaused("zeta"),
            "An identity check failure kept a previous pause.");
        Assert(StartRetryPolicy.IdentityRetryDelay == TimeSpan.FromSeconds(2), "The quick identity retry is not about 2 s.");

        DateTime retryAt;
        policy.RecordFailure("eta", 11, "A", t0, 700);
        Assert(policy.IsDeferred("eta", t0.AddSeconds(5), out retryAt) && retryAt == t0.Add(StartRetryPolicy.RetryDelay) &&
               !policy.IsDeferred("eta", t0.Add(StartRetryPolicy.RetryDelay), out retryAt),
            "Another process of a failed game was not held until the retry time.");
        Assert(policy.IsDeferred("alpha", t0.AddHours(1), out retryAt) && retryAt == DateTime.MaxValue,
            "A paused game was not held until Retry.");

        policy.Reset();
        Assert(!policy.HasPausedGame && !policy.HasEntries &&
               policy.RecordFailure("eps", 3, "APEX identity check failed: busy", t0, 500) == StartRetryPolicy.IdentityRetryDelay,
            "A manual retry did not clear the pause and quick-retry state.");

        Assert(!policy.ObserveController("unavailable", false) && !policy.ObserveController("apex5", false),
            "The first controller report counted as a change.");
        Assert(!policy.ObserveController("unavailable", true) && !policy.ObserveController("ambiguous", false) &&
               !policy.ObserveController("apex5", false),
            "A bridge start or an ambiguous scan counted as a controller change.");
        Assert(!policy.ObserveController("unavailable", false) && policy.ObserveController("apex5", false),
            "A controller that went unavailable and came back was not treated as a change.");
        Assert(policy.ObserveController("apex6", false) && policy.ObserveController("disconnected", false) &&
               !policy.ObserveController("disconnected", false),
            "A controller swap or disconnection was not detected.");

        var retained = new StartRetryPolicy();
        retained.RecordFailure("alpha", 11, "Isolation failed", t0, 800);
        retained.RecordFailure("alpha", 11, "Isolation failed", t0, 801);
        retained.Forget(800, t0);
        retained.Forget(801, t0.AddSeconds(1));
        retained.Retain(new HashSet<uint> { 4 }, t0.AddSeconds(29));
        Assert(retained.IsPaused("alpha"), "A launcher-to-game PID handoff released the pause of the game.");
        retained.Observe("alpha", 802);
        retained.Retain(new HashSet<uint> { 4, 802 }, t0.AddMinutes(2));
        Assert(retained.IsPaused("alpha"), "A paused game that is still running was forgotten.");
        retained.Retain(new HashSet<uint> { 4 }, t0.AddMinutes(3));
        retained.Retain(new HashSet<uint> { 4 }, t0.AddMinutes(3).Add(StartRetryPolicy.GameClosedDelay));
        Assert(!retained.IsPaused("alpha") && !retained.HasEntries &&
               retained.RecordFailure("alpha", 11, "Isolation failed", t0.AddMinutes(4), 803) == StartRetryPolicy.RetryDelay,
            "A game closed for longer than the closed delay kept its failure history.");
    }

    private static void TestAutomaticStartPause()
    {
        var catalog = CreateGameList("{\"games\":[{\"title\":\"Alpha Game\",\"normalized\":\"alphagame\",\"profile\":\"standard\",\"adaptiveTriggers\":true}]}");
        var settings = new TraySettings();
        settings.SetGameExecutable("alphagame", @"C:\Fake\Alpha.exe");
        int launchAttempts = 0;
        var manager = new EngineSessionManager(() => { launchAttempts++; return null; }, "Local\\ASB.RetryPauseTest." + Guid.NewGuid().ToString("N"), () => false);
        using (var monitor = new ProcessMonitorService(catalog, manager, null, settings, false))
        {
            try
            {
                var now = DateTime.UtcNow;
                monitor.retryClock = () => now;
                Action advance = () => now = now.Add(StartRetryPolicy.RetryDelay).AddSeconds(1);
                var flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var check = typeof(ProcessMonitorService).GetMethod("CheckCandidateProcess", flags);
                var cooldowns = (Dictionary<uint, DateTime>)typeof(ProcessMonitorService).GetField("retryCooldowns", flags).GetValue(monitor);
                var paused = new List<string>();
                var reasons = new List<string>();
                monitor.AutomaticStartPaused += (title, reason) => { paused.Add(title); reasons.Add(reason); };
                Action<uint> attempt = pid => check.Invoke(monitor, new object[] { pid, "Alpha.exe", @"C:\Fake\Alpha.exe", 0L, null, "test", false });

                attempt(3001);
                Assert(launchAttempts == 1 && paused.Count == 0 && !monitor.HasPausedAutomaticStart, "A first start failure paused automatic starts.");
                Assert(cooldowns[3001] > now.AddSeconds(8), "A generic start failure lost the normal retry delay.");
                attempt(3001);
                Assert(launchAttempts == 1, "A failed start was retried during its cooldown.");
                attempt(3002);
                Assert(launchAttempts == 1 && cooldowns[3002] <= now.Add(StartRetryPolicy.RetryDelay),
                    "Another process of the same game bypassed the retry delay.");
                advance();
                attempt(3001);
                Assert(launchAttempts == 2 && paused.Count == 1 && paused[0] == "Alpha Game" && monitor.HasPausedAutomaticStart,
                    "Two identical start failures did not pause automatic starts with a notification.");
                Assert(!string.IsNullOrWhiteSpace(reasons[0]) && reasons[0] == manager.LastReason,
                    "The pause notification did not carry the engine error text.");
                attempt(3001);
                Assert(launchAttempts == 2 && paused.Count == 1 && cooldowns[3001] == DateTime.MaxValue,
                    "A paused game process was retried automatically.");
                attempt(3002);
                Assert(launchAttempts == 2 && paused.Count == 1 && cooldowns[3002] == DateTime.MaxValue,
                    "A new process of a paused game restarted the bridge.");

                monitor.RetryPausedStarts();
                Assert(!monitor.HasPausedAutomaticStart && !cooldowns.ContainsKey(3001), "A manual retry did not resume automatic starts.");
                attempt(3001);
                Assert(launchAttempts == 3 && !monitor.HasPausedAutomaticStart, "A manual retry kept the previous failure count.");
                advance();
                attempt(3001);
                Assert(launchAttempts == 4 && paused.Count == 2 && monitor.HasPausedAutomaticStart, "Automatic starts did not pause again.");

                monitor.ReportControllerStatus("apex5");
                Assert(monitor.HasPausedAutomaticStart, "The first controller report resumed automatic starts.");
                monitor.ReportControllerStatus("apex6");
                Assert(!monitor.HasPausedAutomaticStart && !cooldowns.ContainsKey(3001), "A controller change did not resume automatic starts.");

                attempt(3001);
                advance();
                attempt(3001);
                Assert(launchAttempts == 6 && monitor.HasPausedAutomaticStart, "The pause was not re-armed after a controller change.");
                monitor.ReportControllerStatus("unavailable");
                Assert(monitor.HasPausedAutomaticStart, "An unavailable controller alone resumed automatic starts.");
                monitor.ReportControllerStatus("apex6");
                Assert(!monitor.HasPausedAutomaticStart, "A controller that came back after being unavailable did not resume automatic starts.");

                attempt(3001);
                advance();
                attempt(3001);
                Assert(launchAttempts == 8 && monitor.HasPausedAutomaticStart, "The pause was not re-armed after a reconnection.");
                var isStarting = typeof(EngineSessionManager).GetField("isStarting", flags);
                isStarting.SetValue(manager, true);
                try
                {
                    monitor.ReportControllerStatus("unavailable");
                    monitor.ReportControllerStatus("apex6");
                    Assert(monitor.HasPausedAutomaticStart, "A bridge start counted as a controller change.");
                    monitor.RetryPausedStarts();
                    for (int i = 0; i < 3; i++)
                    {
                        advance();
                        attempt(3009);
                    }
                    Assert(launchAttempts == 8 && !monitor.HasPausedAutomaticStart && cooldowns[3009] < DateTime.MaxValue,
                        "Refusals while the Tray session was starting paused automatic starts.");
                }
                finally { isStarting.SetValue(manager, false); }

                lock (cooldowns) cooldowns.Clear();
                attempt(3001);
                advance();
                attempt(3001);
                Assert(launchAttempts == 10 && monitor.HasPausedAutomaticStart, "The pause was not re-armed after a busy session.");
                typeof(ProcessMonitorService).GetMethod("ForgetStartFailures", flags).Invoke(monitor, new object[] { 3001u });
                Assert(monitor.HasPausedAutomaticStart && !cooldowns.ContainsKey(3001),
                    "The exit of one game process released the pause of the whole game.");

                var prune = typeof(ProcessMonitorService).GetMethod("PruneStartRetries", flags, null, new[] { typeof(ICollection<uint>) }, null);
                prune.Invoke(monitor, new object[] { new HashSet<uint> { 4 } });
                now = now.Add(StartRetryPolicy.GameClosedDelay);
                prune.Invoke(monitor, new object[] { new HashSet<uint> { 4 } });
                Assert(!monitor.HasPausedAutomaticStart && !cooldowns.ContainsKey(3002) && !cooldowns.ContainsKey(3009),
                    "A closed game kept its pause or the cooldown of exited processes.");
                attempt(3005);
                Assert(launchAttempts == 11 && !monitor.HasPausedAutomaticStart, "A restarted game stayed paused.");
            }
            finally { manager.Dispose(); }
        }

        var external = new EngineSessionManager(() => null, "Local\\ASB.RetryExternalTest." + Guid.NewGuid().ToString("N"), () => true);
        using (var monitor = new ProcessMonitorService(catalog, external, null, settings, false))
        {
            try
            {
                var flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var check = typeof(ProcessMonitorService).GetMethod("CheckCandidateProcess", flags);
                var cooldowns = (Dictionary<uint, DateTime>)typeof(ProcessMonitorService).GetField("retryCooldowns", flags).GetValue(monitor);
                for (int i = 0; i < 3; i++)
                {
                    lock (cooldowns) cooldowns.Remove(5001);
                    check.Invoke(monitor, new object[] { 5001u, "Alpha.exe", @"C:\Fake\Alpha.exe", 0L, null, "test", false });
                }
                Assert(!monitor.HasPausedAutomaticStart && cooldowns[5001] < DateTime.MaxValue,
                    "A session owned by Playnite or another app paused automatic starts.");
            }
            finally { external.Dispose(); }
        }
    }

    private static void TestPidChurningFailureLoopPauses()
    {
        var executable = Assembly.GetExecutingAssembly().Location;
        var catalog = CreateGameList("{\"games\":[{\"title\":\"Silent Game\",\"normalized\":\"silentgame\",\"profile\":\"standard\",\"adaptiveTriggers\":true}]}");
        var settings = new TraySettings();
        settings.SetGameExecutable("silentgame", @"C:\Fake\Silent\Silent.exe");
        int launchAttempts = 0;
        const string readiness = "Virtual DualSense HID readiness verification failed after 2 attempts: The newly-created virtual DualSense firmware interface was not found.";
        var manager = new EngineSessionManager(() => { launchAttempts++; return executable; }, "Local\\ASB.ChurnTest." + Guid.NewGuid().ToString("N"), () => false);
        Environment.SetEnvironmentVariable("ASB_TEST_FAKE_FAILURE", "9|" + readiness);
        try
        {
            using (var monitor = new ProcessMonitorService(catalog, manager, null, settings, false))
            {
                var now = DateTime.UtcNow;
                monitor.retryClock = () => now;
                var flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var check = typeof(ProcessMonitorService).GetMethod("CheckCandidateProcess", flags);
                var forget = typeof(ProcessMonitorService).GetMethod("ForgetStartFailures", flags);
                var paused = new List<string>();
                monitor.AutomaticStartPaused += (title, reason) => paused.Add(title + "|" + reason);
                uint pid = 8100;
                for (int cycle = 0; cycle < 6; cycle++)
                {
                    check.Invoke(monitor, new object[] { pid, "Silent.exe", @"C:\Fake\Silent\Silent.exe", 0L, null, "test", false });
                    forget.Invoke(monitor, new object[] { pid });
                    pid++;
                    now = now.Add(StartRetryPolicy.RetryDelay).AddSeconds(1);
                }
                Assert(launchAttempts == 2, "A failure loop with a new game PID each time kept restarting the engine (" + launchAttempts + " starts).");
                Assert(paused.Count == 1 && paused[0] == "Silent Game|" + readiness && monitor.HasPausedAutomaticStart,
                    "The PID-churning failure loop did not pause once with the readiness error text.");
                Assert(manager.StateName == "Failed" && manager.LastReason == readiness && !manager.IsSessionActive && !manager.IsBusy,
                    "The failed start did not leave an idle, failed state with its reason.");
                monitor.RetryPausedStarts();
                check.Invoke(monitor, new object[] { pid, "Silent.exe", @"C:\Fake\Silent\Silent.exe", 0L, null, "test", false });
                Assert(launchAttempts == 3 && !monitor.HasPausedAutomaticStart, "Retry did not allow a new start of the paused game.");
            }
        }
        finally
        {
            Environment.SetEnvironmentVariable("ASB_TEST_FAKE_FAILURE", null);
            manager.Dispose();
        }
    }

    private static void TestUnexpectedEngineExitBacksOff()
    {
        var executable = Assembly.GetExecutingAssembly().Location;
        var catalog = CreateGameList("{\"games\":[{\"title\":\"Hell Game\",\"normalized\":\"hellgame\",\"profile\":\"standard\",\"adaptiveTriggers\":true}]}");
        var settings = new TraySettings();
        settings.SetGameExecutable("hellgame", @"C:\Fake\Hell\Hell.exe");
        int launchAttempts = 0;
        var manager = new EngineSessionManager(() => { launchAttempts++; return executable; }, "Local\\ASB.RuntimeExitTest." + Guid.NewGuid().ToString("N"), () => false);
        Environment.SetEnvironmentVariable("ASB_TEST_FAKE_RUNTIME_FAILURE", "11|Controller input stopped (test).");
        try
        {
            using (var monitor = new ProcessMonitorService(catalog, manager, null, settings, false))
            {
                var now = DateTime.UtcNow;
                monitor.retryClock = () => now;
                var flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var check = typeof(ProcessMonitorService).GetMethod("CheckCandidateProcess", flags);
                var release = typeof(ProcessMonitorService).GetMethod("ReleaseEndedSession", flags);
                var cooldowns = (Dictionary<uint, DateTime>)typeof(ProcessMonitorService).GetField("retryCooldowns", flags).GetValue(monitor);
                var tracker = (GameProcessSessionTracker)typeof(ProcessMonitorService).GetField("processSession", flags).GetValue(monitor);
                var paused = new List<string>();
                monitor.AutomaticStartPaused += (title, reason) => paused.Add(reason);
                Action<uint> attempt = pid => check.Invoke(monitor, new object[] { pid, "Hell.exe", @"C:\Fake\Hell\Hell.exe", 0L, null, "test", false });

                attempt(8201);
                Assert(launchAttempts == 1 && tracker.Contains(8201), "The first session did not start.");
                WaitUntil(() => !manager.IsSessionActive, TimeSpan.FromSeconds(5), "The engine exit was not observed.");
                release.Invoke(monitor, null);
                Assert(!tracker.HasSession && cooldowns[8201] > now.AddSeconds(8) && cooldowns[8201] < DateTime.MaxValue && paused.Count == 0,
                    "An engine that died after Ready was restarted immediately instead of after the retry delay.");
                attempt(8201);
                attempt(8202);
                Assert(launchAttempts == 1, "The game was restarted during the delay after an unexpected engine exit.");

                now = now.Add(StartRetryPolicy.RetryDelay).AddSeconds(1);
                attempt(8202);
                Assert(launchAttempts == 2, "The game was not retried after the delay.");
                WaitUntil(() => !manager.IsSessionActive, TimeSpan.FromSeconds(5), "The second engine exit was not observed.");
                release.Invoke(monitor, null);
                Assert(paused.Count == 1 && paused[0] == "Controller input stopped (test)." && monitor.HasPausedAutomaticStart,
                    "Two identical engine exits after Ready did not pause automatic starts.");
                now = now.AddMinutes(1);
                attempt(8203);
                Assert(launchAttempts == 2, "A paused activation loop restarted the engine.");

                manager.StopSession("Test stop");
                int ignoredCode;
                string ignoredReason;
                Assert(!manager.TryTakeUnexpectedExit(out ignoredCode, out ignoredReason),
                    "A stop requested by the Tray counted as an unexpected engine exit.");
            }
        }
        finally
        {
            Environment.SetEnvironmentVariable("ASB_TEST_FAKE_RUNTIME_FAILURE", null);
            manager.Dispose();
        }
    }

    private static void TestLauncherHandoffGraceAndInstallFolder()
    {
        var game = new SupportedGame { Title = "Alpha Game", Normalized = "alphagame" };
        var t0 = new DateTime(2026, 10, 19, 12, 0, 0, DateTimeKind.Utc);
        var tracker = new GameProcessSessionTracker();
        tracker.Start(game, 100, @"D:\Games\Alpha Game\Alpha.exe", t0);
        Assert(tracker.Remove(100, t0.AddSeconds(5)) && tracker.IsAwaitingReplacement,
            "The launcher exit did not start the replacement grace period.");
        Assert(!tracker.ShouldStop(t0.AddSeconds(5).Add(GameProcessSessionTracker.LaunchExitGracePeriod).AddMilliseconds(-1)) &&
               GameProcessSessionTracker.LaunchExitGracePeriod >= TimeSpan.FromSeconds(10),
            "A launcher-to-game handoff during startup was cut after the short exit grace period.");
        Assert(tracker.ShouldStop(t0.AddSeconds(5).Add(GameProcessSessionTracker.LaunchExitGracePeriod)),
            "The startup grace period never expired.");
        tracker.Start(game, 101, @"D:\Games\Alpha Game\Alpha.exe", t0);
        var late = t0.Add(GameProcessSessionTracker.LaunchPhase).AddMinutes(10);
        Assert(tracker.Remove(101, late) && tracker.ShouldStop(late.Add(GameProcessSessionTracker.ExitGracePeriod)),
            "Closing a game after a long session kept the bridge for the startup grace period.");

        Assert(GameProcessSessionTracker.GetInstallFolder(@"D:\Games\Alpha Game\Alpha.exe") == @"D:\Games\Alpha Game\" &&
               GameProcessSessionTracker.GetInstallFolder(@"D:\Games\Alpha.exe") == null &&
               GameProcessSessionTracker.GetInstallFolder(@"C:\Alpha.exe") == null &&
               GameProcessSessionTracker.GetInstallFolder("Alpha.exe") == null,
            "A shallow or relative folder was accepted as a game install folder.");
        tracker.Start(game, 102, @"D:\Games\Alpha Game\Alpha.exe", t0);
        Assert(tracker.IsInInstallFolder(@"D:\Games\Alpha Game\Alpha\Binaries\Win64\Alpha-Win64-Shipping.exe") &&
               !tracker.IsInInstallFolder(@"D:\Games\Alpha Game 2\Other.exe") &&
               !tracker.IsInInstallFolder(@"D:\Games\Other\Other.exe"),
            "The install-folder match accepted another game or missed the shipping executable.");

        var executable = Assembly.GetExecutingAssembly().Location;
        var catalog = CreateGameList("{\"games\":[{\"title\":\"Alpha Game\",\"normalized\":\"alphagame\",\"profile\":\"standard\",\"adaptiveTriggers\":true}]}");
        var settings = new TraySettings();
        settings.SetGameExecutable("alphagame", @"C:\Fake\Alpha Game\Alpha.exe");
        int launchAttempts = 0;
        var manager = new EngineSessionManager(() => { launchAttempts++; return executable; }, "Local\\ASB.HandoffTest." + Guid.NewGuid().ToString("N"), () => false);
        try
        {
            using (var monitor = new ProcessMonitorService(catalog, manager, null, settings, false))
            {
                var flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var check = typeof(ProcessMonitorService).GetMethod("CheckCandidateProcess", flags);
                var stopped = typeof(ProcessMonitorService).GetMethod("HandleProcessStopped", flags);
                var expire = typeof(ProcessMonitorService).GetMethod("TryStopExpiredSession", flags);
                var session = (GameProcessSessionTracker)typeof(ProcessMonitorService).GetField("processSession", flags).GetValue(monitor);
                check.Invoke(monitor, new object[] { 8301u, "Alpha.exe", @"C:\Fake\Alpha Game\Alpha.exe", 0L, null, "test", false });
                Assert(manager.IsSessionActive && session.Contains(8301), "The launcher did not start the session.");
                check.Invoke(monitor, new object[] { 8302u, "Unreal-Win64-Shipping.exe", @"C:\Fake\Alpha Game\Unreal\Binaries\Win64\Unreal-Win64-Shipping.exe", 0L, null, "test", false });
                check.Invoke(monitor, new object[] { 8303u, "Helper.exe", @"C:\Fake\Other Tool\Helper.exe", 0L, null, "test", false });
                Assert(session.Contains(8302) && !session.Contains(8303) && launchAttempts == 1,
                    "The unmatched shipping executable in the game folder was not attached, or an unrelated process was.");
                stopped.Invoke(monitor, new object[] { 8301u, "test exit" });
                Assert(!session.IsAwaitingReplacement && !(bool)expire.Invoke(monitor, null) && manager.IsSessionActive,
                    "The launcher exit stopped the bridge although the game executable was still running.");
                stopped.Invoke(monitor, new object[] { 8302u, "test exit" });
                Assert(session.IsAwaitingReplacement && !(bool)expire.Invoke(monitor, null) && manager.IsSessionActive,
                    "The bridge stopped before the replacement grace period.");
                check.Invoke(monitor, new object[] { 8304u, "Unreal-Win64-Shipping.exe", @"C:\Fake\Alpha Game\Unreal\Binaries\Win64\Unreal-Win64-Shipping.exe", 0L, null, "test", false });
                Assert(session.Contains(8304) && !session.IsAwaitingReplacement && launchAttempts == 1 && manager.IsSessionActive,
                    "A game process restarted during loading restarted the bridge instead of reattaching.");
                manager.StopSession("Test stop");
            }
        }
        finally { manager.Dispose(); }
    }

    private static void TestForegroundSwitchesNeverRestartSession()
    {
        var executable = Assembly.GetExecutingAssembly().Location;
        var catalog = CreateGameList("{\"games\":[" +
            "{\"title\":\"Alpha Game\",\"normalized\":\"alphagame\",\"profile\":\"standard\",\"adaptiveTriggers\":true}," +
            "{\"title\":\"Beta Game\",\"normalized\":\"betagame\",\"profile\":\"standard\",\"adaptiveTriggers\":true}]}");
        var settings = new TraySettings();
        const string alphaPath = @"C:\Fake\Alpha Game\Alpha.exe";
        settings.SetGameExecutable("alphagame", alphaPath);
        settings.SetGameExecutable("betagame", @"C:\Fake\Beta Game\Beta.exe");
        int launchAttempts = 0;
        var manager = new EngineSessionManager(() => { launchAttempts++; return executable; },
            "Local\\ASB.AltTabTest." + Guid.NewGuid().ToString("N"), () => false);
        try
        {
            using (var monitor = new ProcessMonitorService(catalog, manager, null, settings, false))
            {
                var flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var check = typeof(ProcessMonitorService).GetMethod("CheckCandidateProcess", flags);
                var prune = typeof(ProcessMonitorService).GetMethod("PruneExitedTrackedProcesses", flags);
                var release = typeof(ProcessMonitorService).GetMethod("ReleaseEndedSession", flags);
                var expire = typeof(ProcessMonitorService).GetMethod("TryStopExpiredSession", flags);
                var session = (GameProcessSessionTracker)typeof(ProcessMonitorService).GetField("processSession", flags).GetValue(monitor);
                int detections = 0;
                monitor.GameDetected += (game, path) => detections++;
                var creation = new Dictionary<uint, long> { { 8501, 1000 }, { 8502, 2000 } };
                monitor.livenessSource = (uint id, long expected, out long ticks) =>
                {
                    ticks = 0;
                    if (!creation.TryGetValue(id, out ticks)) return ProcessLivenessState.Exited;
                    return expected > 0 && expected != ticks ? ProcessLivenessState.Replaced : ProcessLivenessState.Alive;
                };

                check.Invoke(monitor, new object[] { 8501u, "Alpha.exe", alphaPath, 0L, null, "poll", false });
                Assert(manager.IsSessionActive && session.Contains(8501) && launchAttempts == 1 && detections == 1,
                    "The game did not start one session.");

                for (int altTab = 0; altTab < 25; altTab++)
                {
                    check.Invoke(monitor, new object[] { 8601u, "Browser.exe", @"C:\Fake\Browser\Browser.exe", 0L, null, "foreground", false });
                    check.Invoke(monitor, new object[] { 8602u, "Beta.exe", @"C:\Fake\Beta Game\Beta.exe", 0L, null, "foreground", false });
                    prune.Invoke(monitor, null);
                    release.Invoke(monitor, null);
                    Assert(!(bool)expire.Invoke(monitor, null), "A foreground switch expired the session.");
                }
                Assert(manager.IsSessionActive && session.Contains(8501) && !session.Contains(8601) && !session.Contains(8602) &&
                       !session.IsAwaitingReplacement && launchAttempts == 1 && detections == 1 &&
                       manager.ActiveGameTitle == "Alpha Game",
                    "Alt+Tab to another application or game restarted, detached or replaced the session.");

                check.Invoke(monitor, new object[] { 8502u, "Alpha.exe", alphaPath, 0L, null, "foreground", false });
                check.Invoke(monitor, new object[] { 8502u, "Alpha.exe", alphaPath, 0L, null, "foreground", false });
                prune.Invoke(monitor, null);
                Assert(session.Contains(8501) && session.Contains(8502) && launchAttempts == 1 && detections == 1,
                    "The game window regaining focus as a second process restarted the session instead of attaching.");

                monitor.livenessSource = ProcessLiveness.Check;
                manager.StopSession("Test stop");
            }
        }
        finally { manager.Dispose(); }
    }

    private const uint MissingProcessId = 0x7FFFFFF0;

    private static Process FindProtectedProcess()
    {
        foreach (var name in new[] { "csrss", "smss", "wininit", "services", "lsass" })
        {
            var candidates = Process.GetProcessesByName(name);
            foreach (var candidate in candidates)
            {
                bool denied;
                try { GC.KeepAlive(candidate.HasExited); denied = false; }
                catch (Exception) { denied = true; }
                if (denied)
                {
                    foreach (var other in candidates) if (!ReferenceEquals(other, candidate)) other.Dispose();
                    return candidate;
                }
                candidate.Dispose();
            }
        }
        return null;
    }

    private static void TestProcessLivenessClassification()
    {
        using (var current = Process.GetCurrentProcess())
        {
            long ticks;
            Assert(ProcessLiveness.Check((uint)current.Id, 0, out ticks) == ProcessLivenessState.Alive &&
                   ticks == current.StartTime.ToUniversalTime().Ticks,
                "The current process was not alive or its creation time differed from Process.StartTime.");
            Assert(ProcessLiveness.Check((uint)current.Id, ticks) == ProcessLivenessState.Alive &&
                   ProcessLiveness.Check((uint)current.Id, ticks + TimeSpan.TicksPerSecond) == ProcessLivenessState.Replaced,
                "A reused PID with another creation time was not reported as a different process.");
        }

        Assert(ProcessLiveness.Check(0, 0) == ProcessLivenessState.Exited &&
               ProcessLiveness.Check(MissingProcessId, 0) == ProcessLivenessState.Exited &&
               !ProcessLiveness.IsRunning(MissingProcessId, 0) &&
               ProcessLiveness.TryGetCreationTimeUtcTicks(MissingProcessId) == 0,
            "A missing PID was not reported as exited.");

        var start = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"), "/c exit 3")
        {
            UseShellExecute = false,
            CreateNoWindow = true
        };
        uint exitedId;
        using (var child = Process.Start(start))
        {
            exitedId = (uint)child.Id;
            Assert(child.WaitForExit(10000), "The short-lived child process did not exit.");
            Assert(ProcessLiveness.Check(exitedId, 0) == ProcessLivenessState.Exited,
                "An exited process whose handle is still open was not reported as exited.");
        }
        var afterClose = ProcessLiveness.Check(exitedId, 0);
        Assert(afterClose == ProcessLivenessState.Exited || afterClose == ProcessLivenessState.Alive,
            "A closed exited process was classified as unknown.");
        if (afterClose == ProcessLivenessState.Alive)
            Console.WriteLine("NOTE: PID {0} was reused immediately after the child exited.", exitedId);

        var protectedProcess = FindProtectedProcess();
        if (protectedProcess == null)
        {
            Console.WriteLine("NOTE: no access-denied system process found; protected liveness check skipped.");
            return;
        }
        using (protectedProcess)
        {
            var pid = (uint)protectedProcess.Id;
            bool oldLogicSaysExited;
            try { oldLogicSaysExited = protectedProcess.HasExited; }
            catch (Exception) { oldLogicSaysExited = true; }
            Assert(oldLogicSaysExited, "Process.HasExited unexpectedly succeeded on " + protectedProcess.ProcessName + ".");

            long ticks;
            Assert(ProcessLiveness.Check(pid, 0, out ticks) == ProcessLivenessState.Alive && ticks > 0,
                "The protected process " + protectedProcess.ProcessName + " was not seen alive with a creation time.");
            Assert(ProcessLiveness.IsRunning(pid, ticks) &&
                   ProcessLiveness.TryGetCreationTimeUtcTicks(pid) == ticks &&
                   ProcessLiveness.Check(pid, ticks - TimeSpan.TicksPerSecond) == ProcessLivenessState.Replaced,
                "The protected process identity check did not detect a different creation time.");
        }
    }

    private static void TestProtectedGameProcessStaysAttached(string testRoot)
    {
        var protectedProcess = FindProtectedProcess();
        var executable = Assembly.GetExecutingAssembly().Location;
        var catalog = CreateGameList("{\"games\":[{\"title\":\"Alpha Game\",\"normalized\":\"alphagame\",\"profile\":\"standard\",\"adaptiveTriggers\":true}]}");
        var settings = new TraySettings();
        const string gamePath = @"C:\Fake\Alpha Game\Alpha.exe";
        settings.SetGameExecutable("alphagame", gamePath);
        int launchAttempts = 0;
        var manager = new EngineSessionManager(() => { launchAttempts++; return executable; }, "Local\\ASB.ProtectedTest." + Guid.NewGuid().ToString("N"), () => false);
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var check = typeof(ProcessMonitorService).GetMethod("CheckCandidateProcess", flags);
        var prune = typeof(ProcessMonitorService).GetMethod("PruneExitedTrackedProcesses", flags);
        var release = typeof(ProcessMonitorService).GetMethod("ReleaseEndedSession", flags);
        var expire = typeof(ProcessMonitorService).GetMethod("TryStopExpiredSession", flags);
        var observing = typeof(ProcessMonitorService).GetMethod("IsExecutableObservationActive", flags);
        try
        {
            using (var learning = new ExecutableLearningService(Path.Combine(testRoot, "protected-learning.json"), TimeSpan.FromHours(1)))
            using (var monitor = new ProcessMonitorService(catalog, manager, learning, settings, false))
            {
                var session = (GameProcessSessionTracker)typeof(ProcessMonitorService).GetField("processSession", flags).GetValue(monitor);
                if (protectedProcess == null)
                {
                    Console.WriteLine("NOTE: no access-denied system process found; protected session simulation skipped.");
                }
                else
                {
                    using (protectedProcess)
                    {
                        var pid = (uint)protectedProcess.Id;
                        check.Invoke(monitor, new object[] { pid, "Alpha.exe", gamePath, 0L, null, "test", false });
                        Assert(manager.IsSessionActive && session.Contains(pid) && launchAttempts == 1 && learning.PendingCount == 1,
                            "The protected game process did not start a session with a pending observation.");
                        for (int tick = 0; tick < 40; tick++)
                        {
                            prune.Invoke(monitor, null);
                            release.Invoke(monitor, null);
                            Assert(!(bool)expire.Invoke(monitor, null), "The protected game session expired.");
                        }
                        Assert(session.Contains(pid) && !session.IsAwaitingReplacement && manager.IsSessionActive &&
                               launchAttempts == 1 && learning.PendingCount == 1,
                            "A living protected game process was detached, restarted or had its learning cancelled.");
                        var game = catalog.GetAllGames().First(g => g.Normalized == "alphagame");
                        var systemPath = Path.Combine(Environment.SystemDirectory, protectedProcess.ProcessName + ".exe");
                        Assert((bool)observing.Invoke(monitor, new object[] { pid, systemPath, ProcessLiveness.TryGetCreationTimeUtcTicks(pid), game }) &&
                               !(bool)observing.Invoke(monitor, new object[] { pid, systemPath, ProcessLiveness.TryGetCreationTimeUtcTicks(pid) - TimeSpan.TicksPerSecond, game }),
                            "Learning did not keep observing a protected process, or ignored a reused PID.");
                    }
                    manager.StopSession("Test stop");
                    release.Invoke(monitor, null);
                }

                launchAttempts = 0;
                var creation = new Dictionary<uint, long> { { 8401, 1000 }, { 8402, 2000 } };
                bool unknown = false;
                monitor.livenessSource = (uint id, long expected, out long ticks) =>
                {
                    ticks = 0;
                    if (unknown) return ProcessLivenessState.Unknown;
                    if (!creation.TryGetValue(id, out ticks)) return ProcessLivenessState.Exited;
                    return expected > 0 && expected != ticks ? ProcessLivenessState.Replaced : ProcessLivenessState.Alive;
                };
                check.Invoke(monitor, new object[] { 8401u, "Alpha.exe", gamePath, 0L, null, "test", false });
                check.Invoke(monitor, new object[] { 8402u, "Alpha.exe", gamePath, 0L, null, "test", false });
                Assert(manager.IsSessionActive && session.Contains(8401) && session.Contains(8402) && launchAttempts == 1,
                    "The simulated game processes were not attached to one session.");
                unknown = true;
                for (int tick = 0; tick < 10; tick++) prune.Invoke(monitor, null);
                Assert(session.Contains(8401) && session.Contains(8402), "An unclassified liveness result detached a game process.");
                unknown = false;
                prune.Invoke(monitor, null);
                creation[8401] = 5000;
                prune.Invoke(monitor, null);
                Assert(!session.Contains(8401) && session.Contains(8402) && manager.IsSessionActive,
                    "A PID reused by another process stayed attached to the game session.");
                creation.Remove(8402);
                prune.Invoke(monitor, null);
                Assert(!session.Contains(8402) && session.IsAwaitingReplacement,
                    "An exited game process was not detached.");
                monitor.livenessSource = ProcessLiveness.Check;
                manager.StopSession("Test stop");
            }
        }
        finally { manager.Dispose(); }
    }

    private static void TestPreparedLaunchLifecycle()
    {
        var executable = Assembly.GetExecutingAssembly().Location;
        var catalog = CreateGameList("{\"games\":[{\"title\":\"Silent Game\",\"normalized\":\"silentgame\",\"profile\":\"standard\",\"adaptiveTriggers\":true}]}");
        var settings = new TraySettings();
        var manager = new EngineSessionManager(() => executable, "Local\\ASB.PreparedTest." + Guid.NewGuid().ToString("N"), () => false);
        const string launcher = @"C:\Fake\Silent Game\Silent.exe";
        const string shipping = @"C:\Fake\Silent Game\Silent\Binaries\Win64\Silent-Win64-Shipping.exe";
        var running = new Dictionary<uint, string> { { 4, null } };
        try
        {
            using (var monitor = new ProcessMonitorService(catalog, manager, null, settings, false))
            {
                monitor.processIdSource = () => running.Keys.ToArray();
                monitor.processPathSource = pid => { string path; return running.TryGetValue(pid, out path) ? path : null; };
                var exited = new List<string>();
                monitor.GameExited += path => exited.Add(path);
                var t0 = DateTime.UtcNow;
                string error;

                settings.ForcedProfile = "standard";
                Assert(manager.StartSession("Silent Game", "standard", settings, out error), "The prepared session did not start: " + error);
                running[9001] = launcher;
                monitor.TrackPreparedLaunch(launcher, "Silent Game", 9001);
                Assert(monitor.HasPreparedLaunch && !monitor.TryEndPreparedLaunch(t0.AddSeconds(1)), "A running prepared game ended its session.");
                running.Remove(9001);
                running[9002] = shipping;
                Assert(!monitor.TryEndPreparedLaunch(t0.AddSeconds(2)) && !monitor.TryEndPreparedLaunch(t0.AddSeconds(30)),
                    "The launcher-to-game handoff of a prepared launch stopped the bridge.");
                running.Remove(9002);
                var gone = t0.AddSeconds(31);
                Assert(!monitor.TryEndPreparedLaunch(gone) &&
                       !monitor.TryEndPreparedLaunch(gone.Add(PreparedLaunchTracker.ExitGracePeriod).AddSeconds(-1)) && manager.IsSessionActive,
                    "The prepared session stopped before its exit grace period.");
                Assert(monitor.TryEndPreparedLaunch(gone.Add(PreparedLaunchTracker.ExitGracePeriod)),
                    "Closing the prepared game did not end its session.");
                Assert(!manager.IsSessionActive && !manager.IsBusy && manager.StateName == "Stopped" && manager.ActiveGameTitle == "Aucun" &&
                       settings.ForcedProfile == "none" && !monitor.HasPreparedLaunch && exited.Count == 1 && exited[0] == launcher,
                    "The prepared game exit left a stale session, forced mode or dashboard game.");
                Assert(manager.StartSession("Other Game", "standard", settings, out error), "A new start was refused after the prepared game closed: " + error);
                manager.StopSession("Test stop");

                settings.ForcedProfile = "standard";
                Assert(manager.StartSession("Forced manual bridge", "standard", settings, out error), "The forced session did not start: " + error);
                monitor.TrackPreparedLaunch(launcher, "Silent Game", 0);
                Assert(!monitor.TryEndPreparedLaunch(DateTime.UtcNow.AddMinutes(5)) && manager.IsSessionActive &&
                       settings.ForcedProfile == "standard" && !monitor.HasPreparedLaunch,
                    "A stale prepared launch stopped another forced session.");
                monitor.TrackPreparedLaunch(launcher, "Forced manual bridge", 0);
                monitor.CancelPreparedLaunch();
                Assert(!monitor.HasPreparedLaunch && !monitor.TryEndPreparedLaunch(DateTime.UtcNow.AddMinutes(5)) && manager.IsSessionActive,
                    "Turning forced activation off or on did not cancel the prepared launch.");
                manager.StopSession("Test stop");
            }
        }
        finally
        {
            settings.ForcedProfile = "none";
            manager.Dispose();
        }
    }

    private static void TestIdentityFailureQuickRetry()
    {
        var executable = Assembly.GetExecutingAssembly().Location;
        var catalog = CreateGameList("{\"games\":[{\"title\":\"Alpha Game\",\"normalized\":\"alphagame\",\"profile\":\"standard\",\"adaptiveTriggers\":true}]}");
        var settings = new TraySettings();
        settings.SetGameExecutable("alphagame", @"C:\Fake\Alpha.exe");
        var manager = new EngineSessionManager(() => executable, "Local\\ASB.QuickRetryTest." + Guid.NewGuid().ToString("N"), () => false);
        Environment.SetEnvironmentVariable("ASB_TEST_FAKE_FAILURE", "3|APEX identity check failed: receiver asleep (test).");
        try
        {
            string error;
            int exitCode;
            Assert(!manager.StartSession("Alpha Game", "standard", settings, 0, out error, out exitCode) &&
                   exitCode == 3 && error == "APEX identity check failed: receiver asleep (test).",
                "The engine failure exit code was not reported: " + exitCode + " " + error);
            using (var monitor = new ProcessMonitorService(catalog, manager, null, settings, false))
            {
                var flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var check = typeof(ProcessMonitorService).GetMethod("CheckCandidateProcess", flags);
                var cooldowns = (Dictionary<uint, DateTime>)typeof(ProcessMonitorService).GetField("retryCooldowns", flags).GetValue(monitor);
                var paused = new List<string>();
                monitor.AutomaticStartPaused += (title, reason) => paused.Add(title);
                Action<uint> attemptProcess = pid => check.Invoke(monitor, new object[] { pid, "Alpha.exe", @"C:\Fake\Alpha.exe", 0L, null, "test", false });
                var timers = (System.Collections.IDictionary)typeof(ProcessMonitorService).GetField("quickRetryTimers", flags).GetValue(monitor);

                attemptProcess(4009);
                lock (cooldowns) cooldowns[4009] = DateTime.MaxValue;
                attemptProcess(4001);
                DateTime retryAt;
                lock (cooldowns) retryAt = cooldowns[4001];
                Assert(retryAt <= DateTime.UtcNow.AddSeconds(2.5) && paused.Count == 0,
                    "An identity check failure waited for the normal detection cycle.");
                WaitUntil(() => { lock (cooldowns) return timers.Count == 0; }, TimeSpan.FromSeconds(5),
                    "Quick retry timers were not released.");
                lock (cooldowns) retryAt = cooldowns[4009];
                Assert(retryAt == DateTime.MaxValue, "A quick retry released a cooldown it did not schedule.");

                var now = DateTime.UtcNow;
                monitor.retryClock = () => now;
                for (int i = 0; i < 3; i++)
                {
                    lock (cooldowns) cooldowns.Remove(4001);
                    attemptProcess(4001);
                    lock (cooldowns) retryAt = cooldowns[4001];
                    Assert(paused.Count == 0 && !monitor.HasPausedAutomaticStart &&
                           retryAt > now.AddSeconds(8) && retryAt < DateTime.MaxValue,
                        "Repeated identity check failures stopped the normal automatic retries.");
                    now = now.Add(StartRetryPolicy.RetryDelay).AddSeconds(1);
                }
            }
        }
        finally
        {
            Environment.SetEnvironmentVariable("ASB_TEST_FAKE_FAILURE", null);
            manager.Dispose();
        }
    }

    private static void TestDatabaseExecutableResolutionAndCollisions()
    {
        const string json = "{\"games\":[" +
            "{\"title\":\"Alpha Game\",\"normalized\":\"alphagame\"," +
            "\"adaptiveTriggers\":true,\"hapticFeedback\":true,\"profile\":\"standard\"," +
            "\"steamAppId\":10,\"steamAppIdVerified\":true,\"executables\":[\"Bin/AlphaGame.exe\",\"Shared.exe\",\"not-a-program\"]}," +
            "{\"title\":\"Beta Game\",\"normalized\":\"betagame\"," +
            "\"adaptiveTriggers\":true,\"hapticFeedback\":true,\"profile\":\"standard\"," +
            "\"steamAppId\":20,\"steamAppIdVerified\":true,\"executables\":[\"BetaGame.exe\",\"shared.EXE\"]}]}";
        var gameList = CreateGameList(json);

        SupportedGame game;
        Assert(gameList.TryFindByExecutable(@"D:\Games\Alpha\ALPHAGAME.EXE", out game),
            "A database executable did not resolve case-insensitively by basename.");
        Assert(game != null && game.Title == "Alpha Game",
            "A database executable resolved to the wrong game.");
        Assert(!gameList.TryFindByExecutable(@"D:\Games\Shared.exe", out game),
            "An executable shared by two games was not rejected as ambiguous.");
        Assert(!gameList.TryFindByExecutable("not-a-program", out game),
            "A non-executable database value was indexed.");

        const string unverifiedJson = "{\"games\":[{" +
            "\"title\":\"Unverified Game\",\"normalized\":\"unverifiedgame\"," +
            "\"adaptiveTriggers\":true,\"hapticFeedback\":true," +
            "\"profile\":\"standard\",\"steamAppId\":999," +
            "\"steamAppIdVerified\":false,\"executables\":[\"Unsafe.exe\"]}]}";
        var unverifiedList = CreateGameList(unverifiedJson);
        Assert(!unverifiedList.TryFindByExecutable("Unsafe.exe", out game),
            "An executable tied to an unverified Steam AppID entered the runtime index.");
        Assert(!unverifiedList.TryFindBySteamAppId(999, out game),
            "An unverified Steam AppID entered the runtime identity index.");

        const string replacementJson = "{\"games\":[{" +
            "\"title\":\"Gamma Game\",\"normalized\":\"gammagame\"," +
            "\"adaptiveTriggers\":true,\"hapticFeedback\":true," +
            "\"profile\":\"standard\",\"steamAppId\":30,\"steamAppIdVerified\":true," +
            "\"executables\":[\"GammaGame.exe\"]}]}";
        ReloadGameList(gameList, replacementJson);
        Assert(!gameList.TryFindByExecutable("AlphaGame.exe", out game),
            "Reloading the cloud database retained a stale executable mapping.");
        Assert(gameList.TryFindByExecutable("GammaGame.exe", out game) &&
               game != null && game.Title == "Gamma Game",
            "Reloading the cloud database did not publish the new executable snapshot.");
    }

    private static void TestDatabaseExecutableMissPerformance()
    {
        var gameList = CreateGameList();
        SupportedGame ignored;
        const string missingPath = @"E:\Games\Missing\Missing.exe";

        for (int i = 0; i < 5000; i++) gameList.TryFindByExecutable(missingPath, out ignored);

        var samples = new long[20000];
        for (int i = 0; i < samples.Length; i++)
        {
            long started = Stopwatch.GetTimestamp();
            gameList.TryFindByExecutable(missingPath, out ignored);
            samples[i] = Stopwatch.GetTimestamp() - started;
        }
        Array.Sort(samples);
        double p99Milliseconds = samples[(samples.Length * 99) / 100] * 1000.0 / Stopwatch.Frequency;
        Console.WriteLine("Database-executable miss p99: {0:F6} ms", p99Milliseconds);
        Assert(p99Milliseconds <= 0.05,
            "The database-executable miss exceeded the 0.05 ms p99 budget.");
    }

    private static void TestGameProcessSessionPidHandoff()
    {
        var gameList = CreateGameList();
        var game = FindGame(gameList, "Alpha Game");
        var tracker = new GameProcessSessionTracker();
        var startedAt = new DateTime(2026, 9, 3, 12, 0, 0, DateTimeKind.Utc);
        var grace = TimeSpan.FromSeconds(2);

        tracker.Start(game, 100, @"D:\Games\Alpha\Launcher.exe");
        Assert(tracker.HasSession && tracker.ProcessCount == 1,
            "Starting a detected game did not register its first PID.");

        Assert(tracker.TryAttach(game, 101, @"D:\Games\Alpha\AlphaGame.exe"),
            "A second PID for the same game was not attached.");
        Assert(tracker.ProcessCount == 2,
            "Attaching the game executable replaced the launcher PID instead of tracking both.");

        Assert(tracker.Remove(100, startedAt, grace),
            "The launcher PID was not removed.");
        Assert(tracker.ProcessCount == 1 && !tracker.IsAwaitingReplacement,
            "Closing one PID incorrectly put a multi-PID session into its exit grace period.");

        Assert(tracker.Remove(101, startedAt, grace),
            "The final game PID was not removed.");
        Assert(tracker.IsAwaitingReplacement,
            "Closing the final game PID did not start the replacement grace period.");
        Assert(!tracker.ShouldStop(startedAt.AddMilliseconds(1999)),
            "The game session expired before the full PID replacement grace period.");

        Assert(tracker.TryAttach(game, 102, @"D:\Games\Alpha\AlphaGame-Win64.exe"),
            "A replacement PID for the same game was not accepted during the grace period.");
        Assert(!tracker.IsAwaitingReplacement && !tracker.ShouldStop(startedAt.AddSeconds(3)),
            "Attaching a replacement PID did not cancel the pending teardown.");

        var otherGame = new SupportedGame
        {
            Title = "Beta Game",
            Normalized = "betagame",
            SteamAppId = 654321,
            SteamAppIdVerified = true
        };
        Assert(!tracker.TryAttach(otherGame, 200, @"D:\Games\Beta\BetaGame.exe"),
            "A PID belonging to another game was attached to the active session.");

        Assert(tracker.Remove(102, startedAt, grace),
            "The replacement game PID was not removed.");
        Assert(tracker.ShouldStop(startedAt.AddSeconds(2)),
            "The session did not expire after the replacement grace period elapsed.");
    }

    private static void TestPlatformClientsNeverCountAsGameProcesses()
    {
        var excluded = new[]
        {
            "steam.exe",
            @"C:\Program Files (x86)\Steam\steamwebhelper.exe",
            "Battle.net.exe",
            "Agent.exe",
            "EpicGamesLauncher.exe",
            "EADesktop.exe",
            "UbisoftConnect.exe",
            "GalaxyClient.exe",
            "RockstarGamesLauncher.exe",
            "XboxPcApp.exe",
            "RiotClientServices.exe",
            "Playnite.FullscreenApp.exe"
        };

        foreach (var executable in excluded)
        {
            Assert(PlatformClientProcessFilter.IsExcluded(executable),
                "A generic game-platform client was allowed to count as a game PID: " + executable);
        }

        Assert(!PlatformClientProcessFilter.IsExcluded("GenshinImpact.exe"),
            "A real game executable was rejected as a generic platform client.");
        Assert(!PlatformClientProcessFilter.IsExcluded("launcher.exe"),
            "A game-specific launcher name was rejected without evidence that it is a platform client.");
    }

    private static void TestShortGameNamesCannotFuzzyMatchUnrelatedProcesses()
    {
        const string json = "{\"games\":[" +
            "{\"title\":\"Control\",\"normalized\":\"control\"," +
            "\"adaptiveTriggers\":true,\"hapticFeedback\":false," +
            "\"profile\":\"standard\",\"steamAppId\":0,\"steamAppIdVerified\":false}," +
            "{\"title\":\"Alpha Game\",\"normalized\":\"alphagame\"," +
            "\"adaptiveTriggers\":true,\"hapticFeedback\":true," +
            "\"profile\":\"standard\",\"steamAppId\":123456,\"steamAppIdVerified\":true}]}";
        var gameList = CreateGameList(json);

        SupportedGame resolved;
        Assert(gameList.TryFindExactGame("Control", out resolved) &&
               resolved != null && resolved.Title == "Control",
            "The real Control title no longer resolved exactly.");
        Assert(!gameList.TryFindGame("Controlify", out resolved),
            "Controlify incorrectly activated the game Control.");
        Assert(!gameList.TryFindGame("Game Controller Support", out resolved),
            "A generic controller process incorrectly activated the game Control.");
        Assert(!gameList.TryFindGame("Flydigi Control Center", out resolved),
            "A controller utility incorrectly activated the game Control.");
        Assert(gameList.TryFindGame("Alpha Game Deluxe Edition", out resolved) &&
               resolved != null && resolved.Title == "Alpha Game",
            "A sufficiently specific catalogue title lost safe fuzzy matching.");
    }

    private static void TestPidTrackingFastPathPerformance()
    {
        var tracker = new GameProcessSessionTracker();
        var game = new SupportedGame
        {
            Title = "Alpha Game",
            Normalized = "alphagame",
            SteamAppId = 123456,
            SteamAppIdVerified = true
        };
        tracker.Start(game, 100, @"D:\Games\Alpha\AlphaGame.exe");

        var sync = new object();
        for (int i = 0; i < 5000; i++)
        {
            lock (sync) tracker.Contains(999);
            PlatformClientProcessFilter.IsExcluded("AlphaGame.exe");
        }

        var samples = new long[20000];
        for (int i = 0; i < samples.Length; i++)
        {
            long started = Stopwatch.GetTimestamp();
            lock (sync) tracker.Contains(999);
            PlatformClientProcessFilter.IsExcluded("AlphaGame.exe");
            samples[i] = Stopwatch.GetTimestamp() - started;
        }

        Array.Sort(samples);
        double p99Milliseconds = samples[(samples.Length * 99) / 100] * 1000.0 / Stopwatch.Frequency;
        Console.WriteLine("PID/filter fast-path p99: {0:F6} ms", p99Milliseconds);
        Assert(p99Milliseconds <= 0.05,
            "The PID and platform-client checks exceeded the 0.05 ms p99 budget.");
    }

    private static void TestGeneratedDatabaseExecutableCoverage()
    {
        var databasePath = Path.GetFullPath(Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory,
            "..", "..", "..", "data", "supported_games.json"));
        Assert(File.Exists(databasePath), "The generated supported-games database is missing.");

        var gameList = CreateGameList(File.ReadAllText(databasePath, Encoding.UTF8));
        var executableGames = gameList.GetAllGames().Count(game => game.Executables.Length > 0);
        Assert(executableGames >= 100,
            "The generated database contains suspiciously few Discord executable mappings.");
        var manualFixGames = gameList.GetAllGames().Where(game => game.RequiresManualFix).ToList();
        Assert(manualFixGames.Count >= 20,
            "The generated database lost the PCGamingWiki RequireManualFix metadata.");
        Assert(manualFixGames.All(game => !string.IsNullOrWhiteSpace(game.ManualFixUrl)),
            "A manual-fix game has no PCGamingWiki guidance URL.");
        Assert(manualFixGames.Count(game => ManualFixGuide.BuildEntries(game).Count > 0) >= 20,
            "The generated database lost the PCGamingWiki manual-fix notes.");
        var translatableGames = manualFixGames.Where(game => ManualFixGuide.BuildEntries(game, "fr")
            .Any(entry => entry.Note.Length > 3 && !ManualFixGuide.BuildEntries(game, "en")
                .Any(english => english.Note == entry.Note))).Count();
        Assert(translatableGames >= 25,
            "The generated database lost the translations of the manual-fix notes.");

        SupportedGame resolved;
        Assert(gameList.TryFindByExecutable(@"C:\Games\Apex\r5apex.exe", out resolved) &&
               resolved != null && resolved.Title == "Apex Legends",
            "The generated Discord executable index did not resolve a known supported game.");
        Assert(gameList.TryFindByExecutable(
                   @"C:\Program Files (x86)\Steam\steamapps\common\Call of Duty HQ\cod.exe",
                   out resolved) &&
               resolved != null && resolved.Title == "Call of Duty",
            "The shared Call of Duty HQ executable was not detected.");
    }

    // Issue #29: "addedAt" drives the "Recently added" home shelf.
    private static void TestCatalogAddedDates()
    {
        var gameList = CreateGameList("{\"games\":[" +
            "{\"title\":\"Dated\",\"normalized\":\"dated\",\"adaptiveTriggers\":true,\"addedAt\":\"2026-09-29\"}," +
            "{\"title\":\"Undated\",\"normalized\":\"undated\",\"hapticFeedback\":true}," +
            "{\"title\":\"Bad Date\",\"normalized\":\"baddate\",\"hapticFeedback\":true,\"addedAt\":\"2026-02-30\"}," +
            "{\"title\":\"Timestamp\",\"normalized\":\"timestamp\",\"hapticFeedback\":true,\"addedAt\":\"2026-09-29T10:00:00Z\"}]}");
        var games = gameList.GetAllGames().ToDictionary(game => game.Normalized);
        Assert(games["dated"].AddedAt == new DateTime(2026, 9, 29), "A valid catalogue addedAt date was not parsed.");
        Assert(games["dated"].AddedAt.Value.Kind == DateTimeKind.Utc, "addedAt must be a UTC calendar date.");
        Assert(games["undated"].AddedAt == null, "A game without addedAt must stay undated.");
        Assert(games["baddate"].AddedAt == null, "An impossible addedAt date was accepted.");
        Assert(games["timestamp"].AddedAt == null, "Only plain YYYY-MM-DD addedAt values are accepted.");

        var databasePath = Path.GetFullPath(Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "data", "supported_games.json"));
        var generated = CreateGameList(File.ReadAllText(databasePath, Encoding.UTF8)).GetAllGames();
        Assert(generated.All(game => game.AddedAt.HasValue), "Every generated catalogue entry should carry addedAt.");
        Assert(generated.Any(game => game.AddedAt.Value > generated.Min(other => other.AddedAt.Value)),
            "The generated catalogue lost its post-import additions.");
    }

    private static CloudGameListService CreateGameList()
    {
        const string json = "{\"games\":[{" +
            "\"title\":\"Alpha Game\",\"normalized\":\"alphagame\"," +
            "\"adaptiveTriggers\":true,\"hapticFeedback\":true," +
            "\"profile\":\"standard\",\"steamAppId\":123456,\"steamAppIdVerified\":true}]}";
        return CreateGameList(json);
    }

    private static CloudGameListService CreateGameList(string json)
    {
        var service = new CloudGameListService();
        ReloadGameList(service, json);
        return service;
    }

    private static void ReloadGameList(CloudGameListService service, string json)
    {
        var method = typeof(CloudGameListService).GetMethod(
            "ParseAndLoadJson", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert(method != null && (bool)method.Invoke(service, new object[] { json }),
            "The test game database could not be loaded.");
    }

    private static SupportedGame FindGame(CloudGameListService service, string title)
    {
        SupportedGame game;
        Assert(service.TryFindExactGame(title, out game), "The expected test game was not found.");
        return game;
    }

    private static void WaitUntil(Func<bool> condition, TimeSpan timeout, string message)
    {
        var started = Stopwatch.StartNew();
        while (started.Elapsed < timeout)
        {
            if (condition()) return;
            Thread.Sleep(10);
        }
        throw new InvalidOperationException(message);
    }

    private static bool FileExistsWithoutText(string path, string unwantedText)
    {
        try
        {
            return File.Exists(path) && !File.ReadAllText(path).Contains(unwantedText);
        }
        catch (IOException)
        {
            // Atomic persistence can hold the destination for a few
            // milliseconds. WaitUntil will retry until the writer releases it.
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static void TestSteamAlreadyRunningDetection()
    {
        var session = new DateTime(2026, 10, 9, 12, 0, 0, DateTimeKind.Utc);
        var before = session.AddMinutes(-30);
        var restarted = session.AddMinutes(-5);
        DateTime? steamStart;

        Assert(!SteamProcessChecker.Decide(new DateTime?[0], session, null, out steamStart),
            "No Steam process must not warn");
        Assert(!SteamProcessChecker.Decide(new DateTime?[] { session.AddSeconds(5) }, session, null, out steamStart),
            "Steam started after isolation must not warn");
        Assert(SteamProcessChecker.Decide(new DateTime?[] { before }, session, null, out steamStart) && steamStart == before,
            "Steam already running when isolation started must warn");
        Assert(!SteamProcessChecker.Decide(new DateTime?[] { before }, session, before, out steamStart),
            "The same Steam instance must be warned only once");
        Assert(SteamProcessChecker.Decide(new DateTime?[] { restarted }, session, before, out steamStart) && steamStart == restarted,
            "A restarted Steam instance that predates the session must warn again");
        Assert(SteamProcessChecker.Decide(new DateTime?[] { null }, session, null, out steamStart),
            "An unreadable Steam start time is treated as already running");
        Assert(!SteamProcessChecker.Decide(new DateTime?[] { null }, session, DateTime.MinValue, out steamStart),
            "An unreadable Steam start time is warned only once");
    }

    private static void TestInstallerIdentityIgnoresVersionResourcePadding(string root)
    {
        string padding = new string(' ', 45);

        Assert(ReleaseSecurity.NormalizeVersionField(null) == string.Empty,
            "a missing version field should normalize to an empty string");
        Assert(ReleaseSecurity.NormalizeVersionField(new string(' ', 20)) == string.Empty,
            "an all-padding field such as the blank Inno FileVersion should normalize to empty");
        Assert(ReleaseSecurity.NormalizeVersionField("ApexSenseBridge" + padding) == "ApexSenseBridge",
            "trailing spaces added by Inno Setup should be removed");
        Assert(ReleaseSecurity.NormalizeVersionField("\0 \t1.0.2 \0\r\n \0") == "1.0.2",
            "mixed leading and trailing whitespace and NUL padding should be removed");
        Assert(ReleaseSecurity.NormalizeVersionField("Apex SenseBridge") == "Apex SenseBridge",
            "interior spaces are part of the value and must be preserved");
        Assert(ReleaseSecurity.NormalizeVersionField("Apex\0SenseBridge") == "Apex\0SenseBridge",
            "interior NUL characters are part of the value and must be preserved");

        string[] acceptedProducts =
        {
            "ApexSenseBridge",
            "ApexSenseBridge" + padding,
            "ApexSenseBridge\0\0",
            "  apexsensebridge \0 "
        };
        foreach (string product in acceptedProducts)
        {
            Assert(ReleaseSecurity.IsExpectedProductName(product),
                "a padded ApexSenseBridge product name should be accepted: [" + product + "]");
        }

        string[] rejectedProducts =
        {
            null,
            string.Empty,
            padding,
            "ApexSenseBridgeTray",
            "ApexSenseBridge Setup" + padding,
            "Apex SenseBridge",
            "ApexSenseBridge\0Tray",
            "USBip" + padding
        };
        foreach (string product in rejectedProducts)
        {
            Assert(!ReleaseSecurity.IsExpectedProductName(product),
                "a different product name must be rejected: [" + product + "]");
        }

        Assert(ReleaseSecurity.MatchesReleaseVersion("1.0.2" + padding, "v1.0.2"),
            "a space-padded product version should match the release tag");
        Assert(ReleaseSecurity.MatchesReleaseVersion("1.0.2\0" + padding, "1.0.2"),
            "a NUL-then-space padded product version should match the release tag");
        Assert(ReleaseSecurity.MatchesReleaseVersion(" 1.0.2.0 ", " V1.0.2 "),
            "padding on the release tag side should be ignored too");
        Assert(ReleaseSecurity.MatchesReleaseVersion("1.0.2", "1.0.2" + padding),
            "a padded expected version should match an exact product version");
        Assert(!ReleaseSecurity.MatchesReleaseVersion("1.0.3" + padding, "1.0.2"),
            "a different patch version must be rejected");
        Assert(!ReleaseSecurity.MatchesReleaseVersion("1.1.2" + padding, "1.0.2"),
            "a different minor version must be rejected");
        Assert(!ReleaseSecurity.MatchesReleaseVersion("2.0.2" + padding, "1.0.2"),
            "a different major version must be rejected");
        Assert(!ReleaseSecurity.MatchesReleaseVersion("1.0" + padding, "1.0.2"),
            "a product version without a build number must be rejected");
        Assert(!ReleaseSecurity.MatchesReleaseVersion(string.Empty, "1.0.2"),
            "a blank product version must be rejected");
        Assert(!ReleaseSecurity.MatchesReleaseVersion(null, "1.0.2"),
            "a missing product version must be rejected");
        Assert(!ReleaseSecurity.MatchesReleaseVersion("garbage" + padding, "1.0.2"),
            "an unparsable product version must be rejected");
        Assert(!ReleaseSecurity.MatchesReleaseVersion("1.0.2", "garbage"),
            "an unparsable release tag must be rejected");
        Assert(!ReleaseSecurity.MatchesReleaseVersion("1.0.2", padding),
            "a blank release tag must be rejected");

        const string subject = "CN=ApexSenseBridge contributors, O=ApexSenseBridge";
        Assert(ReleaseSecurity.IsSamePublisher(subject, subject.ToLowerInvariant()),
            "the same signer subject should match regardless of case");
        Assert(!ReleaseSecurity.IsSamePublisher(subject, "CN=Someone Else, O=Someone Else"),
            "a different signer must be rejected");
        Assert(!ReleaseSecurity.IsSamePublisher(subject, subject + padding),
            "the signer subject is compared strictly and is never padded");
        Assert(!ReleaseSecurity.IsSamePublisher(null, null) &&
               !ReleaseSecurity.IsSamePublisher(string.Empty, string.Empty),
            "missing signer subjects must be rejected");

        const string otherSubject = "CN=Someone Else, O=Someone Else";
        Assert(ReleaseSecurity.IsAcceptedPublisher(subject, string.Empty) &&
               ReleaseSecurity.IsAcceptedPublisher(subject, null) &&
               !ReleaseSecurity.IsAcceptedPublisher(string.Empty, string.Empty) &&
               !ReleaseSecurity.IsAcceptedPublisher(null, null) &&
               ReleaseSecurity.IsAcceptedPublisher(subject, subject) &&
               !ReleaseSecurity.IsAcceptedPublisher(otherSubject, subject),
            "an install without a trusted signature accepts any signer; a signed install accepts only its own publisher");

        string innoFixture = FindRepositoryFile(Path.Combine(
            "third_party", "prerequisites", "USBip-0.9.8.0-x64.exe"));
        Assert(innoFixture != null, "the tracked Inno Setup prerequisite used as a padding fixture is missing");
        FileVersionInfo genuine = FileVersionInfo.GetVersionInfo(innoFixture);
        Assert(genuine.ProductName.Length > "USBip".Length &&
               ReleaseSecurity.NormalizeVersionField(genuine.ProductName) == "USBip",
            "a genuine Inno Setup binary pads its product name with trailing spaces");
        Assert(genuine.ProductVersion.Length > "0.9.8.0".Length &&
               ReleaseSecurity.MatchesReleaseVersion(genuine.ProductVersion, "v0.9.8"),
            "a genuine Inno Setup binary pads its product version with trailing spaces");

        string paddedSetup = CompileVersionedExecutable(
            root, "padded-setup.exe", "ApexSenseBridge" + padding, "1.0.2" + padding);
        Assert(FileVersionInfo.GetVersionInfo(paddedSetup).ProductName.Length > "ApexSenseBridge".Length,
            "the padded test executable should really carry a padded product name");
        string error;
        Assert(!ReleaseSecurity.VerifyInstaller(paddedSetup, "v1.0.2", paddedSetup, out error),
            "an unsigned setup must still be rejected");
        Assert(error != null && error.IndexOf("Authenticode", StringComparison.Ordinal) >= 0,
            "padded identity fields should pass the product and version checks and fail only the "
            + "signature check, not: " + error);
        Assert(!ReleaseSecurity.VerifyInstaller(paddedSetup, null, paddedSetup, out error) &&
               error != null && error.IndexOf("Authenticode", StringComparison.Ordinal) >= 0,
            "a padded product name should pass when no release version is required");
        Assert(!ReleaseSecurity.VerifyInstaller(paddedSetup, "v1.0.3", paddedSetup, out error) &&
               error != null && error.IndexOf("does not match", StringComparison.Ordinal) >= 0,
            "a padded setup for another release must still be rejected by version");

        string otherProduct = CompileVersionedExecutable(
            root, "other-product.exe", "SomethingElse" + padding, "1.0.2" + padding);
        Assert(!ReleaseSecurity.VerifyInstaller(otherProduct, "v1.0.2", otherProduct, out error) &&
               error != null && error.IndexOf("not an ApexSenseBridge Extended setup", StringComparison.Ordinal) >= 0,
            "a padded setup for another product must still be rejected by product name");

        string otherVersion = CompileVersionedExecutable(
            root, "other-version.exe", "ApexSenseBridge" + padding, "9.9.9" + padding);
        Assert(!ReleaseSecurity.VerifyInstaller(otherVersion, "v1.0.2", otherVersion, out error) &&
               error != null && error.IndexOf("does not match", StringComparison.Ordinal) >= 0,
            "a padded setup with a different version must still be rejected by version");

        Assert(!ReleaseSecurity.VerifyInstaller(
                Path.Combine(root, "not-downloaded.exe"), "v1.0.2", paddedSetup, out error) &&
               error != null && error.IndexOf("missing", StringComparison.Ordinal) >= 0,
            "a missing setup file must be rejected");
    }

    private static string CompileVersionedExecutable(
        string root, string fileName, string productName, string productVersion)
    {
        string path = Path.Combine(root, fileName);
        string source =
            "using System.Reflection;\n" +
            "[assembly: AssemblyProduct(\"" + productName + "\")]\n" +
            "[assembly: AssemblyInformationalVersion(\"" + productVersion + "\")]\n" +
            "[assembly: AssemblyFileVersion(\"1.0.2.0\")]\n" +
            "internal static class Program { private static int Main() { return 0; } }\n";
        var parameters = new System.CodeDom.Compiler.CompilerParameters
        {
            GenerateExecutable = true,
            GenerateInMemory = false,
            OutputAssembly = path
        };
        using (var provider = new Microsoft.CSharp.CSharpCodeProvider())
        {
            System.CodeDom.Compiler.CompilerResults results = provider.CompileAssemblyFromSource(parameters, source);
            if (results.Errors.HasErrors)
            {
                throw new InvalidOperationException(
                    "The versioned test executable did not compile: " + results.Errors[0].ErrorText);
            }
        }
        return path;
    }

    private static string FindRepositoryFile(string relativePath)
    {
        string directory = AppDomain.CurrentDomain.BaseDirectory;
        for (int depth = 0; depth < 8 && !string.IsNullOrEmpty(directory); depth++)
        {
            string candidate = Path.Combine(directory, relativePath);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = Path.GetDirectoryName(directory.TrimEnd('\\'));
        }

        return null;
    }

    private static void TestCoverMemoryBudget()
    {
        Assert(CoverDecodeSize.DecodePixelWidth(1200, 1800) == 360, "A 2x library cover is not decoded at the shelf width.");
        Assert(CoverDecodeSize.DecodePixelWidth(600, 900) == 360, "A library cover is not decoded at the shelf width.");
        Assert(CoverDecodeSize.DecodePixelWidth(460, 215) == 0, "A landscape header is shrunk below the portrait height it fills.");
        Assert(CoverDecodeSize.DecodePixelWidth(1920, 1080) == 960, "A large landscape image does not keep 540 pixels of height.");
        Assert(CoverDecodeSize.DecodePixelWidth(300, 450) == 0, "A small cover is upscaled while decoding.");
        Assert(CoverDecodeSize.DecodePixelWidth(0, 900) == 0, "An unknown image size requests a decode width.");

        var cache = new BoundedLruCache<string, int>(3, StringComparer.OrdinalIgnoreCase);
        cache.Set("a", 1);
        cache.Set("b", 2);
        cache.Set("c", 3);
        int value;
        Assert(cache.TryGet("A", out value) && value == 1, "The cover cache is not case-insensitive.");
        cache.Set("d", 4);
        Assert(!cache.TryGet("b", out value), "The least recently used cover was not evicted.");
        Assert(cache.TryGet("a", out value) && cache.TryGet("c", out value) && cache.TryGet("d", out value) && cache.Count == 3,
            "A recently used cover was evicted.");
        cache.Set("c", 30);
        Assert(cache.Count == 3 && cache.TryGet("c", out value) && value == 30,
            "Replacing a cover changed the cache size or kept the old image.");
        cache.Clear();
        Assert(cache.Count == 0 && !cache.TryGet("a", out value), "Clearing the cover cache kept an entry.");
    }

    private static void TestStartupDiagnosticsReport()
    {
        var previousCulture = Thread.CurrentThread.CurrentCulture;
        var previousUiCulture = Thread.CurrentThread.CurrentUICulture;
        try
        {
            var chinese = new CultureInfo("zh-CN");
            Thread.CurrentThread.CurrentCulture = chinese;
            Thread.CurrentThread.CurrentUICulture = chinese;
            StartupDiagnostics.ResetForTests();

            StartupDiagnostics.Mark("settings");
            var ballast = new byte[8 * 1024 * 1024];
            ballast[ballast.Length - 1] = 1;
            StartupDiagnostics.Mark("tray-icon");
            for (int i = 0; i < StartupDiagnostics.MaxPhases * 3; i++) StartupDiagnostics.Mark("flood");
            StartupDiagnostics.Complete();
            StartupDiagnostics.Mark("late");

            var report = StartupDiagnostics.Describe();
            GC.KeepAlive(ballast);
            var phaseLines = report.Split('\n').Count(line => line.TrimStart().StartsWith("phase ", StringComparison.Ordinal));

            Assert(report.Contains("culture zh-CN/zh-CN"), "startup diagnostics must name the active culture: " + report);
            Assert(report.Contains("phase settings at ") && report.Contains("phase tray-icon at "),
                "startup diagnostics must list recorded phases in order: " + report);
            Assert(phaseLines == StartupDiagnostics.MaxPhases, "startup phase history must stay bounded, got " + phaseLines);
            Assert(!report.Contains("phase late"), "phases after startup completion must not be recorded");
            Assert(report.Contains("during flood") && report.Contains("managed ") && report.Contains("private "),
                "the failure line must report the current phase and both memory figures: " + report);
            Assert(report.Contains("address space: ") && report.Contains("largest free block "),
                "the failure report must describe the address space: " + report);
            Assert(report.All(c => c < 128), "startup diagnostics must be culture invariant ASCII: " + report);
            Assert(report.Length < 8192, "startup diagnostics must stay small, got " + report.Length);
            Assert(StartupDiagnostics.PrivateBytes() >= ballast.Length, "private bytes must include the managed heap");
            Assert(StartupDiagnostics.LargestFreeBlock() > 0, "the address-space walk must find a free block");
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = previousCulture;
            Thread.CurrentThread.CurrentUICulture = previousUiCulture;
            StartupDiagnostics.ResetForTests();
        }
    }

    private static void TestDockColorTools()
    {
        byte r, g, b;
        // Stored bytes are linear LED drive. #FF1F1F raw (255,31,31) is pink on
        // the dock and must be pink in the preview; pure red stays red.
        DockColorTools.PreviewColor(255, 31, 31, 100, out r, out g, out b);
        Assert(r == 255 && g == 98 && b == 98,
            "raw 255,31,31 at 100% must preview as pink 255,98,98, got " + r + "," + g + "," + b);
        DockColorTools.PreviewColor(255, 0, 0, 100, out r, out g, out b);
        Assert(r == 255 && g == 0 && b == 0, "pure linear red must stay pure red");
        DockColorTools.PreviewColor(255, 255, 255, 100, out r, out g, out b);
        Assert(r == 255 && g == 255 && b == 255, "100% dock brightness must be full white");
        DockColorTools.PreviewColor(255, 255, 255, 60, out r, out g, out b);
        Assert(r == g && g == b && r == 203,
            "60% of the dock maximum must give 203 for white, got " + r);
        DockColorTools.PreviewColor(255, 255, 255, 50, out r, out g, out b);
        Assert(r == g && g == b && r == 188,
            "50% of the dock maximum must give 188 for white, got " + r);
        DockColorTools.PreviewColor(0, 0, 0, 60, out r, out g, out b);
        Assert(r == 0 && g == 0 && b == 0, "black must stay black at any brightness");

        // 100% physical = protocol byte 60 (per the user's dock measurement).
        Assert(DockColorTools.BrightnessByteToPercent(60) == 100 &&
               DockColorTools.BrightnessByteToPercent(30) == 50,
            "protocol byte 60 must map to 100% and 30 to 50%");
        Assert(DockColorTools.BrightnessPercentToByte(100) == 60 &&
               DockColorTools.BrightnessPercentToByte(50) == 30 &&
               DockColorTools.BrightnessPercentToByte(1) == 1,
            "physical percent must map to the 1..60 protocol byte");
        Assert(DockColorTools.BrightnessPercentToByte(150) == 60 &&
               DockColorTools.BrightnessPercentToByte(0) == 1,
            "protocol brightness must be clamped to 1..60");

        // sRGB input -> linear storage -> sRGB preview round trip (8-bit).
        Assert(DockColorTools.SrgbToLinearByte(255) == 255 &&
               DockColorTools.SrgbToLinearByte(0) == 0,
            "white and black must survive the sRGB/linear conversion");
        byte linearGreen = DockColorTools.SrgbToLinearByte(31);
        Assert(linearGreen >= 2 && linearGreen <= 5,
            "sRGB 31 must become a small linear value, got " + linearGreen);
        byte displayGreen = DockColorTools.LinearToSrgbByte(31);
        Assert(displayGreen >= 95 && displayGreen <= 100,
            "linear 31 must look pink in sRGB, got " + displayGreen);

        // Colour groups compare displayed (sRGB) colours, not raw linear bytes.
        Assert(DockColorTools.IsSameColorGroup(255, 0, 0, 255, 0, 0, 0),
            "exact colours must match at tolerance 0");
        Assert(!DockColorTools.IsSameColorGroup(255, 0, 0, 255, 31, 31, 16),
            "pure red and raw 255,31,31 (pink) must not be one group at tolerance 16");
        Assert(DockColorTools.IsSameColorGroup(255, 0, 0, 255, 31, 31, 100),
            "raw red and pink must be one group at a wide tolerance");
        Assert(DockColorTools.IsSameColorGroup(255, 0, 0, 239, 1, 0, 16),
            "a near-red display shade must be grouped within tolerance 16");
        Assert(!DockColorTools.IsLit(0, 0, 0) && DockColorTools.IsLit(1, 0, 0) &&
               DockColorTools.IsLit(0, 0, 1),
            "only a pure black LED counts as off");
    }

    private static void TestDockEditorPreviewAndPauseContract()
    {
        // Must match dockPresetsContentSignature() (64-bit FNV-1a, lowercase hex).
        Assert(DockProfileSyncService.ComputeDockPresetContentSignature(Encoding.ASCII.GetBytes("abc")) ==
               "e71fa2190541574b",
            "The shared dock preset content signature algorithm changed.");

        var root = Path.GetFullPath(Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory, "..", "..", ".."));
        var service = File.ReadAllText(Path.Combine(root,
            "ApexSenseBridgeTray", "Services", "DockProfileSyncService.cs"), Encoding.UTF8);
        var window = File.ReadAllText(Path.Combine(root,
            "ApexSenseBridgeTray", "DockPresetWindow.xaml.cs"), Encoding.UTF8);
        var paths = File.ReadAllText(Path.Combine(root,
            "ApexSenseBridgeTray", "Common", "TriggerStudioPaths.cs"), Encoding.UTF8);
        var cpp = File.ReadAllText(Path.Combine(root,
            "src", "cli", "DockProfileSync.cpp"), Encoding.UTF8);
        Assert(service.Contains("RecordEditorPreview") &&
               service.Contains("DockEditorPreviewPath") &&
               service.Contains("written=") &&
               paths.Contains("dock_profile_sync.editor_preview") &&
               window.Contains("DockProfileSyncService.RecordEditorPreview(selectedPreset + 1)"),
            "Show on dock no longer records which preset/content the dock already shows.");
        Assert(cpp.Contains("consumeEditorPreviewReceiptForPreset") &&
               cpp.Contains("preset editor is open; dock preset") &&
               cpp.Contains("already shown on the charging dock by the editor preview") &&
               cpp.Contains("editorPreviewFile"),
            "The in-bridge dock sync does not honor the editor pause/preview receipt.");
    }

    private static void TestLearnedSettingsAndCustomGameUiContract()
    {
        var root = Path.GetFullPath(Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory, "..", "..", ".."));
        var xaml = File.ReadAllText(Path.Combine(root,
            "ApexSenseBridgeTray", "GameListWindow.xaml"), Encoding.UTF8);
        var code = File.ReadAllText(Path.Combine(root,
            "ApexSenseBridgeTray", "GameListWindow.xaml.cs"), Encoding.UTF8);
        var dialogXaml = File.ReadAllText(Path.Combine(root,
            "ApexSenseBridgeTray", "CustomGameWindow.xaml"), Encoding.UTF8);
        var dialogCode = File.ReadAllText(Path.Combine(root,
            "ApexSenseBridgeTray", "CustomGameWindow.xaml.cs"), Encoding.UTF8);
        var project = File.ReadAllText(Path.Combine(root,
            "ApexSenseBridgeTray", "ApexSenseBridgeTray.csproj"), Encoding.UTF8);

        Assert(xaml.Contains("CertifiedDetailHost") &&
               xaml.Contains("LearnedDetailHost") &&
               xaml.Contains("x:Name=\"DetailPanel\"") &&
               xaml.Contains("PnlDetailLearnedHint") &&
               xaml.Contains("BtnDeleteCustomGame") &&
               xaml.Contains("BtnAddCustomGameCertified") &&
               xaml.Contains("BtnAddCustomGameLearned") &&
               xaml.Contains("BadgeDetailCustom") &&
               xaml.Contains("RadMyGames") &&
               xaml.Contains("IsDetailSelected"),
            "The Learned tab no longer shares the certified detail editor, or custom-game controls are missing.");
        Assert(code.Contains("AttachDetailPanelForTab") &&
               code.Contains("selectedLearnedGame") &&
               code.Contains("ResolveLearnedGame") &&
               code.Contains("currentTabIndex == 2") &&
               code.Contains("OnAddCustomGameClick") &&
               code.Contains("ValidateCustomGameInput") &&
               code.Contains("OnDeleteCustomGameClick") &&
               code.Contains("TryGetCustomGameForExecutable") &&
               code.Contains("EnsureCustomGameLearnedBindings") &&
               code.Contains("EnsureManualBinding") &&
               code.Contains("MarkCustomGameLearnedBindingSeeded") &&
               code.Contains("RadMyGames") &&
               code.Contains(".OrderBy(g => g.IsCustom ? 0 : 1)") &&
               code.Contains("Loc_LearnedDetailSettingsHint"),
            "Learned-file settings are not linked to the certified game view model or custom-game handlers are missing.");
        Assert(dialogXaml.Contains("TxtTitle") &&
               dialogXaml.Contains("TxtExecutable") &&
               dialogXaml.Contains("TxtError") &&
               dialogXaml.Contains("BtnBrowse") &&
               dialogCode.Contains("Validator") &&
               dialogCode.Contains("SuggestTitleFromExecutable") &&
               project.Contains("CustomGameWindow.xaml") &&
               project.Contains("CustomGameWindow.xaml.cs"),
            "The Add custom game dialog is missing or not part of the Tray project.");

        string[] newKeys =
        {
            "Loc_AddCustomGame", "Loc_AddCustomGameHint", "Loc_CustomGameDialogHint",
            "Loc_CustomGameTitleLabel", "Loc_CustomGameTitlePlaceholder",
            "Loc_CustomGameExecutableLabel", "Loc_CustomGameExecutablePlaceholder",
            "Loc_CustomGameBrowse", "Loc_CustomGameAdd", "Loc_CustomGameTitleRequired",
            "Loc_CustomGameExecutableRequired", "Loc_CustomGameExecutableInvalid",
            "Loc_CustomGameDuplicateName", "Loc_CustomGameDuplicateExecutable",
            "Loc_BadgeCustomGame", "Loc_CustomGameDelete", "Loc_CustomGameDeleteConfirm",
            "Loc_CustomGameDeleteTitle", "Loc_CustomGameExecuted",
            "Loc_LearnedDetailSettingsHint", "Loc_TabMyGames", "Loc_DetectionMethodManual"
        };
        foreach (var language in new[] { "en", "ru", "es", "fr", "ja", "ko", "pt", "vi", "zh" })
        {
            var json = File.ReadAllText(Path.Combine(root,
                "ApexSenseBridgeTray", "Resources", "Languages", language + ".json"), Encoding.UTF8);
            foreach (var key in newKeys)
            {
                Assert(json.Contains("\"" + key + "\""),
                    "Language " + language + " is missing the 1.2.5 localization key " + key);
            }
        }
    }

    private static void TestManualCustomGameBindings(string root)
    {
        var serializer = new System.Web.Script.Serialization.JavaScriptSerializer();
        var settings = new TraySettings();
        var custom = new CustomGame
        {
            Title = "My Custom Game",
            Normalized = CloudGameListService.Normalize("My Custom Game"),
            Executable = @"D:\Games\Custom\MyCustom.exe"
        };
        Assert(settings.AddCustomGame(custom), "The custom game for the manual-binding test was rejected.");
        Assert(!settings.GetCustomGames().Single().LearnedBindingSeeded,
            "A freshly added custom game must start without the learned-binding seed flag.");
        Assert(settings.MarkCustomGameLearnedBindingSeeded("mycustomgame"),
            "The learned-binding seed flag was not set for the custom game.");
        Assert(!settings.MarkCustomGameLearnedBindingSeeded("mycustomgame"),
            "Setting the learned-binding seed flag twice must report no change.");
        var restored = serializer.Deserialize<TraySettings>(serializer.Serialize(settings));
        Assert(restored.GetCustomGames().Single().LearnedBindingSeeded,
            "The learned-binding seed flag did not survive the settings round-trip.");

        var cachePath = Path.Combine(root, "manual-custom-learning.json");
        var executable = Path.GetFullPath(@"D:\Games\Custom\MyCustom.exe");
        using (var service = new ExecutableLearningService(cachePath, TimeSpan.Zero))
        {
            Assert(service.EnsureManualBinding(executable, "My Custom Game", "mycustomgame"),
                "EnsureManualBinding did not create the learned row for the custom game.");
            Assert(service.Count == 1, "The manual binding was not added exactly once.");
            var binding = service.GetBindings().Single();
            Assert(ExecutableLearningService.IsManualCustomBinding(binding) &&
                   binding.Path == executable &&
                   binding.Executable == "MyCustom.exe" &&
                   binding.GameTitle == "My Custom Game" &&
                   binding.GameNormalized == "mycustomgame" &&
                   binding.SuccessfulSessions == 0,
                "The manual custom-game binding had unexpected fields.");
            Assert(service.EnsureManualBinding(executable, "My Custom Game", "mycustomgame") &&
                   service.Count == 1,
                "Repeating EnsureManualBinding duplicated or dropped the existing binding.");
            Assert(!service.EnsureManualBinding(executable, "Other Game", "othergame"),
                "EnsureManualBinding reassigned a binding owned by another game.");
            Assert(!service.EnsureManualBinding(@"D:\Games\Custom\Bad.txt", "Bad", "bad"),
                "EnsureManualBinding accepted a non-.exe path.");
        }

        using (var reloaded = new ExecutableLearningService(cachePath, TimeSpan.Zero))
        {
            reloaded.InitializeAsync();
            WaitUntil(() => reloaded.Count == 1, TimeSpan.FromSeconds(2),
                "The manual custom-game binding did not survive a cache reload.");
            var binding = reloaded.GetBindings().Single();
            Assert(ExecutableLearningService.IsManualCustomBinding(binding) &&
                   binding.SuccessfulSessions == 0,
                "A reloaded manual binding lost its marker or gained a fake session count.");
        }
    }

    private static void TestRgbSettings()
    {
        var settings = new TraySettings();
        Assert(!settings.DefaultRgbEnabled && settings.DefaultRgbColor == "#003791" &&
               settings.GameRgbColors != null && settings.GameRgbColors.Count == 0,
            "A fresh TraySettings must default to a disabled #003791 lightbar color with no per-game overrides.");

        Assert(TraySettings.NormalizeRgbHex("#003791") == "#003791" &&
               TraySettings.NormalizeRgbHex("a1b2c3") == "#A1B2C3" &&
               TraySettings.NormalizeRgbHex("  #AbCdEf  ") == "#ABCDEF" &&
               TraySettings.NormalizeRgbHex(null) == "" &&
               TraySettings.NormalizeRgbHex("") == "" &&
               TraySettings.NormalizeRgbHex("#12345") == "" &&
               TraySettings.NormalizeRgbHex("#1234567") == "" &&
               TraySettings.NormalizeRgbHex("12345g") == "" &&
               TraySettings.NormalizeRgbHex("#12 345") == "" &&
               TraySettings.NormalizeRgbHex("##003791") == "",
            "NormalizeRgbHex did not enforce the canonical #RRGGBB form.");

        byte r, g, b;
        Assert(TraySettings.TryParseRgbHex("#003791", out r, out g, out b) && r == 0 && g == 0x37 && b == 0x91,
            "TryParseRgbHex did not decode #003791.");
        Assert(TraySettings.TryParseRgbHex("a1B2c3", out r, out g, out b) && r == 0xA1 && g == 0xB2 && b == 0xC3,
            "TryParseRgbHex did not accept a bare hex color.");
        r = g = b = 7;
        Assert(!TraySettings.TryParseRgbHex("red", out r, out g, out b) && r == 0 && g == 0 && b == 0,
            "TryParseRgbHex accepted an invalid color or left stale components.");

        var colors = new TraySettings();
        colors.SetGameRgbColor("alphagame", "Alpha Game", "112233");
        Assert(colors.GameRgbColors.Count == 2 &&
               colors.GetGameRgbColor("alphagame") == "#112233" &&
               colors.GetGameRgbColor("ALPHAGAME") == "#112233" &&
               colors.GetGameRgbColor("Alpha Game") == "#112233" &&
               colors.GetGameRgbColor(" alpha game ") == "#112233" &&
               colors.GetGameRgbColor("unknown") == "" &&
               colors.GetGameRgbColor(null) == "" &&
               colors.GetGameRgbColor("") == "",
            "SetGameRgbColor did not store/read normalized and title aliases case-insensitively.");
        colors.SetGameRgbColor("alphagame", "Alpha Game", "#aabbcc");
        Assert(colors.GameRgbColors.Count == 2 &&
               colors.GetGameRgbColor("alphagame") == "#AABBCC" &&
               colors.GetGameRgbColor("Alpha Game") == "#AABBCC",
            "Updating a per-game RGB color duplicated aliases or lost the canonical value.");
        colors.SetGameRgbColor("alphagame", "Alpha Game", "not-a-color");
        Assert(colors.GameRgbColors.Count == 0 && colors.GetGameRgbColor("alphagame") == "" &&
               colors.GetGameRgbColor("Alpha Game") == "",
            "An invalid per-game RGB color did not remove the override and both aliases.");
        colors.SetGameRgbColor("alphagame", "Alpha Game", "#112233");
        colors.SetGameRgbColor("alphagame", "Alpha Game", "");
        Assert(colors.GameRgbColors.Count == 0,
            "An empty per-game RGB color did not remove the override and both aliases.");

        var serializer = new System.Web.Script.Serialization.JavaScriptSerializer();
        settings.DefaultRgbEnabled = true;
        settings.DefaultRgbColor = "#AABBCC";
        settings.SetGameRgbColor("betagame", "Beta Game", "#112233");
        var restored = serializer.Deserialize<TraySettings>(serializer.Serialize(settings));
        Assert(restored.DefaultRgbEnabled && restored.DefaultRgbColor == "#AABBCC" &&
               restored.GetGameRgbColor("betagame") == "#112233" &&
               restored.GetGameRgbColor("Beta Game") == "#112233",
            "RGB settings did not survive a serializer round-trip.");
        var missing = serializer.Deserialize<TraySettings>("{\"AutoDetectGames\":true}");
        Assert(!missing.DefaultRgbEnabled && missing.DefaultRgbColor == "#003791" &&
               missing.GameRgbColors != null && missing.GameRgbColors.Count == 0,
            "Missing RGB fields must fall back to the documented defaults.");

        var messy = serializer.Deserialize<TraySettings>(
            "{\"DefaultRgbEnabled\":true,\"DefaultRgbColor\":\"not-a-color\"," +
            "\"GameRgbColors\":{\"alphagame\":\"#112233\",\"Alpha Game\":\"aabbcc\"," +
            "\"betagame\":\"#12345\",\"broken\":\"#zzzzzz\",\"   \":\"#445566\",\"gammagame\":null}}");
        messy.NormalizeRgbSettings();
        Assert(messy.DefaultRgbColor == "#003791" &&
               messy.GameRgbColors != null && messy.GameRgbColors.Count == 2 &&
               messy.GetGameRgbColor("alphagame") == "#112233" &&
               messy.GetGameRgbColor("Alpha Game") == "#AABBCC" &&
               messy.GetGameRgbColor("betagame") == "" && messy.GetGameRgbColor("broken") == "" &&
               messy.GetGameRgbColor("gammagame") == "",
            "NormalizeRgbSettings did not restore defaults and drop malformed per-game colors.");
        var nullRgb = serializer.Deserialize<TraySettings>(
            "{\"DefaultRgbColor\":null,\"GameRgbColors\":null}");
        nullRgb.NormalizeRgbSettings();
        Assert(nullRgb.DefaultRgbColor == "#003791" && nullRgb.GameRgbColors != null &&
               nullRgb.GameRgbColors.Count == 0,
            "NormalizeRgbSettings did not null-guard the persisted RGB fields.");

        var cleanup = new TraySettings();
        Assert(cleanup.AddCustomGame(new CustomGame { Title = "Remove Me", Normalized = "removeme", Executable = @"D:\Games\Remove\Remove.exe" }) &&
               cleanup.AddCustomGame(new CustomGame { Title = "Keep Me", Normalized = "keepme", Executable = @"D:\Games\Keep\Keep.exe" }),
            "Could not create the RGB cleanup custom games.");
        cleanup.SetGameRgbColor("removeme", "Remove Me", "#112233");
        cleanup.SetGameRgbColor("keepme", "Keep Me", "#445566");
        Assert(cleanup.RemoveCustomGame("REMOVEME"),
            "RemoveCustomGame did not remove the custom game for RGB cleanup.");
        Assert(cleanup.GetGameRgbColor("removeme") == "" &&
               cleanup.GetGameRgbColor("Remove Me") == "" &&
               cleanup.GetGameRgbColor("keepme") == "#445566" &&
               cleanup.GetGameRgbColor("Keep Me") == "#445566" &&
               cleanup.GameRgbColors.Count == 2,
            "RemoveCustomGame did not clean both RGB aliases for the removed custom game.");

        var root = Path.GetFullPath(Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory, "..", "..", ".."));
        var source = File.ReadAllText(Path.Combine(
            root, "ApexSenseBridgeTray", "Models", "TraySettings.cs"), Encoding.UTF8);
        Assert(source.Contains("settings.NormalizeRgbSettings();") &&
               source.Contains("DefaultRgbColorHex = \"#003791\""),
            "TraySettings.Load() does not normalize the persisted RGB settings.");
    }

    private static void TestRgbBridgeArguments()
    {
        var builder = typeof(EngineSessionManager).GetMethod("BuildArguments", BindingFlags.Static | BindingFlags.NonPublic);
        Assert(builder != null, "EngineSessionManager.BuildArguments was not found.");
        Func<TraySettings, string, string> build = (settings, gameTitle) =>
            (string)builder.Invoke(null, new object[] { "standard", settings, 2, gameTitle });
        string stateFileArgument = " --lightbar-state-file \"" + LightbarIdleService.StateFilePath + "\"";

        var plain = new TraySettings();
        string baseline = build(plain, "Alpha Game");
        Assert(!baseline.Contains("--lightbar-default-color") && !baseline.Contains("--lightbar-game-color") &&
               !baseline.Contains("--lightbar-state-file"),
            "An unconfigured RGB setup must not add lightbar color or state-file arguments.");
        Assert(baseline.Contains("--controller-calibration apex5:") &&
               baseline.Contains("--touchpad-stick-buttons "),
            "The RGB change dropped existing bridge arguments.");

        var defaults = new TraySettings { DefaultRgbEnabled = true, DefaultRgbColor = "a1b2c3" };
        defaults.GetControllerCalibration("apex5").SyncLightbar = false;
        string defaultArgs = build(defaults, "Alpha Game");
        Assert(defaultArgs.Contains(" --lightbar-default-color A1B2C3") &&
               !defaultArgs.Contains("--lightbar-game-color") &&
               !defaultArgs.Contains("#A1B2C3") &&
               defaultArgs.Contains(stateFileArgument) &&
               defaultArgs.IndexOf(" --lightbar-default-color ", StringComparison.Ordinal) >
               defaultArgs.IndexOf("--controller-calibration apex6:", StringComparison.Ordinal),
            "An enabled default RGB color was not passed after the calibration args, or the SyncLightbar toggle gated it.");

        defaults.DefaultRgbColor = "#003791";
        string hashArgs = build(defaults, "Alpha Game");
        Assert(hashArgs.Contains(" --lightbar-default-color 003791") &&
               !hashArgs.Contains("--lightbar-default-color #"),
            "A #RRGGBB default color must be sent as bare uppercase RRGGBB.");

        defaults.DefaultRgbColor = "red";
        string invalidDefault = build(defaults, "Alpha Game");
        Assert(!invalidDefault.Contains("--lightbar-default-color"),
            "An invalid default RGB color was passed to the bridge.");
        Assert(invalidDefault.Contains(stateFileArgument),
            "An enabled default RGB policy must still pass the live state file when its color is invalid.");
        defaults.DefaultRgbEnabled = false;
        defaults.DefaultRgbColor = "#A1B2C3";
        string disabledDefault = build(defaults, "Alpha Game");
        Assert(!disabledDefault.Contains("--lightbar-default-color") &&
               !disabledDefault.Contains("--lightbar-state-file"),
            "A disabled default RGB color without per-game colors was passed to the bridge.");

        var perGame = new TraySettings();
        perGame.GetControllerCalibration("apex5").SyncLightbar = false;
        perGame.GetControllerCalibration("apex6").SyncLightbar = false;
        perGame.SetGameRgbColor("alphagame", "Alpha Game", "112233");
        string alphaArgs = build(perGame, "Alpha Game");
        Assert(alphaArgs.Contains(" --lightbar-game-color 112233") &&
               alphaArgs.Contains(stateFileArgument) &&
               !alphaArgs.Contains("--lightbar-default-color"),
            "The active game's per-game RGB override or the live state file was not passed to the bridge.");
        string otherArgs = build(perGame, "Other Game");
        Assert(!otherArgs.Contains("--lightbar-game-color") &&
               otherArgs.Contains(stateFileArgument),
            "A per-game RGB policy must pass the live state file to any session without leaking the active game color.");
        string manualArgs = build(perGame, "Forced manual bridge");
        Assert(!manualArgs.Contains("--lightbar-game-color") &&
               manualArgs.Contains(stateFileArgument),
            "A manual bridge session (generic session title) must still pass the live state file for the running game.");
        perGame.SetGameRgbColor("alphagame", "Alpha Game", "not-a-color");
        string removedArgs = build(perGame, "Alpha Game");
        Assert(!removedArgs.Contains("--lightbar-game-color") &&
               !removedArgs.Contains("--lightbar-state-file"),
            "An invalid per-game RGB override was passed to the bridge, or the state file stayed after the policy was removed.");

        // A color stored only under the normalized identity must still resolve
        // when StartSession passes the display title.
        var normalizedOnly = new TraySettings();
        normalizedOnly.GameRgbColors = new Dictionary<string, string> { { "alphagame", "#445566" } };
        string normalizedArgs = build(normalizedOnly, "Alpha Game");
        Assert(normalizedArgs.Contains(" --lightbar-game-color 445566") &&
               normalizedArgs.Contains(stateFileArgument),
            "The per-game lookup did not resolve the display title to a normalized-keyed color, or dropped the state file.");

        var both = new TraySettings
        {
            DefaultRgbEnabled = true,
            DefaultRgbColor = "#003791"
        };
        both.GetControllerCalibration("apex5").SyncLightbar = false;
        both.GetControllerCalibration("apex6").SyncLightbar = false;
        both.SetGameRgbColor("alphagame", "Alpha Game", "#AABBCC");
        string bothArgs = build(both, "Alpha Game");
        int defaultIndex = bothArgs.IndexOf(" --lightbar-default-color 003791", StringComparison.Ordinal);
        int gameIndex = bothArgs.IndexOf(" --lightbar-game-color AABBCC", StringComparison.Ordinal);
        int stateIndex = bothArgs.IndexOf(" --lightbar-state-file \"", StringComparison.Ordinal);
        int calibrationIndex = bothArgs.IndexOf("--controller-calibration apex6:", StringComparison.Ordinal);
        Assert(defaultIndex > calibrationIndex && gameIndex > defaultIndex && stateIndex > gameIndex,
            "Default, per-game and state-file RGB arguments must be appended after the calibration args in a stable order.");
        Assert(bothArgs.Contains("--lightbar-default-color 003791") &&
               bothArgs.Contains("--lightbar-game-color AABBCC") &&
               bothArgs.Contains(stateFileArgument),
            "Default, per-game and state-file RGB arguments must be able to coexist.");
    }

    private static void TestLightbarIdleStateText(string testRoot)
    {
        const string catalogJson = "{\"games\":[" +
            "{\"title\":\"Alpha Game\",\"normalized\":\"alphagame\",\"profile\":\"standard\",\"steamAppId\":1101,\"steamAppIdVerified\":true,\"executables\":[\"AlphaGame.exe\",\"AlphaLauncher.exe\"]}," +
            "{\"title\":\"Beta Game\",\"normalized\":\"betagame\",\"profile\":\"standard\",\"steamAppId\":1102,\"steamAppIdVerified\":true,\"executables\":[\"Beta.exe\"]}," +
            "{\"title\":\"Gamma Game\",\"normalized\":\"gammagame\",\"profile\":\"standard\",\"steamAppId\":1103,\"steamAppIdVerified\":true,\"executables\":[\"Gamma.exe\"]}," +
            "{\"title\":\"GTA 6\",\"normalized\":\"gta6\",\"profile\":\"standard\",\"steamAppId\":1105,\"steamAppIdVerified\":true,\"executables\":[\"GTA6.exe\"]}," +
            "{\"title\":\"Learned Game\",\"normalized\":\"learnedgame\",\"profile\":\"standard\",\"steamAppId\":1104,\"steamAppIdVerified\":true,\"executables\":[\"LearnedGame.exe\"]}" +
            "]}";
        var games = CreateGameList(catalogJson);
        Func<TraySettings, ExecutableLearningService, string> buildState = (settings, learning) =>
        {
            games.SetCustomGames(settings.GetCustomGames());
            using (var service = new LightbarIdleService(settings, games, learning))
                return service.BuildStateText();
        };
        Func<TraySettings, ExecutableLearningService, Func<string>, string> buildStateWithProvider =
            (settings, learning, provider) =>
            {
                games.SetCustomGames(settings.GetCustomGames());
                using (var service = new LightbarIdleService(settings, games, learning, provider))
                    return service.BuildStateText();
            };

        var empty = new TraySettings();
        Assert(buildState(empty, null) == "",
            "A fresh profile with no RGB settings must not produce helper state.");
        Assert(buildStateWithProvider(empty, null, () => "GTA 6") == "",
            "A running game without any RGB policy must not produce helper state.");

        var defaultOnly = new TraySettings { DefaultRgbEnabled = true, DefaultRgbColor = "a1b2c3" };
        defaultOnly.GetControllerCalibration("apex5").LightbarBrightnessPercent = 30;
        defaultOnly.GetControllerCalibration("apex6").LightbarBrightnessPercent = 80;
        string defaultState = buildState(defaultOnly, null);
        Assert(defaultState == "version=1\ndefaultEnabled=1\ndefault=A1B2C3\napex5Brightness=30\napex6Brightness=80\ngameRunning=0\n",
            "Default-only lightbar state is wrong: " + defaultState.Replace("\n", "\\n"));

        var plainDefault = new TraySettings { DefaultRgbEnabled = true };
        string plainState = buildState(plainDefault, null);
        Assert(plainState.Contains("default=003791\n") &&
               plainState.Contains("apex5Brightness=100\n") &&
               plainState.Contains("apex6Brightness=100\n") &&
               plainState.Contains("gameRunning=0\n") &&
               !plainState.Contains("activeGameColor="),
            "Missing calibrations must default to full brightness, #003791 and gameRunning=0.");

        var clamped = new TraySettings { DefaultRgbEnabled = true, DefaultRgbColor = "#112233" };
        clamped.ControllerCalibrations = new Dictionary<string, ControllerCalibration>
        {
            { "apex5", new ControllerCalibration { LightbarBrightnessPercent = 250 } },
            { "apex6", new ControllerCalibration { LightbarBrightnessPercent = -7 } }
        };
        string clampedState = buildState(clamped, null);
        Assert(clampedState.Contains("apex5Brightness=100\n") &&
               clampedState.Contains("apex6Brightness=0\n"),
            "The lightbar brightness values were not clamped to 0..100.");

        var catalogState = new TraySettings();
        catalogState.SetGameRgbColor("gammagame", "Gamma Game", "#334455");
        catalogState.SetGameRgbColor("alphagame", "Alpha Game", "112233");
        string state = buildState(catalogState, null);
        Assert(state.Contains("defaultEnabled=0\n") && state.Contains("default=003791\n"),
            "A disabled default color must still be written when a usable game line exists.");
        Assert(state.Contains("game=112233|AlphaGame.exe|AlphaLauncher.exe\n"),
            "The catalog executable filenames were not emitted for the per-game color: " +
            state.Replace("\n", "\\n"));
        Assert(state.Contains("game=334455|Gamma.exe\n"),
            "The second configured game did not produce its own line.");
        Assert(state.Contains("gameRunning=0\n") && !state.Contains("activeGameColor="),
            "Without a running game the state must set gameRunning=0 and omit activeGameColor.");
        Assert(state.Split('\n').Count(line => line.StartsWith("game=112233|", StringComparison.Ordinal)) == 1,
            "The normalized/title aliases produced duplicate game lines.");
        int alphaIndex = state.IndexOf("game=112233|", StringComparison.Ordinal);
        int gammaIndex = state.IndexOf("game=334455|", StringComparison.Ordinal);
        Assert(alphaIndex > 0 && gammaIndex > alphaIndex,
            "Game lines are not sorted deterministically by canonical game identity.");

        string unconfiguredRunning = buildStateWithProvider(catalogState, null, () => "Beta Game");
        Assert(unconfiguredRunning.Contains("gameRunning=1\n") &&
               !unconfiguredRunning.Contains("activeGameColor=") &&
               unconfiguredRunning.Contains("game=112233|AlphaGame.exe|AlphaLauncher.exe\n"),
            "A running game without an RGB override must set gameRunning=1 without an activeGameColor line.");
        string activeWithoutDefault = buildStateWithProvider(catalogState, null, () => "Alpha Game");
        Assert(activeWithoutDefault.Contains("defaultEnabled=0\n") &&
               activeWithoutDefault.Contains("gameRunning=1\n") &&
               activeWithoutDefault.Contains("activeGameColor=112233\n"),
            "A running per-game color must be emitted even when the default RGB toggle is off.");

        var syncOn = new TraySettings { DefaultRgbEnabled = true };
        syncOn.GetControllerCalibration("apex5").SyncLightbar = true;
        syncOn.GetControllerCalibration("apex6").SyncLightbar = true;
        Assert(buildState(syncOn, null).Contains("defaultEnabled=1\n"),
            "The idle lightbar state must not depend on the SyncLightbar toggle.");

        var badDefault = new TraySettings { DefaultRgbEnabled = true, DefaultRgbColor = "bad" };
        badDefault.SetGameRgbColor("betagame", "Beta Game", "#112233");
        string badDefaultState = buildState(badDefault, null);
        Assert(badDefaultState.Contains("defaultEnabled=0\n") &&
               !badDefaultState.Contains("default=") &&
               badDefaultState.Contains("game=112233|Beta.exe\n"),
            "An invalid default color with a valid per-game color must disable the default without dropping game lines.");

        string learnedRoot = Path.Combine(testRoot, "rgb-idle-learning");
        Directory.CreateDirectory(learnedRoot);
        string cachePath = Path.Combine(learnedRoot, "learned_executables.json");
        using (var learning = new ExecutableLearningService(cachePath, TimeSpan.Zero))
        {
            Assert(learning.EnsureManualBinding(@"D:\Games\Learned\LearnedGame.exe", "Learned Game", "learnedgame"),
                "Could not seed the learned RGB test binding.");
            var mixed = new TraySettings();
            mixed.SetGameExecutable("betagame", @"E:\Games\Beta\Beta.exe");
            mixed.SetGameRgbColor("betagame", "Beta Game", "#AABBCC");
            mixed.SetGameRgbColor("learnedgame", "Learned Game", "#00FF00");
            string mixedState = buildState(mixed, learning);
            Assert(mixedState.Contains("game=AABBCC|E:\\Games\\Beta\\Beta.exe|Beta.exe\n"),
                "The configured settings executable was not emitted before the catalog filename.");
            Assert(mixedState.Contains("game=00FF00|D:\\Games\\Learned\\LearnedGame.exe|LearnedGame.exe\n"),
                "The learned binding path was not emitted before the catalog filename.");
        }

        var customSettings = new TraySettings();
        Assert(customSettings.AddCustomGame(new CustomGame
        {
            Title = "My Custom",
            Normalized = "mycustom",
            Executable = @"D:\Games\Custom\MyCustom.exe"
        }), "Could not add the custom game for the RGB state test.");
        customSettings.SetGameRgbColor("mycustom", "My Custom", "#445566");
        string customState = buildState(customSettings, null);
        Assert(customState.Contains("game=445566|D:\\Games\\Custom\\MyCustom.exe\n"),
            "The custom game executable was not emitted in the lightbar state.");
        Assert(customState.Split('\n').Count(line => line.StartsWith("game=445566|", StringComparison.Ordinal)) == 1,
            "The custom game's normalized/title aliases produced duplicate game lines.");
        string runningCustomState = buildStateWithProvider(customSettings, null, () => "My Custom");
        Assert(runningCustomState.Contains("gameRunning=1\n") &&
               runningCustomState.Contains("activeGameColor=445566\n"),
            "A running custom game title did not resolve its per-game active color.");

        // The motivating case: a manual bridge runs under its generic title
        // while GTA 6 is actually running; the state file must carry its blue.
        var gtaSettings = new TraySettings { DefaultRgbEnabled = true, DefaultRgbColor = "#003791" };
        gtaSettings.SetGameRgbColor("gta6", "GTA 6", "#00007C");
        string gtaState = buildStateWithProvider(gtaSettings, null, () => "GTA 6");
        Assert(gtaState.Contains("gameRunning=1\n") &&
               gtaState.Contains("activeGameColor=00007C\n") &&
               !gtaState.Contains("activeGameColor=#") &&
               gtaState.Contains("game=00007C|GTA6.exe\n"),
            "The running GTA 6 game did not emit gameRunning=1 and its bare activeGameColor: " +
            gtaState.Replace("\n", "\\n"));
        int brightnessLine = gtaState.IndexOf("apex6Brightness=", StringComparison.Ordinal);
        int runningLine = gtaState.IndexOf("gameRunning=", StringComparison.Ordinal);
        int activeLine = gtaState.IndexOf("activeGameColor=", StringComparison.Ordinal);
        int gameLine = gtaState.IndexOf("game=00007C|", StringComparison.Ordinal);
        Assert(brightnessLine >= 0 && runningLine > brightnessLine && activeLine > runningLine &&
               gameLine > activeLine,
            "gameRunning/activeGameColor must sit after brightness and before game lines.");

        var normalizedRunning = new TraySettings { DefaultRgbEnabled = true };
        normalizedRunning.GameRgbColors = new Dictionary<string, string> { { "gta6", "#00007C" } };
        Assert(buildStateWithProvider(normalizedRunning, null, () => "GTA 6").Contains("activeGameColor=00007C\n"),
            "A running display title must resolve a per-game color stored only under its normalized identity.");

        string whitespaceRunning = buildStateWithProvider(gtaSettings, null, () => "   ");
        Assert(whitespaceRunning.Contains("gameRunning=0\n") &&
               !whitespaceRunning.Contains("activeGameColor="),
            "A whitespace running-game title must behave like no running game.");
        string throwingRunning = buildStateWithProvider(gtaSettings, null,
            () => { throw new InvalidOperationException("running game probe failed"); });
        Assert(throwingRunning.Contains("gameRunning=0\n") &&
               !throwingRunning.Contains("activeGameColor=") &&
               throwingRunning.Contains("default=003791\n"),
            "A throwing running-game provider must be ignored without dropping the rest of the state.");
        string nullRunning = buildStateWithProvider(gtaSettings, null, () => null);
        Assert(nullRunning.Contains("gameRunning=0\n") &&
               !nullRunning.Contains("activeGameColor="),
            "A null running-game title must behave like no running game.");

        var junk = new TraySettings();
        junk.GameExecutables = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "junkgame", "D:\\Games\\Bad|Name.exe" },
            { "junkgame2", "D:\\Games\\Bad\r\nName.exe" },
            { "junkgame3", "   " }
        };
        junk.GameRgbColors = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "junkgame", "#112233" },
            { "junkgame2", "#223344" },
            { "junkgame3", "#334455" }
        };
        Assert(buildState(junk, null) == "",
            "Games whose only executable patterns are empty/|/newline values must be skipped.");

        var badColors = new TraySettings();
        badColors.GameRgbColors = new Dictionary<string, string>
        {
            { "alphagame", "#zzzzzz" },
            { "betagame", "#12345" },
            { "gammagame", null }
        };
        Assert(buildState(badColors, null) == "",
            "Malformed per-game RGB colors must be ignored.");

        var noPatterns = new TraySettings();
        noPatterns.SetGameRgbColor("unknown game", "Unknown Game", "#112233");
        Assert(buildState(noPatterns, null) == "",
            "A valid color without any executable patterns must not produce a game line or helper state.");
        Assert(buildStateWithProvider(noPatterns, null, () => "Unknown Game") == "",
            "A running game without a usable state rule must not produce helper state.");
    }

    private static void TestLightbarIdleWiringContract()
    {
        var root = Path.GetFullPath(Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory, "..", "..", ".."));
        var app = File.ReadAllText(Path.Combine(root, "ApexSenseBridgeTray", "App.xaml.cs"), Encoding.UTF8);
        var service = File.ReadAllText(Path.Combine(root, "ApexSenseBridgeTray", "Services", "LightbarIdleService.cs"), Encoding.UTF8);
        var engine = File.ReadAllText(Path.Combine(root, "ApexSenseBridgeTray", "Services", "EngineSessionManager.cs"), Encoding.UTF8);
        var traySettingsSource = File.ReadAllText(Path.Combine(root, "ApexSenseBridgeTray", "Models", "TraySettings.cs"), Encoding.UTF8);
        var trayProject = File.ReadAllText(Path.Combine(root, "ApexSenseBridgeTray", "ApexSenseBridgeTray.csproj"), Encoding.UTF8);
        var testProject = File.ReadAllText(Path.Combine(root, "tests", "ApexSenseBridgeTray.LearningTests.csproj"), Encoding.UTF8);

        int fieldIndex = app.IndexOf("private LightbarIdleService lightbarIdleService;", StringComparison.Ordinal);
        int learnIndex = app.IndexOf("learningService.InitializeAsync();", StringComparison.Ordinal);
        int createIndex = app.IndexOf("new LightbarIdleService(settings, gameListService, learningService, GetLightbarRunningGameTitle)", StringComparison.Ordinal);
        int startIndex = app.IndexOf("lightbarIdleService.Start();", StringComparison.Ordinal);
        int monitorIndex = app.IndexOf("monitorService = new ProcessMonitorService(", StringComparison.Ordinal);
        const string disposeCall = "lightbarIdleService.Dispose();";
        int disposeCount = (app.Length - app.Replace(disposeCall, "").Length) / disposeCall.Length;
        Assert(fieldIndex >= 0 && learnIndex >= 0 && monitorIndex >= 0 && createIndex > learnIndex &&
               createIndex > monitorIndex && startIndex > createIndex && disposeCount >= 2,
            "App does not create (after monitorService/learning), start and dispose the LightbarIdleService in both cleanup paths.");
        Assert(trayProject.Contains("<Compile Include=\"Services\\LightbarIdleService.cs\" />") &&
               testProject.Contains("<Compile Include=\"..\\ApexSenseBridgeTray\\Services\\LightbarIdleService.cs\">") &&
               testProject.Contains("<Link>Production\\LightbarIdleService.cs</Link>"),
            "LightbarIdleService.cs is not compiled by the Tray and learning-test projects.");

        int providerStart = app.IndexOf("private string GetLightbarRunningGameTitle()", StringComparison.Ordinal);
        int providerEnd = providerStart >= 0
            ? app.IndexOf("internal void RefreshDockProfileSync()", providerStart, StringComparison.Ordinal)
            : -1;
        string provider = providerStart >= 0 && providerEnd > providerStart
            ? app.Substring(providerStart, providerEnd - providerStart)
            : string.Empty;
        Assert(provider.Contains("BridgeSession.ReadActiveSession()") &&
               provider.Contains("LocalizationManager.Get(\"Loc_ManualBridgeGameTitle\")") &&
               provider.Contains("TryGetRunningGameWindow") &&
               provider.Contains("catch") &&
               provider.Contains("return null;"),
            "App's running-game provider does not prefer the auto-session title and fall back to the running game window.");

        Assert(LightbarIdleService.StateFilePath ==
               Path.Combine(TriggerStudioPaths.DataDirectory, "lightbar_idle_state.txt") &&
               LightbarIdleService.StopFilePath ==
               Path.Combine(TriggerStudioPaths.DataDirectory, "lightbar_idle.stop"),
            "The lightbar idle state/stop files are not in the shared data directory.");
        Assert(LightbarIdleService.BuildHelperArguments(4321, @"C:\Data\lightbar_idle.stop", @"C:\Data\lightbar_idle_state.txt") ==
               "lightbar-idle --owner-pid 4321 --stop-file \"C:\\Data\\lightbar_idle.stop\" --state-file \"C:\\Data\\lightbar_idle_state.txt\" --poll-ms 500",
            "The lightbar-idle helper command line does not match the engine contract.");
        Assert(service.Contains("InstallLocator.ResolveHelper(\"ApexSenseBridgeRGB.exe\")") &&
               service.Contains("CreateNoWindow = true") &&
               service.Contains("Process.GetCurrentProcess().Id") &&
               service.Contains("--poll-ms 500") &&
               service.Contains("[LightbarIdle]") &&
               service.Contains("new UTF8Encoding(false)") &&
               service.Contains("File.Replace(") &&
               service.Contains("WaitForExit(2000)") &&
               service.Contains("Kill()") &&
               service.Contains("stateTimer.Change(1000, 1000)") &&
               service.Contains("restartTimer.Change(3000, 5000)") &&
               service.Contains("internal string BuildStateText()") &&
               service.Contains("lightbar_idle_state.txt") &&
               service.Contains("lightbar_idle.stop"),
            "The lightbar-idle supervisor does not implement the expected lifecycle contract.");
        Assert(service.Contains("Func<string> runningGameTitleProvider = null") &&
               service.Contains("runningGameTitleProvider") &&
               service.Contains("ReadRunningGameTitle") &&
               service.Contains("gameRunning=") &&
               service.Contains("activeGameColor="),
            "LightbarIdleService does not expose the running-game provider or the live policy state lines.");
        Assert(engine.Contains("BuildLightbarColorArguments(settings, gameTitle)") &&
               engine.Contains("--lightbar-default-color") &&
               engine.Contains("--lightbar-game-color") &&
               engine.Contains("--lightbar-state-file") &&
               engine.Contains("LightbarIdleService.StateFilePath") &&
               engine.Contains("settings.DefaultRgbEnabled") &&
               engine.Contains("settings.GetGameRgbColor(gameTitle)"),
            "EngineSessionManager does not append the lightbar RGB or live state-file arguments.");
        Assert(traySettingsSource.Contains("settings.NormalizeRgbSettings();") &&
               traySettingsSource.Contains("if (GameRgbColors != null) RemoveDictionaryKeys(GameRgbColors, keys);"),
            "TraySettings does not normalize RGB settings on load or clean them with custom games.");
    }

    private static void TestRgbUiContract()
    {
        var root = Path.GetFullPath(Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory, "..", "..", ".."));
        var trayDir = Path.Combine(root, "ApexSenseBridgeTray");
        var xaml = File.ReadAllText(Path.Combine(trayDir, "GameListWindow.xaml"), Encoding.UTF8);
        var code = File.ReadAllText(Path.Combine(trayDir, "GameListWindow.xaml.cs"), Encoding.UTF8);
        var project = File.ReadAllText(Path.Combine(trayDir, "ApexSenseBridgeTray.csproj"), Encoding.UTF8);
        var pickerXamlPath = Path.Combine(trayDir, "RgbColorWindow.xaml");
        var pickerCodePath = Path.Combine(trayDir, "RgbColorWindow.xaml.cs");

        Assert(File.Exists(pickerXamlPath) && File.Exists(pickerCodePath),
            "The RGB color picker RgbColorWindow.xaml/.xaml.cs is missing.");
        var pickerXaml = File.ReadAllText(pickerXamlPath, Encoding.UTF8);
        var pickerCode = File.ReadAllText(pickerCodePath, Encoding.UTF8);

        // --- RgbColorWindow: modal chrome, presets, sliders, validation, result ---
        Assert(project.Contains("<Page Include=\"RgbColorWindow.xaml\">") &&
               project.Contains("<Compile Include=\"RgbColorWindow.xaml.cs\">") &&
               project.Contains("<DependentUpon>RgbColorWindow.xaml</DependentUpon>"),
            "RgbColorWindow.xaml/.xaml.cs are not registered in ApexSenseBridgeTray.csproj.");
        Assert(pickerXaml.Contains("x:Key=\"ColorCircleButton\"") &&
               pickerXaml.Contains("Tag=\"#003791\"") && pickerXaml.Contains("Tag=\"#00A2FF\"") &&
               pickerXaml.Contains("Tag=\"#FF2222\"") && pickerXaml.Contains("Tag=\"#00E676\"") &&
               pickerXaml.Contains("Tag=\"#FFB300\"") && pickerXaml.Contains("Tag=\"#9D4EDD\"") &&
               pickerXaml.Contains("Tag=\"#FFFFFF\"") &&
               pickerXaml.Contains("Click=\"OnColorPresetClick\"") &&
               pickerXaml.Contains("x:Name=\"SliderR\"") && pickerXaml.Contains("x:Name=\"SliderG\"") &&
               pickerXaml.Contains("x:Name=\"SliderB\"") && pickerXaml.Contains("x:Name=\"BoxColorPreview\"") &&
               pickerXaml.Contains("Minimum=\"0\"") && pickerXaml.Contains("Maximum=\"255\"") &&
               pickerXaml.Contains("x:Name=\"TxtHex\"") && pickerXaml.Contains("OnHexTextChanged") &&
               pickerXaml.Contains("x:Name=\"BtnOk\"") && pickerXaml.Contains("x:Name=\"BtnCancel\"") &&
               pickerXaml.Contains("Click=\"OnOkClick\"") && pickerXaml.Contains("Click=\"OnCancelClick\"") &&
               pickerXaml.Contains("PreviewKeyDown=\"OnPreviewKeyDown\"") &&
               pickerXaml.Contains("MouseLeftButtonDown=\"OnWindowDrag\"") &&
               pickerXaml.Contains("WindowStartupLocation=\"CenterOwner\"") &&
               pickerXaml.Contains("WindowStyle=\"None\"") &&
               pickerXaml.Contains("ConsoleWindowFrame") &&
               pickerXaml.Contains("Loc_RgbColorWindowTitle") && pickerXaml.Contains("Loc_RgbColorWindowHint") &&
               pickerXaml.Contains("Loc_RgbColorRed") && pickerXaml.Contains("Loc_RgbColorGreen") &&
               pickerXaml.Contains("Loc_RgbColorBlue") && pickerXaml.Contains("Loc_RgbColorHexInvalid") &&
               pickerXaml.Contains("Loc_BtnApplyRgb") && pickerXaml.Contains("Loc_Cancel"),
            "RgbColorWindow.xaml is missing presets, RGB sliders/preview, hex validation or modal chrome.");
        Assert(pickerCode.Contains("public string SelectedHex") &&
               pickerCode.Contains("public RgbColorWindow(string initialHex") &&
               pickerCode.Contains("TraySettings.NormalizeRgbHex") &&
               pickerCode.Contains("TraySettings.TryParseRgbHex") &&
               pickerCode.Contains("SelectedHex = normalized") &&
               pickerCode.Contains("Key.Escape") &&
               pickerCode.Contains("CloseWithResult(true)") &&
               pickerCode.Contains("DialogResult = result;") &&
               pickerCode.Contains("OnColorPresetClick") &&
               pickerCode.Contains("OnRgbSliderChanged") &&
               pickerCode.Contains("OnHexTextChanged") &&
               pickerCode.Contains("SetHexValid"),
            "RgbColorWindow.xaml.cs does not expose a normalized SelectedHex with OK/Cancel/Escape handling.");

        // --- Default RGB setting: rows, handlers and model visibility ---
        string[] defaultRgbNames =
        {
            "TileSettingDefaultRgb", "BadgeSettingDefaultRgb", "DotSettingDefaultRgb",
            "RowDefaultRgbColor", "SwatchDefaultRgbColor", "TxtDefaultRgbColor",
            "BtnDefaultRgbColor"
        };
        foreach (var name in defaultRgbNames)
            Assert(CountOf(xaml, "x:Name=\"" + name + "\"") == 1,
                "GameListWindow.xaml must declare " + name + " exactly once.");
        int brightnessIndex = xaml.IndexOf("x:Name=\"RowLightbarBrightness\"", StringComparison.Ordinal);
        int defaultToggleIndex = xaml.IndexOf("x:Name=\"TileSettingDefaultRgb\"", StringComparison.Ordinal);
        int defaultColorIndex = xaml.IndexOf("x:Name=\"RowDefaultRgbColor\"", StringComparison.Ordinal);
        int zoneEmulationIndex = xaml.IndexOf("x:Name=\"TileSettingZoneEmulation\"", StringComparison.Ordinal);
        Assert(brightnessIndex >= 0 && defaultToggleIndex > brightnessIndex &&
               defaultColorIndex > defaultToggleIndex && zoneEmulationIndex > defaultColorIndex,
            "The default RGB rows must sit directly under the lightbar rows in the settings column.");
        Assert(xaml.Contains("MouseLeftButtonDown=\"OnSettingDefaultRgbToggled\"") &&
               xaml.Contains("Click=\"OnDefaultRgbColorClick\"") &&
               xaml.Contains("ToolTip=\"{DynamicResource Loc_DefaultRgbHint}\"") &&
               xaml.Contains("ToolTip=\"{DynamicResource Loc_DefaultRgbColorHint}\"") &&
               xaml.Contains("Loc_DefaultRgbChooseColor") &&
               xaml.Contains("Loc_DefaultRgbColor}"),
            "The default RGB toggle/color row wiring or labels are missing from GameListWindow.xaml.");
        Assert(code.Contains("OnSettingDefaultRgbToggled") &&
               code.Contains("settings.DefaultRgbEnabled = !settings.DefaultRgbEnabled;") &&
               code.Contains("UpdateSettingToggle(BadgeSettingDefaultRgb, DotSettingDefaultRgb, settings.DefaultRgbEnabled)") &&
               code.Contains("TileSettingDefaultRgb.Visibility = TileSettingSyncLightbar.Visibility;") &&
               code.Contains("TileSettingDefaultRgb.IsEnabled = TileSettingSyncLightbar.IsEnabled;") &&
               code.Contains("RowDefaultRgbColor.Visibility = TileSettingSyncLightbar.Visibility;") &&
               code.Contains("RowDefaultRgbColor.IsEnabled = TileSettingSyncLightbar.IsEnabled;") &&
               code.Contains("UpdateRgbSettingViews();") &&
               code.Contains("ApplyRgbSwatch(SwatchDefaultRgbColor, TxtDefaultRgbColor, defaultColor);") &&
               code.Contains("settings.DefaultRgbColor = normalized;") &&
               code.Contains("new RgbColorWindow(current, LocalizationManager.Get(\"Loc_DefaultRgb\"))") &&
               code.Contains("OnDefaultRgbColorClick"),
            "Default RGB visibility, toggle/color handlers or swatch refresh are not wired in GameListWindow.xaml.cs.");

        int col1Start = code.IndexOf("private FrameworkElement[] GetSettingsCol1Items", StringComparison.Ordinal);
        int col1End = code.IndexOf("private FrameworkElement GetFocusedSettingsItem", StringComparison.Ordinal);
        Assert(col1Start >= 0 && col1End > col1Start,
            "GetSettingsCol1Items was not found in GameListWindow.xaml.cs.");
        string col1 = code.Substring(col1Start, col1End - col1Start);
        int col1Brightness = col1.IndexOf("RowLightbarBrightness", StringComparison.Ordinal);
        int col1DefaultToggle = col1.IndexOf("TileSettingDefaultRgb", StringComparison.Ordinal);
        int col1DefaultButton = col1.IndexOf("BtnDefaultRgbColor", StringComparison.Ordinal);
        Assert(col1Brightness >= 0 && col1DefaultToggle > col1Brightness && col1DefaultButton > col1DefaultToggle,
            "GetSettingsCol1Items must expose TileSettingDefaultRgb and BtnDefaultRgbColor after the lightbar rows.");
        int activateStart = code.IndexOf("private void ActivateCurrentItem()", StringComparison.Ordinal);
        int activateEnd = code.IndexOf("private void DeleteLearnedItemPrompt", StringComparison.Ordinal);
        string activate = activateStart >= 0 && activateEnd > activateStart
            ? code.Substring(activateStart, activateEnd - activateStart)
            : string.Empty;
        Assert(activate.Contains("item == TileSettingDefaultRgb") &&
               activate.Contains("OnSettingDefaultRgbToggled") &&
               activate.Contains("item == BtnDefaultRgbColor") &&
               activate.Contains("OnDefaultRgbColorClick"),
            "Gamepad activation does not dispatch the default RGB toggle/color button.");

        // --- Per-game RGB in the shared detail panel ---
        string[] gameRgbNames =
        {
            "PnlGameRgb", "TileGameRgb", "BadgeGameRgb", "DotGameRgb", "RowGameRgbColor",
            "SwatchGameRgbColor", "TxtGameRgbColor", "BtnGameRgbColor"
        };
        foreach (var name in gameRgbNames)
            Assert(CountOf(xaml, "x:Name=\"" + name + "\"") == 1,
                "GameListWindow.xaml must declare " + name + " exactly once.");
        Assert(!xaml.Contains("x:Name=\"TxtDefaultRgbHint\"") &&
               !xaml.Contains("x:Name=\"TxtGameRgbHint\"") &&
               !code.Contains("TxtDefaultRgbHint") && !code.Contains("TxtGameRgbHint"),
            "The visible RGB color descriptions under the default and per-game controls must be removed (including Learned files).");
        int detailIndex = xaml.IndexOf("x:Name=\"DetailPanel\"", StringComparison.Ordinal);
        int gameRgbIndex = xaml.IndexOf("x:Name=\"PnlGameRgb\"", StringComparison.Ordinal);
        int learnedHostIndex = xaml.IndexOf("x:Name=\"LearnedDetailHost\"", StringComparison.Ordinal);
        int excludeIndex = xaml.IndexOf("x:Name=\"BtnDetailToggleExclude\"", StringComparison.Ordinal);
        Assert(detailIndex >= 0 && gameRgbIndex > detailIndex && gameRgbIndex < learnedHostIndex &&
               excludeIndex > gameRgbIndex,
            "The per-game RGB section must live inside the shared DetailPanel before the exclude button.");
        Assert(xaml.Contains("MouseLeftButtonDown=\"OnGameRgbToggleClick\"") &&
               xaml.Contains("Click=\"OnGameRgbColorClick\"") &&
               xaml.Contains("ToolTip=\"{DynamicResource Loc_GameRgbHint}\"") &&
               xaml.Contains("Loc_GameRgbColor") && xaml.Contains("Loc_GameRgbChooseColor") &&
               xaml.Contains("Text=\"{DynamicResource Loc_GameRgb}\""),
            "The per-game RGB toggle/color row wiring or labels are missing from GameListWindow.xaml.");
        int detailStart = code.IndexOf("private void UpdateDetailPane()", StringComparison.Ordinal);
        int detailEnd = code.IndexOf("private void OnDetailCoverPropertyChanged", StringComparison.Ordinal);
        string detail = detailStart >= 0 && detailEnd > detailStart
            ? code.Substring(detailStart, detailEnd - detailStart)
            : string.Empty;
        Assert(detail.Contains("UpdateGameRgbPanel();") &&
               code.Contains("private void UpdateGameRgbPanel()") &&
               code.Contains("string color = settings.GetGameRgbColor(game.Normalized);") &&
               code.Contains("PnlGameRgb.Visibility = Visibility.Collapsed;") &&
               code.Contains("RowGameRgbColor.Visibility = hasColor ? Visibility.Visible : Visibility.Collapsed;") &&
               code.Contains("UpdateSettingToggle(BadgeGameRgb, DotGameRgb, hasColor);") &&
               code.Contains("ApplyRgbSwatch(SwatchGameRgbColor, TxtGameRgbColor, color);"),
            "UpdateDetailPane does not refresh the shared per-game RGB panel safely.");
        Assert(code.Contains("private void OnGameRgbToggleClick") &&
               code.Contains("settings.SetGameRgbColor(game.Normalized, game.Title, string.Empty);") &&
               code.Contains("settings.SetGameRgbColor(game.Normalized, game.Title, normalized);") &&
               code.Contains("string starting = TraySettings.NormalizeRgbHex(settings.DefaultRgbColor);") &&
               code.Contains("TraySettings.DefaultRgbColorHex") &&
               code.Contains("new RgbColorWindow(current, game.Title)") &&
               code.Contains("OnGameRgbColorClick"),
            "The per-game RGB toggle/color handlers are missing or do not persist through SetGameRgbColor.");

        // --- 1.2.5 fix regression guards ---
        Assert(xaml.Contains("Click=\"OnLearnedSelectionChanged\"") &&
               code.Contains("private void OnLearnedSelectionChanged"),
            "The learned bulk-selection checkbox handler must stay wired.");

        // --- Localization: all 9 languages, same key set, valid JSON, RU translated ---
        string[] newKeys =
        {
            "Loc_DefaultRgb", "Loc_DefaultRgbHint", "Loc_DefaultRgbColor", "Loc_DefaultRgbColorHint",
            "Loc_DefaultRgbChooseColor", "Loc_GameRgb", "Loc_GameRgbHint", "Loc_GameRgbColor",
            "Loc_GameRgbChooseColor", "Loc_RgbColorWindowTitle", "Loc_RgbColorWindowHint",
            "Loc_RgbColorRed", "Loc_RgbColorGreen", "Loc_RgbColorBlue", "Loc_RgbColorHexInvalid"
        };
        var serializer = new System.Web.Script.Serialization.JavaScriptSerializer();
        var languageDir = Path.Combine(trayDir, "Resources", "Languages");
        Dictionary<string, object> enDict = null;
        Dictionary<string, object> ruDict = null;
        var baselineKeys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var language in new[] { "en", "ru", "es", "fr", "ja", "ko", "pt", "vi", "zh" })
        {
            var json = File.ReadAllText(Path.Combine(languageDir, language + ".json"), Encoding.UTF8);
            Dictionary<string, object> dict = null;
            try { dict = serializer.Deserialize<Dictionary<string, object>>(json); }
            catch { dict = null; }
            Assert(dict != null, "Language " + language + " is not valid JSON.");
            if (language == "en")
            {
                enDict = dict;
                baselineKeys = new HashSet<string>(dict.Keys, StringComparer.Ordinal);
            }
            else
            {
                Assert(dict.Count == baselineKeys.Count && baselineKeys.All(dict.ContainsKey),
                    "Language " + language + " does not have the same key set as en.json.");
            }
            foreach (var key in newKeys)
            {
                Assert(dict.ContainsKey(key) && !string.IsNullOrWhiteSpace(Convert.ToString(dict[key])),
                    "Language " + language + " is missing the 1.2.5 RGB key " + key);
            }
            if (language == "ru") ruDict = dict;
        }
        foreach (var key in newKeys)
        {
            Assert(ruDict != null && enDict != null &&
                   !string.Equals(Convert.ToString(ruDict[key]), Convert.ToString(enDict[key]), StringComparison.Ordinal),
                "Russian localization for " + key + " was not translated.");
        }
    }

    private static int CountOf(string text, string value)
    {
        if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(value)) return 0;
        int count = 0;
        int index = 0;
        while ((index = text.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += value.Length;
        }
        return count;
    }


    private static void Assert(bool condition, string message)
    {
        assertions++;
        if (!condition) throw new InvalidOperationException(message);
    }
}
