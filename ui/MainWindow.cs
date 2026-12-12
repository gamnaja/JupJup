using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace JupJup {
    /// <summary>The compact widget.</summary>
    internal sealed partial class MainWindow {
        public readonly Window Window;
        private readonly Settings settings;
        private readonly TextBox url;
        private readonly TextBlock placeholder, foundTitle, progressText, message, messageIcon, folderText;
        private readonly FrameworkElement linkEdit, found, choiceRow, progressRow, messageBox;
        private readonly Border thumb;
        private readonly ComboBox choice;
        private readonly RadioButton modeVideo, modeAudio;
        private readonly WrapPanel messageActions;
        private readonly ProgressBar bar;
        private readonly Button saveBtn;
        private readonly DispatcherTimer debounce;

        private UiState state = UiState.Empty;
        private LinkInfo info;
        private bool fellBack;
        private CancellationTokenSource lookupCts, saveCts;
        private string lastSavedPath;
        private bool suppressUrlChange;

        private T Get<T>(string name) where T : class { return Window.FindName(name) as T; }

        /// <summary>The XAML carries no words; everything the user reads comes from Strings.</summary>
        private void Localize() {
            Window.Title = Strings.WindowTitle;
            Get<TextBlock>("AppTitle").Text = Strings.AppName;
            Get<TextBlock>("AppSubtitle").Text = Strings.Subtitle;
            Get<Button>("CloseBtn").ToolTip = Strings.Close;
            Get<Button>("GearBtn").ToolTip = Strings.Settings;
            Get<Button>("PasteBtn").Content = Strings.Paste;
            placeholder.Text = Strings.LinkPlaceholder;
            AutomationNameOf(url, Strings.Link);
            found.ToolTip = Strings.ClickToChangeLink;
            modeVideo.Content = Strings.ModeVideo;
            modeAudio.Content = Strings.ModeAudio;
            AutomationNameOf(choice, Strings.Quality);
            Get<Button>("CancelBtn").Content = Strings.Cancel;
            saveBtn.Content = Strings.Download;
            LocalizeTrim();
        }

        /// <summary>After a language change: redraw every word, keep what the user picked.</summary>
        private void Relocalize() {
            Localize();
            UpdateFolderLabel();
            if (state == UiState.Video || state == UiState.Audio) {
                var kept = choice.SelectedItem as ChoiceItem;
                // A message on screen (save error, folder problem with its button, cancelled) stays as it is.
                bool shown = messageBox.Visibility == Visibility.Visible;
                string text = message.Text, icon = messageIcon.Text; var brush = message.Foreground;
                var buttons = messageActions.Children.OfType<Button>().ToArray();
                ShowChoices(state);
                if (kept != null)
                    foreach (var o in choice.Items) { var c = o as ChoiceItem; if (c != null && c.Key == kept.Key) choice.SelectedItem = c; }
                if (shown && settings.Folder != null) {
                    messageActions.Children.Clear();
                    message.Text = text; messageIcon.Text = icon; message.Foreground = brush; messageIcon.Foreground = brush;
                    foreach (var b in buttons) messageActions.Children.Add(b);
                    SetVisible(messageActions, buttons.Length > 0);
                    SetVisible(messageBox, true);
                }
            } else if (state == UiState.NeedsFolder || state == UiState.Empty) SetState(state);
        }

        public MainWindow(Settings settings) {
            this.settings = settings;
            using (var xaml = Assembly.GetExecutingAssembly().GetManifestResourceStream("ui.xaml"))
                Window = (Window)XamlReader.Load(xaml);
            url = Get<TextBox>("Url"); placeholder = Get<TextBlock>("Placeholder"); foundTitle = Get<TextBlock>("FoundTitle");
            progressText = Get<TextBlock>("ProgressText");
            message = Get<TextBlock>("Message"); messageIcon = Get<TextBlock>("MessageIcon"); folderText = Get<TextBlock>("FolderText");
            linkEdit = Get<FrameworkElement>("LinkEdit"); found = Get<FrameworkElement>("Found"); choiceRow = Get<FrameworkElement>("ChoiceRow");
            progressRow = Get<FrameworkElement>("ProgressRow"); messageBox = Get<FrameworkElement>("MessageBox");
            thumb = Get<Border>("Thumb"); choice = Get<ComboBox>("Choice");
            modeVideo = Get<RadioButton>("ModeVideo"); modeAudio = Get<RadioButton>("ModeAudio");
            messageActions = Get<WrapPanel>("MessageActions");
            bar = Get<ProgressBar>("Bar"); saveBtn = Get<Button>("SaveBtn");
            InitTrim();
            Localize();

            debounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
            debounce.Tick += delegate { debounce.Stop(); StartLookup(); };

            url.TextChanged += delegate {
                placeholder.Visibility = url.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
                if (suppressUrlChange) return;
                debounce.Stop();
                if (IsLink(url.Text.Trim())) debounce.Start();
            };
            Get<Button>("PasteBtn").Click += delegate { PasteFromClipboard(); };
            found.MouseLeftButtonUp += delegate { if (state != UiState.Saving) EditLink(); };
            modeVideo.Checked += delegate { if (info != null && info.Kind == LinkKind.Video) ShowChoices(UiState.Video); };
            modeAudio.Checked += delegate { if (info != null && info.Kind == LinkKind.Video) ShowChoices(UiState.Audio); };
            choice.SelectionChanged += delegate { fellBack = false; };
            Get<Button>("CancelBtn").Click += delegate { if (saveCts != null) saveCts.Cancel(); };
            Get<Button>("FolderBtn").Click += delegate { PickFolder(); };
            Get<Button>("GearBtn").Click += delegate { OpenSettings(); };
            Get<Button>("CloseBtn").Click += delegate { Window.Close(); };
            saveBtn.Click += async delegate { await Save(); };
            Get<Border>("Shell").MouseLeftButtonDown += (s, e) => {
                if (e.OriginalSource is Border || e.OriginalSource is StackPanel || e.OriginalSource is DockPanel || (e.OriginalSource is TextBlock && !(e.Source is Button)))
                    try { Window.DragMove(); } catch (InvalidOperationException) { }
            };
            Window.PreviewKeyDown += (s, e) => {
                if (e.Key != Key.Escape || choice.IsDropDownOpen) return;   // Esc on an open list only closes the list
                e.Handled = true;
                if (state == UiState.Saving && saveCts != null) saveCts.Cancel(); else Window.Close();
            };
            Window.Closing += (s, e) => {
                if (state == UiState.Saving) { e.Cancel = true; ShowMessage(Strings.PressCancelToStop, "!", "#5B6CFF"); }
            };
            // No clipboard autofill: the link is pasted only on purpose (button or Ctrl+V). Focus the box so Ctrl+V works at once.
            Window.Loaded += delegate { url.Focus(); };
            UpdateFolderLabel();
            if (settings.Mode == "audio") modeAudio.IsChecked = true;
        }

        // ---------- helpers ----------
        private static bool IsLink(string value) {
            Uri uri;
            return !string.IsNullOrWhiteSpace(value) && !value.Any(ch => char.IsWhiteSpace(ch) || char.IsControl(ch))
                && Uri.TryCreate(value, UriKind.Absolute, out uri) && !string.IsNullOrEmpty(uri.Host)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        }
        private void UpdateFolderLabel() {
            string name = settings.Folder == null ? Strings.FolderNotSet : Path.GetFileName(settings.Folder.TrimEnd('\\'));
            if (string.IsNullOrEmpty(name)) name = settings.Folder;
            folderText.Text = Strings.SaveTo(name);
            Get<Button>("FolderBtn").ToolTip = settings.Folder;
        }
        private void SetVisible(FrameworkElement e, bool v) { e.Visibility = v ? Visibility.Visible : Visibility.Collapsed; }

        private void ShowMessage(string text, string icon, string color, params Button[] actions) {
            message.Text = text; messageIcon.Text = icon ?? "";
            var brush = (Brush)new BrushConverter().ConvertFromString(color);
            message.Foreground = brush; messageIcon.Foreground = brush;
            messageActions.Children.Clear();
            foreach (var b in actions) messageActions.Children.Add(b);
            SetVisible(messageActions, actions.Length > 0);
            SetVisible(messageBox, true);
        }
        private void HideMessage() { SetVisible(messageBox, false); }
        private Button Action(string text, Action onClick, bool main) {
            var b = new Button { Content = text, Margin = new Thickness(6, 0, 0, 0), Style = (Style)Window.FindResource(main ? "Main" : "Plain") };
            if (main) b.Padding = new Thickness(12, 4, 12, 4);
            b.Click += delegate { onClick(); };
            return b;
        }

        private void SetState(UiState s) {
            state = s;
            bool hasInfo = s == UiState.Video || s == UiState.Audio || s == UiState.Saving || s == UiState.Done;
            SetVisible(linkEdit, !hasInfo); SetVisible(found, hasInfo);
            SetVisible(choiceRow, s == UiState.Video || s == UiState.Audio);
            ShowTrimFor(s);
            SetVisible(progressRow, s == UiState.Saving || s == UiState.LookingUp);
            Get<Button>("CancelBtn").Visibility = s == UiState.Saving ? Visibility.Visible : Visibility.Collapsed;
            Get<FrameworkElement>("Footer").Visibility = s == UiState.Done ? Visibility.Collapsed : Visibility.Visible;
            Get<Button>("FolderBtn").IsEnabled = s != UiState.Saving;
            saveBtn.IsEnabled = (s == UiState.Video || s == UiState.Audio) && settings.Folder != null;
            if (s != UiState.Error && s != UiState.Done && s != UiState.NeedsTools) HideMessage();
            // No save folder yet: keep asking for one; nothing can be downloaded until it is picked.
            if (settings.Folder == null && (s == UiState.Empty || s == UiState.Video || s == UiState.Audio || s == UiState.NeedsFolder))
                ShowMessage(Strings.ChooseFolderFirst, "📁", "#5B6CFF", Action(Strings.ChooseFolder, PickFolder, true));
        }

        // ---------- ① link ----------
        private void PasteFromClipboard() {
            try {
                string text = Clipboard.ContainsText() ? Clipboard.GetText().Trim() : "";
                if (!IsLink(text)) { ShowMessage(Strings.NoLinkCopied, "!", "#C0392B"); return; }
                suppressUrlChange = true; url.Text = text; suppressUrlChange = false;
                url.CaretIndex = url.Text.Length;
                StartLookup();
            } catch (ExternalException) { ShowMessage(Strings.ClipboardBusy, "!", "#C0392B"); }
        }

        private void EditLink() {
            if (lookupCts != null) lookupCts.Cancel();
            ResetTrim();
            info = null;
            SetState(UiState.Empty);
            url.Focus(); url.SelectAll();
        }

        private async void StartLookup() {
            string link = url.Text.Trim();
            if (!IsLink(link) || state == UiState.Saving) return;
            if (lookupCts != null) lookupCts.Cancel();
            var cts = new CancellationTokenSource(); lookupCts = cts;
            SetState(UiState.LookingUp);
            bar.IsIndeterminate = true; progressText.Text = Strings.CheckingLink;
            LinkInfo result;
            try { result = await Task.Run(() => Probe.Lookup(link, cts.Token)); }
            catch (OperationCanceledException) { return; }
            catch (Exception ex) { result = new LinkInfo { Kind = LinkKind.Error, Url = link, Error = ex.GetBaseException().Message }; }
            if (cts != lookupCts) return;
            bar.IsIndeterminate = false;
            ShowInfo(result);
        }

        internal void ShowInfo(LinkInfo result) {
            ResetTrim();
            info = result;
            if (result.Kind == LinkKind.Error) {
                SetState(UiState.Error);
                var actions = new List<Button>();
                if (Tools.Missing().Count > 0) actions.Add(Action(Strings.InstallTools, InstallTools, true));
                ShowMessage(result.Error ?? Strings.NeedsAttention, "!", "#C0392B", actions.ToArray());
                return;
            }
            foundTitle.Text = result.Title ?? result.Url;
            SetThumb(thumb, result.ThumbnailUrl);
            ShowChoices(modeAudio.IsChecked == true ? UiState.Audio : UiState.Video);
        }

        private static void SetThumb(Border target, string src) {
            if (string.IsNullOrEmpty(src)) return;
            try {
                var img = new BitmapImage();
                img.BeginInit(); img.UriSource = new Uri(src); img.DecodePixelWidth = 120; img.CacheOption = BitmapCacheOption.OnLoad; img.EndInit();
                img.DownloadCompleted += delegate { target.Background = new ImageBrush(img) { Stretch = Stretch.UniformToFill }; };
                if (!img.IsDownloading) target.Background = new ImageBrush(img) { Stretch = Stretch.UniformToFill };
            } catch (Exception) { /* keep the gradient placeholder */ }
        }

        // ---------- ② / ③ ----------
        // WPF binds properties only; QualityOption uses fields, so the list shows these wrappers.
        private sealed class ChoiceItem { public string Key { get; set; } public string Label { get; set; } public string Detail { get; set; } public QualityOption Quality { get; set; } }

        private void ShowChoices(UiState s) {
            choice.Items.Clear();
            if (s == UiState.Video) {
                QualityOption picked = Formats.Pick(info.Qualities, settings.QualityKey, out fellBack);
                bool fb = fellBack;
                foreach (var q in info.Qualities) {
                    if (q.IsCompat) choice.Items.Add(new Separator { IsEnabled = false });
                    var item = new ChoiceItem { Key = q.Key, Label = UiText.QualityLabel(q), Detail = UiText.QualityDetail(q), Quality = q };
                    choice.Items.Add(item);
                    if (q == picked) choice.SelectedItem = item;
                }
                fellBack = fb;
                AutomationNameOf(choice, Strings.Quality);
            } else {
                string codec = AudioCodecLabel(info.AudioCodec);
                var opts = new[] {
                    new ChoiceItem { Key = "mp3", Label = "MP3", Detail = Strings.Mp3Detail },
                    new ChoiceItem { Key = "wav", Label = "WAV", Detail = Strings.WavDetail },
                    new ChoiceItem { Key = "original", Label = Strings.Original, Detail = (codec.Length > 0 ? codec + " · " : "") + Strings.NoConversion } };
                foreach (var o in opts) choice.Items.Add(o);
                choice.SelectedItem = opts.FirstOrDefault(o => o.Key == settings.AudioFormat) ?? opts[0];
                AutomationNameOf(choice, Strings.AudioFormat);
            }
            SetState(s);
        }
        private static void AutomationNameOf(DependencyObject o, string name) { System.Windows.Automation.AutomationProperties.SetName(o, name); }
        private static string AudioCodecLabel(string acodec) {
            if (string.IsNullOrEmpty(acodec)) return "";
            string a = acodec.ToLowerInvariant();
            if (a.StartsWith("opus")) return "Opus";
            if (a.StartsWith("mp4a")) return "AAC";
            return a.Split('.')[0].ToUpperInvariant();
        }

        // ---------- ⑤ / ⑥ ----------
        private async Task Save() {
            if (info == null || state == UiState.Saving) return;
            var req = new SaveRequest { Info = info, Folder = settings.Folder };
            string mode = modeAudio.IsChecked == true ? "audio" : "video";
            if (mode == "video") {
                var c = choice.SelectedItem as ChoiceItem;
                if (c == null || c.Quality == null) return;
                req.Quality = c.Quality;
            } else {
                var a = choice.SelectedItem as ChoiceItem;
                req.AudioFormat = a == null ? "mp3" : a.Key;
                req.Quality = info.Qualities.FirstOrDefault();
            }
            req.Mode = mode;
            if (trimOpen && section != null) req.Section = new SectionRange { Start = section.Start, End = section.End };
            bool usedFallback = fellBack && mode == "video";
            var cts = new CancellationTokenSource(); saveCts = cts;
            SetState(UiState.Saving);
            bar.IsIndeterminate = true; bar.Value = 0; progressText.Text = Strings.Preparing;
            try {
                var result = await Task.Run(() => Downloader.Save(req, p => Window.Dispatcher.BeginInvoke(new Action(() => OnProgress(p))), cts.Token));
                result.QualityFellBack = usedFallback;
                lastSavedPath = result.Files.Count > 0 ? result.Files[0].Path : null;
                settings.Mode = mode == "audio" ? "audio" : "video";
                if (mode == "video" && !usedFallback) settings.QualityKey = req.Quality.Key;
                if (mode == "audio") settings.AudioFormat = req.AudioFormat;
                TrySaveSettings();
                SetState(UiState.Done);
                foundTitle.Text = info.Title;
                ShowMessage(UiText.Done(result, mode), "✓", "#2E9B5F",
                    Action(Strings.OpenFileLocation, RevealSaved, false), Action(Strings.NewLink, NewLink, true));
            } catch (OperationCanceledException) {
                SetState(mode == "audio" ? UiState.Audio : UiState.Video);
                ShowMessage(Strings.SaveCancelled, "■", "#666A7A");
            } catch (FolderProblem ex) {
                SetState(mode == "audio" ? UiState.Audio : UiState.Video);
                ShowMessage(ex.Message, "!", "#C0392B", Action(Strings.ChooseFolder, PickFolder, true));
            } catch (Exception ex) {
                SetState(mode == "audio" ? UiState.Audio : UiState.Video);
                string msg = ex.GetBaseException().Message;
                var actions = new List<Button>();
                if (msg.EndsWith(Strings.ClickInstallTools, StringComparison.Ordinal)) actions.Add(Action(Strings.InstallTools, InstallTools, true));
                ShowMessage(msg, "!", "#C0392B", actions.ToArray());
            } finally { saveCts = null; cts.Dispose(); }
        }

        private void OnProgress(Progress p) {
            if (state != UiState.Saving) return;
            if (p.Phase == "download" && p.Percent >= 0) {
                bar.IsIndeterminate = false; bar.Value = p.Percent;
                string t = p.Percent.ToString("0") + "%";
                if (p.Speed != null) t += " · " + p.Speed;
                if (p.Eta != null) t += Strings.TimeLeft(p.Eta);
                progressText.Text = t;
            } else {
                bar.IsIndeterminate = true;
                progressText.Text = p.Phase == "process" ? Strings.Tidying : p.Phase == "verify" ? Strings.Verifying : Strings.Downloading;
            }
        }

        private void RevealSaved() {
            try {
                if (lastSavedPath != null && File.Exists(lastSavedPath))
                    Process.Start(new ProcessStartInfo("explorer.exe", "/select," + Proc.Quote(lastSavedPath)) { UseShellExecute = false });
                else if (Directory.Exists(settings.Folder)) Process.Start(new ProcessStartInfo(settings.Folder) { UseShellExecute = true });
            } catch (Exception ex) { ShowMessage(ex.Message, "!", "#C0392B"); }
        }

        private void NewLink() {
            ResetTrim();
            info = null; lastSavedPath = null;
            suppressUrlChange = true; url.Text = ""; suppressUrlChange = false;
            SetState(UiState.Empty);
            url.Focus();
        }

        // ---------- folder / tools ----------
        private void PickFolder() {
            using (var picker = new Forms.FolderBrowserDialog()) {
                picker.Description = Strings.PickFolder;
                if (Directory.Exists(settings.Folder)) picker.SelectedPath = settings.Folder;
                if (picker.ShowDialog(new Owner(Window)) == Forms.DialogResult.OK) {
                    bool first = settings.Folder == null;
                    settings.Folder = picker.SelectedPath;
                    UpdateFolderLabel(); TrySaveSettings();
                    if (state == UiState.NeedsFolder || state == UiState.Empty) { SetState(UiState.Empty); if (first) CheckTools(); }
                    else if (state == UiState.Video || state == UiState.Audio) SetState(state);   // re-enables Download, clears the folder message
                }
            }
        }

        /// <summary>Called once the window is shown: a save folder comes first, then the tools.</summary>
        public void Start() {
            if (settings.Folder == null) SetState(UiState.NeedsFolder); else CheckTools();
        }

        private void OpenSettings() {
            if (!SettingsDialog.Show(Window, settings)) return;
            Strings.Apply(settings.Language);
            TrySaveSettings();
            Relocalize();
        }
        private sealed class Owner : Forms.IWin32Window {
            public IntPtr Handle { get; private set; }
            public Owner(Window w) { Handle = new System.Windows.Interop.WindowInteropHelper(w).Handle; }
        }

        private async void InstallTools() {
            SetState(UiState.NeedsTools);
            ShowMessage(Strings.InstallingTools, "…", "#5B6CFF");
            int code;
            Action<int, int, string> step = (i, n, name) =>
                Window.Dispatcher.BeginInvoke(new Action(() => ShowMessage(Strings.InstallingStep(i, n, name), "…", "#5B6CFF")));
            try { code = await Task.Run(() => Tools.InstallMissing(step)); }
            catch (Exception ex) { ShowMessage(Strings.ToolInstallFailed(ex.GetBaseException().Message), "!", "#C0392B", Action(Strings.Retry, InstallTools, true)); return; }
            if (code == 0) { ShowMessage(Strings.ToolsInstalled, "✓", "#2E9B5F"); if (IsLink(url.Text.Trim())) StartLookup(); else SetState(UiState.Empty); }
            else ShowMessage(code == 2 ? Strings.WingetMissing : Strings.ToolsNotInstalled, "!", "#C0392B", Action(Strings.Retry, InstallTools, true));
        }

        public void CheckTools() {
            var missing = Tools.Missing();
            if (missing.Count == 0) return;
            SetState(UiState.NeedsTools);
            ShowMessage(Strings.ToolsMissingList(string.Join(", ", missing)), "!", "#C0392B", Action(Strings.InstallTools, InstallTools, true));
        }

        private void TrySaveSettings() {
            try { settings.Save(Settings.DefaultPath); } catch (Exception) { /* settings are a convenience */ }
        }

        // ---------- screenshots for visual checks (--screenshot) ----------
        internal void Demo(int n) {
            var q = new List<QualityOption> {
                new QualityOption { Key = "best", Label = Strings.BestQuality, Detail = "2160p · AV1", VideoFormatId = "1", ShortEdge = 2160 },
                new QualityOption { Key = "1440", Label = "1440p", Detail = "VP9", ShortEdge = 1440 },
                new QualityOption { Key = "1080-60", Label = "1080p 60", Detail = "AV1", ShortEdge = 1080, Fps = 60 },
                new QualityOption { Key = "compat", Label = Strings.Compat(1080), Detail = "H.264", ShortEdge = 1080, IsCompat = true } };
            var video = new LinkInfo { Kind = LinkKind.Video, Url = "https://youtu.be/x", Title = "Sample video", Qualities = q, AudioCodec = "opus" };
            switch (n) {
                case 1: SetState(UiState.Empty); break;
                case 2: modeVideo.IsChecked = true; ShowInfo(video); break;
                case 3: modeAudio.IsChecked = true; ShowInfo(video); break;
                case 4:
                    modeVideo.IsChecked = true; ShowInfo(video); SetState(UiState.Saving);
                    OnProgress(new Progress { Phase = "download", Percent = 62, Speed = "8.4MiB/s", Eta = "00:12" }); break;
                case 5:
                    info = video; foundTitle.Text = video.Title; SetState(UiState.Done);
                    var r = new SaveResult(); r.Files.Add(new SavedFile { Kind = "video", Width = 3840, Height = 2160, Codec = "AV1", Bytes = 432013312 });
                    ShowMessage(UiText.Done(r, "video"), "✓", "#2E9B5F", Action(Strings.OpenFileLocation, RevealSaved, false), Action(Strings.NewLink, NewLink, true)); break;
                case 6: settings.Folder = null; UpdateFolderLabel(); Start(); break;
                case 7: ShowInfo(new LinkInfo { Kind = LinkKind.Error, Url = "https://www.instagram.com/p/x/", Error = Strings.YouTubeOnly }); break;
                case 8:
                    video.DurationSec = 754;
                    modeVideo.IsChecked = true; ShowInfo(video); OpenTrim();
                    MoveHandle(true, 65); MoveHandle(false, 150); break;
            }
        }
    }
}
