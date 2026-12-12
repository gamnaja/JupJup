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
        private SectionRange section;                 // the chosen part while the panel is open
        private bool playing, preparing, playingClip, streamFailed, mediaOpen;
        private double playTo;                        // stream: stop here (seconds in the video)
        private double pendingSeek = -1;              // seek once the media has opened
        private string clipPath; private SectionRange clipFor;
        private CancellationTokenSource clipCts;
        private readonly Dictionary<string, BitmapImage> sheets = new Dictionary<string, BitmapImage>();
        private BitmapImage thumbImage;
        private int stillRequest;
        private const double ClipMax = 60;           // a fallback clip covers at most the first minute of the part

        private void InitTrim() {
            trimBtn = Get<Button>("TrimBtn"); playBtn = Get<Button>("PlayBtn");
            trimPanel = Get<FrameworkElement>("TrimPanel"); screen = Get<FrameworkElement>("Screen");
            still = Get<Image>("Still"); player = Get<MediaElement>("Player");
            startBox = Get<TextBox>("StartBox"); endBox = Get<TextBox>("EndBox");
            trimText = Get<TextBlock>("TrimText"); lengthText = Get<TextBlock>("LengthText");
            screenTime = Get<TextBlock>("ScreenTime"); screenNote = Get<TextBlock>("ScreenNote");
            playIcon = Get<TextBlock>("PlayIcon"); playText = Get<TextBlock>("PlayText");
            keyframeNote = Get<TextBlock>("KeyframeNote");
            startLabel = Get<TextBlock>("StartLabel"); endLabel = Get<TextBlock>("EndLabel");
            range = new RangeBar();
            Get<Border>("RangeHost").Child = range;

            playTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };
            playTimer.Tick += delegate { OnPlayTick(); };
            openTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(10) };
            openTimer.Tick += delegate { openTimer.Stop(); if (playing && !playingClip) StreamFailed(); };

            trimBtn.Click += delegate { if (trimOpen) CloseTrim(); else OpenTrim(); };
            playBtn.Click += delegate { if (playing || preparing) StopPlayback(); else StartPlayback(); };
            screen.MouseLeftButtonUp += (s, e) => { e.Handled = true; if (playing || preparing) StopPlayback(); else StartPlayback(); };
            range.HandleMoved += (isStart, t) => MoveHandle(isStart, t);
            range.SeekRequested += t => MoveHandle(Math.Abs(t - section.Start) <= Math.Abs(t - section.End), t);

            HookTimeBox(startBox, true); HookTimeBox(endBox, false);

            player.MediaOpened += delegate {
                openTimer.Stop();
                mediaOpen = true;
                if (pendingSeek >= 0) { player.Position = TimeSpan.FromSeconds(pendingSeek); pendingSeek = -1; }
            };
            player.MediaEnded += delegate { StopPlayback(); };
            player.MediaFailed += (s, e) => {
                openTimer.Stop();
                if (!playing) return;
                if (!playingClip) { StreamFailed(); return; }
                StopPlayback();
                ShowMessage(Strings.PreviewFailed(e.ErrorException == null ? "" : e.ErrorException.Message), "!", "#C0392B");
            };
            Window.Closed += delegate {
                StopPlayback();
                try { player.Close(); } catch (InvalidOperationException) { }
                Preview.Cleanup();
            };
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
            try { player.Close(); } catch (InvalidOperationException) { }
            player.Source = null;
            mediaOpen = false;
            clipPath = null; clipFor = null; streamFailed = false;
            sheets.Clear(); thumbImage = null; still.Source = null;
            stillRequest++;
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
            SetVisible(player, false);
            SetVisible(still, true);
            range.Playhead = -1;
            screenTime.Text = TimeText.Format(t);
            int request = ++stillRequest;
            var sb = info == null ? null : info.Storyboard;
            if (sb == null || sb.Sheets.Count == 0) { ShowThumbnail(); return; }
            StoryboardTile tile = sb.TileAt(t);
            string src = sb.Sheets[tile.Sheet].Url;
            BitmapImage sheet;
            if (!sheets.TryGetValue(src, out sheet)) {
                sheet = LoadImage(src, 0);
                if (sheet == null) { ShowThumbnail(); return; }
                sheets[src] = sheet;
            }
            if (sheet.IsDownloading) {
                EventHandler done = null;
                done = delegate {
                    sheet.DownloadCompleted -= done;
                    if (request == stillRequest) ShowTile(sheet, sb, tile);
                };
                sheet.DownloadCompleted += done;
                sheet.DownloadFailed += delegate { if (request == stillRequest) ShowThumbnail(); };
                return;
            }
            ShowTile(sheet, sb, tile);
        }

        private void ShowTile(BitmapImage sheet, Storyboard sb, StoryboardTile tile) {
            try {
                // Sheets can come scaled; work out the tile size from the picture itself.
                int w = sheet.PixelWidth / sb.Columns, h = sheet.PixelHeight / sb.Rows;
                if (w <= 0 || h <= 0) { ShowThumbnail(); return; }
                var rect = new Int32Rect(tile.Column * w, tile.Row * h, w, h);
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

        private void StartPlayback() {
            if (section == null || state == UiState.Saving) return;
            var part = new SectionRange { Start = section.Start, End = section.End };
            if (clipPath != null && clipFor != null && clipFor.Start == part.Start && clipFor.End == part.End) { PlayClip(); return; }
            if (!streamFailed && !string.IsNullOrEmpty(info.PreviewUrl)) {
                Uri uri;
                if (Uri.TryCreate(info.PreviewUrl, UriKind.Absolute, out uri)) { PlayStream(uri, part); return; }
            }
            FetchAndPlay(part);
        }

        private void PlayStream(Uri uri, SectionRange part) {
            playingClip = false;
            playTo = part.End;
            if (player.Source == null || player.Source != uri) { mediaOpen = false; player.Source = uri; }
            if (mediaOpen) { player.Position = TimeSpan.FromSeconds(part.Start); pendingSeek = -1; }
            else { pendingSeek = part.Start; openTimer.Start(); }
            BeginPlaying();
        }

        private void PlayClip() {
            playingClip = true;
            var uri = new Uri(clipPath);
            if (player.Source == null || player.Source != uri) { mediaOpen = false; player.Source = uri; }
            if (mediaOpen) player.Position = TimeSpan.Zero;
            pendingSeek = -1;
            BeginPlaying();
        }

        private void BeginPlaying() {
            playing = true;
            SetVisible(still, false);
            SetVisible(player, true);
            player.Play();
            playTimer.Start();
            ShowPlayButton();
        }

        private void StreamFailed() {
            if (!playing || playingClip) return;
            streamFailed = true;                       // YouTube's direct stream would not play here; use a small download from now on
            var part = new SectionRange { Start = section.Start, End = section.End };
            StopPlayback();
            FetchAndPlay(part);
        }

        private async void FetchAndPlay(SectionRange part) {
            if (clipCts != null) clipCts.Cancel();
            var cts = new CancellationTokenSource(); clipCts = cts;
            preparing = true;
            screenNote.Text = Strings.PreparingPreview;
            SetVisible(screenNote, true);
            ShowPlayButton();
            var forInfo = info;
            string path;
            var fetch = new SectionRange { Start = part.Start, End = Math.Min(part.End, part.Start + ClipMax) };
            try { path = await Task.Run(() => Preview.FetchClip(forInfo, fetch, cts.Token)); }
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
            clipPath = path; clipFor = part;
            if (section == null || section.Start != part.Start || section.End != part.End || state == UiState.Saving) { ShowPlayButton(); return; }
            PlayClip();
        }

        private void OnPlayTick() {
            if (!playing || section == null) return;
            double pos = player.Position.TotalSeconds;
            // A clip starts at the part's start (or a little before, as the saved file will).
            double at = playingClip ? section.Start + pos : pos;
            if (pendingSeek >= 0) return;
            range.Playhead = Math.Min(at, section.End);
            screenTime.Text = TimeText.Format(Math.Min(at, section.End));
            if (!playingClip && pos >= playTo) StopPlayback();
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
                try { player.Pause(); } catch (InvalidOperationException) { }
            }
            if (playIcon != null) ShowPlayButton();
        }
    }
}
