using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace JupJup {
    /// <summary>The optional trim panel: timeline with two handles, time boxes and a low-quality preview.
    /// Closed, the window looks and saves exactly as before.</summary>
    internal sealed partial class MainWindow {
        private Button trimBtn, playBtn;
        private FrameworkElement trimPanel, screen;
        private Image still;
        private MediaElement player;
        private TextBox startBox, endBox;
        private TextBlock trimText, lengthText, screenTime, screenNote, playIcon, playText, keyframeNote, startLabel, endLabel;
        private RangeBar range;
        private DispatcherTimer playTimer, openTimer;

        private bool trimOpen;
        private bool? inWindow;                       // can the preview play inside the window (needs Windows Media Player)
        private SectionRange section;                 // the chosen part while the panel is open
        private bool playing, preparing, playingClip, streamFailed, mediaOpen;
        private double pendingSeek = -1;              // seek once the media has opened
        private List<SectionRange> parts;             // what is being played: the part, or its head and tail
        private int partIndex;
        private List<string> clipPaths; private SectionRange clipFor;   // downloaded clips, one per entry of parts
        private CancellationTokenSource clipCts;
        private readonly Dictionary<string, BitmapImage> sheets = new Dictionary<string, BitmapImage>();
        private readonly HashSet<string> failedSheets = new HashSet<string>();
        private BitmapImage thumbImage;
        private string stillSheet;                    // sheet the screen is waiting for
        private double stillAt;

        private void InitTrim() {
            trimBtn = Get<Button>("TrimBtn"); playBtn = Get<Button>("PlayBtn");
            trimPanel = Get<FrameworkElement>("TrimPanel"); screen = Get<FrameworkElement>("Screen");
            still = Get<Image>("Still");
            startBox = Get<TextBox>("StartBox"); endBox = Get<TextBox>("EndBox");
            trimText = Get<TextBlock>("TrimText"); lengthText = Get<TextBlock>("LengthText");
            screenTime = Get<TextBlock>("ScreenTime"); screenNote = Get<TextBlock>("ScreenNote");
            playIcon = Get<TextBlock>("PlayIcon"); playText = Get<TextBlock>("PlayText");
            keyframeNote = Get<TextBlock>("KeyframeNote");
            startLabel = Get<TextBlock>("StartLabel"); endLabel = Get<TextBlock>("EndLabel");
            range = new RangeBar();
            Get<Border>("RangeHost").Child = range;

            playTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };
            playTimer.Tick += delegate { Safe(OnPlayTick); };
            openTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(10) };
            openTimer.Tick += delegate { openTimer.Stop(); Safe(() => { if (playing && !playingClip) StreamFailed(); }); };

            trimBtn.Click += delegate { if (trimOpen) CloseTrim(); else OpenTrim(); };
            playBtn.Click += delegate { Safe(TogglePlayback); };
            screen.MouseLeftButtonUp += (s, e) => { e.Handled = true; Safe(TogglePlayback); };
            range.HandleMoved += (isStart, t) => MoveHandle(isStart, Section.Snap(t, info.DurationSec));
            range.SeekRequested += t => MoveHandle(Math.Abs(t - section.Start) <= Math.Abs(t - section.End), Section.Snap(t, info.DurationSec));

            HookTimeBox(startBox, true); HookTimeBox(endBox, false);

            Window.Closed += delegate {
                StopPlayback();
                if (player != null) try { player.Close(); } catch (Exception) { }
                Preview.Cleanup();
            };
        }

        /// <summary>The player is made only when it is first needed, and only where Windows Media Player exists.</summary>
        private bool PlaysInWindow() {
            if (inWindow == null) inWindow = MediaSupport.InWindow() && MediaPlayerOpens();
            return inWindow.Value;
        }

        /// <summary>On some PCs WPF's player exists but cannot open anything (NullReferenceException inside WPF).
        /// Try it once on a player that is not on screen, so the one on screen is never made there.</summary>
        private static bool MediaPlayerOpens() {
            var probe = new MediaPlayer();
            try {
                probe.Open(new Uri(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "jupjup-probe.mp4")));
                return true;
            } catch (Exception ex) {
                ErrorLog.Write(ex);
                return false;
            } finally { try { probe.Close(); } catch (Exception) { } }
        }

        private void EnsurePlayer() {
            if (player != null) return;
            player = new MediaElement { Stretch = Stretch.Uniform, LoadedBehavior = MediaState.Manual, UnloadedBehavior = MediaState.Manual,
                                        ScrubbingEnabled = false, Visibility = Visibility.Collapsed };
            ((Panel)screen).Children.Insert(1, player);    // above the still, under the note and the time
            player.MediaOpened += delegate { Safe(() => {
                openTimer.Stop();
                mediaOpen = true;
                if (pendingSeek >= 0) { player.Position = TimeSpan.FromSeconds(pendingSeek); pendingSeek = -1; }
            }); };
            player.MediaEnded += delegate { Safe(() => { if (playing) NextPart(); }); };
            player.MediaFailed += (s, e) => Safe(() => {
                openTimer.Stop();
                if (!playing) return;
                if (!playingClip) { StreamFailed(); return; }
                if (e.ErrorException != null) ErrorLog.Write(e.ErrorException);
                StopPlayback();
                if (!MediaBroke(false)) ShowMessage(Strings.PreviewFailed(e.ErrorException == null ? "" : e.ErrorException.Message), "!", "#C0392B");
            });
        }

        private void LocalizeTrim() {
            trimText.Text = Strings.Trim;
            trimBtn.ToolTip = trimOpen ? Strings.TrimCloseTip : Strings.TrimTip;
            startLabel.Text = Strings.StartTime; endLabel.Text = Strings.EndTime;
            AutomationNameOf(startBox, Strings.StartTime); AutomationNameOf(endBox, Strings.EndTime);
            AutomationNameOf(range, Strings.Timeline);
            keyframeNote.Text = Strings.KeyframeNote;
            screenNote.Text = preparing ? Strings.PreparingPreview : "";
            ShowPlayButton();
            if (section != null) ShowSection();
        }

        private bool CanTrim() { return info != null && info.Kind == LinkKind.Video && info.DurationSec > 0; }

        /// <summary>Called from SetState: the button shows with the choices, the panel only while it is open.</summary>
        private void ShowTrimFor(UiState s) {
            bool choosing = s == UiState.Video || s == UiState.Audio;
            SetVisible(trimBtn, choosing && CanTrim());
            SetVisible(trimPanel, choosing && trimOpen);
            if (!choosing) StopPlayback();
        }

        private void OpenTrim() {
            if (!CanTrim()) return;
            trimOpen = true;
            section = new SectionRange { Start = 0, End = info.DurationSec };
            range.Duration = info.DurationSec;
            range.Playhead = -1;
            trimBtn.Background = new SolidColorBrush(Color.FromRgb(0xEE, 0xF0, 0xFF));
            trimBtn.ToolTip = Strings.TrimCloseTip;
            ShowSection();
            ShowStillAt(0);
            SetVisible(trimPanel, state == UiState.Video || state == UiState.Audio);
        }

        /// <summary>Closes the panel; the next save is the whole video again.</summary>
        private void CloseTrim() {
            StopPlayback();
            trimOpen = false;
            section = null;
            trimBtn.ClearValue(Control.BackgroundProperty);
            trimBtn.ToolTip = Strings.TrimTip;
            SetVisible(trimPanel, false);
            if (message.Text == Strings.BadTime) HideMessage();
        }

        /// <summary>A new link (or none): forget the panel, the clip and the cached images.</summary>
        private void ResetTrim() {
            CloseTrim();
            if (player != null) {
                try { player.Close(); } catch (Exception) { }
                player.Source = null;
            }
            mediaOpen = false;
            clipPaths = null; clipFor = null; parts = null; streamFailed = false;
            sheets.Clear(); failedSheets.Clear(); thumbImage = null; still.Source = null;
            stillSheet = null;
        }

        private void MoveHandle(bool isStart, double t) {
            if (section == null) return;
            section = Section.Clamp(isStart ? t : section.Start, isStart ? section.End : t, info.DurationSec, isStart);
            if (playing || preparing) StopPlayback();
            ShowSection();
            ShowStillAt(isStart ? section.Start : section.End);
        }

        private void ShowSection() {
            range.Start = section.Start; range.End = section.End;
            startBox.Text = TimeText.Format(section.Start);
            endBox.Text = TimeText.Format(section.End);
            lengthText.Text = Strings.PartLength(TimeText.Format(section.End - section.Start));
        }

        private void HookTimeBox(TextBox box, bool isStart) {
            box.PreviewKeyDown += (s, e) => {
                if (e.Key != Key.Enter) return;
                e.Handled = true;              // Enter here sets the time; it must not start the download
                CommitTime(box, isStart);
                box.SelectAll();
            };
            box.LostKeyboardFocus += delegate { CommitTime(box, isStart); };
            box.GotKeyboardFocus += delegate { box.SelectAll(); };
        }

        private void CommitTime(TextBox box, bool isStart) {
            if (section == null) return;
            string current = TimeText.Format(isStart ? section.Start : section.End);
            if (box.Text.Trim() == current) return;
            double t;
            if (!TimeText.TryParse(box.Text.Trim(), out t)) {
                ShowMessage(Strings.BadTime, "!", "#C0392B");
                box.Text = current;
                return;
            }
            if (message.Text == Strings.BadTime) HideMessage();
            MoveHandle(isStart, t);
        }

        // ---------- still pictures ----------
        private void ShowStillAt(double t) {
            if (player != null) SetVisible(player, false);
            SetVisible(still, true);
            range.Playhead = -1;
            screenTime.Text = TimeText.Format(t);
            stillAt = t; stillSheet = null;
            var sb = info == null ? null : info.Storyboard;
            if (sb == null || sb.Sheets.Count == 0) { ShowThumbnail(); return; }
            StoryboardTile tile = sb.TileAt(t);
            string src = sb.Sheets[tile.Sheet].Url;
            if (failedSheets.Contains(src)) { ShowThumbnail(); return; }
            BitmapImage sheet;
            if (!sheets.TryGetValue(src, out sheet)) {
                sheet = LoadImage(src, 0);
                if (sheet == null) { failedSheets.Add(src); ShowThumbnail(); return; }
                sheets[src] = sheet;
                // Hooked once per sheet: when it arrives, show it if the screen is still waiting for it.
                sheet.DownloadCompleted += delegate { if (stillSheet == src && !playing && !preparing) ShowStillAt(stillAt); };
                sheet.DownloadFailed += delegate {
                    sheets.Remove(src); failedSheets.Add(src);
                    if (stillSheet == src) ShowThumbnail();
                };
            }
            if (sheet.IsDownloading) { stillSheet = src; return; }
            ShowTile(sheet, sb, tile);
        }

        private void ShowTile(BitmapImage sheet, Storyboard sb, StoryboardTile tile) {
            try {
                // The last sheet can be cut short, so tiles are cut at the size yt-dlp reports, not sheet size / rows.
                var rect = new Int32Rect(tile.Column * sb.TileWidth, tile.Row * sb.TileHeight, sb.TileWidth, sb.TileHeight);
                if (rect.X + rect.Width > sheet.PixelWidth || rect.Y + rect.Height > sheet.PixelHeight) { ShowThumbnail(); return; }
                still.Source = new CroppedBitmap(sheet, rect);
            } catch (Exception) { ShowThumbnail(); }
        }

        private void ShowThumbnail() {
            if (thumbImage == null && info != null && !string.IsNullOrEmpty(info.ThumbnailUrl)) thumbImage = LoadImage(info.ThumbnailUrl, 480);
            still.Source = thumbImage;
        }

        private static BitmapImage LoadImage(string src, int decodeWidth) {
            try {
                var img = new BitmapImage();
                img.BeginInit();
                img.UriSource = new Uri(src);
                if (decodeWidth > 0) img.DecodePixelWidth = decodeWidth;
                img.CacheOption = BitmapCacheOption.OnLoad;
                img.EndInit();
                return img;
            } catch (Exception) { return null; }
        }

        // ---------- playback ----------
        private void ShowPlayButton() {
            bool busy = playing || preparing;
            playIcon.Text = busy ? "" : "";   // Pause / Play
            playText.Text = busy ? Strings.Pause : Strings.PlayPart;
        }

        private void TogglePlayback() { if (playing || preparing) StopPlayback(); else StartPlayback(); }

        /// <summary>The preview must never take the app down: anything unexpected stops it, is logged, and is shown under the panel.</summary>
        private void Safe(Action a) {
            try { a(); }
            catch (Exception ex) {
                string log = ErrorLog.Write(ex);
                bool media = ex.StackTrace != null && (ex.StackTrace.Contains("System.Windows.Media.MediaPlayer") || ex.StackTrace.Contains("AVElementHelper"));
                bool wasStream = !playingClip;
                try { StopPlayback(); } catch (Exception) { }
                if (media && MediaBroke(wasStream)) return;
                try { SetVisible(still, true); } catch (Exception) { }
                ShowMessage(Strings.PreviewFailed(Strings.ErrorDetails(ex.Message, ErrorLog.Where(ex), log)), "!", "#C0392B");
            }
        }

        /// <summary>The player inside the window failed. A stream that won't open becomes a small download played here
        /// (WPF fails on YouTube's stream with a NullReferenceException on some PCs); a clip that won't play opens in the PC's own player.
        /// False when there is nothing to fall back to.</summary>
        private bool MediaBroke(bool wasStream) {
            DropPlayer();   // off the screen at once, or WPF opens it again when it is loaded and fails outside any guard
            if (section == null || state == UiState.Saving) return false;
            if (wasStream) streamFailed = true;
            else { inWindow = false; clipPaths = null; clipFor = null; }
            FetchAndPlay(new SectionRange { Start = section.Start, End = section.End });
            return true;
        }

        private void DropPlayer() {
            if (player == null) return;
            var p = player;
            player = null; mediaOpen = false; pendingSeek = -1;
            try { ((Panel)screen).Children.Remove(p); } catch (Exception) { }
            try { p.Source = null; } catch (Exception) { }
        }

        private void StartPlayback() {
            if (section == null || state == UiState.Saving) return;
            var want = new SectionRange { Start = section.Start, End = section.End };
            if (!PlaysInWindow()) {
                if (clipPaths != null && SameRange(clipFor, want)) OpenOutside(clipPaths[0]);
                else FetchAndPlay(want);
                return;
            }
            EnsurePlayer();
            parts = Section.PreviewParts(want);
            if (clipPaths != null && SameRange(clipFor, want)) { playingClip = true; PlayPart(0); return; }
            if (!streamFailed && !string.IsNullOrEmpty(info.PreviewUrl)) {
                Uri uri;
                if (Uri.TryCreate(info.PreviewUrl, UriKind.Absolute, out uri)) {
                    playingClip = false;
                    if (player.Source == null || player.Source != uri) { mediaOpen = false; player.Source = uri; }
                    PlayPart(0);
                    return;
                }
            }
            FetchAndPlay(want);
        }

        private bool checking;                        // --check-preview: never open other programs

        /// <summary>For --check-preview: opens the panel on sample data, presses Play part, waits, and says what it saw.</summary>
        internal string CheckPreview(string previewUrl, int seconds, bool forceInWindow, string localClip) {
            checking = true;
            if (forceInWindow) inWindow = true;
            Demo(8);
            info.PreviewUrl = previewUrl;
            if (localClip != null) {
                MoveHandle(false, 95);    // short enough to be one part
                clipPaths = new List<string> { localClip }; clipFor = new SectionRange { Start = section.Start, End = section.End };
            }
            var steps = new System.Text.StringBuilder();
            playBtn.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            steps.AppendLine("in window: " + PlaysInWindow());
            steps.AppendLine("after press: playing=" + playing + " preparing=" + preparing);
            var frame = new DispatcherFrame();
            var stop = new DispatcherTimer { Interval = TimeSpan.FromSeconds(seconds) };
            stop.Tick += delegate { stop.Stop(); frame.Continue = false; };
            stop.Start();
            Dispatcher.PushFrame(frame);
            steps.AppendLine("after wait: playing=" + playing + " preparing=" + preparing + " streamFailed=" + streamFailed + " mediaOpen=" + mediaOpen + " inWindow=" + inWindow);
            steps.Append("message: " + (messageBox.Visibility == Visibility.Visible ? message.Text : "(none)"));
            StopPlayback();
            return steps.ToString();
        }

        private static bool SameRange(SectionRange a, SectionRange b) { return a != null && b != null && a.Start == b.Start && a.End == b.End; }

        /// <summary>Plays entry i of parts: a seek in the stream, or the matching downloaded clip.</summary>
        private void PlayPart(int i) {
            partIndex = i;
            EnsurePlayer();
            if (playingClip) {
                var uri = new Uri(clipPaths[i]);
                if (player.Source == null || player.Source != uri) { mediaOpen = false; player.Source = uri; }
                else if (mediaOpen) player.Position = TimeSpan.Zero;
                pendingSeek = -1;
            } else if (mediaOpen) {
                player.Position = TimeSpan.FromSeconds(parts[i].Start); pendingSeek = -1;
            } else { pendingSeek = parts[i].Start; openTimer.Start(); }
            playing = true;
            SetVisible(still, false);
            SetVisible(player, true);
            player.Play();
            playTimer.Start();
            ShowPlayButton();
        }

        private void NextPart() {
            if (parts != null && partIndex + 1 < parts.Count) PlayPart(partIndex + 1);
            else StopPlayback();
        }

        private void StreamFailed() {
            if (!playing || playingClip) return;
            streamFailed = true;                       // YouTube's direct stream would not play here; use small downloads from now on
            var want = new SectionRange { Start = section.Start, End = section.End };
            StopPlayback();
            FetchAndPlay(want);
        }

        private async void FetchAndPlay(SectionRange want) {
            if (clipCts != null) clipCts.Cancel();
            var cts = new CancellationTokenSource(); clipCts = cts;
            preparing = true;
            screenNote.Text = Strings.PreparingPreview;
            SetVisible(screenNote, true);
            ShowPlayButton();
            var forInfo = info;
            bool outside = !PlaysInWindow();
            var fetch = MediaSupport.ClipParts(want, !outside);
            List<string> paths;
            try {
                paths = await Task.Run(() => {
                    var got = new List<string>();
                    foreach (var p in fetch) got.Add(Preview.FetchClip(forInfo, p, cts.Token));
                    return got;
                });
            }
            catch (OperationCanceledException) { return; }
            catch (Exception ex) {
                if (cts != clipCts) return;
                clipCts = null; preparing = false;
                SetVisible(screenNote, false); ShowPlayButton();
                string msg = ex is InvalidOperationException ? ex.Message : Strings.PreviewFailed(ex.GetBaseException().Message);
                ShowMessage(msg, "!", "#C0392B");
                return;
            }
            if (cts != clipCts) return;
            clipCts = null; preparing = false;
            SetVisible(screenNote, false);
            clipPaths = paths; clipFor = want;
            if (!SameRange(section, want) || state == UiState.Saving) { ShowPlayButton(); return; }
            if (outside) { ShowPlayButton(); Safe(() => OpenOutside(paths[0])); return; }
            parts = fetch; playingClip = true;
            Safe(() => PlayPart(0));
        }

        /// <summary>No Windows Media Player: the clip opens in whatever plays videos on this PC.</summary>
        private void OpenOutside(string path) {
            if (checking) { ShowMessage(Strings.PreviewOutside, "i", "#5B6CFF"); return; }
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path) { UseShellExecute = true });
            ShowMessage(Strings.PreviewOutside, "i", "#5B6CFF");
        }

        private void OnPlayTick() {
            if (!playing || section == null || parts == null || pendingSeek >= 0) return;
            double pos = player.Position.TotalSeconds;
            var part = parts[partIndex];
            // A clip starts at its part's start (or a little before, as the saved file will).
            double at = Math.Min(playingClip ? part.Start + pos : pos, part.End);
            range.Playhead = at;
            screenTime.Text = TimeText.Format(at);
            if (!playingClip && pos >= part.End) NextPart();
        }

        private void StopPlayback() {
            if (preparing) {
                if (clipCts != null) { clipCts.Cancel(); clipCts = null; }
                preparing = false;
                if (screenNote != null) SetVisible(screenNote, false);
            }
            if (playTimer != null) playTimer.Stop();
            if (openTimer != null) openTimer.Stop();
            if (playing) {
                playing = false;
                if (player != null) try { player.Pause(); } catch (Exception) { }
            }
            if (playIcon != null) ShowPlayButton();
        }
    }
}
