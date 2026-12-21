using ApexSenseBridgeTray.Common;
using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace ApexSenseBridgeTray
{
    public enum UpdateDialogKind
    {
        Info,
        Warning,
        Error,
        Success,
        Update
    }

    /// <summary>
    /// Dark console-style replacement for the standard Windows MessageBox used by
    /// the update flow. Keeps the same icon/language and keyboard conventions
    /// (Esc = secondary/close, Enter = primary action).
    /// </summary>
    public partial class UpdateDialogWindow : Window
    {
        public bool Result { get; private set; }

        public UpdateDialogWindow(string windowTitle, string message, UpdateDialogKind kind,
                                  string primaryText, string secondaryText)
            : this(windowTitle, message, kind, primaryText, secondaryText, null)
        {
        }

        public UpdateDialogWindow(string windowTitle, string message, UpdateDialogKind kind,
                                  string primaryText, string secondaryText, string subtitle)
        {
            InitializeComponent();
            WindowCorners.ApplyRounded(this);
            if (!string.IsNullOrWhiteSpace(windowTitle)) Title = windowTitle;
            TxtSubtitle.Text = string.IsNullOrWhiteSpace(subtitle)
                ? LocalizationManager.Get("Loc_UpdateDialogSubtitle")
                : subtitle;
            TxtMessage.Text = message ?? string.Empty;
            BtnPrimary.Content = string.IsNullOrWhiteSpace(primaryText)
                ? LocalizationManager.Get("Loc_UpdateDialogOk")
                : primaryText;
            if (string.IsNullOrWhiteSpace(secondaryText))
            {
                BtnSecondary.Visibility = Visibility.Collapsed;
            }
            else
            {
                BtnSecondary.Content = secondaryText;
                BtnSecondary.Visibility = Visibility.Visible;
            }
            ApplyKind(kind);
            Loaded += delegate { try { Activate(); } catch { } };
        }

        private void ApplyKind(UpdateDialogKind kind)
        {
            string accent;
            string halo;
            string glyph;
            switch (kind)
            {
                case UpdateDialogKind.Warning:
                    accent = "#FBBF24"; halo = "#33F59E0B";
                    glyph = "M 12,3 L 22,20 L 2,20 Z M 12,9 L 12,14 M 12,17 L 12,18";
                    break;
                case UpdateDialogKind.Error:
                    accent = "#FCA5A5"; halo = "#33EF4444";
                    glyph = "M 12,2 A 10,10 0 1 0 12.001,2 Z M 8,8 L 16,16 M 16,8 L 8,16";
                    break;
                case UpdateDialogKind.Success:
                    accent = "#6EE7B7"; halo = "#3334D399";
                    glyph = "M 12,2 A 10,10 0 1 0 12.001,2 Z M 7.5,12.5 L 10.8,15.8 L 16.5,9";
                    break;
                case UpdateDialogKind.Update:
                    accent = "#8DB7FF"; halo = "#331E6FE8";
                    glyph = "M 4,12 A 8,8 0 0 1 20,12 M 20,5 L 20,12 L 13,12 M 20,12 A 8,8 0 0 1 4,12 M 4,19 L 4,12 L 11,12";
                    break;
                case UpdateDialogKind.Info:
                default:
                    accent = "#8DB7FF"; halo = "#331E6FE8";
                    glyph = "M 12,2 A 10,10 0 1 0 12.001,2 Z M 12,11 L 12,17 M 12,7.3 L 12,7.8";
                    break;
            }
            IconTile.Background = Freeze(halo);
            IconGlyph.Stroke = Freeze(accent);
            IconGlyph.Data = Geometry.Parse(glyph);
        }

        private static Brush Freeze(string hex)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            brush.Freeze();
            return brush;
        }

        private void OnHeaderMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState != MouseButtonState.Pressed) return;
            try { DragMove(); } catch { }
        }

        private void OnPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                Finish(false);
            }
            else if (e.Key == Key.Enter)
            {
                e.Handled = true;
                Finish(true);
            }
        }

        private void OnPrimaryClick(object sender, RoutedEventArgs e) { Finish(true); }
        private void OnSecondaryClick(object sender, RoutedEventArgs e) { Finish(false); }
        private void OnCloseClick(object sender, RoutedEventArgs e) { Finish(false); }

        private void Finish(bool result)
        {
            Result = result;
            try { DialogResult = result; }
            catch { Close(); }
        }
    }

    internal static class UpdateDialog
    {
        public static void ShowInfo(string title, string message, string subtitle = null)
        {
            Show(title, message, UpdateDialogKind.Info,
                LocalizationManager.Get("Loc_UpdateDialogOk"), null, subtitle);
        }

        public static void ShowWarning(string title, string message, string subtitle = null)
        {
            Show(title, message, UpdateDialogKind.Warning,
                LocalizationManager.Get("Loc_UpdateDialogOk"), null, subtitle);
        }

        public static void ShowError(string title, string message, string subtitle = null)
        {
            Show(title, message, UpdateDialogKind.Error,
                LocalizationManager.Get("Loc_UpdateDialogOk"), null, subtitle);
        }

        public static void ShowSuccess(string title, string message, string subtitle = null)
        {
            Show(title, message, UpdateDialogKind.Success,
                LocalizationManager.Get("Loc_UpdateDialogOk"), null, subtitle);
        }

        public static bool ShowUpdatePrompt(string title, string message)
        {
            return Show(title, message, UpdateDialogKind.Update,
                LocalizationManager.Get("Loc_UpdateDialogUpdateNow"),
                LocalizationManager.Get("Loc_UpdateDialogLater")) == true;
        }

        private static bool? Show(string title, string message, UpdateDialogKind kind,
                                  string primaryText, string secondaryText, string subtitle = null)
        {
            Application app = Application.Current;
            if (app != null && !app.Dispatcher.CheckAccess())
            {
                return app.Dispatcher.Invoke(new Func<bool?>(delegate
                {
                    return ShowCore(title, message, kind, primaryText, secondaryText, subtitle);
                }));
            }
            return ShowCore(title, message, kind, primaryText, secondaryText, subtitle);
        }

        private static bool? ShowCore(string title, string message, UpdateDialogKind kind,
                                      string primaryText, string secondaryText, string subtitle)
        {
            Window owner = null;
            Application app = Application.Current;
            if (app != null)
            {
                foreach (Window candidate in app.Windows)
                {
                    if (candidate.IsVisible && candidate.IsActive)
                    {
                        owner = candidate;
                        break;
                    }
                }
            }
            var dialog = new UpdateDialogWindow(title, message, kind, primaryText, secondaryText, subtitle);
            if (owner != null && !ReferenceEquals(owner, dialog))
            {
                dialog.Owner = owner;
                dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            }
            return dialog.ShowDialog();
        }
    }
}

