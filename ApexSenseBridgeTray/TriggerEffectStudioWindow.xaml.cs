using ApexSenseBridgeTray.Common;
using ApexSenseBridgeTray.Models;
using ApexSenseBridgeTray.Services;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace ApexSenseBridgeTray
{
    // Dropdown item for a vibration section: its text and the exact colour the
    // section uses on the trigger timeline.
    public sealed class TriggerVibrationSegmentChoice
    {
        public string Text { get; set; }
        public Brush Brush { get; set; }
        public override string ToString() { return Text; }
    }

    internal enum TriggerEditorPresetKind
    {
        Resistance,
        Snap,
        Pulsation,
        Bow
    }

    // A preset chip in the Trigger Editor palette. Mapping mirrors Controller
    // Test exactly (VirtualDualSenseProtocol.NormalizeTriggerMode):
    //   Snap/weapon presets -> click effect "Выстрел" (native Apex6ImpactShape)
    //   machinegun/rifle/smg/lmg -> 130 Hz vibration (native 0x26)
    //   resistance -> nine-zone Feedback ramp (native 0x21)
    //   pulsation -> 130 Hz vibration; bow -> linear ramp + Snap (native 0x22)
    internal sealed class TriggerEditorPreset
    {
        public string Id;
        public string NameKey;
        public TriggerEditorPresetKind Kind;
        public bool IsWeapon;
        public int DefaultStartRaw = 80;
    }

    internal static class TriggerEditorPresets
    {
        public static readonly IReadOnlyList<TriggerEditorPreset> All = new[]
        {
            new TriggerEditorPreset { Id = "mode:resistance", NameKey = "Loc_TriggerModeResistance", Kind = TriggerEditorPresetKind.Resistance },
            new TriggerEditorPreset { Id = "mode:snap", NameKey = "Loc_TriggerModeWeapon", Kind = TriggerEditorPresetKind.Snap },
            new TriggerEditorPreset { Id = "mode:pulsation", NameKey = "Loc_TriggerModeVibration", Kind = TriggerEditorPresetKind.Pulsation },
            new TriggerEditorPreset { Id = "mode:bow", NameKey = "Loc_TriggerModeBow", Kind = TriggerEditorPresetKind.Bow },
            // Controller Test normalises these four weapon names to its vibration mode (0x26).
            new TriggerEditorPreset { Id = "weapon:machinegun", NameKey = "Loc_TriggerPresetMachineGun", Kind = TriggerEditorPresetKind.Pulsation, IsWeapon = true },
            new TriggerEditorPreset { Id = "weapon:rifle", NameKey = "Loc_TriggerPresetRifle", Kind = TriggerEditorPresetKind.Pulsation, IsWeapon = true },
            new TriggerEditorPreset { Id = "weapon:smg", NameKey = "Loc_TriggerPresetSubmachineGun", Kind = TriggerEditorPresetKind.Pulsation, IsWeapon = true },
            new TriggerEditorPreset { Id = "weapon:lmg", NameKey = "Loc_TriggerPresetLightMachineGun", Kind = TriggerEditorPresetKind.Pulsation, IsWeapon = true },
            // The other eight weapon names normalise to Controller Test's weapon (Snap) mode (0x25).
            new TriggerEditorPreset { Id = "weapon:pistol", NameKey = "Loc_TriggerPresetPistol", Kind = TriggerEditorPresetKind.Snap, IsWeapon = true, DefaultStartRaw = 50 },
            new TriggerEditorPreset { Id = "weapon:shotgun", NameKey = "Loc_TriggerPresetShotgun", Kind = TriggerEditorPresetKind.Snap, IsWeapon = true, DefaultStartRaw = 50 },
            new TriggerEditorPreset { Id = "weapon:sniperrifle", NameKey = "Loc_TriggerPresetSniperRifle", Kind = TriggerEditorPresetKind.Snap, IsWeapon = true, DefaultStartRaw = 178 },
            new TriggerEditorPreset { Id = "weapon:sword", NameKey = "Loc_TriggerPresetSword", Kind = TriggerEditorPresetKind.Snap, IsWeapon = true },
            new TriggerEditorPreset { Id = "weapon:blade", NameKey = "Loc_TriggerPresetBlade", Kind = TriggerEditorPresetKind.Snap, IsWeapon = true },
            new TriggerEditorPreset { Id = "weapon:dagger", NameKey = "Loc_TriggerPresetDagger", Kind = TriggerEditorPresetKind.Snap, IsWeapon = true, DefaultStartRaw = 50 },
            new TriggerEditorPreset { Id = "weapon:axe", NameKey = "Loc_TriggerPresetAxe", Kind = TriggerEditorPresetKind.Snap, IsWeapon = true },
            new TriggerEditorPreset { Id = "weapon:club", NameKey = "Loc_TriggerPresetClub", Kind = TriggerEditorPresetKind.Snap, IsWeapon = true }
        };

        public static TriggerEditorPreset Find(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            foreach (var preset in All)
                if (string.Equals(preset.Id, id, StringComparison.OrdinalIgnoreCase)) return preset;
            return null;
        }
    }

    internal sealed class TriggerTimelineEntry : INotifyPropertyChanged
    {
        private bool isSelected;
        public RecordedTriggerEffect Effect { get; set; }
        public string Title { get; set; }
        public string Detail { get; set; }

        public bool IsSelected
        {
            get { return isSelected; }
            set
            {
                if (isSelected == value) return;
                isSelected = value;
                var handler = PropertyChanged;
                if (handler != null) handler(this, new PropertyChangedEventArgs("IsSelected"));
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
    }

    public partial class TriggerEffectStudioWindow : Window
    {
        private readonly TraySettings settings;
        private readonly EngineSessionManager sessionManager;
        private readonly ProcessMonitorService monitorService;
        private readonly ControllerTestService testService;
        private readonly DispatcherTimer recordTimer;
        private readonly DispatcherTimer previewTimer;
        private readonly string[] presetNames;
        private TriggerStudioProfiles profiles;
        private TriggerRecordingSession recording;
        private List<RecordedTriggerEffect> recordedEffects = new List<RecordedTriggerEffect>();
        private List<TriggerEffectItem> effectItems = new List<TriggerEffectItem>();
        private List<TriggerWeaponPresetEffect> weaponPresetItems = new List<TriggerWeaponPresetEffect>();
        private List<TriggerVibrationSegment> vibrationSegments = new List<TriggerVibrationSegment>();
        private int selectedVibrationSegmentIndex;
        private bool updatingVibrationSegments;
        private byte editorVibrationMode = 0x21;
        private enum TimelineDragMode { None, Move, ResizeStart, ResizeEnd }
        private TimelineDragMode timelineDragMode = TimelineDragMode.None;
        private int timelineDragSegmentIndex = -1;
        private Point timelineDragOrigin;
        private double timelineDragTrackWidth = 1.0;
        private int timelineDragStartStart;
        private int timelineDragStartEnd;
        private bool timelineDragMoved;
        private const string TriggerPresetDataFormat = "ApexSenseBridge.TriggerEditorPreset";
        // Controller Test raw levels are 2/4/6/8. Snap drive = burstDriveForForce(level*8):
        // 70+57*(force-8)/40 -> 81,104,127,127 -> 64/82/100/100% of the 127 click drive.
        private static readonly int[] PresetClickStrengthPercent = { 64, 82, 100, 100 };
        // Bow snap force = min(8, level+3)*8 -> drives 116,127,127,127 -> 91/100/100/100%.
        private static readonly int[] PresetBowSnapStrengthPercent = { 91, 100, 100, 100 };
        private static readonly int[] PresetVibrationStrength = { 2, 4, 6, 8 };
        // Feedback medium percent = raw/20*100. Native vibration amplitude = 10*level,
        // so medium percent = 50*level -> 100/200/300/400% (slider now goes to 400%).
        private static readonly int[] PresetVibrationMediumPercent = { 100, 200, 300, 400 };
        private Point? presetDragStart;
        private string presetDragId;
        private string selectedPresetCardId = "weapon:machinegun";
        private bool updatingPresetControls;
        private bool presetDragMoved;
        private bool presetDragOverTimeline;
        private FrameworkElement presetDragElement;
        private bool presetHeaderDragging;
        private Point presetHeaderDragStart;
        private double presetHeaderStartOffsetX;
        private double presetHeaderStartOffsetY;
        private int presetPreviewVersion;
        private bool presetPreviewRunning;
        private string presetPreviewPresetId = "";
        private DispatcherTimer presetPreviewDebounceTimer;
        private int presetPendingStrength = 100;
        private int presetPendingFrequency = 2;
        private RecordedTriggerEffect selectedRecorded;
        private TriggerKickdownProfile selectedModified;
        private bool editingModified;
        private bool editorDirty;
        private bool timelineVisible;
        private readonly Dictionary<string, TriggerKickdownProfile> timelineDrafts =
            new Dictionary<string, TriggerKickdownProfile>(StringComparer.OrdinalIgnoreCase);
        private List<TriggerTimelineEntry> timelineEntries = new List<TriggerTimelineEntry>();
        private bool isLoading;
        private bool playbackRunning;
        private bool stoppingPlayback;
        private bool sessionOperationPending;
        private string lastBridgeError;
        private bool livePositionVisible;
        private int leftPosition;
        private int rightPosition;
        private string recordingGameProcess = string.Empty;
        private string lastForegroundGameProcess = string.Empty;

        private static readonly Brush TrackBrush = Frozen(Color.FromRgb(42, 53, 82));
        private static readonly Brush GameZoneBrush = Frozen(Color.FromArgb(0x55, 0x2E, 0x6B, 0xFF));
        // 16 distinct section colours (teal, blue, violet, pink, ...).
        // Segment N uses the same colour on the timeline and in the dropdown.
        private static readonly Brush[] VibrationSegmentBrushes =
        {
            Frozen(Color.FromRgb(0x1D, 0xC8, 0xB8)),
            Frozen(Color.FromRgb(0x4D, 0x8D, 0xFF)),
            Frozen(Color.FromRgb(0xBD, 0x7C, 0xFF)),
            Frozen(Color.FromRgb(0xFF, 0x6F, 0xAE)),
            Frozen(Color.FromRgb(0xFF, 0xB4, 0x54)),
            Frozen(Color.FromRgb(0xA6, 0xE3, 0x6D)),
            Frozen(Color.FromRgb(0xFF, 0x6B, 0x6B)),
            Frozen(Color.FromRgb(0x5A, 0xD1, 0xE6)),
            Frozen(Color.FromRgb(0xE5, 0xD8, 0x5A)),
            Frozen(Color.FromRgb(0x8F, 0x7C, 0xFF)),
            Frozen(Color.FromRgb(0xF7, 0x8F, 0xB3)),
            Frozen(Color.FromRgb(0x3D, 0xDC, 0x97)),
            Frozen(Color.FromRgb(0xFF, 0x95, 0x6B)),
            Frozen(Color.FromRgb(0x9B, 0xB7, 0xFF)),
            Frozen(Color.FromRgb(0xD9, 0xA7, 0xFF)),
            Frozen(Color.FromRgb(0xB8, 0xE9, 0x86))
        };
        private static readonly Brush VibrationNumberBrush = Frozen(Color.FromRgb(0x07, 0x12, 0x22));
        private static readonly Brush ClickBrush = Frozen(Color.FromRgb(0xFF, 0xC8, 0x57));
        private static readonly Brush NativePresetBrush = Frozen(Color.FromRgb(0xFF, 0x9D, 0x5A));
        private static readonly Brush PresetCardBg = Frozen(Color.FromRgb(0x14, 0x1F, 0x36));
        private static readonly Brush PresetCardSelBg = Frozen(Color.FromRgb(0x15, 0x28, 0x4E));
        private static readonly Brush PresetCardBorder = Frozen(Color.FromRgb(0x26, 0x33, 0x50));
        private static readonly Brush PresetCardSelBorder = Frozen(Color.FromRgb(0x4C, 0x8D, 0xFF));
        private static readonly Brush PresetIconBg = Frozen(Color.FromRgb(0x1A, 0x2D, 0x50));
        private static readonly Brush PresetIconSelBg = Frozen(Color.FromRgb(0x1D, 0x3B, 0x73));
        private static readonly Brush PresetIconStroke = Frozen(Color.FromRgb(0x7F, 0xB4, 0xFF));
        private static readonly Brush PresetDropBrush = Frozen(Color.FromArgb(0x38, 0x4C, 0x8D, 0xFF));
        private static readonly Brush ModeChipBg = Frozen(Color.FromRgb(0x1A, 0x2D, 0x50));
        private static readonly Brush ModeChipBorder = Frozen(Color.FromRgb(0x2B, 0x3E, 0x63));
        private static readonly Brush MutedBrush = Frozen(Color.FromRgb(0x6E, 0x79, 0x95));
        private static readonly Brush TextBrush = Frozen(Color.FromRgb(0xF4, 0xF6, 0xFB));
        private static readonly Brush SoftTextBrush = Frozen(Color.FromRgb(0xAA, 0xB4, 0xCC));
        private static readonly Brush LeftIndicatorBrush = Frozen(Color.FromRgb(0x8D, 0xB7, 0xFF));
        private static readonly Brush RightIndicatorBrush = Frozen(Color.FromRgb(0xFF, 0xFF, 0xFF));

        private static Brush VibrationSegmentBrush(int index)
        {
            if (index < 0) index = 0;
            return VibrationSegmentBrushes[index % VibrationSegmentBrushes.Length];
        }

        public TriggerEffectStudioWindow(TraySettings settings, EngineSessionManager sessionManager,
                                         ProcessMonitorService monitorService = null)
        {
            this.settings = settings ?? TraySettings.Load();
            this.sessionManager = sessionManager;
            this.monitorService = monitorService;
            InitializeComponent();
            WindowCorners.ApplyRounded(this);
            PreviewKeyDown += OnEditorPreviewKeyDown;
            if (PresetPopup != null) PresetPopup.Closed += OnPresetPopupClosed;
            Closed += (s, e) => StopPresetPreview();

            testService = new ControllerTestService(() => this.settings.SelectedControllerKey);
            profiles = TriggerStudioProfiles.Load(TriggerStudioPaths.ProfilesPath);
            presetNames = TriggerEffectPreset.All
                .Select(preset => LocalizationManager.Get(preset.LocalizationKey))
                .ToArray();
            InitializePresetPalette();
            presetPreviewDebounceTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(220)
            };
            presetPreviewDebounceTimer.Tick += OnPresetPreviewDebounceTick;

            settings.TriggerStudioGameProcess =
                TriggerGameDetector.NormalizeProcessName(settings.TriggerStudioGameProcess);

            recordTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            recordTimer.Tick += (s, e) =>
            {
                if (recording != null && recording.IsRecording)
                {
                    var elapsed = DateTime.Now - recording.StartedAt;
                    TxtRecordTimer.Text = string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}",
                        (int)elapsed.TotalMinutes, elapsed.Seconds);
                }
            };
            previewTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(33) };
            previewTimer.Tick += OnPreviewTick;

            Loaded += OnWindowLoaded;
            Closed += OnWindowClosed;
            TxtSelectionHint.Text = LocalizationManager.Get("Loc_TriggerStudioSelectEffect");
            TxtRecordStatus.Text = LocalizationManager.Get("Loc_TriggerStudioRecordHint");
            TxtGamesStatus.Text = LocalizationManager.Get("Loc_TriggerStudioGamesHint");
            RecordPanel.Visibility = Visibility.Visible;
            GamesPanel.Visibility = Visibility.Collapsed;
            EffectList.ItemsSource = recordedEffects;
            SetEditorStatus(string.Empty);
            RefreshGamesUi(settings.TriggerStudioGameProcess, null);
            ClearEditorSelection();
        }

        private static Brush Frozen(Color color)
        {
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            return brush;
        }

        private void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            GamepadNavigationService.IsNavigationSuspended = true;
            previewTimer.Start();
            if (profiles.HasProfiles && selectedRecorded == null && selectedModified == null)
            {
                TabModified.IsChecked = true;
                OnLeftTabChanged(null, null);
            }
            UpdateTriggerVisual();
        }

        private void OnWindowClosed(object sender, EventArgs e)
        {
            GamepadNavigationService.IsNavigationSuspended = false;
            recordTimer.Stop();
            previewTimer.Stop();
            try
            {
                testService.StopCustomTriggerPlayback();
                testService.Dispose();
            }
            catch { }
        }

        private void OnWindowDrag(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                try { DragMove(); } catch { }
            }
        }

        private void OnCloseClick(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private bool SessionActive
        {
            get { return sessionManager != null && sessionManager.IsSessionActive; }
        }

        private bool Busy
        {
            get { return playbackRunning || stoppingPlayback || sessionOperationPending; }
        }

        private string SelectedGame
        {
            get { return GameCombo == null ? null : GameCombo.SelectedItem as string; }
        }

        private byte SelectedMode
        {
            get
            {
                if (editingModified && selectedModified != null) return selectedModified.Mode;
                if (selectedRecorded != null) return selectedRecorded.Mode;
                return 0;
            }
        }

        private bool IsWeaponEditor
        {
            get { return SelectedMode == 0x25; }
        }

        private void OnLeftTabChanged(object sender, RoutedEventArgs e)
        {
            if (RecordPanel == null || GamesPanel == null) return;
            timelineVisible = false;
            if (TimelinePanel != null) TimelinePanel.Visibility = Visibility.Collapsed;
            ShowSingleTrackVisual();
            UpdatePlaySelectedButton();
            var showGames = TabModified.IsChecked == true;
            RecordPanel.Visibility = showGames ? Visibility.Collapsed : Visibility.Visible;
            GamesPanel.Visibility = showGames ? Visibility.Visible : Visibility.Collapsed;
            if (showGames && IsLoaded)
            {
                RefreshGamesUi(SelectedGame ?? settings.TriggerStudioGameProcess,
                    editingModified && selectedModified != null ? selectedModified.Id : null);
                if (!editingModified && selectedRecorded == null && ModifiedList.Items.Count > 0)
                {
                    isLoading = true;
                    ModifiedList.SelectedIndex = 0;
                    isLoading = false;
                    var first = ModifiedList.SelectedItem as TriggerKickdownProfile;
                    if (first != null) LoadModifiedSelection(first);
                }
            }
        }

        private void UpdateRecordButtons()
        {
            var rec = recording != null && recording.IsRecording;
            BtnRecord.IsEnabled = !rec && !Busy;
            BtnStop.IsEnabled = rec;
        }

        private bool HasEditorSelection
        {
            get { return editingModified ? selectedModified != null : selectedRecorded != null; }
        }

        private bool EditorEditable
        {
            get
            {
                if (editingModified) return selectedModified != null;
                return selectedRecorded != null;
            }
        }

        private void UpdateEditorEnabledState()
        {
            var editable = EditorEditable && !Busy;
            EditorPanel.IsEnabled = editable;
            BtnPlay.IsEnabled = editable;
            BtnStopPlayback.IsEnabled = playbackRunning || presetPreviewRunning;
            BtnSave.IsEnabled = editable;
            BtnDelete.IsEnabled = EditorEditable && !Busy && HasSavedProfileForSelection;
            UpdateVibrationSegmentButtons();
            UpdatePresetChipAvailability();
            ChkApplyBoth.IsEnabled = editable;
            TxtName.IsEnabled = editable;
            EffectList.IsHitTestVisible = !Busy;
            EffectList.Focusable = !Busy;
            ModifiedList.IsHitTestVisible = !Busy;
            ModifiedList.Focusable = !Busy;
            GameCombo.IsEnabled = !Busy;
            BtnRestore.IsEnabled = !Busy && !string.IsNullOrWhiteSpace(SelectedGame) &&
                                   profiles.ForGame(SelectedGame).Count > 0;
            BtnEditAll.IsEnabled = recordedEffects.Count > 0 && !Busy;
            if (BtnExportGame != null)
            {
                BtnExportGame.IsEnabled = !Busy && !string.IsNullOrWhiteSpace(SelectedGame) &&
                                          profiles.ForGame(SelectedGame).Count > 0;
                BtnImportGame.IsEnabled = !Busy && !string.IsNullOrWhiteSpace(SelectedGame);
                BtnExportAll.IsEnabled = !Busy && profiles.HasProfiles;
                BtnImportAll.IsEnabled = !Busy;
            }
            UpdatePlaySelectedButton();
            UpdateRecordButtons();
        }

        private bool HasSavedProfileForSelection
        {
            get
            {
                if (editingModified && selectedModified != null) return true;
                if (selectedRecorded != null)
                {
                    return profiles.FindMatch(selectedRecorded.GameProcess, selectedRecorded.Side,
                        selectedRecorded.Mode, selectedRecorded.Mask, selectedRecorded.Packed) != null;
                }
                return false;
            }
        }

        private static string DraftKey(RecordedTriggerEffect effect)
        {
            return effect == null ? string.Empty
                : (effect.GameProcess ?? string.Empty) + "|" + effect.MatchKey;
        }

        private void CaptureEditorDraft()
        {
            if (selectedRecorded == null || !EditorEditable) return;
            timelineDrafts[DraftKey(selectedRecorded)] = ReadEditorProfile();
        }

        private List<TriggerTimelineEntry> BuildTimelineEntries()
        {
            var ordered = recordedEffects.OrderBy(effect => effect.FirstMs).ToList();
            var entries = new List<TriggerTimelineEntry>();
            if (ordered.Count == 0) return entries;
            var baseMs = ordered.Min(effect => effect.FirstMs);
            for (var index = 0; index < ordered.Count; ++index)
            {
                var effect = ordered[index];
                var seconds = (effect.FirstMs - baseMs) / 1000.0;
                entries.Add(new TriggerTimelineEntry
                {
                    Effect = effect,
                    IsSelected = true,
                    Title = string.Format(
                        LocalizationManager.Get("Loc_TriggerStudioTimelineEntryFormat"),
                        index + 1,
                        seconds.ToString("0.00", CultureInfo.InvariantCulture),
                        effect.Label),
                    Detail = effect.BytesDisplay + " · " + string.Format(
                        LocalizationManager.Get("Loc_TriggerStudioOccurrencesFormat"),
                        effect.Occurrences)
                });
            }
            return entries;
        }

        private void OnEditAllClick(object sender, RoutedEventArgs e)
        {
            if (Busy || recordedEffects.Count == 0) return;
            CaptureEditorDraft();
            timelineEntries = BuildTimelineEntries();
            TimelineList.ItemsSource = null;
            isLoading = true;
            TimelineList.ItemsSource = timelineEntries;
            isLoading = false;
            timelineVisible = true;
            RecordPanel.Visibility = Visibility.Collapsed;
            GamesPanel.Visibility = Visibility.Collapsed;
            TimelinePanel.Visibility = Visibility.Visible;
            if (timelineEntries.Count > 0)
            {
                isLoading = true;
                TimelineList.SelectedIndex = 0;
                isLoading = false;
                selectedModified = null;
                editingModified = false;
                LoadRecordedSelection(timelineEntries[0].Effect);
            }
            UpdateEditorEnabledState();
            UpdateMultiTrackVisibility();
            UpdatePlaySelectedButton();
        }

        private void OnTimelineSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (isLoading) return;
            var entry = TimelineList.SelectedItem as TriggerTimelineEntry;
            if (entry == null) return;
            if (selectedRecorded != null && !ReferenceEquals(selectedRecorded, entry.Effect))
            {
                CaptureEditorDraft();
            }
            selectedModified = null;
            editingModified = false;
            isLoading = true;
            EffectList.SelectedItem = null;
            ModifiedList.SelectedItem = null;
            isLoading = false;
            LoadRecordedSelection(entry.Effect);
            if (timelineVisible) UpdateMultiTrackTracks();
        }

        private void OnTimelineBackClick(object sender, RoutedEventArgs e)
        {
            timelineVisible = false;
            TimelinePanel.Visibility = Visibility.Collapsed;
            RecordPanel.Visibility = Visibility.Visible;
            ShowSingleTrackVisual();
            if (TabRecord != null) TabRecord.IsChecked = true;
            if (selectedRecorded != null) LoadRecordedSelection(selectedRecorded);
            UpdateEditorEnabledState();
        }

        private List<TriggerTimelineEntry> GetSelectedTimelineEntries()
        {
            return timelineEntries.Where(entry => entry.IsSelected).ToList();
        }

        private TriggerKickdownProfile ProfileForTimelineEntry(TriggerTimelineEntry entry)
        {
            var effect = entry.Effect;
            if (selectedRecorded != null && ReferenceEquals(selectedRecorded, effect) &&
                !editingModified && EditorEditable)
            {
                return ReadEditorProfile();
            }
            TriggerKickdownProfile draft;
            if (timelineDrafts.TryGetValue(DraftKey(effect), out draft)) return draft.Clone();
            var saved = profiles.FindMatch(effect.GameProcess, effect.Side, effect.Mode,
                effect.Mask, effect.Packed);
            return saved != null
                ? saved.Clone()
                : profiles.BuildDefault(effect, effect.GameProcess);
        }

        private void UpdatePlaySelectedButton()
        {
            if (BtnPlaySelected == null) return;
            var selected = GetSelectedTimelineEntries();
            var count = selected.Count;
            BtnPlaySelected.Content = count > 0
                ? string.Format(LocalizationManager.Get("Loc_TriggerStudioPlaySelectedFormat"), count)
                : LocalizationManager.Get("Loc_TriggerStudioPlaySelected");
            BtnPlaySelected.IsEnabled = timelineVisible && count > 0 && !Busy;
            if (BtnSelectAll != null)
            {
                var all = timelineEntries.Count > 0 && count == timelineEntries.Count;
                BtnSelectAll.Content = LocalizationManager.Get(all
                    ? "Loc_TriggerStudioClearSelection"
                    : "Loc_TriggerStudioSelectAll");
                BtnSelectAll.IsEnabled = timelineEntries.Count > 0 && !Busy;
            }
        }

        private void ShowSingleTrackVisual()
        {
            if (SingleVisualBorder != null) SingleVisualBorder.Visibility = Visibility.Visible;
            if (MultiTrackBorder != null) MultiTrackBorder.Visibility = Visibility.Collapsed;
        }

        private void UpdateMultiTrackVisibility()
        {
            if (SingleVisualBorder == null || MultiTrackBorder == null) return;
            if (!timelineVisible)
            {
                ShowSingleTrackVisual();
                UpdatePlaySelectedButton();
                return;
            }
            var selected = GetSelectedTimelineEntries();
            if (selected.Count >= 2)
            {
                SingleVisualBorder.Visibility = Visibility.Collapsed;
                MultiTrackBorder.Visibility = Visibility.Visible;
                UpdateMultiTrackTracks();
            }
            else
            {
                ShowSingleTrackVisual();
            }
            UpdatePlaySelectedButton();
        }

        private void RefreshTracksIfNeeded()
        {
            if (isLoading || !timelineVisible || MultiTrackBorder == null ||
                MultiTrackBorder.Visibility != Visibility.Visible)
                return;
            UpdateMultiTrackTracks();
        }

        private void UpdateMultiTrackTracks()
        {
            if (TracksPanel == null || !timelineVisible) return;
            TracksPanel.Children.Clear();
            var selected = GetSelectedTimelineEntries();
            foreach (var entry in selected)
            {
                var profile = ProfileForTimelineEntry(entry);
                var row = new StackPanel { Margin = new Thickness(0, 0, 0, 8) };
                var header = new DockPanel { Margin = new Thickness(0, 0, 0, 3) };
                var meta = MakeText(TriggerEffectStudioService.DescribeProfile(profile),
                    10, MutedBrush);
                DockPanel.SetDock(meta, Dock.Right);
                header.Children.Add(meta);
                header.Children.Add(MakeText(entry.Effect.Label, 11, SoftTextBrush, FontWeights.SemiBold));
                row.Children.Add(header);
                var border = new Border
                {
                    Background = Frozen(Color.FromRgb(0x0C, 0x14, 0x28)),
                    BorderBrush = Frozen(Color.FromRgb(0x1F, 0x2F, 0x52)),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(4, 3, 4, 3)
                };
                var canvas = new Canvas { Height = 32 };
                border.Child = canvas;
                row.Children.Add(border);
                TracksPanel.Children.Add(row);
                var capturedProfile = profile;
                var capturedEntry = entry;
                canvas.SizeChanged += (s, a) =>
                    DrawTrackTimeline(canvas, capturedEntry, capturedProfile);
                DrawTrackTimeline(canvas, capturedEntry, capturedProfile);
            }
        }

        private void DrawTrackTimeline(Canvas canvas, TriggerTimelineEntry entry,
                                       TriggerKickdownProfile profile)
        {
            var width = canvas.ActualWidth;
            if (width < 40 || profile == null) return;
            canvas.Children.Clear();
            const double left = 4.0;
            var trackWidth = Math.Max(20.0, width - 8.0);
            const double trackY = 8.0;
            const double trackHeight = 16.0;
            var track = new Rectangle
            {
                Width = trackWidth, Height = trackHeight, RadiusX = 6, RadiusY = 6,
                Fill = TrackBrush
            };
            Canvas.SetLeft(track, left);
            Canvas.SetTop(track, trackY);
            canvas.Children.Add(track);

            var mask = entry.Effect.Mask;
            if (mask != 0)
            {
                var zoneWidth = trackWidth / 10.0;
                for (var zone = 0; zone < 10; ++zone)
                {
                    if ((mask & (1 << zone)) == 0) continue;
                    var zoneRect = new Rectangle
                    {
                        Width = Math.Max(1.0, zoneWidth - 1.0), Height = trackHeight,
                        RadiusX = 3, RadiusY = 3, Fill = GameZoneBrush
                    };
                    Canvas.SetLeft(zoneRect, left + zone * zoneWidth + 0.5);
                    Canvas.SetTop(zoneRect, trackY);
                    canvas.Children.Add(zoneRect);
                }
            }
            if (entry.Effect.Mode != 0x25)
            {
                var bands = profile.VibrationSegments != null && profile.VibrationSegments.Count > 0
                    ? profile.VibrationSegments
                    : new List<TriggerVibrationSegment>
                    {
                        new TriggerVibrationSegment
                        {
                            StartPercent = profile.StartPercent,
                            EndPercent = profile.ClickPercent
                        }
                    };
                for (var bandIndex = 0; bandIndex < bands.Count; ++bandIndex)
                {
                    var bandLeft = trackWidth * Clamp(bands[bandIndex].StartPercent, 0, 100) / 100.0;
                    var bandRight = trackWidth * Clamp(bands[bandIndex].EndPercent, 0, 100) / 100.0;
                    var bandWidth = Math.Max(2.0, bandRight - bandLeft);
                    var band = new Rectangle
                    {
                        Width = bandWidth,
                        Height = trackHeight, RadiusX = 6, RadiusY = 6,
                        Fill = VibrationSegmentBrush(bandIndex)
                    };
                    Canvas.SetLeft(band, left + bandLeft);
                    Canvas.SetTop(band, trackY);
                    canvas.Children.Add(band);
                    if (bandWidth >= 14.0)
                    {
                        var numberLabel = MakeText(
                            (bandIndex + 1).ToString(CultureInfo.InvariantCulture),
                            9.5, VibrationNumberBrush, FontWeights.Bold);
                        numberLabel.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                        Canvas.SetLeft(numberLabel, left + bandLeft +
                            (bandWidth - numberLabel.DesiredSize.Width) / 2.0);
                        Canvas.SetTop(numberLabel, trackY +
                            (trackHeight - numberLabel.DesiredSize.Height) / 2.0);
                        canvas.Children.Add(numberLabel);
                    }
                }
            }
            var positions = (profile.Effects ?? new List<TriggerEffectItem>())
                .Select(item => Clamp(item.PositionPercent, 1, 100))
                .OrderBy(position => position).ToList();
            foreach (var position in positions)
            {
                var x = left + trackWidth * position / 100.0;
                var marker = new Line
                {
                    X1 = x, X2 = x, Y1 = 3, Y2 = trackY + trackHeight + 4,
                    Stroke = ClickBrush, StrokeThickness = 2.5,
                    StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round
                };
                canvas.Children.Add(marker);
            }
        }

        private void OnTimelineCheckClicked(object sender, RoutedEventArgs e)
        {
            if (!timelineVisible) return;
            var checkBox = sender as CheckBox;
            var entry = checkBox != null ? checkBox.DataContext as TriggerTimelineEntry : null;
            if (entry != null) entry.IsSelected = checkBox.IsChecked == true;
            var selected = GetSelectedTimelineEntries();
            if (selected.Count == 1)
            {
                isLoading = true;
                TimelineList.SelectedItem = selected[0];
                isLoading = false;
                selectedModified = null;
                editingModified = false;
                LoadRecordedSelection(selected[0].Effect);
            }
            UpdateMultiTrackVisibility();
        }

        private void OnSelectAllClick(object sender, RoutedEventArgs e)
        {
            if (!timelineVisible || timelineEntries.Count == 0) return;
            var selected = GetSelectedTimelineEntries();
            var selectAll = selected.Count != timelineEntries.Count;
            foreach (var entry in timelineEntries) entry.IsSelected = selectAll;
            if (selectAll && timelineEntries.Count == 1)
            {
                isLoading = true;
                TimelineList.SelectedItem = timelineEntries[0];
                isLoading = false;
                LoadRecordedSelection(timelineEntries[0].Effect);
            }
            UpdateMultiTrackVisibility();
        }

        private TriggerKickdownProfile BuildCombinedPreviewProfile(
            List<TriggerTimelineEntry> selected)
        {
            var first = selected[0];
            var merged = new TriggerKickdownProfile
            {
                Game = first.Effect.GameProcess ?? string.Empty,
                Name = first.Effect.GameProcess ?? string.Empty,
                Mode = 0x21,
                SourceSide = first.Effect.Side,
                MatchAnyFeedback = true,
                StartPercent = 100,
                ClickPercent = 1,
                MediumPercent = 0,
                VibrationBoostPercent = 100,
                Frequency = 85,
                Effects = new List<TriggerEffectItem>(),
                VibrationSegments = new List<TriggerVibrationSegment>(),
                WeaponPresets = new List<TriggerWeaponPresetEffect>()
            };
            var hasBand = false;
            foreach (var entry in selected)
            {
                var profile = ProfileForTimelineEntry(entry);
                if (entry.Effect.Mode != 0x25)
                {
                    hasBand = true;
                    if (entry.Effect.Mode == 0x21 && merged.VibrationSegments.Count < 16)
                    {
                        var sourceSegments = profile.VibrationSegments != null &&
                                             profile.VibrationSegments.Count > 0
                            ? profile.VibrationSegments
                            : new List<TriggerVibrationSegment>
                            {
                                new TriggerVibrationSegment
                                {
                                    StartPercent = profile.StartPercent,
                                    EndPercent = profile.ClickPercent,
                                    MediumPercent = profile.MediumPercent,
                                    Frequency = profile.Frequency
                                }
                            };
                        foreach (var segment in sourceSegments)
                        {
                            if (merged.VibrationSegments.Count >= 16) break;
                            merged.VibrationSegments.Add(segment.Clone());
                        }
                    }
                    merged.StartPercent = Math.Min(merged.StartPercent, profile.StartPercent);
                    merged.ClickPercent = Math.Max(merged.ClickPercent, profile.ClickPercent);
                    double equivalent;
                    if (entry.Effect.Mode == 0x26)
                    {
                        var level = Clamp((int)Math.Round(profile.MediumPercent / 300.0 * 8.0), 1, 8);
                        equivalent = level * 100.0;
                    }
                    else if (entry.Effect.Mode == 0x22)
                    {
                        var level = Clamp((int)Math.Round(profile.MediumPercent / 300.0 * 8.0), 1, 8);
                        equivalent = level * 60.0;
                    }
                    else
                    {
                        equivalent = profile.MediumPercent;
                    }
                    merged.MediumPercent = Math.Max(merged.MediumPercent,
                        Clamp((int)Math.Round(equivalent), 0, 400));
                    merged.VibrationBoostPercent = Math.Max(merged.VibrationBoostPercent,
                        Clamp(profile.VibrationBoostPercent, 100, 1000));
                    if (entry.Effect.Mode == 0x26 || entry.Effect.Mode == 0x22)
                        merged.Frequency = profile.Frequency;
                }
                foreach (var item in profile.Effects ?? new List<TriggerEffectItem>())
                {
                    if (merged.Effects.Count >= 8) break;
                    if (merged.Effects.Any(existing =>
                            existing.PositionPercent == item.PositionPercent &&
                            existing.Shape == item.Shape)) continue;
                    merged.Effects.Add(item.Clone());
                }
                foreach (var weaponPreset in profile.WeaponPresets ?? new List<TriggerWeaponPresetEffect>())
                {
                    if (merged.WeaponPresets.Count >= 8) break;
                    merged.WeaponPresets.Add(weaponPreset.Clone());
                }
            }
            if (!hasBand)
            {
                merged.StartPercent = 0;
                merged.ClickPercent = 100;
                merged.MediumPercent = 0;
            }
            else
            {
                merged.StartPercent = Clamp(merged.StartPercent, 0, 99);
                merged.ClickPercent = Clamp(merged.ClickPercent, 1, 100);
                if (merged.StartPercent >= merged.ClickPercent)
                    merged.StartPercent = Math.Max(0, merged.ClickPercent - 1);
                if (merged.VibrationSegments.Count > 0)
                {
                    merged.StartPercent = merged.VibrationSegments[0].StartPercent;
                    merged.ClickPercent = merged.VibrationSegments[0].EndPercent;
                    merged.MediumPercent = merged.VibrationSegments[0].MediumPercent;
                    merged.Frequency = merged.VibrationSegments[0].Frequency;
                }
            }
            merged.Effects = merged.Effects.OrderBy(item => item.PositionPercent).ToList();
            if (merged.MediumPercent == 0 && merged.Effects.Count == 0)
                merged.MediumPercent = 80;
            return merged;
        }

        private async void OnPlaySelectedClick(object sender, RoutedEventArgs e)
        {
            if (Busy) return;
            StopPresetPreview();
            var selected = GetSelectedTimelineEntries();
            if (selected.Count == 0) return;
            if (selected.Count == 1)
            {
                isLoading = true;
                TimelineList.SelectedItem = selected[0];
                isLoading = false;
                selectedModified = null;
                editingModified = false;
                LoadRecordedSelection(selected[0].Effect);
                OnPlayClick(null, null);
                return;
            }
            CaptureEditorDraft();
            var mixProfiles = selected.Select(ProfileForTimelineEntry).ToList();
            settings.TriggerStudioGameProcess =
                TriggerGameDetector.NormalizeProcessName(selected[0].Effect.GameProcess);
            settings.Save();

            var hadBridge = SessionActive || (sessionManager != null && sessionManager.IsSessionActive);
            if (hadBridge || (sessionManager != null && sessionManager.IsBusy))
            {
                sessionOperationPending = true;
                UpdateEditorEnabledState();
                SetEditorStatus(LocalizationManager.Get("Loc_TriggerStudioStoppingBridgeForPlay"));
                var stopped = await StopBridgeForPlaybackAsync();
                sessionOperationPending = false;
                UpdateEditorEnabledState();
                if (!stopped)
                {
                    var stopReason = string.IsNullOrWhiteSpace(lastBridgeError)
                        ? LocalizationManager.Get("Loc_TriggerStudioSimulateFailedGeneric")
                        : lastBridgeError;
                    SetEditorStatus(string.Format(
                        LocalizationManager.Get("Loc_TriggerStudioSimulateFailed"), stopReason));
                    return;
                }
            }
            try
            {
                TriggerStudioProfiles.WritePreviewMix(TriggerStudioPaths.PreviewProfilePath, mixProfiles);
            }
            catch (Exception ex)
            {
                SetEditorStatus(string.Format(
                    LocalizationManager.Get("Loc_TriggerStudioSimulateFailed"), ex.Message));
                return;
            }
            string playbackGame = selected[0].Effect.GameProcess;
            string resolvedTuningGame;
            var strength = ResolvePlaybackTriggerStrength(playbackGame, out resolvedTuningGame);
            if (!testService.StartMixedTriggerPlayback(
                    TriggerStudioPaths.PreviewProfilePath, strength))
            {
                var reason = testService.LastCliError;
                if (string.IsNullOrWhiteSpace(reason))
                    reason = LocalizationManager.Get("Loc_TriggerStudioSimulateFailedGeneric");
                SetEditorStatus(string.Format(
                    LocalizationManager.Get("Loc_TriggerStudioSimulateFailed"), reason));
                return;
            }
            playbackRunning = true;
            livePositionVisible = false;
            leftPosition = 0;
            rightPosition = 0;
            UpdateEditorEnabledState();
            try
            {
                AppLog.WriteLine("tray_detection.log",
                    "[TriggerStudio] Playback started (mix): gameProcess='" +
                    (playbackGame ?? string.Empty) + "' tuningGame='" +
                    (resolvedTuningGame ?? string.Empty) + "' strength=" + strength +
                    " count=" + selected.Count + " stoppedBridge=" + hadBridge);
            }
            catch { }
            SetEditorStatus(LocalizationManager.Get("Loc_TriggerStudioSimulatingSelected"));
            UpdateTriggerVisual();
            UpdateMultiTrackTracks();
        }

        private void OnSaveAllClick(object sender, RoutedEventArgs e)
        {
            if (Busy) return;
            if (timelineEntries.Count == 0) timelineEntries = BuildTimelineEntries();
            if (timelineEntries.Count == 0) return;
            CaptureEditorDraft();
            string game = null;
            var savedCount = 0;
            foreach (var entry in timelineEntries)
            {
                var effect = entry.Effect;
                var key = DraftKey(effect);
                TriggerKickdownProfile profile;
                TriggerKickdownProfile draft;
                if (timelineDrafts.TryGetValue(key, out draft))
                {
                    profile = draft.Clone();
                }
                else
                {
                    var existing = profiles.FindMatch(effect.GameProcess, effect.Side,
                        effect.Mode, effect.Mask, effect.Packed);
                    profile = existing ?? profiles.BuildDefault(effect, effect.GameProcess);
                }
                if (string.IsNullOrWhiteSpace(profile.Name))
                {
                    profile.Name = string.IsNullOrWhiteSpace(effect.Name)
                        ? effect.GameProcess : effect.Name;
                }
                profiles.Upsert(profile);
                var stored = profiles.All.FirstOrDefault(item =>
                    string.Equals(item.Id, profile.Id, StringComparison.OrdinalIgnoreCase));
                timelineDrafts[key] = (stored ?? profile).Clone();
                game = profile.Game;
                savedCount++;
            }
            try
            {
                profiles.Save(TriggerStudioPaths.ProfilesPath);
            }
            catch (Exception ex)
            {
                SetEditorStatus(ex.Message);
                return;
            }
            if (!string.IsNullOrWhiteSpace(game))
            {
                settings.TriggerStudioGameProcess = TriggerGameDetector.NormalizeProcessName(game);
                settings.Save();
                RefreshGamesUi(game, null);
            }
            if (selectedRecorded != null)
            {
                editorDirty = false;
                UpdateEditorEnabledState();
            }
            SetEditorStatus(string.Format(
                LocalizationManager.Get("Loc_TriggerStudioSavedAllFormat"), savedCount));
            UpdateMultiTrackTracks();
            UpdatePlaySelectedButton();
        }

        private void SetRecordStatus(string text)
        {
            TxtRecordStatus.Text = text ?? string.Empty;
        }

        private void SetGamesStatus(string text)
        {
            TxtGamesStatus.Text = text ?? string.Empty;
        }

        private void SetEditorStatus(string text)
        {
            TxtEditorStatus.Text = text ?? string.Empty;
        }

        // ---------- Recording ----------

        private async void OnRecordStartClick(object sender, RoutedEventArgs e)
        {
            AppLog.WriteLine("tray_detection.log",
                "[TriggerStudio] Record button pressed: sessionActive=" + SessionActive);
            if (Busy) return;
            if (!SessionActive)
            {
                sessionOperationPending = true;
                UpdateRecordButtons();
                UpdateEditorEnabledState();
                SetRecordStatus(LocalizationManager.Get("Loc_TriggerStudioActivatingBridge"));
                var active = await EnsureBridgeActiveAsync();
                sessionOperationPending = false;
                UpdateRecordButtons();
                UpdateEditorEnabledState();
                if (!active)
                {
                    var reason = string.IsNullOrWhiteSpace(lastBridgeError)
                        ? LocalizationManager.Get("Loc_TriggerStudioBridgeActivationFailedGeneric")
                        : lastBridgeError;
                    SetRecordStatus(string.Format(
                        LocalizationManager.Get("Loc_TriggerStudioBridgeActivationFailed"), reason));
                    return;
                }
                SetRecordStatus(LocalizationManager.Get("Loc_TriggerStudioRecordHint"));
                await WaitForTriggerLogReadyAsync();
            }
            StartRecordingCore();
        }

        private async Task WaitForTriggerLogReadyAsync()
        {
            for (var attempt = 0; attempt < 25; ++attempt)
            {
                try
                {
                    if (File.Exists(TriggerStudioPaths.EventLogPath))
                    {
                        await Task.Delay(250);
                        return;
                    }
                }
                catch { }
                await Task.Delay(100);
            }
        }

        private void StartRecordingCore()
        {
            if (!SessionActive)
            {
                SetRecordStatus(LocalizationManager.Get("Loc_TriggerStudioNotActive"));
                return;
            }
            recording = new TriggerRecordingSession(TriggerStudioPaths.EventLogPath);
            recording.Start();
            recordedEffects = new List<RecordedTriggerEffect>();
            timelineDrafts.Clear();
            timelineEntries = new List<TriggerTimelineEntry>();
            timelineVisible = false;
            if (TimelinePanel != null) TimelinePanel.Visibility = Visibility.Collapsed;
            ShowSingleTrackVisual();
            UpdatePlaySelectedButton();
            EffectList.ItemsSource = recordedEffects;
            TxtRecordTimer.Text = "00:00";
            SetEditorStatus(string.Empty);
            recordingGameProcess = TriggerGameDetector.DetectKnownGameProcess(monitorService)
                                   ?? TriggerGameDetector.DetectLargestWindowProcess()
                                   ?? settings.TriggerStudioGameProcess
                                   ?? string.Empty;
            recordingGameProcess = TriggerGameDetector.NormalizeProcessName(recordingGameProcess);
            lastForegroundGameProcess = string.Empty;
            ClearEditorSelection();
            recordTimer.Start();
            UpdateRecordButtons();
            SetRecordStatus(LocalizationManager.Get("Loc_TriggerStudioRecording"));
            UpdateTriggerVisual();
        }

        private void OnRecordStopClick(object sender, RoutedEventArgs e)
        {
            if (recording == null) return;
            recordTimer.Stop();
            var effects = recording.Stop();
            recording = null;
            recordedEffects = effects != null
                ? new List<RecordedTriggerEffect>(effects)
                : new List<RecordedTriggerEffect>();
            timelineDrafts.Clear();
            timelineEntries = new List<TriggerTimelineEntry>();
            timelineVisible = false;
            if (TimelinePanel != null) TimelinePanel.Visibility = Visibility.Collapsed;
            ShowSingleTrackVisual();
            UpdatePlaySelectedButton();

            var game = lastForegroundGameProcess;
            if (string.IsNullOrWhiteSpace(game)) game = TriggerGameDetector.DetectKnownGameProcess(monitorService);
            if (string.IsNullOrWhiteSpace(game)) game = TriggerGameDetector.DetectLargestWindowProcess();
            if (string.IsNullOrWhiteSpace(game)) game = recordingGameProcess;
            if (string.IsNullOrWhiteSpace(game)) game = settings.TriggerStudioGameProcess;
            game = TriggerGameDetector.NormalizeProcessName(game);
            if (string.IsNullOrWhiteSpace(game)) game = "unknown.exe";
            foreach (var effect in recordedEffects)
            {
                effect.GameProcess = game;
                effect.Name = game;
            }
            settings.TriggerStudioGameProcess = game;
            settings.Save();

            EffectList.ItemsSource = null;
            EffectList.ItemsSource = recordedEffects;
            RefreshGamesUi(game, null);
            AppLog.WriteLine("tray_detection.log",
                "[TriggerStudio] Stop button: effects=" + recordedEffects.Count +
                ", game=" + game);

            if (recordedEffects.Count == 0)
            {
                SetRecordStatus(LocalizationManager.Get("Loc_TriggerStudioNoEvents"));
                ClearEditorSelection();
                UpdateRecordButtons();
                return;
            }
            string recordedMessage = string.Format(
                LocalizationManager.Get("Loc_TriggerStudioRecordedFormat"), recordedEffects.Count);
            if (recordedEffects
                .GroupBy(effect => effect.Side ?? string.Empty, StringComparer.OrdinalIgnoreCase)
                .Any(group => group.Count() > 1))
            {
                recordedMessage += " " + LocalizationManager.Get(
                    "Loc_TriggerStudioRecordedMultiStageHint");
            }
            SetRecordStatus(recordedMessage);
            var preferred = recordedEffects.FirstOrDefault(item => item.IsLocalizedFeedback)
                            ?? recordedEffects.FirstOrDefault(item => item.IsFeedback)
                            ?? recordedEffects.First();
            selectedModified = null;
            editingModified = false;
            isLoading = true;
            ModifiedList.SelectedItem = null;
            EffectList.SelectedItem = preferred;
            isLoading = false;
            LoadRecordedSelection(preferred);
            UpdateRecordButtons();
        }

        // ---------- Games and modified triggers ----------

        private void RefreshGamesUi(string selectGame, string selectProfileId)
        {
            if (GameCombo == null || ModifiedList == null) return;
            var games = new List<string>();
            foreach (var game in profiles.Games) games.Add(game);
            var preferred = TriggerGameDetector.NormalizeProcessName(selectGame);
            if (string.IsNullOrWhiteSpace(preferred))
                preferred = TriggerGameDetector.NormalizeProcessName(settings.TriggerStudioGameProcess);
            if (string.IsNullOrWhiteSpace(preferred) && !string.IsNullOrWhiteSpace(selectedRecorded?.GameProcess))
                preferred = selectedRecorded.GameProcess;
            foreach (var recording in recordedEffects)
            {
                if (!string.IsNullOrWhiteSpace(recording.GameProcess))
                {
                    if (!games.Any(item => string.Equals(item, recording.GameProcess, StringComparison.OrdinalIgnoreCase)))
                        games.Add(recording.GameProcess);
                }
            }
            if (!string.IsNullOrWhiteSpace(preferred) &&
                !games.Any(item => string.Equals(item, preferred, StringComparison.OrdinalIgnoreCase)))
            {
                games.Add(preferred);
            }
            games = games.OrderBy(item => item, StringComparer.OrdinalIgnoreCase).ToList();

            isLoading = true;
            GameCombo.ItemsSource = games;
            string targetGame = games.FirstOrDefault(item =>
                string.Equals(item, preferred, StringComparison.OrdinalIgnoreCase));
            if (targetGame == null && games.Count > 0) targetGame = games[0];
            GameCombo.SelectedItem = targetGame;
            isLoading = false;
            PopulateModifiedList(targetGame, selectProfileId);
        }

        private void PopulateModifiedList(string game, string selectProfileId)
        {
            if (ModifiedList == null) return;
            var items = profiles.ForGame(game);
            isLoading = true;
            ModifiedList.ItemsSource = items;
            TriggerKickdownProfile target = null;
            if (!string.IsNullOrWhiteSpace(selectProfileId))
            {
                target = items.FirstOrDefault(item =>
                    string.Equals(item.Id, selectProfileId, StringComparison.OrdinalIgnoreCase));
            }
            ModifiedList.SelectedItem = target;
            isLoading = false;
            if (items.Count == 0)
            {
                SetGamesStatus(string.IsNullOrWhiteSpace(game)
                    ? LocalizationManager.Get("Loc_TriggerStudioNoModifiedYet")
                    : string.Format(LocalizationManager.Get("Loc_TriggerStudioNoModifiedForGame"), game));
            }
            else
            {
                SetGamesStatus(string.Format(
                    LocalizationManager.Get("Loc_TriggerStudioModifiedCountFormat"), game, items.Count));
            }
            UpdateEditorEnabledState();
        }

        private void OnGameSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (isLoading) return;
            var game = GameCombo.SelectedItem as string;
            if (string.IsNullOrWhiteSpace(game)) return;
            settings.TriggerStudioGameProcess = TriggerGameDetector.NormalizeProcessName(game);
            settings.Save();
            PopulateModifiedList(game, null);
            if (editingModified && selectedModified != null &&
                !string.Equals(selectedModified.Game, game, StringComparison.OrdinalIgnoreCase))
            {
                ClearEditorSelection();
            }
            UpdateEditorEnabledState();
        }

        private void OnModifiedSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (isLoading) return;
            var item = ModifiedList.SelectedItem as TriggerKickdownProfile;
            if (item == null) return;
            selectedRecorded = null;
            isLoading = true;
            EffectList.SelectedItem = null;
            isLoading = false;
            LoadModifiedSelection(item);
        }

        private void OnRecordedSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (isLoading) return;
            var item = EffectList.SelectedItem as RecordedTriggerEffect;
            if (item == null) return;
            selectedModified = null;
            editingModified = false;
            isLoading = true;
            ModifiedList.SelectedItem = null;
            isLoading = false;
            LoadRecordedSelection(item);
        }

        private static string SafeConfigFileName(string game)
        {
            var invalid = System.IO.Path.GetInvalidFileNameChars();
            var raw = string.IsNullOrWhiteSpace(game) ? "all-games" : game.Trim();
            return new string(raw.Select(ch => invalid.Contains(ch) ? '_' : ch).ToArray());
        }

        private void SetConfigStatus(string message)
        {
            SetGamesStatus(message);
            SetEditorStatus(message);
        }

        private void OnExportGameClick(object sender, RoutedEventArgs e)
        {
            ExportConfig(SelectedGame);
        }

        private void OnExportAllClick(object sender, RoutedEventArgs e)
        {
            ExportConfig(null);
        }

        private void ExportConfig(string game)
        {
            if (Busy) return;
            var scoped = !string.IsNullOrWhiteSpace(game);
            if (scoped && string.IsNullOrWhiteSpace(SelectedGame))
            {
                SetConfigStatus(LocalizationManager.Get("Loc_TriggerStudioConfigNoSelectedGame"));
                return;
            }
            var count = scoped ? profiles.ForGame(SelectedGame).Count : profiles.All.Count;
            if (count == 0)
            {
                SetConfigStatus(LocalizationManager.Get("Loc_TriggerStudioConfigNoProfiles"));
                return;
            }
            var dialog = new SaveFileDialog
            {
                Title = LocalizationManager.Get("Loc_TriggerStudioExportDialogTitle"),
                Filter = "ApexSenseBridge Extended vibration config (*.ini)|*.ini|All files (*.*)|*.*",
                DefaultExt = ".ini",
                AddExtension = true,
                OverwritePrompt = true,
                FileName = scoped
                    ? "ApexSenseBridge-" + SafeConfigFileName(SelectedGame) + ".ini"
                    : "ApexSenseBridge-all-games.ini",
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
            };
            if (dialog.ShowDialog(this) != true) return;
            try
            {
                var exported = profiles.Export(dialog.FileName, scoped ? SelectedGame : null);
                if (exported == 0)
                {
                    SetConfigStatus(LocalizationManager.Get("Loc_TriggerStudioConfigNoProfiles"));
                    return;
                }
                SetConfigStatus(string.Format(
                    LocalizationManager.Get("Loc_TriggerStudioConfigExportedFormat"),
                    exported, dialog.FileName));
            }
            catch (Exception ex)
            {
                SetConfigStatus(ex.Message);
            }
        }

        private void OnImportGameClick(object sender, RoutedEventArgs e)
        {
            ImportConfig(SelectedGame);
        }

        private void OnImportAllClick(object sender, RoutedEventArgs e)
        {
            ImportConfig(null);
        }

        private void ImportConfig(string targetGame)
        {
            if (Busy) return;
            if (!string.IsNullOrWhiteSpace(targetGame) && string.IsNullOrWhiteSpace(SelectedGame))
            {
                SetConfigStatus(LocalizationManager.Get("Loc_TriggerStudioConfigNoSelectedGame"));
                return;
            }
            var dialog = new OpenFileDialog
            {
                Title = LocalizationManager.Get("Loc_TriggerStudioImportDialogTitle"),
                Filter = "ApexSenseBridge Extended vibration config (*.ini)|*.ini|All files (*.*)|*.*",
                CheckFileExists = true,
                Multiselect = false,
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
            };
            if (dialog.ShowDialog(this) != true) return;
            string error;
            IList<string> affected;
            int imported;
            try
            {
                imported = profiles.Import(dialog.FileName, targetGame, out error, out affected);
                if (imported == 0)
                {
                    var message = string.Equals(error, "no_profiles", StringComparison.Ordinal)
                        ? LocalizationManager.Get("Loc_TriggerStudioConfigEmptyFile")
                        : LocalizationManager.Get("Loc_TriggerStudioConfigInvalidFile");
                    SetConfigStatus(string.Format(
                        LocalizationManager.Get("Loc_TriggerStudioConfigImportFailed"), message));
                    return;
                }
                profiles.Save(TriggerStudioPaths.ProfilesPath);
            }
            catch (Exception ex)
            {
                SetConfigStatus(string.Format(
                    LocalizationManager.Get("Loc_TriggerStudioConfigImportFailed"), ex.Message));
                return;
            }
            foreach (var key in timelineDrafts
                .Where(pair => affected.Any(game =>
                    string.Equals(pair.Value.Game, game, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(pair.Value.Game, SelectedGame, StringComparison.OrdinalIgnoreCase)))
                .Select(pair => pair.Key).ToList())
            {
                timelineDrafts.Remove(key);
            }
            var firstGame = targetGame ?? affected.FirstOrDefault();
            var firstProfile = profiles.ForGame(firstGame).FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(firstGame))
            {
                settings.TriggerStudioGameProcess =
                    TriggerGameDetector.NormalizeProcessName(firstGame);
                settings.Save();
            }
            ClearEditorSelection();
            RefreshGamesUi(firstGame, firstProfile != null ? firstProfile.Id : null);
            if (firstProfile != null)
            {
                var target = ModifiedList.Items.OfType<TriggerKickdownProfile>().FirstOrDefault(item =>
                    string.Equals(item.Id, firstProfile.Id, StringComparison.OrdinalIgnoreCase));
                if (target != null)
                {
                    isLoading = true;
                    ModifiedList.SelectedItem = target;
                    isLoading = false;
                    LoadModifiedSelection(target);
                }
            }
            SetConfigStatus(string.Format(
                LocalizationManager.Get("Loc_TriggerStudioConfigImportedFormat"),
                imported, string.Join(", ", affected)));
        }

        private void OnRestoreClick(object sender, RoutedEventArgs e)
        {
            if (Busy) return;
            var game = SelectedGame;
            if (string.IsNullOrWhiteSpace(game))
            {
                SetEditorStatus(LocalizationManager.Get("Loc_TriggerStudioNoGameSelected"));
                return;
            }
            var removed = profiles.DeleteGame(game);
            foreach (var key in timelineDrafts
                .Where(pair => string.Equals(pair.Value.Game, game, StringComparison.OrdinalIgnoreCase))
                .Select(pair => pair.Key).ToList())
            {
                timelineDrafts.Remove(key);
            }
            try
            {
                profiles.Save(TriggerStudioPaths.ProfilesPath);
            }
            catch (Exception ex)
            {
                SetEditorStatus(ex.Message);
                return;
            }
            var previousModified = editingModified ? selectedModified : null;
            var previousRecorded = selectedRecorded;
            selectedModified = null;
            editingModified = false;
            if (previousModified != null &&
                string.Equals(previousModified.Game, game, StringComparison.OrdinalIgnoreCase))
            {
                ClearEditorSelection();
            }
            RefreshGamesUi(game, null);
            if (previousRecorded != null &&
                string.Equals(previousRecorded.GameProcess, game, StringComparison.OrdinalIgnoreCase))
            {
                selectedModified = null;
                editingModified = false;
                selectedRecorded = previousRecorded;
                LoadRecordedSelection(previousRecorded);
            }
            var message = string.Format(LocalizationManager.Get("Loc_TriggerStudioRestoredFormat"), game);
            SetGamesStatus(message);
            SetEditorStatus(message);
            UpdateEditorEnabledState();
        }

        // ---------- Editor selection ----------

        private void ClearEditorSelection()
        {
            selectedRecorded = null;
            selectedModified = null;
            editingModified = false;
            isLoading = true;
            if (EffectList != null) EffectList.SelectedItem = null;
            if (ModifiedList != null) ModifiedList.SelectedItem = null;
            isLoading = false;
            if (TxtName == null) return;
            TxtName.Text = string.Empty;
            TxtGameInfo.Text = string.Empty;
            TxtSelectedEffect.Text = string.Empty;
            TxtRawBytes.Text = string.Empty;
            TxtSelectionHint.Text = LocalizationManager.Get("Loc_TriggerStudioSelectEffect");
            editorDirty = false;
            EditorPanel.Visibility = Visibility.Visible;
            TxtNotEditable.Visibility = Visibility.Collapsed;
            isLoading = true;
            ChkApplyBoth.IsChecked = false;
            isLoading = false;
            UpdateTriggerTargetBadge();
            if (PresetPopup != null) PresetPopup.IsOpen = false;
            StopPresetPreview();
            effectItems = new List<TriggerEffectItem>();
            weaponPresetItems = new List<TriggerWeaponPresetEffect>();
            vibrationSegments = new List<TriggerVibrationSegment>();
            selectedVibrationSegmentIndex = 0;
            updatingVibrationSegments = true;
            if (CboVibrationSegments != null) CboVibrationSegments.Items.Clear();
            updatingVibrationSegments = false;
            if (VibrationSegmentsBar != null) VibrationSegmentsBar.Visibility = Visibility.Collapsed;
            BuildEffectRows();
            TxtNoEffects.Visibility = Visibility.Collapsed;
            UpdateEditorEnabledState();
            UpdateValueLabels();
            UpdateTriggerVisual();
        }

        private void LoadRecordedSelection(RecordedTriggerEffect effect)
        {
            if (effect == null) { ClearEditorSelection(); return; }
            selectedRecorded = effect;
            selectedModified = null;
            editingModified = false;
            TxtNotEditable.Visibility = Visibility.Collapsed;
            if (string.IsNullOrWhiteSpace(effect.GameProcess))
            {
                effect.GameProcess = TriggerGameDetector.NormalizeProcessName(
                    settings.TriggerStudioGameProcess);
            }
            if (string.IsNullOrWhiteSpace(effect.Name)) effect.Name = effect.GameProcess;

            TriggerKickdownProfile draft;
            var fromDraft = timelineDrafts.TryGetValue(DraftKey(effect), out draft);
            var saved = profiles.FindMatch(effect.GameProcess, effect.Side, effect.Mode,
                effect.Mask, effect.Packed);
            var profile = fromDraft
                ? draft.Clone()
                : (saved ?? profiles.BuildDefault(effect, effect.GameProcess));
            TxtSelectedEffect.Text = effect.Label;
            TxtRawBytes.Text = effect.BytesDisplay;
            TxtSelectionHint.Text = string.Format(
                LocalizationManager.Get("Loc_TriggerStudioOccurrencesFormat"), effect.Occurrences);
            EditorPanel.Visibility = Visibility.Visible;
            PopulateEditor(profile);
            TxtName.Text = profile.Name;
            ChkApplyBoth.IsChecked = profile.MatchAnyFeedback;
            UpdateTriggerTargetBadge();
            TxtGameInfo.Text = FormatGameInfo(effect.GameProcess, effect.BytesDisplay);
            editorDirty = fromDraft;
            UpdateEditorEnabledState();
        }

        private void LoadModifiedSelection(TriggerKickdownProfile profile)
        {
            if (profile == null) { ClearEditorSelection(); return; }
            selectedModified = profile.Clone();
            selectedRecorded = null;
            editingModified = true;
            TxtNotEditable.Visibility = Visibility.Collapsed;
            EditorPanel.Visibility = Visibility.Visible;
            TxtSelectedEffect.Text = profile.DisplayName;
            TxtRawBytes.Text = profile.EffectId;
            TxtSelectionHint.Text = profile.Game;
            PopulateEditor(profile);
            TxtName.Text = profile.Name;
            ChkApplyBoth.IsChecked = profile.MatchAnyFeedback;
            UpdateTriggerTargetBadge();
            TxtGameInfo.Text = FormatGameInfo(profile.Game, profile.EffectId);
            editorDirty = false;
            UpdateEditorEnabledState();
        }

        private string FormatGameInfo(string game, string effectId)
        {
            var gameText = string.IsNullOrWhiteSpace(game)
                ? LocalizationManager.Get("Loc_TriggerStudioUnknownGame")
                : game;
            return string.Format(LocalizationManager.Get("Loc_TriggerStudioGameInfoFormat"),
                gameText, effectId ?? string.Empty);
        }

        // ---------- Multi-section vibration (Feedback profiles) ----------

        private bool SupportsVibrationSegments
        {
            get { return editorVibrationMode == 0x21; }
        }

        private string FormatVibrationSegment(int index, TriggerVibrationSegment segment)
        {
            return string.Format(CultureInfo.InvariantCulture,
                LocalizationManager.Get("Loc_TriggerStudioVibrationSegmentItemFormat"),
                index + 1, segment.StartPercent, segment.EndPercent,
                segment.MediumPercent, segment.Frequency);
        }

        private TriggerVibrationSegmentChoice MakeVibrationSegmentChoice(
            int index, TriggerVibrationSegment segment)
        {
            return new TriggerVibrationSegmentChoice
            {
                Text = FormatVibrationSegment(index, segment),
                Brush = VibrationSegmentBrush(index)
            };
        }

        private void InitializeVibrationSegments(TriggerKickdownProfile profile)
        {
            vibrationSegments = new List<TriggerVibrationSegment>();
            if (profile.VibrationSegments != null)
            {
                foreach (var segment in profile.VibrationSegments)
                    if (segment != null) vibrationSegments.Add(segment.Clone());
            }
            if (vibrationSegments.Count == 0 && !profile.VibrationSegmentsSpecified)
            {
                vibrationSegments.Add(new TriggerVibrationSegment
                {
                    StartPercent = Clamp(profile.StartPercent, 0, 99),
                    EndPercent = Clamp(profile.ClickPercent, 1, 100),
                    MediumPercent = Clamp(profile.MediumPercent, 0, 400),
                    Frequency = Clamp(profile.Frequency, 1, 180)
                });
            }
            else if (vibrationSegments.Count > 16)
            {
                vibrationSegments = vibrationSegments.Take(16).ToList();
            }
            // Number and colour sections in trigger-travel order (1 = leftmost).
            vibrationSegments = vibrationSegments
                .OrderBy(segment => segment.StartPercent)
                .ThenBy(segment => segment.EndPercent)
                .ToList();
            selectedVibrationSegmentIndex = 0;
            RebuildVibrationSegmentSelector();
            LoadSelectedVibrationSegmentIntoSliders();
            UpdateVibrationSegmentButtons();
        }

        private void RebuildVibrationSegmentSelector()
        {
            updatingVibrationSegments = true;
            try
            {
                CboVibrationSegments.Items.Clear();
                for (var index = 0; index < vibrationSegments.Count; ++index)
                    CboVibrationSegments.Items.Add(
                        MakeVibrationSegmentChoice(index, vibrationSegments[index]));
                if (vibrationSegments.Count > 0)
                    CboVibrationSegments.SelectedIndex =
                        Clamp(selectedVibrationSegmentIndex, 0, vibrationSegments.Count - 1);
            }
            finally
            {
                updatingVibrationSegments = false;
            }
            UpdateVibrationSegmentButtons();
        }

        private void RefreshSelectedVibrationSegmentText()
        {
            if (selectedVibrationSegmentIndex < 0 ||
                selectedVibrationSegmentIndex >= vibrationSegments.Count ||
                selectedVibrationSegmentIndex >= CboVibrationSegments.Items.Count) return;
            updatingVibrationSegments = true;
            try
            {
                CboVibrationSegments.Items[selectedVibrationSegmentIndex] =
                    MakeVibrationSegmentChoice(selectedVibrationSegmentIndex,
                        vibrationSegments[selectedVibrationSegmentIndex]);
                CboVibrationSegments.SelectedIndex = selectedVibrationSegmentIndex;
            }
            finally
            {
                updatingVibrationSegments = false;
            }
        }

        private void LoadSelectedVibrationSegmentIntoSliders()
        {
            if (selectedVibrationSegmentIndex < 0 ||
                selectedVibrationSegmentIndex >= vibrationSegments.Count) return;
            var segment = vibrationSegments[selectedVibrationSegmentIndex];
            isLoading = true;
            try
            {
                SliderStart.Value = Clamp(segment.StartPercent, 0, 99);
                SliderEnd.Value = Clamp(segment.EndPercent, 1, 100);
                if (SliderStart.Value >= SliderEnd.Value)
                    SliderStart.Value = Math.Max(0, SliderEnd.Value - 1);
                SliderMedium.Value = Clamp(segment.MediumPercent, 0, 400);
                SliderFrequency.Value = Clamp(segment.Frequency, 1, 180);
            }
            finally
            {
                isLoading = false;
            }
            UpdateValueLabels();
        }

        private void CaptureSlidersIntoSelectedSegment()
        {
            if (selectedVibrationSegmentIndex < 0 ||
                selectedVibrationSegmentIndex >= vibrationSegments.Count) return;
            var segment = vibrationSegments[selectedVibrationSegmentIndex];
            segment.StartPercent = Clamp((int)Math.Round(SliderStart.Value), 0, 99);
            segment.EndPercent = Clamp((int)Math.Round(SliderEnd.Value), 1, 100);
            if (segment.StartPercent >= segment.EndPercent)
                segment.StartPercent = Math.Max(0, segment.EndPercent - 1);
            segment.MediumPercent = Clamp((int)Math.Round(SliderMedium.Value), 0, 400);
            segment.Frequency = Clamp((int)Math.Round(SliderFrequency.Value), 1, 180);
        }

        private void UpdateVibrationSegmentButtons()
        {
            if (VibrationSegmentsBar == null) return;
            var editable = EditorEditable && !Busy && SupportsVibrationSegments;
            VibrationSegmentsBar.Visibility = SupportsVibrationSegments && HasEditorSelection
                ? Visibility.Visible : Visibility.Collapsed;
            CboVibrationSegments.IsEnabled = editable && vibrationSegments.Count > 0;
            BtnAddVibrationSegment.IsEnabled = editable && vibrationSegments.Count < 16;
            BtnRemoveVibrationSegment.IsEnabled = editable && vibrationSegments.Count > 0;
            if (SliderStart != null) SliderStart.IsEnabled = editable && vibrationSegments.Count > 0;
            if (SliderEnd != null) SliderEnd.IsEnabled = editable && vibrationSegments.Count > 0;
            if (SliderMedium != null) SliderMedium.IsEnabled = editable && vibrationSegments.Count > 0;
            if (SliderFrequency != null) SliderFrequency.IsEnabled = editable && vibrationSegments.Count > 0;
        }

        private void OnVibrationSegmentSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (updatingVibrationSegments || isLoading || !IsInitialized) return;
            var next = CboVibrationSegments.SelectedIndex;
            if (next < 0 || next >= vibrationSegments.Count ||
                next == selectedVibrationSegmentIndex) return;
            CaptureSlidersIntoSelectedSegment();
            selectedVibrationSegmentIndex = next;
            LoadSelectedVibrationSegmentIntoSliders();
            UpdateTriggerVisual();
        }

        private void OnAddVibrationSegmentClick(object sender, RoutedEventArgs e)
        {
            if (Busy || !EditorEditable || !SupportsVibrationSegments ||
                vibrationSegments.Count >= 16) return;
            CaptureSlidersIntoSelectedSegment();
            var previous = vibrationSegments.Count > 0
                ? vibrationSegments[Clamp(selectedVibrationSegmentIndex, 0, vibrationSegments.Count - 1)]
                : new TriggerVibrationSegment();
            int start, end;
            // Copy the previous section's length (start..end span), place the
            // new section directly after it; if there is no room after, place
            // an equally long section directly before it.
            var length = Math.Max(1, previous.EndPercent - previous.StartPercent);
            if (previous.EndPercent + length <= 100)
            {
                start = previous.EndPercent;
                end = previous.EndPercent + length;
            }
            else if (previous.StartPercent - length >= 0)
            {
                start = previous.StartPercent - length;
                end = previous.StartPercent;
            }
            else if (previous.EndPercent < 100)
            {
                start = previous.EndPercent;
                end = 100;
            }
            else if (previous.StartPercent > 0)
            {
                start = 0;
                end = previous.StartPercent;
            }
            else
            {
                // A 0-100% section leaves no free room; create a 0-50% copy.
                start = 0;
                end = 50;
            }
            var created = new TriggerVibrationSegment
            {
                StartPercent = start,
                EndPercent = end,
                MediumPercent = previous.MediumPercent,
                Frequency = previous.Frequency
            };
            vibrationSegments.Add(created);
            vibrationSegments = vibrationSegments
                .OrderBy(segment => segment.StartPercent)
                .ThenBy(segment => segment.EndPercent)
                .ToList();
            selectedVibrationSegmentIndex = vibrationSegments.IndexOf(created);
            RebuildVibrationSegmentSelector();
            LoadSelectedVibrationSegmentIntoSliders();
            editorDirty = true;
            UpdateTriggerVisual();
        }

        private void OnRemoveVibrationSegmentClick(object sender, RoutedEventArgs e)
        {
            RemoveSelectedVibrationSegment();
        }

        private void RemoveSelectedVibrationSegment()
        {
            if (Busy || !EditorEditable || !SupportsVibrationSegments ||
                vibrationSegments.Count == 0) return;
            CaptureSlidersIntoSelectedSegment();
            selectedVibrationSegmentIndex = Clamp(selectedVibrationSegmentIndex, 0,
                vibrationSegments.Count - 1);
            vibrationSegments.RemoveAt(selectedVibrationSegmentIndex);
            selectedVibrationSegmentIndex = Math.Min(selectedVibrationSegmentIndex,
                vibrationSegments.Count - 1);
            if (selectedVibrationSegmentIndex < 0) selectedVibrationSegmentIndex = 0;
            RebuildVibrationSegmentSelector();
            LoadSelectedVibrationSegmentIntoSliders();
            UpdateVibrationSegmentButtons();
            editorDirty = true;
            UpdateTriggerVisual();
        }

        private void OnTriggerTimelineRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (Busy || !EditorEditable || !SupportsVibrationSegments) return;
            var point = e.GetPosition(TriggerBarCanvas);
            var trackWidth = Math.Max(20.0, TriggerBarCanvas.ActualWidth - 10.0);
            TimelineDragMode mode;
            var hit = HitTestTimelineSegment(point, trackWidth, out mode);
            if (hit < 0 || mode == TimelineDragMode.None) { e.Handled = true; return; }
            if (hit != selectedVibrationSegmentIndex)
            {
                CaptureSlidersIntoSelectedSegment();
                selectedVibrationSegmentIndex = hit;
                updatingVibrationSegments = true;
                try { CboVibrationSegments.SelectedIndex = hit; }
                finally { updatingVibrationSegments = false; }
                LoadSelectedVibrationSegmentIntoSliders();
                UpdateTriggerVisual();
            }
            var menu = new ContextMenu
            {
                PlacementTarget = TriggerBarCanvas,
                Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint
            };
            var remove = new MenuItem
            {
                Header = LocalizationManager.Get("Loc_TriggerStudioRemoveVibrationMenu")
            };
            remove.Click += (s, args) => RemoveSelectedVibrationSegment();
            menu.Items.Add(remove);
            menu.IsOpen = true;
            e.Handled = true;
        }

        // ---------- Dragging vibration sections on the trigger timeline ----------

        private bool CanDragTimelineSegments
        {
            get
            {
                return SupportsVibrationSegments && EditorEditable && !Busy &&
                       !playbackRunning && !isLoading && HasEditorSelection &&
                       vibrationSegments.Count > 0;
            }
        }

        private int HitTestTimelineSegment(Point point, double trackWidth,
                                           out TimelineDragMode mode)
        {
            mode = TimelineDragMode.None;
            if (point.Y < 27.0 || point.Y > 74.0) return -1;
            var percent = ClampDouble(point.X / Math.Max(20.0, trackWidth) * 100.0, 0.0, 100.0);
            var edgePercent = Math.Max(0.8, 8.0 / Math.Max(20.0, trackWidth) * 100.0);
            Func<double, double, bool> nearStart = (value, start) =>
                Math.Abs(value - start) <= edgePercent;
            if (selectedVibrationSegmentIndex >= 0 &&
                selectedVibrationSegmentIndex < vibrationSegments.Count)
            {
                var selected = vibrationSegments[selectedVibrationSegmentIndex];
                if (Math.Abs(percent - selected.StartPercent) <= edgePercent)
                {
                    mode = TimelineDragMode.ResizeStart;
                    return selectedVibrationSegmentIndex;
                }
                if (Math.Abs(percent - selected.EndPercent) <= edgePercent)
                {
                    mode = TimelineDragMode.ResizeEnd;
                    return selectedVibrationSegmentIndex;
                }
            }
            for (var index = vibrationSegments.Count - 1; index >= 0; --index)
            {
                var segment = vibrationSegments[index];
                if (percent < segment.StartPercent - edgePercent ||
                    percent > segment.EndPercent + edgePercent) continue;
                var closeToStart = nearStart(percent, segment.StartPercent);
                var closeToEnd = Math.Abs(percent - segment.EndPercent) <= edgePercent;
                if (closeToStart && (!closeToEnd ||
                    Math.Abs(percent - segment.StartPercent) <=
                    Math.Abs(percent - segment.EndPercent)))
                    mode = TimelineDragMode.ResizeStart;
                else if (closeToEnd) mode = TimelineDragMode.ResizeEnd;
                else mode = TimelineDragMode.Move;
                return index;
            }
            return -1;
        }

        private void OnTriggerTimelineMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (TriggerBarCanvas.Background == null)
                TriggerBarCanvas.Background = Brushes.Transparent;
            if (!CanDragTimelineSegments) return;
            var position = e.GetPosition(TriggerBarCanvas);
            var trackWidth = Math.Max(20.0, TriggerBarCanvas.ActualWidth - 10.0);
            TimelineDragMode mode;
            var hit = HitTestTimelineSegment(position, trackWidth, out mode);
            if (hit < 0 || mode == TimelineDragMode.None) return;
            if (hit != selectedVibrationSegmentIndex)
            {
                CaptureSlidersIntoSelectedSegment();
                selectedVibrationSegmentIndex = hit;
                updatingVibrationSegments = true;
                try
                {
                    if (hit < CboVibrationSegments.Items.Count)
                        CboVibrationSegments.SelectedIndex = hit;
                }
                finally
                {
                    updatingVibrationSegments = false;
                }
                LoadSelectedVibrationSegmentIntoSliders();
            }
            timelineDragMode = mode;
            timelineDragSegmentIndex = hit;
            timelineDragOrigin = position;
            timelineDragTrackWidth = trackWidth;
            timelineDragStartStart = vibrationSegments[hit].StartPercent;
            timelineDragStartEnd = vibrationSegments[hit].EndPercent;
            timelineDragMoved = false;
            TriggerBarCanvas.CaptureMouse();
            e.Handled = true;
            UpdateTriggerVisual();
        }

        private void OnTriggerTimelineMouseMove(object sender, MouseEventArgs e)
        {
            if (timelineDragMode == TimelineDragMode.None)
            {
                if (!CanDragTimelineSegments)
                {
                    TriggerBarCanvas.Cursor = null;
                    return;
                }
                var hover = e.GetPosition(TriggerBarCanvas);
                var hoverWidth = Math.Max(20.0, TriggerBarCanvas.ActualWidth - 10.0);
                TimelineDragMode hoverMode;
                var hoverIndex = HitTestTimelineSegment(hover, hoverWidth, out hoverMode);
                TriggerBarCanvas.Cursor = hoverIndex < 0 ? null :
                    (hoverMode == TimelineDragMode.Move ? Cursors.SizeAll : Cursors.SizeWE);
                return;
            }
            var position = e.GetPosition(TriggerBarCanvas);
            var delta = (int)Math.Round((position.X - timelineDragOrigin.X) /
                                        Math.Max(20.0, timelineDragTrackWidth) * 100.0);
            if (!ApplyTimelineDragDelta(delta)) return;
            e.Handled = true;
        }

        private bool ApplyTimelineDragDelta(int delta)
        {
            if (timelineDragMode == TimelineDragMode.None ||
                timelineDragSegmentIndex < 0 ||
                timelineDragSegmentIndex >= vibrationSegments.Count) return false;
            var newStart = timelineDragStartStart;
            var newEnd = timelineDragStartEnd;
            switch (timelineDragMode)
            {
                case TimelineDragMode.Move:
                    var shift = Clamp(delta, -timelineDragStartStart, 100 - timelineDragStartEnd);
                    newStart = timelineDragStartStart + shift;
                    newEnd = timelineDragStartEnd + shift;
                    break;
                case TimelineDragMode.ResizeStart:
                    newStart = Clamp(timelineDragStartStart + delta, 0, timelineDragStartEnd - 1);
                    break;
                case TimelineDragMode.ResizeEnd:
                    newEnd = Clamp(timelineDragStartEnd + delta, timelineDragStartStart + 1, 100);
                    break;
            }
            var segment = vibrationSegments[timelineDragSegmentIndex];
            if (segment.StartPercent == newStart && segment.EndPercent == newEnd) return false;
            timelineDragMoved = true;
            segment.StartPercent = newStart;
            segment.EndPercent = newEnd;
            isLoading = true;
            try
            {
                SliderStart.Value = newStart;
                SliderEnd.Value = newEnd;
            }
            finally
            {
                isLoading = false;
            }
            UpdateValueLabels();
            RefreshSelectedVibrationSegmentText();
            editorDirty = true;
            UpdateTriggerVisual();
            return true;
        }

        private void SortVibrationSegmentsKeepingSelected(int selectedIndex)
        {
            if (selectedIndex < 0 || selectedIndex >= vibrationSegments.Count) return;
            var selected = vibrationSegments[selectedIndex];
            vibrationSegments = vibrationSegments
                .OrderBy(segment => segment.StartPercent)
                .ThenBy(segment => segment.EndPercent)
                .ToList();
            selectedVibrationSegmentIndex = Math.Max(0, vibrationSegments.IndexOf(selected));
            RebuildVibrationSegmentSelector();
            LoadSelectedVibrationSegmentIntoSliders();
        }

        private void FinishTimelineDrag(bool releaseCapture)
        {
            if (timelineDragMode == TimelineDragMode.None) return;
            var moved = timelineDragMoved;
            var index = timelineDragSegmentIndex;
            timelineDragMode = TimelineDragMode.None;
            timelineDragSegmentIndex = -1;
            timelineDragMoved = false;
            if (releaseCapture && TriggerBarCanvas.IsMouseCaptured)
                TriggerBarCanvas.ReleaseMouseCapture();
            TriggerBarCanvas.Cursor = null;
            if (moved)
            {
                SortVibrationSegmentsKeepingSelected(index);
                editorDirty = true;
                UpdateTriggerVisual();
            }
        }

        private void OnTriggerTimelineMouseUp(object sender, MouseButtonEventArgs e)
        {
            if (timelineDragMode == TimelineDragMode.None) return;
            FinishTimelineDrag(true);
            e.Handled = true;
        }

        private void OnTriggerTimelineLostMouseCapture(object sender, MouseEventArgs e)
        {
            FinishTimelineDrag(false);
        }

        private void OnTriggerTimelineMouseLeave(object sender, MouseEventArgs e)
        {
            if (timelineDragMode == TimelineDragMode.None) TriggerBarCanvas.Cursor = null;
        }

        private static double ClampDouble(double value, double minimum, double maximum)
        {
            return Math.Max(minimum, Math.Min(maximum, value));
        }

        // ---------- Trigger / weapon preset palette (1:1 Controller Test mapping) ----------

        private void InitializePresetPalette()
        {
            if (PresetModesPanel == null || PresetWeaponsPanel == null) return;
            PresetModesPanel.Children.Clear();
            PresetWeaponsPanel.Children.Clear();
            foreach (var preset in TriggerEditorPresets.All)
            {
                var name = LocalizationManager.Get(preset.NameKey);
                if (preset.IsWeapon)
                {
                    PresetWeaponsPanel.Children.Add(CreateWeaponPresetCard(preset, name));
                }
                else
                {
                    var chip = new Border
                    {
                        Tag = preset.Id,
                        Background = ModeChipBg,
                        BorderBrush = ModeChipBorder,
                        BorderThickness = new Thickness(1),
                        CornerRadius = new CornerRadius(13),
                        Padding = new Thickness(9, 4, 9, 4),
                        Margin = new Thickness(0, 0, 6, 5),
                        Cursor = Cursors.Hand,
                        ToolTip = string.Format(LocalizationManager.Get("Loc_TriggerStudioPresetChipHint"), name),
                        Child = new TextBlock
                        {
                            Text = name, FontSize = 10.5, Foreground = TextBrush,
                            VerticalAlignment = VerticalAlignment.Center
                        }
                    };
                    chip.PreviewMouseLeftButtonDown += OnPresetElementMouseDown;
                    chip.PreviewMouseMove += OnPresetElementMouseMove;
                    chip.PreviewMouseLeftButtonUp += OnPresetElementMouseUp;
                    PresetModesPanel.Children.Add(chip);
                }
            }
            if (TriggerEditorPresets.Find(selectedPresetCardId) == null ||
                !TriggerEditorPresets.Find(selectedPresetCardId).IsWeapon)
                selectedPresetCardId = "weapon:machinegun";
            SyncPresetControls(TriggerEditorPresets.Find(selectedPresetCardId), true);
            UpdatePresetCardSelectionStyles();
            UpdatePresetChipAvailability();
        }

        private static string PresetDescriptionKey(TriggerEditorPreset preset)
        {
            switch (preset.Id)
            {
                case "weapon:machinegun": return "Loc_TriggerPresetDescMachineGun";
                case "weapon:rifle": return "Loc_TriggerPresetDescRifle";
                case "weapon:smg": return "Loc_TriggerPresetDescSubmachineGun";
                case "weapon:lmg": return "Loc_TriggerPresetDescLightMachineGun";
                case "weapon:pistol": return "Loc_TriggerPresetDescPistol";
                case "weapon:shotgun": return "Loc_TriggerPresetDescShotgun";
                case "weapon:sniperrifle": return "Loc_TriggerPresetDescSniperRifle";
                case "weapon:sword": return "Loc_TriggerPresetDescSword";
                case "weapon:blade": return "Loc_TriggerPresetDescBlade";
                case "weapon:dagger": return "Loc_TriggerPresetDescDagger";
                case "weapon:axe": return "Loc_TriggerPresetDescAxe";
                default: return "Loc_TriggerPresetDescClub";
            }
        }

        private static string PresetIconGeometryData(string id)
        {
            switch (id)
            {
                case "weapon:machinegun":
                    return "M2,9 H15 V13 H12 V16 H9 V13 H5 L2,15 Z M15,10 H22 M18,12 V16 M5,16 L3,20 M10,16 V19";
                case "weapon:rifle":
                    return "M2,15 L14,7 H19 V10 H16 L7,17 H4 Z M19,8 H22 M17,14 L14,20";
                case "weapon:smg":
                    return "M5,8 H17 V12 H12 V15 H9 V12 H5 Z M17,9 H21 M11,15 V19";
                case "weapon:lmg":
                    return "M3,8 H19 V12 H15 V15 H12 V12 H7 Z M19,10 H22 M5,15 L2,20 M12,15 L14,20";
                case "weapon:pistol":
                    return "M4,8 H20 V12 H13 L12,16 H9 L9,12 H4 Z M9,12 L7,18";
                case "weapon:shotgun":
                    return "M2,14 L17,7 H21 V10 H19 L5,17 Z M4,19 L14,14";
                case "weapon:sniperrifle":
                    return "M2,12 H22 M12,4 V20 M7,17 L12,14 L17,17 M17,8 H18";
                case "weapon:sword":
                    return "M4,19 L17,6 M14,5 L19,10 M7,13 L11,17 M3,20 L5,18";
                case "weapon:blade":
                    return "M5,19 C8,11 14,6 21,4 C17,10 13,15 7,18 M4,19 L8,20";
                case "weapon:dagger":
                    return "M12,3 L15,11 L13,15 L12,13 L11,15 L9,11 Z M8,16 H16 M12,16 V21";
                case "weapon:axe":
                    return "M6,20 L16,6 M11,4 C16,5 20,8 20,11 C17,10 14,10 12,12 M9,16 L13,18";
                default:
                    return "M8,20 L16,8 M14,4 C18,4 21,8 19,12 C17,15 13,13 11,12 L8,8 C6,6 8,4 12,4";
            }
        }

        private Border CreateWeaponPresetIconBadge(string id)
        {
            var badge = new Border
            {
                Width = 34, Height = 34, CornerRadius = new CornerRadius(8),
                Background = PresetIconBg, Margin = new Thickness(0, 0, 9, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Child = new Viewbox
                {
                    Width = 24, Height = 24,
                    Child = new System.Windows.Shapes.Path
                    {
                        Data = Geometry.Parse(PresetIconGeometryData(id)),
                        Stroke = PresetIconStroke, StrokeThickness = 1.7,
                        StrokeStartLineCap = PenLineCap.Round,
                        StrokeEndLineCap = PenLineCap.Round,
                        StrokeLineJoin = PenLineJoin.Round,
                        Fill = Brushes.Transparent
                    }
                }
            };
            return badge;
        }

        private Border CreateWeaponPresetCard(TriggerEditorPreset preset, string name)
        {
            var card = new Border
            {
                Tag = preset.Id,
                Width = 192, Height = 60,
                Margin = new Thickness(0, 0, 6, 4),
                CornerRadius = new CornerRadius(8),
                BorderThickness = new Thickness(1),
                BorderBrush = PresetCardBorder,
                Background = PresetCardBg,
                Padding = new Thickness(8, 5, 7, 5),
                Cursor = Cursors.Hand
            };
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(40) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var badge = CreateWeaponPresetIconBadge(preset.Id);
            Grid.SetColumn(badge, 0);
            var texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var title = MakeText(name, 11.2, TextBrush, FontWeights.SemiBold);
            title.TextTrimming = TextTrimming.CharacterEllipsis;
            var desc = MakeText(LocalizationManager.Get(PresetDescriptionKey(preset)), 10.2, SoftTextBrush);
            desc.TextWrapping = TextWrapping.Wrap;
            desc.TextTrimming = TextTrimming.None;
            desc.MaxHeight = 30;
            desc.Margin = new Thickness(0, 1, 0, 0);
            desc.LineHeight = 12;
            texts.Children.Add(title);
            texts.Children.Add(desc);
            Grid.SetColumn(texts, 1);
            grid.Children.Add(badge);
            grid.Children.Add(texts);
            card.Child = grid;
            card.PreviewMouseLeftButtonDown += OnPresetElementMouseDown;
            card.PreviewMouseMove += OnPresetElementMouseMove;
            card.PreviewMouseLeftButtonUp += OnPresetElementMouseUp;
            return card;
        }

        // Unified custom drag + double-click handling for weapon cards and
        // the additional mode chips. A DoDragDrop from a WPF Popup was unreliable
        // (and cards lost MouseMove as soon as the pointer left them), so the
        // pressed element captures the mouse and we hit-test the timeline in
        // main-window coordinates. Releasing over the timeline adds the preset
        // at that point; double-click adds it at the native test start.
        private void OnPresetElementMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (Busy || !EditorEditable) return;
            var element = sender as FrameworkElement;
            var id = element != null ? element.Tag as string : null;
            if (string.IsNullOrEmpty(id)) return;
            var preset = TriggerEditorPresets.Find(id);
            if (preset == null) return;
            if (presetPreviewDebounceTimer != null) presetPreviewDebounceTimer.Stop();
            if (preset.IsWeapon) SelectPresetCard(id);
            if (e.ClickCount == 2)
            {
                ResetPresetDrag();
                AddTriggerPreset(id, null);
                e.Handled = true;
                return;
            }
            presetDragStart = e.GetPosition(this);
            presetDragId = id;
            presetDragElement = element;
            presetDragMoved = false;
            presetDragOverTimeline = false;
            try { element.CaptureMouse(); } catch { }
            e.Handled = true;
        }

        private void OnPresetElementMouseMove(object sender, MouseEventArgs e)
        {
            if (!presetDragStart.HasValue || string.IsNullOrEmpty(presetDragId)) return;
            if (!presetDragMoved)
            {
                if (e.LeftButton != MouseButtonState.Pressed)
                {
                    ResetPresetDrag();
                    return;
                }
                var current = e.GetPosition(this);
                if (Math.Abs(current.X - presetDragStart.Value.X) < SystemParameters.MinimumHorizontalDragDistance &&
                    Math.Abs(current.Y - presetDragStart.Value.Y) < SystemParameters.MinimumVerticalDragDistance)
                    return;
                presetDragMoved = true;
                Mouse.OverrideCursor = Cursors.Cross;
            }
            UpdatePresetDragHover(e);
            e.Handled = true;
        }

        private void OnPresetElementMouseUp(object sender, MouseButtonEventArgs e)
        {
            if (string.IsNullOrEmpty(presetDragId)) return;
            var id = presetDragId;
            var moved = presetDragMoved;
            var over = presetDragOverTimeline;
            var point = TriggerBarCanvas != null ? e.GetPosition(TriggerBarCanvas) : new Point(-1, -1);
            ResetPresetDrag();
            if (moved && over && CanAddTriggerPreset)
            {
                var trackWidth = Math.Max(20.0, TriggerBarCanvas.ActualWidth - 10.0);
                var percent = Clamp((int)Math.Round(point.X / trackWidth * 100.0), 1, 100);
                AddTriggerPreset(id, percent);
                StopPresetPreview();
            }
            else if (!moved && !Busy)
            {
                // A plain click selects the card/chip and immediately auditions
                // that preset on the gamepad (no need to drag it in first).
                var preset = TriggerEditorPresets.Find(id);
                if (preset != null && EditorEditable)
                    _ = PreviewPresetOnGamepadAsync(preset);
            }
            e.Handled = true;
        }

        // ---------- Instant gamepad audition on card/mode selection ----------

        private TriggerKickdownProfile BuildPresetPreviewProfile(TriggerEditorPreset preset,
            int strengthPercent, int periodPercent)
        {
            var source = ReadEditorProfile();
            if (source == null)
            {
                source = new TriggerKickdownProfile
                {
                    Game = SelectedGame ?? settings.TriggerStudioGameProcess ?? string.Empty,
                    Name = SelectedGame ?? string.Empty,
                    Mode = 0x21,
                    SourceSide = selectedRecorded != null ? selectedRecorded.Side : "rt",
                    StartPercent = 0, ClickPercent = 1, MediumPercent = 0, Frequency = 85,
                    Effects = new List<TriggerEffectItem>(),
                    WeaponPresets = new List<TriggerWeaponPresetEffect>(),
                    VibrationSegments = new List<TriggerVibrationSegment>(),
                    VibrationSegmentsSpecified = true,
                    VibrationBoostPercent = 100
                };
            }
            var preview = source.Clone();
            preview.Mode = 0x21;
            preview.Effects = new List<TriggerEffectItem>();
            preview.WeaponPresets = new List<TriggerWeaponPresetEffect>();
            preview.VibrationSegments = new List<TriggerVibrationSegment>();
            preview.VibrationSegmentsSpecified = true;
            preview.StartPercent = 0;
            preview.ClickPercent = 1;
            preview.MediumPercent = 0;
            preview.Frequency = 85;
            var level = PresetLevelFromStrength(strengthPercent);
            if (preset.IsWeapon)
            {
                var presetName = preset.Id.StartsWith("weapon:", StringComparison.OrdinalIgnoreCase)
                    ? preset.Id.Substring("weapon:".Length) : preset.Id;
                preview.WeaponPresets.Add(new TriggerWeaponPresetEffect
                {
                    Preset = presetName,
                    Level = 4,
                    StartRaw = Clamp(preset.DefaultStartRaw, 0, 255),
                    StrengthPercent = Clamp(strengthPercent, 25, 150),
                    PeriodPercent = PresetHasFrequencyControl(preset)
                        ? Clamp(periodPercent, 25, 200) : 100
                });
                return preview;
            }
            if (preset.Kind == TriggerEditorPresetKind.Snap)
            {
                preview.Effects.Add(new TriggerEffectItem
                {
                    PositionPercent = 60, Shape = 1,
                    StrengthPercent = Clamp(strengthPercent, 25, 150)
                });
                return preview;
            }
            // Continuous modes: mirror AddModePreset's native-equivalent pattern
            // (default starts, no overlap trimming — this is a standalone audition).
            var created = new List<TriggerVibrationSegment>();
            var nativeStrength = PresetVibrationStrength[level];
            if (preset.Kind == TriggerEditorPresetKind.Pulsation)
            {
                created.Add(new TriggerVibrationSegment
                {
                    StartPercent = 10, EndPercent = 100,
                    MediumPercent = PresetVibrationMediumPercent[level], Frequency = 130
                });
            }
            else if (preset.Kind == TriggerEditorPresetKind.Resistance)
            {
                const int firstZone = 1, lastZone = 9, span = lastZone - firstZone;
                for (var zone = firstZone; zone <= lastZone; ++zone)
                {
                    var sectionStart = (int)Math.Round(10 + 90 * (double)(zone - firstZone) / 9.0);
                    var sectionEnd = zone == lastZone
                        ? 100
                        : (int)Math.Round(10 + 90 * (double)(zone - firstZone + 1) / 9.0);
                    if (sectionEnd <= sectionStart) sectionEnd = Math.Min(100, sectionStart + 1);
                    var zoneStrength = 1 + ((nativeStrength - 1) * (zone - firstZone) + span / 2) / span;
                    created.Add(new TriggerVibrationSegment
                    {
                        StartPercent = sectionStart, EndPercent = sectionEnd,
                        MediumPercent = Clamp(40 * zoneStrength, 0, 400), Frequency = 85
                    });
                }
            }
            else
            {
                const double start = 10, end = 70;
                const int steps = 8;
                for (var step = 0; step < steps; ++step)
                {
                    var sectionStart = (int)Math.Round(start + (end - start) * step / steps);
                    var sectionEnd = step == steps - 1
                        ? (int)end
                        : (int)Math.Round(start + (end - start) * (step + 1) / steps);
                    if (sectionEnd <= sectionStart) sectionEnd = Math.Min(100, sectionStart + 1);
                    var midpoint = (sectionStart + sectionEnd) / 2.0;
                    var draw = ClampDouble((midpoint - start) / (end - start), 0.0, 1.0);
                    created.Add(new TriggerVibrationSegment
                    {
                        StartPercent = sectionStart, EndPercent = sectionEnd,
                        MediumPercent = Clamp((int)Math.Round(30.0 * nativeStrength * draw), 0, 400),
                        Frequency = 85
                    });
                }
                preview.Effects.Add(new TriggerEffectItem
                {
                    PositionPercent = 70, Shape = 1,
                    StrengthPercent = PresetBowSnapStrengthPercent[level]
                });
            }
            preview.VibrationSegments = created;
            if (created.Count > 0)
            {
                preview.StartPercent = created[0].StartPercent;
                preview.ClickPercent = created[0].EndPercent;
                preview.MediumPercent = created[0].MediumPercent;
                preview.Frequency = created[0].Frequency;
            }
            return preview;
        }

        private async Task PreviewPresetOnGamepadAsync(TriggerEditorPreset preset)
        {
            if (preset == null || Busy || !EditorEditable) return;
            var version = ++presetPreviewVersion;
            presetPreviewPresetId = preset.Id;
            var strengthPercent = PresetStrengthPercentValue();
            var periodPercent = PresetHasFrequencyControl(preset)
                ? PresetFrequencyPeriodPercent() : 100;
            TriggerKickdownProfile preview;
            try
            {
                preview = BuildPresetPreviewProfile(preset, strengthPercent, periodPercent);
            }
            catch (Exception ex)
            {
                SetEditorStatus(string.Format(
                    LocalizationManager.Get("Loc_TriggerStudioSimulateFailed"), ex.Message));
                return;
            }
            var game = string.IsNullOrWhiteSpace(preview.Game) ? SelectedGame : preview.Game;
            var playbackSide = "both";
            if (ChkApplyBoth.IsChecked != true)
                playbackSide = string.Equals(preview.SourceSide, "lt", StringComparison.OrdinalIgnoreCase)
                    ? "lt" : "rt";
            var hadBridge = SessionActive || (sessionManager != null && sessionManager.IsSessionActive);
            if (hadBridge || (sessionManager != null && sessionManager.IsBusy))
            {
                sessionOperationPending = true;
                UpdateEditorEnabledState();
                SetEditorStatus(LocalizationManager.Get("Loc_TriggerStudioStoppingBridgeForPlay"));
                var stopped = await StopBridgeForPlaybackAsync();
                sessionOperationPending = false;
                UpdateEditorEnabledState();
                if (version != presetPreviewVersion) return;
                if (!stopped)
                {
                    var stopReason = string.IsNullOrWhiteSpace(lastBridgeError)
                        ? LocalizationManager.Get("Loc_TriggerStudioSimulateFailedGeneric")
                        : lastBridgeError;
                    SetEditorStatus(string.Format(
                        LocalizationManager.Get("Loc_TriggerStudioSimulateFailed"), stopReason));
                    return;
                }
            }
            if (version != presetPreviewVersion) return;
            try
            {
                TriggerStudioProfiles.WriteSinglePreview(TriggerStudioPaths.PreviewProfilePath, preview);
            }
            catch (Exception ex)
            {
                SetEditorStatus(string.Format(
                    LocalizationManager.Get("Loc_TriggerStudioSimulateFailed"), ex.Message));
                return;
            }
            string resolvedTuningGame;
            var strength = ResolvePlaybackTriggerStrength(game, out resolvedTuningGame);
            if (presetPreviewRunning)
            {
                // Let the previous audition exit off the UI thread before the
                // next preset is started; StopPresetPreview bumps the version.
                await Task.Run(() => testService.StopCustomTriggerPlayback());
                if (version != presetPreviewVersion) return;
            }
            presetPreviewRunning = false;
            bool started;
            try
            {
                started = testService.StartCustomTriggerPlayback(
                    TriggerStudioPaths.PreviewProfilePath, playbackSide, strength);
            }
            catch (Exception ex)
            {
                SetEditorStatus(string.Format(
                    LocalizationManager.Get("Loc_TriggerStudioSimulateFailed"), ex.Message));
                UpdateEditorEnabledState();
                return;
            }
            if (version != presetPreviewVersion) return;
            if (!started)
            {
                var reason = testService.LastCliError;
                if (string.IsNullOrWhiteSpace(reason))
                    reason = LocalizationManager.Get("Loc_TriggerStudioSimulateFailedGeneric");
                SetEditorStatus(string.Format(
                    LocalizationManager.Get("Loc_TriggerStudioSimulateFailed"), reason));
                UpdateEditorEnabledState();
                return;
            }
            presetPreviewRunning = true;
            UpdateEditorEnabledState();
            SetEditorStatus(string.Format(
                LocalizationManager.Get("Loc_TriggerStudioPresetPreviewing"),
                LocalizationManager.Get(preset.NameKey)));
            if (version == presetPreviewVersion &&
                (PresetStrengthPercentValue() != strengthPercent ||
                 (PresetHasFrequencyControl(preset) &&
                  PresetFrequencyPeriodPercent() != periodPercent)))
            {
                // Sliders moved while a bridge stop or the start was in flight.
                SchedulePresetPreviewRefresh();
            }
            try
            {
                AppLog.WriteLine("tray_detection.log",
                    "[TriggerStudio] Preset preview: id='" + preset.Id + "' strength=" + strength +
                    " side=" + playbackSide + " game='" + (game ?? string.Empty) + "'");
            }
            catch { }
        }

        private void SchedulePresetPreviewRefresh()
        {
            if (presetPreviewDebounceTimer == null) return;
            // Debounce slider ticks: restart the audition once the user pauses.
            presetPreviewDebounceTimer.Stop();
            presetPreviewDebounceTimer.Start();
        }

        private void OnPresetPreviewDebounceTick(object sender, EventArgs e)
        {
            if (presetPreviewDebounceTimer != null) presetPreviewDebounceTimer.Stop();
            if (string.IsNullOrEmpty(presetPreviewPresetId)) return;
            if (PresetPopup == null || !PresetPopup.IsOpen) return;
            if (Busy)
            {
                if (sessionOperationPending) SchedulePresetPreviewRefresh();
                return;
            }
            if (!EditorEditable) return;
            var preset = TriggerEditorPresets.Find(presetPreviewPresetId);
            if (preset != null) _ = PreviewPresetOnGamepadAsync(preset);
        }

        private void StopPresetPreview()
        {
            presetPreviewVersion++;
            presetPreviewPresetId = "";
            if (presetPreviewDebounceTimer != null) presetPreviewDebounceTimer.Stop();
            if (!presetPreviewRunning) return;
            presetPreviewRunning = false;
            try { testService.StopCustomTriggerPlayback(); } catch { }
            try { UpdateEditorEnabledState(); } catch { }
        }

        private void UpdatePresetDragHover(MouseEventArgs e)
        {
            if (!presetDragMoved || TriggerBarCanvas == null || !CanAddTriggerPreset)
            {
                presetDragOverTimeline = false;
                if (TriggerBarCanvas != null) TriggerBarCanvas.Background = Brushes.Transparent;
                return;
            }
            var point = e.GetPosition(TriggerBarCanvas);
            var over = point.X >= 0 && point.Y >= 0 &&
                       point.X <= TriggerBarCanvas.ActualWidth &&
                       point.Y <= TriggerBarCanvas.ActualHeight;
            presetDragOverTimeline = over;
            TriggerBarCanvas.Background = over ? PresetDropBrush : Brushes.Transparent;
            if (over)
            {
                var trackWidth = Math.Max(20.0, TriggerBarCanvas.ActualWidth - 10.0);
                var percent = Clamp((int)Math.Round(point.X / trackWidth * 100.0), 1, 100);
                var preset = TriggerEditorPresets.Find(presetDragId);
                if (preset != null)
                    SetEditorStatus(string.Format(
                        LocalizationManager.Get("Loc_TriggerStudioPresetDragDropHint"),
                        LocalizationManager.Get(preset.NameKey), percent));
            }
        }

        private void ResetPresetDrag()
        {
            presetDragMoved = false;
            presetDragOverTimeline = false;
            if (presetDragElement != null)
            {
                try { presetDragElement.ReleaseMouseCapture(); } catch { }
                presetDragElement = null;
            }
            presetDragStart = null;
            presetDragId = null;
            Mouse.OverrideCursor = null;
            // Every timeline child is IsHitTestVisible=false so the Canvas is the
            // single mouse target. A null Background makes the Canvas invisible
            // to hit testing, which broke section click/drag after closing the
            // presets window (ResetPresetDrag runs from the close path). Always
            // keep the transparent hit surface.
            if (TriggerBarCanvas != null) TriggerBarCanvas.Background = Brushes.Transparent;
        }

        private void SelectPresetCard(string id)
        {
            var preset = TriggerEditorPresets.Find(id);
            if (preset == null || !preset.IsWeapon) return;
            if (selectedPresetCardId != id)
            {
                selectedPresetCardId = id;
                SyncPresetControls(preset, true);
                UpdatePresetCardSelectionStyles();
            }
            UpdatePresetChipAvailability();
        }

        private void UpdatePresetCardSelectionStyles()
        {
            if (PresetWeaponsPanel == null) return;
            foreach (var child in PresetWeaponsPanel.Children)
            {
                var card = child as Border;
                if (card == null) continue;
                var selected = string.Equals(card.Tag as string, selectedPresetCardId,
                    StringComparison.OrdinalIgnoreCase);
                card.Background = selected ? PresetCardSelBg : PresetCardBg;
                card.BorderBrush = selected ? PresetCardSelBorder : PresetCardBorder;
                var grid = card.Child as Grid;
                if (grid != null && grid.Children.Count > 0)
                {
                    var badge = grid.Children[0] as Border;
                    if (badge != null) badge.Background = selected ? PresetIconSelBg : PresetIconBg;
                    var viewbox = badge != null ? badge.Child as Viewbox : null;
                    var path = viewbox != null ? viewbox.Child as System.Windows.Shapes.Path : null;
                    if (path != null)
                        path.Stroke = selected ? TextBrush : PresetIconStroke;
                }
            }
        }

        private static bool PresetHasFrequencyControl(TriggerEditorPreset preset)
        {
            return preset != null && preset.IsWeapon &&
                   (preset.Id == "weapon:machinegun" || preset.Id == "weapon:rifle" ||
                    preset.Id == "weapon:smg" || preset.Id == "weapon:lmg");
        }

        private int PresetFrequencyPeriodPercent()
        {
            var index = Clamp(presetPendingFrequency, 0, 2);
            return index == 0 ? 150 : index == 1 ? 125 : 100;
        }

        private void SyncPresetControls(TriggerEditorPreset preset, bool resetTravel)
        {
            if (preset == null || SliderPresetFrequency == null ||
                SliderPresetStrength == null) return;
            updatingPresetControls = true;
            try
            {
                SliderPresetFrequency.Value = 2;
                SliderPresetStrength.Value = 100;
                presetPendingFrequency = 2;
                presetPendingStrength = 100;
            }
            finally
            {
                updatingPresetControls = false;
            }
            UpdatePresetSliderLabels();
        }

        private void OnPresetSliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!IsInitialized || updatingPresetControls) return;
            if (SliderPresetFrequency != null)
                presetPendingFrequency = Clamp((int)Math.Round(SliderPresetFrequency.Value), 0, 2);
            if (SliderPresetStrength != null)
                presetPendingStrength = Clamp((int)Math.Round(SliderPresetStrength.Value), 25, 150);
            UpdatePresetSliderLabels();
            if (PresetPopup != null && PresetPopup.IsOpen &&
                !string.IsNullOrEmpty(presetPreviewPresetId))
                SchedulePresetPreviewRefresh();
        }

        private void UpdatePresetSliderLabels()
        {
            if (SliderPresetFrequency == null || TxtPresetFrequencyValue == null ||
                SliderPresetStrength == null || TxtPresetStrengthValue == null) return;
            var preset = TriggerEditorPresets.Find(selectedPresetCardId);
            var auto = PresetHasFrequencyControl(preset);
            // Keep the Frequency row in the layout for every preset (dimmed and
            // disabled for single-shot/melee) so selecting another card never
            // changes the window height or shifts the controls below.
            if (PresetFrequencyPanel != null)
            {
                PresetFrequencyPanel.Visibility = Visibility.Visible;
                PresetFrequencyPanel.Opacity = auto ? 1.0 : 0.42;
            }
            SliderPresetFrequency.IsEnabled = auto && CanUseSnapPresets;
            var freq = Clamp(presetPendingFrequency, 0, 2);
            TxtPresetFrequencyValue.Text = auto
                ? LocalizationManager.Get(freq == 0
                    ? "Loc_TriggerStudioPresetFreqLow"
                    : freq == 1 ? "Loc_TriggerStudioPresetFreqMedium" : "Loc_TriggerStudioPresetFreqHigh")
                : "—";
            var strength = Clamp(presetPendingStrength, 25, 150);
            TxtPresetStrengthValue.Text = strength.ToString(CultureInfo.InvariantCulture) + "%";
        }

        private int PresetStrengthPercentValue()
        {
            return Clamp(presetPendingStrength, 25, 150);
        }

        private static int PresetLevelFromStrength(int strengthPercent)
        {
            // Zero-based index for the preset tables (50/70/85/100% -> 0..3).
            if (strengthPercent <= 60) return 0;
            if (strengthPercent <= 78) return 1;
            if (strengthPercent <= 92) return 2;
            return 3;
        }

        private bool CanUseSnapPresets
        {
            get { return SupportsVibrationSegments || IsWeaponEditor; }
        }

        private void UpdatePresetChipAvailability()
        {
            if (PresetModesPanel == null || PresetWeaponsPanel == null) return;
            var editable = EditorEditable && !Busy && HasEditorSelection && !isLoading;
            foreach (var panel in new[] { PresetModesPanel, PresetWeaponsPanel })
            {
                foreach (var child in panel.Children)
                {
                    var chip = child as FrameworkElement;
                    if (chip == null) continue;
                    var preset = TriggerEditorPresets.Find(chip.Tag as string);
                    if (preset == null) continue;
                    var allowed = editable && (preset.IsWeapon ||
                        preset.Kind == TriggerEditorPresetKind.Snap
                            ? CanUseSnapPresets
                            : SupportsVibrationSegments);
                    chip.IsEnabled = allowed;
                    chip.Opacity = allowed ? 1.0 : 0.45;
                }
            }
            if (BtnPresets != null)
                BtnPresets.IsEnabled = EditorEditable && !Busy && HasEditorSelection && CanUseSnapPresets;
        }

        private void OnPresetHeaderMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton != MouseButtonState.Pressed) return;
            if (BtnClosePresets != null && BtnClosePresets.IsMouseOver) return;
            presetHeaderDragging = true;
            presetHeaderDragStart = e.GetPosition(this);
            presetHeaderStartOffsetX = PresetPopup.HorizontalOffset;
            presetHeaderStartOffsetY = PresetPopup.VerticalOffset;
            try { PresetHeader.CaptureMouse(); } catch { }
            e.Handled = true;
        }

        private void OnPresetHeaderMouseMove(object sender, MouseEventArgs e)
        {
            if (!presetHeaderDragging) return;
            if (e.LeftButton != MouseButtonState.Pressed) { EndPresetHeaderDrag(); return; }
            var point = e.GetPosition(this);
            PresetPopup.HorizontalOffset = presetHeaderStartOffsetX +
                (point.X - presetHeaderDragStart.X);
            PresetPopup.VerticalOffset = presetHeaderStartOffsetY +
                (point.Y - presetHeaderDragStart.Y);
            e.Handled = true;
        }

        private void OnPresetHeaderMouseUp(object sender, MouseButtonEventArgs e)
        {
            if (!presetHeaderDragging) return;
            EndPresetHeaderDrag();
            e.Handled = true;
        }

        private void EndPresetHeaderDrag()
        {
            presetHeaderDragging = false;
            try { if (PresetHeader != null) PresetHeader.ReleaseMouseCapture(); } catch { }
        }

        private void OnPresetCloseClick(object sender, RoutedEventArgs e)
        {
            EndPresetHeaderDrag();
            ResetPresetDrag();
            if (PresetPopup != null) PresetPopup.IsOpen = false;
            StopPresetPreview();
            e.Handled = true;
        }

        private void OnEditorPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape && PresetPopup != null && PresetPopup.IsOpen)
            {
                EndPresetHeaderDrag();
                ResetPresetDrag();
                PresetPopup.IsOpen = false;
                StopPresetPreview();
                e.Handled = true;
                return;
            }
            if (e.Key != Key.Delete && e.Key != Key.Back) return;
            if (PresetPopup != null && PresetPopup.IsOpen) return;
            if (Keyboard.FocusedElement is TextBox || Keyboard.FocusedElement is PasswordBox) return;
            if (Busy || !EditorEditable || !SupportsVibrationSegments ||
                vibrationSegments.Count == 0) return;
            e.Handled = true;
            RemoveSelectedVibrationSegment();
        }

        private void OnPresetsClick(object sender, RoutedEventArgs e)
        {
            if (Busy || !EditorEditable || !CanUseSnapPresets) return;
            UpdatePresetChipAvailability();
            PresetPopup.IsOpen = !PresetPopup.IsOpen;
            if (PresetPopup.IsOpen) UpdatePresetSliderLabels();
            else
            {
                EndPresetHeaderDrag();
                ResetPresetDrag();
                StopPresetPreview();
            }
        }

        private void OnPresetPopupClosed(object sender, EventArgs e)
        {
            // Covers every close path (✕, Esc, toggle, implicit popup close):
            // release any popup drag state and always restore the timeline's
            // transparent hit-test surface.
            EndPresetHeaderDrag();
            ResetPresetDrag();
            StopPresetPreview();
        }

        private bool CanAddTriggerPreset
        {
            get
            {
                return EditorEditable && !Busy && !isLoading && HasEditorSelection &&
                       !playbackRunning && CanUseSnapPresets;
            }
        }

        private void OnTriggerTimelineDragOver(object sender, DragEventArgs e)
        {
            var accepted = CanAddTriggerPreset &&
                           e.Data.GetDataPresent(TriggerPresetDataFormat);
            e.Effects = accepted ? DragDropEffects.Copy : DragDropEffects.None;
            e.Handled = true;
        }

        private void OnTriggerTimelineDrop(object sender, DragEventArgs e)
        {
            if (!CanAddTriggerPreset || !e.Data.GetDataPresent(TriggerPresetDataFormat)) return;
            var id = e.Data.GetData(TriggerPresetDataFormat) as string;
            if (string.IsNullOrEmpty(id)) return;
            var position = e.GetPosition(TriggerBarCanvas);
            var trackWidth = Math.Max(20.0, TriggerBarCanvas.ActualWidth - 10.0);
            var percent = Clamp((int)Math.Round(position.X / trackWidth * 100.0), 1, 100);
            AddTriggerPreset(id, percent);
            e.Handled = true;
        }

        private void AddTriggerPreset(string id, int? dropPercent)
        {
            if (!CanAddTriggerPreset) return;
            var preset = TriggerEditorPresets.Find(id);
            if (preset == null) return;
            var strength = PresetStrengthPercentValue();
            var level = PresetLevelFromStrength(strength);
            int added;
            if (preset.IsWeapon)
            {
                var period = PresetHasFrequencyControl(preset)
                    ? PresetFrequencyPeriodPercent() : 100;
                added = AddWeaponPresetEffect(preset, strength, period,
                    preset.DefaultStartRaw, dropPercent);
            }
            else if (preset.Kind == TriggerEditorPresetKind.Snap)
                added = AddSnapPresetClick(preset, strength, dropPercent);
            else added = AddModePreset(preset, level, dropPercent);
            if (added <= 0) return;
            editorDirty = true;
            UpdateEditorEnabledState();
            UpdateTriggerVisual();
        }

        private int DefaultSnapPosition()
        {
            if (effectItems.Count == 0) return 60; // Controller Test weapon break: zone 6 end = 154/255 = 60.4%
            return Clamp(effectItems.Max(item => item.PositionPercent) + 10, 1, 100);
        }

        // Detailed Controller Test weapon presets: the engine's native
        // makeApex6WeaponPreset table, including machinegun/rifle/smg/lmg
        // trains, multi-segment pistol/shotgun/melee waveforms and the sniper
        // echo tail. Position is stored as raw trigger axis 0..255 so default
        // starts (50, 80, 178) match the test exactly; drop maps x to raw.
        private int AddWeaponPresetEffect(TriggerEditorPreset preset, int strengthPercent,
                                          int periodPercent, int defaultStartRaw,
                                          int? dropPercent)
        {
            if (weaponPresetItems.Count >= 8)
            {
                SetEditorStatus(LocalizationManager.Get("Loc_TriggerStudioEffectLimit"));
                return 0;
            }
            var presetName = preset.Id.StartsWith("weapon:", StringComparison.OrdinalIgnoreCase)
                ? preset.Id.Substring("weapon:".Length)
                : preset.Id;
            var startRaw = dropPercent.HasValue
                ? Clamp((int)Math.Round(dropPercent.Value / 100.0 * 255.0), 0, 255)
                : Clamp(defaultStartRaw, 0, 255);
            weaponPresetItems.Add(new TriggerWeaponPresetEffect
            {
                Preset = presetName,
                Level = 4,
                StartRaw = startRaw,
                StrengthPercent = Clamp(strengthPercent, 25, 150),
                PeriodPercent = Clamp(periodPercent, 25, 200)
            });
            weaponPresetItems = weaponPresetItems
                .OrderBy(item => item.StartRaw).ThenBy(item => item.Preset).ToList();
            BuildEffectRows();
            SetEditorStatus(string.Format(LocalizationManager.Get("Loc_TriggerStudioPresetAddedWeapon"),
                LocalizationManager.Get(preset.NameKey),
                (int)Math.Round(startRaw * 100.0 / 255.0), startRaw, strengthPercent));
            return 1;
        }

        // Controller Test weapon / Snap raw effect: 0x25 zones 2 & 6, strength 2/4/6/8.
        // It starts the default Apex6ImpactShape (same as click character "Выстрел",
        // id 1) with burstDriveForForce(level*8): drive 81/104/127/127 -> click
        // strength 64/82/100/100%. This reproduces the test waveform 1:1.
        private int AddSnapPresetClick(TriggerEditorPreset preset, int strengthPercent, int? dropPercent)
        {
            if (effectItems.Count >= 8)
            {
                SetEditorStatus(LocalizationManager.Get("Loc_TriggerStudioEffectLimit"));
                return 0;
            }
            var position = dropPercent.HasValue ? Clamp(dropPercent.Value, 1, 100) : DefaultSnapPosition();
            var strength = Clamp(strengthPercent, 25, 150);
            effectItems.Add(new TriggerEffectItem
            {
                PositionPercent = position,
                Shape = 1, // "Выстрел" = Apex6ImpactShape{}, identical to native Weapon burst
                StrengthPercent = strength
            });
            effectItems = effectItems.OrderBy(item => item.PositionPercent)
                .ThenBy(item => item.Shape).ToList();
            BuildEffectRows();
            SetEditorStatus(string.Format(LocalizationManager.Get("Loc_TriggerStudioPresetAddedEffect"),
                LocalizationManager.Get(preset.NameKey), position, strength));
            return 1;
        }

        // Native Feedback/Vibration/Bow modes from Controller Test. Their drive
        // curves are reproduced with editable vibration sections:
        //  * vibration 0x26: 130 Hz, zones 1-9, amplitude 10*level -> medium 50*level%
        //  * resistance 0x21: zones 1-9 ramping 1..level, amplitude 8*zoneStrength
        //    -> medium 40*zoneStrength%; frequency 85 Hz
        //  * bow 0x22: linear ramp over zones 1-7 (10.2%..70.6%) amplitude 6*level*draw
        //    -> medium 30*level*draw%; plus Snap at the end with bow snap strength.
        private int AddModePreset(TriggerEditorPreset preset, int level, int? dropPercent)
        {
            if (!SupportsVibrationSegments)
            {
                SetEditorStatus(LocalizationManager.Get("Loc_TriggerStudioPresetNeedsFeedback"));
                return 0;
            }
            var strength = PresetVibrationStrength[level];
            var created = new List<TriggerVibrationSegment>();
            if (preset.Kind == TriggerEditorPresetKind.Pulsation)
            {
                var start = dropPercent.HasValue ? Clamp(dropPercent.Value, 0, 99) : 10;
                created.Add(new TriggerVibrationSegment
                {
                    StartPercent = start,
                    EndPercent = 100,
                    MediumPercent = PresetVibrationMediumPercent[level],
                    Frequency = 130
                });
            }
            else if (preset.Kind == TriggerEditorPresetKind.Resistance)
            {
                var start = dropPercent.HasValue ? Clamp(dropPercent.Value, 0, 99) : 10;
                start = Clamp(start, 0, 99);
                const int firstZone = 1, lastZone = 9, span = lastZone - firstZone;
                for (var zone = firstZone; zone <= lastZone; ++zone)
                {
                    var sectionStart = (int)Math.Round(start + (100 - start) * (double)(zone - firstZone) / 9.0);
                    var sectionEnd = zone == lastZone
                        ? 100
                        : (int)Math.Round(start + (100 - start) * (double)(zone - firstZone + 1) / 9.0);
                    if (sectionEnd <= sectionStart) sectionEnd = Math.Min(100, sectionStart + 1);
                    if (sectionStart >= 100) { sectionStart = 99; sectionEnd = 100; }
                    var zoneStrength = 1 + ((strength - 1) * (zone - firstZone) + span / 2) / span;
                    created.Add(new TriggerVibrationSegment
                    {
                        StartPercent = sectionStart,
                        EndPercent = sectionEnd,
                        MediumPercent = Clamp(40 * zoneStrength, 0, 400),
                        Frequency = 85
                    });
                }
            }
            else // Bow: Controller Test zones 1..7 -> 26..180 (~10.2%..70.6%), linear draw ramp.
            {
                var start = dropPercent.HasValue ? Clamp(dropPercent.Value, 0, 40) : 10;
                var end = start + 60;
                const int steps = 8;
                for (var step = 0; step < steps; ++step)
                {
                    var sectionStart = start + (int)Math.Round(60.0 * step / steps);
                    var sectionEnd = step == steps - 1 ? end : start + (int)Math.Round(60.0 * (step + 1) / steps);
                    if (sectionEnd <= sectionStart) sectionEnd = Math.Min(100, sectionStart + 1);
                    var midpoint = (sectionStart + sectionEnd) / 2.0;
                    var draw = ClampDouble((midpoint - start) / 60.0, 0.0, 1.0);
                    created.Add(new TriggerVibrationSegment
                    {
                        StartPercent = sectionStart,
                        EndPercent = sectionEnd,
                        MediumPercent = Clamp((int)Math.Round(30.0 * strength * draw), 0, 400),
                        Frequency = 85
                    });
                }
            }
            if (created.Count == 0) return 0;
            // The preset replaces overlapping old sections in its range, so the
            // native-equivalent pattern is actually heard; keep at most 16 total.
            var surviving = TrimSegmentsForPreset(vibrationSegments, created);
            var remaining = Math.Max(0, 16 - created.Count);
            if (surviving.Count > remaining) surviving = surviving.Take(remaining).ToList();
            vibrationSegments = surviving;
            vibrationSegments.AddRange(created);
            vibrationSegments = vibrationSegments
                .OrderBy(segment => segment.StartPercent)
                .ThenBy(segment => segment.EndPercent)
                .ToList();
            selectedVibrationSegmentIndex = Math.Max(0, vibrationSegments.IndexOf(created[0]));
            RebuildVibrationSegmentSelector();
            LoadSelectedVibrationSegmentIntoSliders();
            UpdateVibrationSegmentButtons();
            if (preset.Kind == TriggerEditorPresetKind.Bow && effectItems.Count < 8)
            {
                // Native bow snap at zone 7 end (~70.6%) with bow snap strength min(8,level+3).
                effectItems.Add(new TriggerEffectItem
                {
                    PositionPercent = 70,
                    Shape = 1, // concrete time-point of the bow release: same native impact click
                    StrengthPercent = PresetBowSnapStrengthPercent[level]
                });
                effectItems = effectItems.OrderBy(item => item.PositionPercent).ToList();
                BuildEffectRows();
            }
            if (created.Count == 1)
            {
                var item = created[0];
                SetEditorStatus(string.Format(
                    LocalizationManager.Get("Loc_TriggerStudioPresetAddedVibration"),
                    LocalizationManager.Get(preset.NameKey),
                    item.StartPercent, item.EndPercent, item.MediumPercent, item.Frequency));
            }
            else
            {
                SetEditorStatus(string.Format(LocalizationManager.Get("Loc_TriggerStudioPresetAdded"),
                    LocalizationManager.Get(preset.NameKey)));
            }
            return created.Count;
        }

        private static List<TriggerVibrationSegment> TrimSegmentsForPreset(
            IEnumerable<TriggerVibrationSegment> existing,
            IEnumerable<TriggerVibrationSegment> created)
        {
            var remaining = existing.ToList();
            foreach (var added in created)
            {
                var next = new List<TriggerVibrationSegment>();
                foreach (var segment in remaining)
                {
                    if (segment.EndPercent <= added.StartPercent ||
                        segment.StartPercent >= added.EndPercent)
                    {
                        next.Add(segment);
                        continue;
                    }
                    if (segment.StartPercent < added.StartPercent)
                    {
                        next.Add(new TriggerVibrationSegment
                        {
                            StartPercent = segment.StartPercent,
                            EndPercent = added.StartPercent,
                            MediumPercent = segment.MediumPercent,
                            Frequency = segment.Frequency
                        });
                    }
                    if (segment.EndPercent > added.EndPercent)
                    {
                        next.Add(new TriggerVibrationSegment
                        {
                            StartPercent = added.EndPercent,
                            EndPercent = segment.EndPercent,
                            MediumPercent = segment.MediumPercent,
                            Frequency = segment.Frequency
                        });
                    }
                }
                remaining = next;
            }
            return remaining;
        }

        private void PopulateEditor(TriggerKickdownProfile profile)
        {
            isLoading = true;
            try
            {
                if (PresetPopup != null) PresetPopup.IsOpen = false;
                StopPresetPreview();
                var weapon = profile.Mode == 0x25;
                editorVibrationMode = profile.Mode;
                BandPanel.Visibility = weapon ? Visibility.Collapsed : Visibility.Visible;
                TxtEffectsTitle.Text = LocalizationManager.Get(weapon
                    ? "Loc_TriggerStudioWeaponEffectsTitle"
                    : "Loc_TriggerStudioEffectsTitle");
                TxtEffectsHint.Text = LocalizationManager.Get(weapon
                    ? "Loc_TriggerStudioWeaponEffectsHint"
                    : "Loc_TriggerStudioEffectsHint");
                SliderStart.Value = weapon ? 0 : Clamp(profile.StartPercent, 0, 99);
                SliderEnd.Value = weapon ? 100 : Clamp(profile.ClickPercent, 1, 100);
                if (SliderStart.Value >= SliderEnd.Value)
                    SliderStart.Value = Math.Max(0, SliderEnd.Value - 1);
                SliderMedium.Value = weapon ? 0 : Clamp(profile.MediumPercent, 0, 400);
                SliderVibrationBoost.Value = Clamp(profile.VibrationBoostPercent, 100, 1000);
                SliderFrequency.Value = weapon ? 85 : Clamp(profile.Frequency, 1, 180);
                InitializeVibrationSegments(profile);
                effectItems = new List<TriggerEffectItem>();
                if (profile.Effects != null)
                {
                    foreach (var item in profile.Effects.OrderBy(item => item.PositionPercent))
                        effectItems.Add(item.Clone());
                }
                weaponPresetItems = new List<TriggerWeaponPresetEffect>();
                if (profile.WeaponPresets != null)
                {
                    foreach (var presetItem in profile.WeaponPresets.OrderBy(item => item.StartRaw))
                        weaponPresetItems.Add(presetItem.Clone());
                }
                BuildEffectRows();
            }
            finally
            {
                isLoading = false;
            }
            UpdateValueLabels();
            UpdateVibrationSegmentButtons();
            UpdatePresetChipAvailability();
            UpdateTriggerVisual();
        }

        private static int Clamp(int value, int minimum, int maximum)
        {
            return Math.Max(minimum, Math.Min(maximum, value));
        }

        private void OnEditorValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (isLoading || !IsInitialized) return;
            if (sender == SliderEnd && SliderEnd.Value <= SliderStart.Value)
            {
                isLoading = true;
                SliderStart.Value = Math.Max(0, SliderEnd.Value - 1);
                isLoading = false;
            }
            else if (sender == SliderStart && SliderStart.Value >= SliderEnd.Value)
            {
                isLoading = true;
                SliderEnd.Value = Math.Min(100, SliderStart.Value + 1);
                isLoading = false;
            }
            if (SupportsVibrationSegments && HasEditorSelection)
            {
                CaptureSlidersIntoSelectedSegment();
                RefreshSelectedVibrationSegmentText();
            }
            editorDirty = true;
            UpdateValueLabels();
            UpdateTriggerVisual();
        }

        private void OnNameChanged(object sender, TextChangedEventArgs e)
        {
        }

        private void OnApplyBothChanged(object sender, RoutedEventArgs e)
        {
            if (isLoading || !IsLoaded) return;
            UpdateTriggerVisual();
            UpdateTriggerTargetBadge();
        }

        private void UpdateTriggerTargetBadge()
        {
            if (TxtTriggerTargetBadge == null) return;
            string side = null;
            if (selectedRecorded != null) side = selectedRecorded.Side;
            else if (selectedModified != null) side = selectedModified.SourceSide;
            string label = ChkApplyBoth.IsChecked == true || side == null
                ? "L + R"
                : (string.Equals(side, "lt", StringComparison.OrdinalIgnoreCase) ? "L" : "R");
            TxtTriggerTargetBadge.Text = "APEX 6 Pro · " + label;
        }

        private void UpdateValueLabels()
        {
            TxtStartValue.Text = ((int)Math.Round(SliderStart.Value)).ToString(CultureInfo.InvariantCulture) + "%";
            TxtEndValue.Text = ((int)Math.Round(SliderEnd.Value)).ToString(CultureInfo.InvariantCulture) + "%";
            TxtMediumValue.Text = ((int)Math.Round(SliderMedium.Value)).ToString(CultureInfo.InvariantCulture) + "%";
            TxtVibrationBoostValue.Text = ((int)Math.Round(SliderVibrationBoost.Value)).ToString(CultureInfo.InvariantCulture) + "%";
            TxtFrequencyValue.Text = ((int)Math.Round(SliderFrequency.Value)).ToString(CultureInfo.InvariantCulture) + " Hz";
        }

        private void OnAddEffectClick(object sender, RoutedEventArgs e)
        {
            if (Busy || !EditorEditable) return;
            if (effectItems.Count >= 8)
            {
                SetEditorStatus(LocalizationManager.Get("Loc_TriggerStudioEffectLimit"));
                return;
            }
            int position;
            if (IsWeaponEditor)
            {
                if (effectItems.Count == 0)
                {
                    position = selectedRecorded != null
                        ? selectedRecorded.DefaultWeaponPositionPercent
                        : 50;
                }
                else
                {
                    position = Clamp(effectItems.Max(item => item.PositionPercent) + 10, 1, 100);
                }
            }
            else
            {
                position = effectItems.Count == 0
                    ? Clamp((int)Math.Round(SliderEnd.Value), 1, 100)
                    : Clamp(effectItems.Max(item => item.PositionPercent) + 10, 1, 100);
            }
            effectItems.Add(new TriggerEffectItem
            {
                PositionPercent = position,
                Shape = IsWeaponEditor ? 1 : 0,
                StrengthPercent = 100
            });
            effectItems = effectItems.OrderBy(item => item.PositionPercent).ToList();
            editorDirty = true;
            BuildEffectRows();
            UpdateEditorEnabledState();
            UpdateTriggerVisual();
        }

        private void BuildEffectRows()
        {
            if (EffectsPanel == null) return;
            EffectsPanel.Children.Clear();
            for (var index = 0; index < effectItems.Count; ++index)
            {
                var item = effectItems[index];
                var grid = new Grid { Margin = new Thickness(0, 2, 0, 2), Height = 28 };
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(130) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(42) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(42) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(26) });

                var number = MakeText((index + 1).ToString(CultureInfo.InvariantCulture), 11, MutedBrush);
                number.HorizontalAlignment = HorizontalAlignment.Center;
                number.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetColumn(number, 0);
                grid.Children.Add(number);

                var positionSlider = new Slider
                {
                    Minimum = 1, Maximum = 100, TickFrequency = 1, IsSnapToTickEnabled = true,
                    Value = Clamp(item.PositionPercent, 1, 100),
                    Style = (Style)FindResource("EffectSlider"),
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 6, 0)
                };
                Grid.SetColumn(positionSlider, 1);
                grid.Children.Add(positionSlider);

                var positionValue = MakeText(
                    Clamp(item.PositionPercent, 1, 100).ToString(CultureInfo.InvariantCulture) + "%",
                    11.5, TextBrush, FontWeights.SemiBold);
                positionValue.HorizontalAlignment = HorizontalAlignment.Right;
                positionValue.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetColumn(positionValue, 2);
                grid.Children.Add(positionValue);

                var preset = new ComboBox
                {
                    ItemsSource = presetNames,
                    SelectedIndex = Clamp(item.Shape, 0, presetNames.Length - 1),
                    Style = (Style)FindResource("StudioCombo"),
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(4, 0, 6, 0)
                };
                Grid.SetColumn(preset, 3);
                grid.Children.Add(preset);

                var strengthSlider = new Slider
                {
                    Minimum = 0, Maximum = 200, TickFrequency = 5, IsSnapToTickEnabled = true,
                    Value = Clamp(item.StrengthPercent, 0, 200),
                    Style = (Style)FindResource("EffectSlider"),
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 6, 0)
                };
                Grid.SetColumn(strengthSlider, 4);
                grid.Children.Add(strengthSlider);

                var strengthValue = MakeText(
                    Clamp(item.StrengthPercent, 0, 200).ToString(CultureInfo.InvariantCulture) + "%",
                    11.5, TextBrush, FontWeights.SemiBold);
                strengthValue.HorizontalAlignment = HorizontalAlignment.Right;
                strengthValue.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetColumn(strengthValue, 5);
                grid.Children.Add(strengthValue);

                var remove = new Button
                {
                    Content = "\u2715",
                    Style = (Style)FindResource("StudioRemoveButton"),
                    Width = 24, Height = 24,
                    VerticalAlignment = VerticalAlignment.Center,
                    ToolTip = LocalizationManager.Get("Loc_TriggerStudioRemoveEffect")
                };
                Grid.SetColumn(remove, 6);
                grid.Children.Add(remove);

                positionSlider.ValueChanged += (s, args) =>
                {
                    if (isLoading) return;
                    item.PositionPercent = Clamp((int)Math.Round(positionSlider.Value), 1, 100);
                    positionValue.Text = item.PositionPercent.ToString(CultureInfo.InvariantCulture) + "%";
                    editorDirty = true;
                    UpdateTriggerVisual();
                };
                preset.SelectionChanged += (s, args) =>
                {
                    if (isLoading) return;
                    item.Shape = Clamp(preset.SelectedIndex, 0, presetNames.Length - 1);
                    editorDirty = true;
                    UpdateTriggerVisual();
                };
                strengthSlider.ValueChanged += (s, args) =>
                {
                    if (isLoading) return;
                    item.StrengthPercent = Clamp((int)Math.Round(strengthSlider.Value), 0, 200);
                    strengthValue.Text = item.StrengthPercent.ToString(CultureInfo.InvariantCulture) + "%";
                    editorDirty = true;
                    UpdateTriggerVisual();
                };
                remove.Click += (s, args) =>
                {
                    if (isLoading || Busy) return;
                    effectItems.Remove(item);
                    editorDirty = true;
                    BuildEffectRows();
                    UpdateEditorEnabledState();
                    UpdateTriggerVisual();
                };

                EffectsPanel.Children.Add(grid);
            }
            for (var weaponIndex = 0; weaponIndex < weaponPresetItems.Count; ++weaponIndex)
            {
                AddNativeWeaponPresetRow(effectItems.Count + weaponIndex + 1, weaponPresetItems[weaponIndex]);
            }
            TxtNoEffects.Text = LocalizationManager.Get(IsWeaponEditor
                ? "Loc_TriggerStudioWeaponNoEffects"
                : "Loc_TriggerStudioNoEffects");
            TxtNoEffects.Visibility = effectItems.Count == 0 && weaponPresetItems.Count == 0
                ? Visibility.Visible : Visibility.Collapsed;
        }

        // Row in the Effects list for a detailed native Controller-Test weapon
        // preset: name, level 1..4, start position (raw 0..255 shown as %) and
        // remove. Rendered 1:1 by the engine's makeApex6WeaponPreset table.
        private void AddNativeWeaponPresetRow(int rowNumber, TriggerWeaponPresetEffect item)
        {
            var grid = new Grid { Margin = new Thickness(0, 2, 0, 2), Height = 28 };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(120) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(145) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(40) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(115) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(44) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(26) });

            var number = MakeText(rowNumber.ToString(CultureInfo.InvariantCulture), 11, MutedBrush);
            number.HorizontalAlignment = HorizontalAlignment.Center;
            number.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(number, 0);
            grid.Children.Add(number);

            var preset = TriggerEditorPresets.All.FirstOrDefault(candidate =>
                candidate.IsWeapon && string.Equals(candidate.Id, "weapon:" + item.Preset,
                    StringComparison.OrdinalIgnoreCase));
            var displayName = preset != null
                ? LocalizationManager.Get(preset.NameKey)
                : item.Preset;
            var name = MakeText("\u25C6 " + displayName, 10.5, ClickBrush, FontWeights.SemiBold);
            name.VerticalAlignment = VerticalAlignment.Center;
            name.TextTrimming = TextTrimming.CharacterEllipsis;
            name.ToolTip = string.Format(LocalizationManager.Get("Loc_TriggerStudioPresetAddedWeaponHint"),
                displayName, item.StrengthPercent);
            Grid.SetColumn(name, 1);
            grid.Children.Add(name);

            var posSlider = new Slider
            {
                Minimum = 0, Maximum = 100, TickFrequency = 1, IsSnapToTickEnabled = true,
                Value = ClampDouble(item.StartRaw * 100.0 / 255.0, 0.0, 100.0),
                Style = (Style)FindResource("EffectSlider"),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 5, 0),
                ToolTip = LocalizationManager.Get("Loc_TriggerStudioPresetPositionHint")
            };
            Grid.SetColumn(posSlider, 2);
            grid.Children.Add(posSlider);

            var posValueText = MakeText(
                string.Format(CultureInfo.InvariantCulture, "{0}%",
                    (int)Math.Round(item.StartRaw * 100.0 / 255.0)),
                11, TextBrush, FontWeights.SemiBold);
            posValueText.HorizontalAlignment = HorizontalAlignment.Right;
            posValueText.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(posValueText, 3);
            grid.Children.Add(posValueText);

            var strengthSlider = new Slider
            {
                Minimum = 25, Maximum = 150, TickFrequency = 5, IsSnapToTickEnabled = true,
                Value = Clamp(item.StrengthPercent, 25, 150),
                Style = (Style)FindResource("EffectSlider"),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 5, 0),
                ToolTip = LocalizationManager.Get("Loc_TriggerStudioPresetStrengthHint")
            };
            Grid.SetColumn(strengthSlider, 4);
            grid.Children.Add(strengthSlider);

            var strengthValueText = MakeText(
                Clamp(item.StrengthPercent, 25, 150).ToString(CultureInfo.InvariantCulture) + "%",
                11, TextBrush, FontWeights.SemiBold);
            strengthValueText.HorizontalAlignment = HorizontalAlignment.Right;
            strengthValueText.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(strengthValueText, 5);
            grid.Children.Add(strengthValueText);

            var remove = new Button
            {
                Content = "\u2715",
                Style = (Style)FindResource("StudioRemoveButton"),
                Width = 24, Height = 24,
                VerticalAlignment = VerticalAlignment.Center,
                ToolTip = LocalizationManager.Get("Loc_TriggerStudioRemoveEffect")
            };
            Grid.SetColumn(remove, 6);
            grid.Children.Add(remove);

            posSlider.ValueChanged += (s, args) =>
            {
                if (isLoading) return;
                var raw = Clamp((int)Math.Round(posSlider.Value / 100.0 * 255.0), 0, 255);
                if (raw == item.StartRaw) return;
                item.StartRaw = raw;
                posValueText.Text = string.Format(CultureInfo.InvariantCulture, "{0}%",
                    (int)Math.Round(raw * 100.0 / 255.0));
                editorDirty = true;
                UpdateTriggerVisual();
            };
            strengthSlider.ValueChanged += (s, args) =>
            {
                if (isLoading) return;
                var strength = Clamp((int)Math.Round(strengthSlider.Value), 25, 150);
                item.StrengthPercent = strength;
                strengthValueText.Text = strength.ToString(CultureInfo.InvariantCulture) + "%";
                editorDirty = true;
                UpdateTriggerVisual();
            };
            remove.Click += (s, args) =>
            {
                if (isLoading || Busy) return;
                weaponPresetItems.Remove(item);
                editorDirty = true;
                BuildEffectRows();
                UpdateEditorEnabledState();
                UpdateTriggerVisual();
            };
            EffectsPanel.Children.Add(grid);
        }

        private TriggerKickdownProfile ReadEditorProfile()
        {
            if (!HasEditorSelection) return null;
            if (editingModified && selectedModified != null)
            {
                var profile = selectedModified.Clone();
                profile.Name = string.IsNullOrWhiteSpace(TxtName.Text)
                    ? (string.IsNullOrWhiteSpace(profile.Game) ? "unknown.exe" : profile.Game)
                    : TxtName.Text.Trim();
                profile.MatchAnyFeedback = ChkApplyBoth.IsChecked == true;
                ApplyBandFields(profile);
                profile.Effects = effectItems.Select(item => item.Clone())
                    .OrderBy(item => item.PositionPercent).ToList();
                return profile;
            }
            if (selectedRecorded == null) return null;
            var game = string.IsNullOrWhiteSpace(selectedRecorded.GameProcess)
                ? TriggerGameDetector.NormalizeProcessName(settings.TriggerStudioGameProcess)
                : selectedRecorded.GameProcess;
            var existing = profiles.FindMatch(game, selectedRecorded.Side, selectedRecorded.Mode,
                selectedRecorded.Mask, selectedRecorded.Packed);
            var result = new TriggerKickdownProfile
            {
                Id = existing != null ? existing.Id : string.Empty,
                Game = game,
                Name = string.IsNullOrWhiteSpace(TxtName.Text) ? game : TxtName.Text.Trim(),
                EffectId = selectedRecorded.BytesDisplay,
                SourceSide = selectedRecorded.Side,
                MatchAnyFeedback = ChkApplyBoth.IsChecked == true,
                Mode = selectedRecorded.Mode,
                Mask = selectedRecorded.Mask,
                Packed = selectedRecorded.Packed,
                Effects = effectItems.Select(item => item.Clone())
                    .OrderBy(item => item.PositionPercent).ToList()
            };
            ApplyBandFields(result);
            return result;
        }

        private void ApplyBandFields(TriggerKickdownProfile profile)
        {
            profile.VibrationBoostPercent = Clamp((int)Math.Round(SliderVibrationBoost.Value), 100, 1000);
            profile.VibrationSegmentsSpecified = true;
            profile.WeaponPresets = weaponPresetItems
                .OrderBy(item => item.StartRaw).ThenBy(item => item.Preset)
                .Select(item => item.Clone()).ToList();
            if (profile.Mode == 0x25)
            {
                profile.StartPercent = 0;
                profile.ClickPercent = 100;
                profile.MediumPercent = 0;
                profile.Frequency = 85;
                profile.VibrationSegments = new List<TriggerVibrationSegment>();
                return;
            }
            if (profile.Mode == 0x21 && vibrationSegments.Count > 0)
            {
                CaptureSlidersIntoSelectedSegment();
                var first = vibrationSegments[0];
                profile.StartPercent = Clamp(first.StartPercent, 0, 99);
                profile.ClickPercent = Clamp(first.EndPercent, 1, 100);
                profile.MediumPercent = Clamp(first.MediumPercent, 0, 400);
                profile.Frequency = Clamp(first.Frequency, 1, 180);
                profile.VibrationSegments = vibrationSegments
                    .Select(segment => segment.Clone()).ToList();
                return;
            }
            if (profile.Mode == 0x21)
            {
                // The last vibration section was deleted: save an explicit empty
                // list so the engine plays no band (not the legacy start/medium).
                profile.StartPercent = 0;
                profile.ClickPercent = 1;
                profile.MediumPercent = 0;
                profile.Frequency = 85;
                profile.VibrationSegments = new List<TriggerVibrationSegment>();
                return;
            }
            profile.StartPercent = Clamp((int)Math.Round(SliderStart.Value), 0, 99);
            profile.ClickPercent = Clamp((int)Math.Round(SliderEnd.Value), 1, 100);
            if (profile.StartPercent >= profile.ClickPercent)
                profile.StartPercent = Math.Max(0, profile.ClickPercent - 1);
            profile.MediumPercent = Clamp((int)Math.Round(SliderMedium.Value), 0, 400);
            profile.Frequency = Clamp((int)Math.Round(SliderFrequency.Value), 1, 180);
            profile.VibrationSegments = new List<TriggerVibrationSegment>();
        }

        // ---------- Save / delete ----------

        private void OnSaveClick(object sender, RoutedEventArgs e)
        {
            if (Busy || !EditorEditable) return;
            var profile = ReadEditorProfile();
            if (profile == null) return;
            profiles.Upsert(profile);
            try
            {
                profiles.Save(TriggerStudioPaths.ProfilesPath);
            }
            catch (Exception ex)
            {
                SetEditorStatus(ex.Message);
                return;
            }
            settings.TriggerStudioGameProcess = TriggerGameDetector.NormalizeProcessName(profile.Game);
            settings.Save();
            var saved = profiles.All.FirstOrDefault(item =>
                string.Equals(item.Id, profile.Id, StringComparison.OrdinalIgnoreCase));
            if (saved == null) saved = profile;
            if (selectedRecorded != null)
            {
                timelineDrafts[DraftKey(selectedRecorded)] = saved.Clone();
            }
            RefreshGamesUi(saved.Game, saved.Id);
            if (timelineVisible)
            {
                editorDirty = false;
                UpdateEditorEnabledState();
                SetEditorStatus(LocalizationManager.Get("Loc_TriggerStudioSaved"));
                UpdateMultiTrackTracks();
                UpdatePlaySelectedButton();
                return;
            }
            if (TabModified != null && TabModified.IsChecked != true)
            {
                TabModified.IsChecked = true;
            }
            else
            {
                OnLeftTabChanged(null, null);
            }
            var items = profiles.ForGame(saved.Game);
            var target = items.FirstOrDefault(item =>
                string.Equals(item.Id, saved.Id, StringComparison.OrdinalIgnoreCase));
            isLoading = true;
            ModifiedList.SelectedItem = target;
            isLoading = false;
            LoadModifiedSelection(target ?? saved);
            editorDirty = false;
            SetEditorStatus(LocalizationManager.Get("Loc_TriggerStudioSaved"));
        }

        private void OnDeleteClick(object sender, RoutedEventArgs e)
        {
            if (Busy || !EditorEditable) return;
            TriggerKickdownProfile profile = null;
            if (editingModified && selectedModified != null)
            {
                profile = profiles.All.FirstOrDefault(item =>
                    string.Equals(item.Id, selectedModified.Id, StringComparison.OrdinalIgnoreCase));
                if (profile == null) profile = selectedModified;
            }
            else if (selectedRecorded != null)
            {
                profile = profiles.FindMatch(selectedRecorded.GameProcess, selectedRecorded.Side,
                    selectedRecorded.Mode, selectedRecorded.Mask, selectedRecorded.Packed);
            }
            if (profile == null)
            {
                SetEditorStatus(LocalizationManager.Get("Loc_TriggerStudioNoProfileToDelete"));
                return;
            }
            profiles.Delete(profile);
            try
            {
                profiles.Save(TriggerStudioPaths.ProfilesPath);
            }
            catch (Exception ex)
            {
                SetEditorStatus(ex.Message);
                return;
            }
            var game = profile.Game;
            var recorded = selectedRecorded;
            if (recorded != null) timelineDrafts.Remove(DraftKey(recorded));
            RefreshGamesUi(game, null);
            if (recorded != null)
            {
                selectedModified = null;
                editingModified = false;
                selectedRecorded = recorded;
                LoadRecordedSelection(recorded);
            }
            else
            {
                ClearEditorSelection();
            }
            if (timelineVisible) UpdateMultiTrackTracks();
            UpdatePlaySelectedButton();
            SetEditorStatus(LocalizationManager.Get("Loc_TriggerStudioDeleted"));
        }

        // ---------- Playback ----------

        // Preview playback runs after the bridge is stopped, so it cannot rely
        // on the engine's live per-game tuning. Resolve the game behind the
        // recorded process and use its per-game trigger strength; otherwise a
        // disabled global slider (0%) would silently mute every preview even
        // though the game itself has an enabled override.
        private GameTuning ResolvePlaybackGameTuning(string gameProcess, out string resolvedGame)
        {
            resolvedGame = null;
            if (settings == null) return null;
            string process = TriggerGameDetector.NormalizeProcessName(gameProcess);
            string stem = string.IsNullOrWhiteSpace(process)
                ? string.Empty
                : System.IO.Path.GetFileNameWithoutExtension(process);
            lock (settings)
            {
                if (settings.CustomGames != null && !string.IsNullOrWhiteSpace(process))
                {
                    foreach (var custom in settings.CustomGames)
                    {
                        if (custom == null || string.IsNullOrWhiteSpace(custom.Executable)) continue;
                        string exeName = TriggerGameDetector.NormalizeProcessName(custom.Executable);
                        if (!string.Equals(exeName, process, StringComparison.OrdinalIgnoreCase) &&
                            !string.Equals(System.IO.Path.GetFileNameWithoutExtension(exeName), stem,
                                           StringComparison.OrdinalIgnoreCase))
                            continue;
                        var customTuning = settings.GetGameTuning(custom.Normalized) ??
                                           settings.GetGameTuning(custom.Title);
                        if (customTuning != null)
                        {
                            resolvedGame = custom.Title;
                            return customTuning;
                        }
                    }
                }
                if (!string.IsNullOrWhiteSpace(process))
                {
                    var direct = settings.GetGameTuning(process);
                    if (direct == null && !string.IsNullOrWhiteSpace(stem))
                        direct = settings.GetGameTuning(stem);
                    if (direct != null)
                    {
                        resolvedGame = process;
                        return direct;
                    }
                }
                if (monitorService != null)
                {
                    try
                    {
                        IntPtr handle;
                        string running;
                        if (monitorService.TryGetRunningGameWindow(out handle, out running) &&
                            !string.IsNullOrWhiteSpace(running))
                        {
                            var runningTuning = settings.GetGameTuning(running.Trim());
                            if (runningTuning != null)
                            {
                                resolvedGame = running.Trim();
                                return runningTuning;
                            }
                        }
                    }
                    catch { }
                }
            }
            return null;
        }

        private int ResolvePlaybackTriggerStrength(string gameProcess, out string resolvedGame)
        {
            var tuning = ResolvePlaybackGameTuning(gameProcess, out resolvedGame);
            if (tuning != null)
                return Math.Max(0, Math.Min(200, tuning.TriggerStrengthPercent));
            int strength = 100;
            try
            {
                strength = settings.GetControllerCalibration("apex6").TriggerStrengthPercent;
            }
            catch { }
            return Math.Max(0, Math.Min(200, strength));
        }

        private async void OnPlayClick(object sender, RoutedEventArgs e)
        {
            if (Busy || !EditorEditable) return;
            StopPresetPreview();
            var profile = ReadEditorProfile();
            if (profile == null) return;
            settings.TriggerStudioGameProcess = TriggerGameDetector.NormalizeProcessName(profile.Game);
            settings.Save();
            var useNativeRecorded = !editingModified && selectedRecorded != null &&
                                    !editorDirty &&
                                    !timelineDrafts.ContainsKey(DraftKey(selectedRecorded)) &&
                                    profiles.FindMatch(selectedRecorded.GameProcess, selectedRecorded.Side,
                                        selectedRecorded.Mode, selectedRecorded.Mask,
                                        selectedRecorded.Packed) == null;

            var hadBridge = SessionActive || (sessionManager != null && sessionManager.IsSessionActive);
            if (hadBridge || (sessionManager != null && sessionManager.IsBusy))
            {
                sessionOperationPending = true;
                UpdateEditorEnabledState();
                SetEditorStatus(LocalizationManager.Get("Loc_TriggerStudioStoppingBridgeForPlay"));
                var stopped = await StopBridgeForPlaybackAsync();
                sessionOperationPending = false;
                UpdateEditorEnabledState();
                if (!stopped)
                {
                    var stopReason = string.IsNullOrWhiteSpace(lastBridgeError)
                        ? LocalizationManager.Get("Loc_TriggerStudioSimulateFailedGeneric")
                        : lastBridgeError;
                    SetEditorStatus(string.Format(
                        LocalizationManager.Get("Loc_TriggerStudioSimulateFailed"), stopReason));
                    return;
                }
            }

            if (!useNativeRecorded)
            {
                try
                {
                    TriggerStudioProfiles.WriteSinglePreview(TriggerStudioPaths.PreviewProfilePath, profile);
                }
                catch (Exception ex)
                {
                    SetEditorStatus(string.Format(
                        LocalizationManager.Get("Loc_TriggerStudioSimulateFailed"), ex.Message));
                    return;
                }
            }

            string playbackGame = !string.IsNullOrWhiteSpace(profile.Game) ? profile.Game : SelectedGame;
            string resolvedTuningGame;
            var strength = ResolvePlaybackTriggerStrength(playbackGame, out resolvedTuningGame);
            // "Apply to both triggers" is honoured by the live preview: when it
            // is off, play only on the recorded/edited trigger; when on, send
            // the effect to both L and R.
            string playbackSide = "both";
            if (ChkApplyBoth.IsChecked != true)
            {
                string sourceSide = useNativeRecorded
                    ? selectedRecorded.Side
                    : profile.SourceSide;
                playbackSide = string.Equals(sourceSide, "lt", StringComparison.OrdinalIgnoreCase)
                    ? "lt"
                    : "rt";
            }
            var started = useNativeRecorded
                ? testService.StartRecordedTriggerPlayback(selectedRecorded.Bytes, playbackSide, strength)
                : testService.StartCustomTriggerPlayback(
                    TriggerStudioPaths.PreviewProfilePath, playbackSide, strength);
            if (!started)
            {
                var reason = testService.LastCliError;
                if (string.IsNullOrWhiteSpace(reason))
                    reason = LocalizationManager.Get("Loc_TriggerStudioSimulateFailedGeneric");
                SetEditorStatus(string.Format(
                    LocalizationManager.Get("Loc_TriggerStudioSimulateFailed"), reason));
                return;
            }
            playbackRunning = true;
            livePositionVisible = false;
            leftPosition = 0;
            rightPosition = 0;
            UpdateEditorEnabledState();
            try
            {
                AppLog.WriteLine("tray_detection.log",
                    "[TriggerStudio] Playback started: gameProcess='" + (playbackGame ?? string.Empty) +
                    "' tuningGame='" + (resolvedTuningGame ?? string.Empty) +
                    "' strength=" + strength + " side=" + playbackSide +
                    " native=" + useNativeRecorded + " stoppedBridge=" + hadBridge);
            }
            catch { }
            SetEditorStatus(LocalizationManager.Get(useNativeRecorded
                ? "Loc_TriggerStudioSimulatingNative"
                : "Loc_TriggerStudioSimulating"));
            UpdateTriggerVisual();
        }

        private async void OnStopPlaybackClick(object sender, RoutedEventArgs e)
        {
            if (!playbackRunning && presetPreviewRunning)
            {
                StopPresetPreview();
                SetEditorStatus(LocalizationManager.Get("Loc_TriggerStudioPlaybackStopped"));
                return;
            }
            if (!playbackRunning) return;
            playbackRunning = false;
            stoppingPlayback = true;
            UpdateEditorEnabledState();
            SetEditorStatus(LocalizationManager.Get("Loc_TriggerStudioPlaybackStopping"));
            try
            {
                await Task.Run(() => testService.StopCustomTriggerPlayback());
            }
            catch { }
            stoppingPlayback = false;
            leftPosition = 0;
            rightPosition = 0;
            livePositionVisible = false;
            UpdateTriggerVisual();
            UpdateEditorEnabledState();
            SetEditorStatus(LocalizationManager.Get("Loc_TriggerStudioPlaybackStopped"));
        }

        private void OnPreviewTick(object sender, EventArgs e)
        {
            if (recording != null && recording.IsRecording)
            {
                var foreground = TriggerGameDetector.GetForegroundProcessName();
                if (!string.IsNullOrWhiteSpace(foreground)) lastForegroundGameProcess = foreground;
            }

            if (playbackRunning && !testService.IsCustomPlaybackRunning)
            {
                playbackRunning = false;
                var error = testService.CustomPlaybackError;
                UpdateEditorEnabledState();
                UpdateTriggerVisual();
                if (!string.IsNullOrWhiteSpace(error))
                {
                    SetEditorStatus(string.Format(
                        LocalizationManager.Get("Loc_TriggerStudioSimulateFailed"), error));
                }
                else
                {
                    SetEditorStatus(LocalizationManager.Get("Loc_TriggerStudioPlaybackStopped"));
                }
            }
            if (presetPreviewRunning && !testService.IsCustomPlaybackRunning)
            {
                // The audition process exited on its own (device lost/error):
                // just restore the buttons; the Popup stays open for another try.
                presetPreviewRunning = false;
                UpdateEditorEnabledState();
            }

            if (!playbackRunning && SessionActive)
            {
                if (livePositionVisible || leftPosition != 0 || rightPosition != 0)
                {
                    livePositionVisible = false;
                    leftPosition = 0;
                    rightPosition = 0;
                    TxtLivePosition.Text = string.Empty;
                    UpdateTriggerVisual();
                }
                return;
            }

            var state = testService.PollInputState();
            var visible = state.Connected;
            var left = visible ? (int)state.LeftTrigger : 0;
            var right = visible ? (int)state.RightTrigger : 0;
            if (left != leftPosition || right != rightPosition || visible != livePositionVisible)
            {
                leftPosition = left;
                rightPosition = right;
                livePositionVisible = visible;
                UpdateTriggerVisual();
            }
            TxtLivePosition.Text = visible
                ? string.Format(LocalizationManager.Get("Loc_TriggerStudioLivePositionFormat"),
                    (int)Math.Round(leftPosition * 100.0 / 255.0),
                    (int)Math.Round(rightPosition * 100.0 / 255.0))
                : string.Empty;
        }

        private async Task<bool> EnsureBridgeActiveAsync()
        {
            lastBridgeError = null;
            if (sessionManager == null)
            {
                lastBridgeError = "Session manager is unavailable.";
                return false;
            }
            if (sessionManager.IsSessionActive) return true;
            for (var attempt = 0; attempt < 80 && sessionManager.IsBusy; ++attempt)
                await Task.Delay(250);
            if (sessionManager.IsSessionActive) return true;

            var previousForced = settings.ForcedProfile;
            settings.ForcedProfile = "standard";
            settings.Save();
            string error = null;
            bool started;
            try
            {
                started = await Task.Run(() => sessionManager.StartSession(
                    LocalizationManager.Get("Loc_ManualBridgeGameTitle"), "standard",
                    settings, out error));
            }
            catch (Exception ex)
            {
                started = false;
                error = ex.Message;
            }
            for (var attempt = 0; attempt < 40 && sessionManager.IsBusy; ++attempt)
                await Task.Delay(250);
            if (!started || !sessionManager.IsSessionActive)
            {
                lastBridgeError = string.IsNullOrWhiteSpace(error)
                    ? LocalizationManager.Get("Loc_TriggerStudioBridgeActivationFailedGeneric")
                    : error;
                try
                {
                    settings.ForcedProfile = previousForced;
                    settings.Save();
                }
                catch { }
                return false;
            }
            if (string.Equals(previousForced, "standard", StringComparison.OrdinalIgnoreCase))
            {
                // A manual bridge stops with a deferred physical reconnect.
                // Wait for the immediate playback reconnect (see App's
                // SessionStopped handler) so the preview CLI sees the pad.
                for (var attempt = 0; attempt < 60; ++attempt)
                {
                    if (ControllerDetectionService.ReadConnectedControllerCount() > 0) break;
                    await Task.Delay(250);
                }
                await Task.Delay(500);
            }
            try { monitorService?.ForceCheck(); } catch { }
            return true;
        }

        private async Task<bool> StopBridgeForPlaybackAsync()
        {
            lastBridgeError = null;
            if (sessionManager == null || !sessionManager.IsSessionActive) return true;
            for (var attempt = 0; attempt < 80 && sessionManager.IsBusy; ++attempt)
                await Task.Delay(250);
            if (!sessionManager.IsSessionActive) return true;
            var previousForced = settings.ForcedProfile;
            settings.ForcedProfile = "none";
            settings.Save();
            try
            {
                await Task.Run(() => sessionManager.StopSession("Trigger effect playback"));
            }
            catch (Exception ex)
            {
                lastBridgeError = ex.Message;
            }
            for (var attempt = 0; attempt < 80 && sessionManager.IsSessionActive; ++attempt)
                await Task.Delay(250);
            if (sessionManager.IsSessionActive)
            {
                if (string.IsNullOrWhiteSpace(lastBridgeError))
                    lastBridgeError = "The bridge did not stop in time.";
                try
                {
                    settings.ForcedProfile = previousForced;
                    settings.Save();
                }
                catch { }
                return false;
            }
            try { monitorService?.ForceCheck(); } catch { }
            return true;
        }

        // ---------- Visualisation ----------

        private void OnTriggerBarSizeChanged(object sender, SizeChangedEventArgs e)
        {
            UpdateTriggerVisual();
        }

        private TriggerKickdownProfile CurrentVisualProfile()
        {
            if (!HasEditorSelection) return null;
            if (editingModified && selectedModified != null) return ReadEditorProfile();
            if (selectedRecorded != null)
            {
                var saved = profiles.FindMatch(selectedRecorded.GameProcess, selectedRecorded.Side,
                    selectedRecorded.Mode, selectedRecorded.Mask, selectedRecorded.Packed);
                if (saved != null)
                {
                    saved.Name = string.IsNullOrWhiteSpace(TxtName.Text) ? saved.Name : TxtName.Text.Trim();
                    saved.MatchAnyFeedback = ChkApplyBoth.IsChecked == true;
                    ApplyBandFields(saved);
                    saved.Effects = effectItems.Select(item => item.Clone())
                        .OrderBy(item => item.PositionPercent).ToList();
                    return saved;
                }
                var fallback = profiles.BuildDefault(selectedRecorded, selectedRecorded.GameProcess);
                ApplyBandFields(fallback);
                fallback.Effects = effectItems.Select(item => item.Clone())
                    .OrderBy(item => item.PositionPercent).ToList();
                return fallback;
            }
            return null;
        }

        private void UpdateTriggerVisual()
        {
            var canvas = TriggerBarCanvas;
            if (canvas == null) return;
            // The Canvas must keep a non-null (transparent) Background: all of
            // its children are IsHitTestVisible=false, so a null background
            // would make the whole timeline ignore mouse clicks/drags.
            if (canvas.Background == null) canvas.Background = Brushes.Transparent;
            var width = canvas.ActualWidth;
            if (width < 40) return;
            canvas.Children.Clear();
            var trackWidth = Math.Max(20.0, width - 10.0);
            const double trackY = 38.0;
            const double trackHeight = 20.0;
            var totalHeight = canvas.Height;

            var track = new Rectangle
            {
                Width = trackWidth, Height = trackHeight, RadiusX = 10, RadiusY = 10,
                Fill = TrackBrush
            };
            Canvas.SetLeft(track, 0);
            Canvas.SetTop(track, trackY);
            canvas.Children.Add(track);

            var mask = 0;
            var hasFeedback = false;
            var weaponMode = SelectedMode == 0x25;
            if (editingModified && selectedModified != null)
            {
                mask = selectedModified.Mask;
                hasFeedback = true;
            }
            else if (selectedRecorded != null)
            {
                mask = selectedRecorded.Mask;
                hasFeedback = true;
            }

            if (mask != 0)
            {
                for (var zone = 0; zone < 10; ++zone)
                {
                    if ((mask & (1 << zone)) == 0) continue;
                    var zoneWidth = trackWidth / 10.0;
                    var zoneRect = new Rectangle
                    {
                        Width = Math.Max(1.0, zoneWidth - 1.0),
                        Height = trackHeight,
                        RadiusX = 3, RadiusY = 3,
                        Fill = GameZoneBrush
                    };
                    Canvas.SetLeft(zoneRect, zone * zoneWidth + 0.5);
                    Canvas.SetTop(zoneRect, trackY);
                    canvas.Children.Add(zoneRect);
                    if (zoneWidth >= 24)
                    {
                        var zoneLabel = MakeText(zone.ToString(CultureInfo.InvariantCulture), 10, SoftTextBrush);
                        zoneLabel.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                        Canvas.SetLeft(zoneLabel, zone * zoneWidth + zoneWidth / 2.0 - zoneLabel.DesiredSize.Width / 2.0);
                        Canvas.SetTop(zoneLabel, trackY + 3);
                        canvas.Children.Add(zoneLabel);
                    }
                }
            }

            if (hasFeedback && (!Busy || playbackRunning))
            {
                var profile = CurrentVisualProfile();
                if (profile != null)
                {
                    var bands = profile.VibrationSegments != null &&
                                (profile.VibrationSegments.Count > 0 || profile.VibrationSegmentsSpecified)
                        ? profile.VibrationSegments
                        : new List<TriggerVibrationSegment>
                        {
                            new TriggerVibrationSegment
                            {
                                StartPercent = profile.StartPercent,
                                EndPercent = profile.ClickPercent,
                                MediumPercent = profile.MediumPercent,
                                Frequency = profile.Frequency
                            }
                        };
                    for (var bandIndex = 0; bandIndex < bands.Count; ++bandIndex)
                    {
                        var bandLeft = trackWidth * Clamp(bands[bandIndex].StartPercent, 0, 100) / 100.0;
                        var bandRight = trackWidth * Clamp(bands[bandIndex].EndPercent, 0, 100) / 100.0;
                        var bandWidth = Math.Max(2.0, bandRight - bandLeft);
                        var band = new Rectangle
                        {
                            Width = bandWidth,
                            Height = trackHeight,
                            RadiusX = 8, RadiusY = 8,
                            Fill = VibrationSegmentBrush(bandIndex)
                        };
                        if (!weaponMode)
                        {
                            Canvas.SetLeft(band, bandLeft);
                            Canvas.SetTop(band, trackY);
                            canvas.Children.Add(band);
                            if (bandWidth >= 18.0)
                            {
                                var numberLabel = MakeText(
                                    (bandIndex + 1).ToString(CultureInfo.InvariantCulture),
                                    11.5, VibrationNumberBrush, FontWeights.Bold);
                                numberLabel.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                                Canvas.SetLeft(numberLabel, bandLeft +
                                    (bandWidth - numberLabel.DesiredSize.Width) / 2.0);
                                Canvas.SetTop(numberLabel, trackY +
                                    (trackHeight - numberLabel.DesiredSize.Height) / 2.0);
                                canvas.Children.Add(numberLabel);
                            }
                        }
                    }

                    if (!weaponMode && SupportsVibrationSegments &&
                        selectedVibrationSegmentIndex >= 0 &&
                        selectedVibrationSegmentIndex < bands.Count)
                    {
                        var selectedBand = bands[selectedVibrationSegmentIndex];
                        var selectedLeft = trackWidth *
                            Clamp(selectedBand.StartPercent, 0, 100) / 100.0;
                        var selectedRight = trackWidth *
                            Clamp(selectedBand.EndPercent, 0, 100) / 100.0;
                        var selectionOutline = new Rectangle
                        {
                            Width = Math.Max(2.0, selectedRight - selectedLeft),
                            Height = trackHeight, RadiusX = 8, RadiusY = 8,
                            Fill = Brushes.Transparent,
                            Stroke = TextBrush, StrokeThickness = 1.5
                        };
                        Canvas.SetLeft(selectionOutline, selectedLeft);
                        Canvas.SetTop(selectionOutline, trackY);
                        canvas.Children.Add(selectionOutline);
                        foreach (var handleX in new[] { selectedLeft, selectedRight })
                        {
                            var grip = new Rectangle
                            {
                                Width = 5, Height = trackHeight + 8,
                                RadiusX = 2.5, RadiusY = 2.5,
                                Fill = TextBrush,
                                Stroke = VibrationNumberBrush, StrokeThickness = 1
                            };
                            Canvas.SetLeft(grip, handleX - 2.5);
                            Canvas.SetTop(grip, trackY - 4);
                            canvas.Children.Add(grip);
                        }
                    }

                    var positions = (profile.Effects ?? new List<TriggerEffectItem>())
                        .Select(item => Clamp(item.PositionPercent, 1, 100))
                        .OrderBy(position => position)
                        .ToList();
                    for (var index = 0; index < positions.Count; ++index)
                    {
                        var effectX = trackWidth * positions[index] / 100.0;
                        var marker = new Line
                        {
                            X1 = effectX, X2 = effectX,
                            Y1 = 22, Y2 = trackY + trackHeight + 8,
                            Stroke = ClickBrush, StrokeThickness = 3,
                            StrokeStartLineCap = PenLineCap.Round,
                            StrokeEndLineCap = PenLineCap.Round
                        };
                        canvas.Children.Add(marker);
                    }
                    var nativePresets = profile.WeaponPresets ?? new List<TriggerWeaponPresetEffect>();
                    foreach (var nativePreset in nativePresets)
                    {
                        var nativeX = trackWidth * Clamp(nativePreset.StartRaw, 0, 255) / 255.0;
                        var nativeMarker = new Line
                        {
                            X1 = nativeX, X2 = nativeX,
                            Y1 = 17, Y2 = trackY + trackHeight + 8,
                            Stroke = NativePresetBrush, StrokeThickness = 2.5,
                            StrokeDashArray = new DoubleCollection { 2.5, 1.5 },
                            StrokeStartLineCap = PenLineCap.Round,
                            StrokeEndLineCap = PenLineCap.Round
                        };
                        canvas.Children.Add(nativeMarker);
                        var diamond = new Rectangle
                        {
                            Width = 7, Height = 7,
                            Fill = NativePresetBrush,
                            RenderTransform = new RotateTransform(45),
                            RenderTransformOrigin = new Point(0.5, 0.5)
                        };
                        Canvas.SetLeft(diamond, nativeX - 3.5);
                        Canvas.SetTop(diamond, 9);
                        canvas.Children.Add(diamond);
                    }
                    if (positions.Count > 0)
                    {
                        string clickText;
                        if (positions.Count == 1)
                        {
                            clickText = LocalizationManager.Get(weaponMode
                                            ? "Loc_TriggerStudioShot"
                                            : "Loc_TriggerStudioLegendClick") + " " +
                                        positions[0].ToString(CultureInfo.InvariantCulture) + "%";
                        }
                        else
                        {
                            clickText = LocalizationManager.Get(weaponMode
                                            ? "Loc_TriggerStudioShots"
                                            : "Loc_TriggerStudioEffectsLabel") + ": " +
                                        string.Join(", ", positions.Select(position =>
                                            position.ToString(CultureInfo.InvariantCulture))) + "%";
                        }
                        var label = MakeText(clickText, 11.5, ClickBrush, FontWeights.SemiBold);
                        label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                        var firstX = trackWidth * positions[0] / 100.0;
                        var labelX = Math.Min(Math.Max(2.0, firstX - label.DesiredSize.Width / 2.0),
                            width - label.DesiredSize.Width - 2.0);
                        Canvas.SetLeft(label, labelX);
                        Canvas.SetTop(label, 3);
                        canvas.Children.Add(label);
                    }

                    if (!weaponMode)
                    {
                        for (var bandIndex = 0; bandIndex < bands.Count; ++bandIndex)
                        {
                            var band = bands[bandIndex];
                            string bandTextValue;
                            if (bands.Count == 1)
                            {
                                bandTextValue =
                                    LocalizationManager.Get("Loc_TriggerStudioLegendVibration") + " " +
                                    band.StartPercent.ToString(CultureInfo.InvariantCulture) + "–" +
                                    band.EndPercent.ToString(CultureInfo.InvariantCulture) + "%";
                            }
                            else if (bands.Count > 4)
                            {
                                var labelWidth = trackWidth *
                                    (Clamp(band.EndPercent, 0, 100) -
                                     Clamp(band.StartPercent, 0, 100)) / 100.0;
                                if (labelWidth < 34.0) continue;
                                bandTextValue = band.StartPercent.ToString(CultureInfo.InvariantCulture) +
                                    "–" + band.EndPercent.ToString(CultureInfo.InvariantCulture) + "%";
                            }
                            else
                            {
                                bandTextValue = string.Format(CultureInfo.InvariantCulture,
                                    LocalizationManager.Get("Loc_TriggerStudioVibrationSegmentTimelineFormat"),
                                    band.StartPercent, band.EndPercent,
                                    band.MediumPercent, band.Frequency);
                            }
                            var bandText = MakeText(bandTextValue, bands.Count > 4 ? 10.5 : 11.5,
                                VibrationSegmentBrush(bandIndex));
                            bandText.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                            var bandLeft = trackWidth * Clamp(band.StartPercent, 0, 100) / 100.0;
                            var bandX = Math.Min(Math.Max(2.0, bandLeft),
                                width - bandText.DesiredSize.Width - 2.0);
                            Canvas.SetLeft(bandText, bandX);
                            Canvas.SetTop(bandText, trackY + trackHeight + 10);
                            canvas.Children.Add(bandText);
                        }
                    }
                }
            }

            for (var step = 0; step <= 4; ++step)
            {
                var percent = step * 25;
                var label = MakeText(percent.ToString(CultureInfo.InvariantCulture) + "%", 10, MutedBrush);
                label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                var x = trackWidth * percent / 100.0;
                if (step == 0) x = 0;
                else if (step == 4) x = width - label.DesiredSize.Width - 2;
                else x -= label.DesiredSize.Width / 2.0;
                Canvas.SetLeft(label, Math.Max(0, x));
                Canvas.SetTop(label, totalHeight - 18);
                canvas.Children.Add(label);
            }

            if (livePositionVisible)
            {
                var leftLine = new Line
                {
                    X1 = trackWidth * leftPosition / 255.0,
                    X2 = trackWidth * leftPosition / 255.0,
                    Y1 = trackY - 5,
                    Y2 = trackY + trackHeight + 5,
                    Stroke = LeftIndicatorBrush,
                    StrokeThickness = 2.5,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round
                };
                canvas.Children.Add(leftLine);
                var rightLine = new Line
                {
                    X1 = trackWidth * rightPosition / 255.0,
                    X2 = trackWidth * rightPosition / 255.0,
                    Y1 = trackY - 2,
                    Y2 = trackY + trackHeight + 2,
                    Stroke = RightIndicatorBrush,
                    StrokeThickness = 2.5,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round
                };
                canvas.Children.Add(rightLine);
            }
            // Keep the timeline itself as the single mouse target so section
            // click/drag and cursor updates work anywhere over the track.
            foreach (UIElement child in canvas.Children) child.IsHitTestVisible = false;
            RefreshTracksIfNeeded();
        }

        private static TextBlock MakeText(string text, double fontSize, Brush foreground,
                                         FontWeight? weight = null)
        {
            return new TextBlock
            {
                Text = text,
                FontSize = fontSize,
                Foreground = foreground,
                FontWeight = weight ?? FontWeights.Normal,
                FontFamily = new FontFamily("Segoe UI Variable Display, Segoe UI, sans-serif")
            };
        }
    }
}
