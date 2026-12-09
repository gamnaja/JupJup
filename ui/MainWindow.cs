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
    internal sealed class MainWindow {
        public readonly Window Window;
        private readonly Settings settings;
        private readonly TextBox url;
        private readonly TextBlock placeholder, foundTitle, itemsHeader, progressText, message, messageIcon, folderText;
        private readonly FrameworkElement linkEdit, found, choiceRow, itemsRow, progressRow, messageBox;
        private readonly Border thumb;
        private readonly ComboBox choice;
        private readonly RadioButton modeVideo, modeAudio;
        private readonly WrapPanel itemsPanel, messageActions;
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
            Window.Title = Strings.AppName;
            Get<TextBlock>("AppTitle").Text = Strings.AppName;
            Get<Button>("CloseBtn").ToolTip = Strings.Close;
            Get<Button>("GearBtn").ToolTip = Strings.LoginConnect;
            Get<Button>("PasteBtn").Content = Strings.Paste;
            placeholder.Text = Strings.LinkPlaceholder;
            AutomationNameOf(url, Strings.Link);
            found.ToolTip = Strings.ClickToChangeLink;
            modeVideo.Content = Strings.ModeVideo;
            modeAudio.Content = Strings.ModeAudio;
            AutomationNameOf(choice, Strings.Quality);
            Get<Button>("SelectAll").Content = Strings.SelectAll;
            Get<Button>("CancelBtn").Content = Strings.Cancel;
            saveBtn.Content = Strings.Save;
        }

        public MainWindow(Settings settings) {
            this.settings = settings;
            using (var xaml = Assembly.GetExecutingAssembly().GetManifestResourceStream("ui.xaml"))
                Window = (Window)XamlReader.Load(xaml);
            url = Get<TextBox>("Url"); placeholder = Get<TextBlock>("Placeholder"); foundTitle = Get<TextBlock>("FoundTitle");
            itemsHeader = Get<TextBlock>("ItemsHeader"); progressText = Get<TextBlock>("ProgressText");
            message = Get<TextBlock>("Message"); messageIcon = Get<TextBlock>("MessageIcon"); folderText = Get<TextBlock>("FolderText");
            linkEdit = Get<FrameworkElement>("LinkEdit"); found = Get<FrameworkElement>("Found"); choiceRow = Get<FrameworkElement>("ChoiceRow");
            itemsRow = Get<FrameworkElement>("ItemsRow"); progressRow = Get<FrameworkElement>("ProgressRow"); messageBox = Get<FrameworkElement>("MessageBox");
            thumb = Get<Border>("Thumb"); choice = Get<ComboBox>("Choice");
            modeVideo = Get<RadioButton>("ModeVideo"); modeAudio = Get<RadioButton>("ModeAudio");
            itemsPanel = Get<WrapPanel>("ItemsPanel"); messageActions = Get<WrapPanel>("MessageActions");
            bar = Get<ProgressBar>("Bar"); saveBtn = Get<Button>("SaveBtn");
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
            Get<Button>("SelectAll").Click += delegate { ToggleAll(); };
            Get<Button>("CancelBtn").Click += delegate { if (saveCts != null) saveCts.Cancel(); };
            Get<Button>("FolderBtn").Click += delegate { PickFolder(); };
            Get<Button>("GearBtn").Click += delegate { OpenCookieDialog(); };
            Get<Button>("CloseBtn").Click += delegate { Window.Close(); };
            saveBtn.Click += async delegate { await Save(); };
            Get<Border>("Shell").MouseLeftButtonDown += (s, e) => {
                if (e.OriginalSource is Border || e.OriginalSource is StackPanel || e.OriginalSource is DockPanel || (e.OriginalSource is TextBlock && !(e.Source is Button)))
                    try { Window.DragMove(); } catch (InvalidOperationException) { }
            };
            Window.PreviewKeyDown += (s, e) => {
                if (e.Key != Key.Escape) return;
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
            string name = Path.GetFileName((settings.Folder ?? "").TrimEnd('\\'));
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
            bool hasInfo = s == UiState.Video || s == UiState.Audio || s == UiState.Items || s == UiState.Saving || s == UiState.Done;
            SetVisible(linkEdit, !hasInfo); SetVisible(found, hasInfo);
            SetVisible(choiceRow, s == UiState.Video || s == UiState.Audio);
            SetVisible(itemsRow, s == UiState.Items);
            SetVisible(progressRow, s == UiState.Saving || s == UiState.LookingUp);
            Get<Button>("CancelBtn").Visibility = s == UiState.Saving ? Visibility.Visible : Visibility.Collapsed;
            Get<FrameworkElement>("Footer").Visibility = s == UiState.Done ? Visibility.Collapsed : Visibility.Visible;
            Get<Button>("FolderBtn").IsEnabled = s != UiState.Saving;
            saveBtn.IsEnabled = s == UiState.Video || s == UiState.Audio || (s == UiState.Items && SelectedCount() > 0);
            saveBtn.Content = UiText.SaveButton(s, SelectedCount(), info != null && info.Kind == LinkKind.Mixed);
            if (s != UiState.Error && s != UiState.Done && s != UiState.NeedsTools && s != UiState.Install) HideMessage();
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
            try { result = await Task.Run(() => Probe.Lookup(link, settings.Cookies(), cts.Token)); }
            catch (OperationCanceledException) { return; }
            catch (Exception ex) { result = new LinkInfo { Kind = LinkKind.Error, Url = link, Error = ex.GetBaseException().Message }; }
            if (cts != lookupCts) return;
            bar.IsIndeterminate = false;
            ShowInfo(result);
        }

        internal void ShowInfo(LinkInfo result) {
            info = result;
            if (result.Kind == LinkKind.Error) {
                SetState(UiState.Error);
                var actions = new List<Button>();
                if (result.NeedsLogin) actions.Add(Action(Strings.LoginConnect, OpenCookieDialog, true));
                if (Tools.Missing().Count > 0) actions.Add(Action(Strings.InstallTools, InstallTools, true));
                ShowMessage(result.Error ?? Strings.NeedsAttention, "!", "#C0392B", actions.ToArray());
                return;
            }
            foundTitle.Text = result.Title ?? result.Url;
            SetThumb(thumb, result.ThumbnailUrl);
            if (result.Kind == LinkKind.Video) ShowChoices(modeAudio.IsChecked == true ? UiState.Audio : UiState.Video);
            else ShowItems();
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
                    var item = new ChoiceItem { Key = q.Key, Label = q.Label, Detail = q.Detail, Quality = q };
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

        // ---------- ④ ----------
        private int SelectedCount() { return info == null ? 0 : info.Items.Count(i => i.Selected); }

        private void ShowItems() {
            itemsPanel.Children.Clear();
            int v = info.Items.Count(i => i.Kind == "video"), im = info.Items.Count - v;
            string kinds = Strings.PostKinds(v, im);
            itemsHeader.Text = Strings.PostHeader(info.Site, kinds);
            foreach (var item in info.Items) itemsPanel.Children.Add(ItemTile(item));
            SetState(UiState.Items);
        }

        private FrameworkElement ItemTile(MediaItem item) {
            var tile = new Border { Width = 58, Height = 58, CornerRadius = new CornerRadius(6), Margin = new Thickness(0, 0, 6, 6), Cursor = Cursors.Hand,
                Background = new LinearGradientBrush((Color)ColorConverter.ConvertFromString("#FFD1DC"), (Color)ColorConverter.ConvertFromString("#A8E6FF"), 45) };
            SetThumb(tile, item.ThumbnailUrl);
            var badge = new Border { Width = 16, Height = 16, CornerRadius = new CornerRadius(4), HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 4, 4, 0),
                Child = new TextBlock { Text = "✓", Foreground = Brushes.White, FontSize = 10, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
            var kind = new TextBlock { Text = item.Kind == "video" ? "▶" : "", Foreground = Brushes.White, FontSize = 14, HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center, Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 4, ShadowDepth = 0, Opacity = .6 } };
            var grid = new Grid(); grid.Children.Add(kind); grid.Children.Add(badge);
            var outer = new Border { Child = grid, Background = Brushes.Transparent };
            tile.Child = outer;
            Action paint = () => {
                badge.Background = item.Selected ? (Brush)Window.FindResource("Accent") : new SolidColorBrush(Color.FromArgb(0x99, 0xFF, 0xFF, 0xFF));
                ((TextBlock)badge.Child).Text = item.Selected ? "✓" : "";
                tile.Opacity = item.Selected ? 1 : .55;
            };
            paint();
            tile.MouseLeftButtonUp += delegate { item.Selected = !item.Selected; paint(); SetState(UiState.Items); };
            tile.ToolTip = Strings.ItemTip(item.Kind == "video", item.Index);
            return tile;
        }

        private void ToggleAll() {
            if (info == null) return;
            bool all = info.Items.All(i => i.Selected);
            foreach (var i in info.Items) i.Selected = !all;
            ShowItems();
        }

        // ---------- ⑤ / ⑥ ----------
        private async Task Save() {
            if (info == null || state == UiState.Saving) return;
            var req = new SaveRequest { Info = info, Folder = settings.Folder, Cookies = settings.Cookies() };
            string mode;
            if (info.Kind == LinkKind.Video) {
                mode = modeAudio.IsChecked == true ? "audio" : "video";
                if (mode == "video") {
                    var c = choice.SelectedItem as ChoiceItem;
                    if (c == null || c.Quality == null) return;
                    req.Quality = c.Quality;
                } else {
                    var a = choice.SelectedItem as ChoiceItem;
                    req.AudioFormat = a == null ? "mp3" : a.Key;
                    req.Quality = info.Qualities.FirstOrDefault();
                }
            } else mode = "items";
            req.Mode = mode;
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
                SetState(info.Kind == LinkKind.Video ? (mode == "audio" ? UiState.Audio : UiState.Video) : UiState.Items);
                ShowMessage(Strings.SaveCancelled, "■", "#666A7A");
            } catch (Exception ex) {
                SetState(info.Kind == LinkKind.Video ? (mode == "audio" ? UiState.Audio : UiState.Video) : UiState.Items);
                string msg = ex.GetBaseException().Message;
                var actions = new List<Button>();
                if (msg == Strings.NeedsLogin) actions.Add(Action(Strings.LoginConnect, OpenCookieDialog, true));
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
            info = null; lastSavedPath = null;
            suppressUrlChange = true; url.Text = ""; suppressUrlChange = false;
            SetState(UiState.Empty);
            url.Focus();
        }

        // ---------- folder / login / tools ----------
        private void PickFolder() {
            using (var picker = new Forms.FolderBrowserDialog()) {
                picker.Description = Strings.PickFolder;
                if (Directory.Exists(settings.Folder)) picker.SelectedPath = settings.Folder;
                if (picker.ShowDialog(new Owner(Window)) == Forms.DialogResult.OK) {
                    settings.Folder = picker.SelectedPath;
                    UpdateFolderLabel(); TrySaveSettings();
                }
            }
        }
        private sealed class Owner : Forms.IWin32Window {
            public IntPtr Handle { get; private set; }
            public Owner(Window w) { Handle = new System.Windows.Interop.WindowInteropHelper(w).Handle; }
        }

        private void OpenCookieDialog() {
            if (CookieDialog.Show(Window, settings)) {
                TrySaveSettings();
                if (info == null || info.Kind == LinkKind.Error) StartLookup();
            }
        }

        private async void InstallTools() {
            SetState(UiState.NeedsTools);
            ShowMessage(Strings.InstallingTools, "…", "#5B6CFF");
            int code;
            try { code = await Task.Run(() => Tools.InstallMissing()); }
            catch (Exception ex) { ShowMessage(Strings.ToolInstallFailed(ex.GetBaseException().Message), "!", "#C0392B", Action(Strings.Retry, InstallTools, true)); return; }
            if (code == 0) { ShowMessage(Strings.ToolsInstalled, "✓", "#2E9B5F"); if (IsLink(url.Text.Trim())) StartLookup(); else SetState(UiState.Empty); }
            else ShowMessage(Strings.CheckInstaller, "!", "#C0392B", Action(Strings.Retry, InstallTools, true));
        }

        public void CheckTools() {
            var missing = Tools.Missing();
            if (missing.Count == 0) return;
            SetState(UiState.NeedsTools);
            ShowMessage(Strings.ToolsMissingList(string.Join(", ", missing)), "!", "#C0392B", Action(Strings.InstallTools, InstallTools, true));
        }

        public void OfferInstall() {
            SetState(UiState.Install);
            ShowMessage(Strings.InstallOffer, "↓", "#5B6CFF",
                Action(Strings.JustRun, () => { SetState(UiState.Empty); CheckTools(); }, false),
                Action(Strings.Install, RunInstall, true));
        }

        private async void RunInstall() {
            ShowMessage(Strings.Installing, "…", "#5B6CFF");
            int code;
            try { code = await Task.Run(() => Installer.Install()); }
            catch (Exception ex) { ShowMessage(Strings.InstallFailed(ex.GetBaseException().Message), "!", "#C0392B", Action(Strings.Retry, RunInstall, true)); return; }
            if (code == 0) Window.Close();   // the installed copy has been started
            else ShowMessage(Strings.InstallDeclined, "!", "#C0392B",
                Action(Strings.JustRun, () => { SetState(UiState.Empty); CheckTools(); }, false), Action(Strings.Retry, RunInstall, true));
        }

        private void TrySaveSettings() {
            try { settings.Save(Settings.KeyPath); } catch (Exception) { /* settings are a convenience */ }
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
                case 7: OfferInstall(); break;
                case 1: SetState(UiState.Empty); break;
                case 2: modeVideo.IsChecked = true; ShowInfo(video); break;
                case 3: modeAudio.IsChecked = true; ShowInfo(video); break;
                case 4:
                    var post = new LinkInfo { Kind = LinkKind.Images, Url = "https://instagram.com/p/x", Site = "instagram", Title = Strings.Post };
                    for (int i = 1; i <= 3; i++) post.Items.Add(new MediaItem { Kind = "image", Index = i });
                    ShowInfo(post); break;
                case 5:
                    modeVideo.IsChecked = true; ShowInfo(video); SetState(UiState.Saving);
                    OnProgress(new Progress { Phase = "download", Percent = 62, Speed = "8.4MiB/s", Eta = "00:12" }); break;
                case 6:
                    info = video; foundTitle.Text = video.Title; SetState(UiState.Done);
                    var r = new SaveResult(); r.Files.Add(new SavedFile { Kind = "video", Width = 3840, Height = 2160, Codec = "AV1", Bytes = 432013312 });
                    ShowMessage(UiText.Done(r, "video"), "✓", "#2E9B5F", Action(Strings.OpenFileLocation, RevealSaved, false), Action(Strings.NewLink, NewLink, true)); break;
            }
        }
    }
}
