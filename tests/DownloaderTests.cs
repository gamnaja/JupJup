using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;

namespace JupJup.Tests {
    public static class DownloaderTests {
        internal static SaveRequest Request(string mode, string folder) {
            var info = new LinkInfo { Kind = LinkKind.Video, Url = "https://www.youtube.com/watch?v=SAMPLE00001", Id = "SAMPLE00001", Title = "t", AudioFormatId = "251" };
            info.Qualities.Add(new QualityOption { Key = "1080", VideoFormatId = "137", ShortEdge = 1080, Codec = "H.264" });
            return new SaveRequest { Info = info, Folder = folder, Mode = mode, Quality = info.Qualities[0], AudioFormat = "mp3", Cookies = new CookieOptions() };
        }

        public static void ParseProgress_Saving() {
            var p = Downloader.ParseProgress("SAVING  22.3%| 26.93MiB/s|   01:39");
            Check.Equal(22.3, p.Percent, "percent");
            Check.Equal("26.93MiB/s", p.Speed, "speed");
            Check.Equal("01:39", p.Eta, "eta");
            Check.Equal("download", p.Phase, "phase");
            p = Downloader.ParseProgress("SAVING N/A%| Unknown B/s| Unknown");
            Check.Equal(-1.0, p.Percent, "unknown percent");
            Check.Equal<string>(null, p.Speed, "unknown speed");
            Check.Equal<string>(null, p.Eta, "unknown eta");
            Check.Equal("process", Downloader.ParseProgress("PROCESSING").Phase, "processing");
            Check.Equal<Progress>(null, Downloader.ParseProgress("[download] Destination: x"), "other lines");
        }

        public static void VideoArgs_ContainsNoPlaylist() {
            var a = Downloader.VideoArgs(Request("video", @"C:\x"), @"C:\f\ffmpeg.exe", @"C:\d\deno.exe");
            Check.True(a.Contains("--no-playlist"), "no-playlist");
            Check.True(a.Contains("--continue"), "resume");
            Check.Equal("https://www.youtube.com/watch?v=SAMPLE00001", a[a.Count - 1], "url last");
            Check.Equal("--", a[a.Count - 2], "separator");
        }

        public static void VideoArgs_UsesChosenFormatIds() {
            var a = Downloader.VideoArgs(Request("video", @"C:\x"), @"C:\f\ffmpeg.exe", @"C:\d\deno.exe");
            Check.Equal("137+251/137", a[a.IndexOf("-f") + 1], "-f");
            Check.Equal("mp4/mkv", a[a.IndexOf("--merge-output-format") + 1], "container");
            Check.True(!a.Contains("-S") && !a.Contains("--remux-video"), "no forced sort/remux");
            Check.Equal("deno:C:\\d\\deno.exe", a[a.IndexOf("--js-runtimes") + 1], "deno");
            Check.Equal(@"C:\f\ffmpeg.exe", a[a.IndexOf("--ffmpeg-location") + 1], "ffmpeg");
        }

        public static void VideoArgs_NoAudioSource_VideoOnly() {
            var r = Request("video", @"C:\x"); r.Info.AudioFormatId = null;
            var a = Downloader.VideoArgs(r, @"C:\f\ffmpeg.exe", null);
            Check.Equal("137", a[a.IndexOf("-f") + 1], "-f video only");
        }

        public static void AudioArgs_Mp3Wav_Original() {
            var r = Request("audio", @"C:\x");
            var a = Downloader.AudioArgs(r, @"C:\f\ffmpeg.exe", null);
            Check.Equal("251/ba", a[a.IndexOf("-f") + 1], "-f audio");
            Check.True(a.Contains("-x"), "extract");
            Check.Equal("mp3", a[a.IndexOf("--audio-format") + 1], "mp3");
            Check.Equal("0", a[a.IndexOf("--audio-quality") + 1], "best vbr");
            r.AudioFormat = "wav";
            a = Downloader.AudioArgs(r, @"C:\f\ffmpeg.exe", null);
            Check.Equal("wav", a[a.IndexOf("--audio-format") + 1], "wav");
            r.AudioFormat = "original";
            a = Downloader.AudioArgs(r, @"C:\f\ffmpeg.exe", null);
            Check.True(!a.Contains("--audio-format"), "original keeps codec");
        }

        public static void VideoArgs_CookiesAppended() {
            var r = Request("video", @"C:\x"); r.Cookies = new CookieOptions { CookiesFile = @"C:\c.txt" };
            var a = Downloader.VideoArgs(r, @"C:\f\ffmpeg.exe", null);
            int i = a.IndexOf("--cookies");
            Check.True(i >= 0 && a[i + 1] == @"C:\c.txt", "cookies");
            Check.True(i < a.IndexOf("--"), "before separator");
        }

        public static void Save_MissingDrive_ThrowsFriendly() {
            char letter = "QRSTUVWXYZ".First(c => !Directory.Exists(c + @":\"));
            var r = Request("video", letter + @":\none");
            try { Downloader.Save(r, p => { }, CancellationToken.None); throw new CheckFailed("did not throw"); }
            catch (InvalidOperationException ex) { Check.True(ex.Message.StartsWith("저장 폴더를 열 수 없어", StringComparison.Ordinal), ex.Message); }
        }

        public static void AudioLabel_Cases() {
            Check.Equal("MP3", Downloader.AudioLabel("mp3"), "mp3");
            Check.Equal("WAV", Downloader.AudioLabel("pcm_s16le"), "wav");
            Check.Equal("Opus", Downloader.AudioLabel("opus"), "opus");
            Check.Equal("AAC", Downloader.AudioLabel("aac"), "aac");
        }

        // ---------- online ----------
        private static string OnlineDir(string tag) {
            string d = Path.Combine(Path.GetTempPath(), "jupjup-online-" + tag + "-" + Guid.NewGuid().ToString("N").Substring(0, 6));
            Directory.CreateDirectory(d); return d;
        }
        private static LinkInfo Mv() {
            return Probe.Lookup("https://www.youtube.com/watch?v=aqz-KE-bpKQ", new CookieOptions(), CancellationToken.None); // Big Buck Bunny (Blender Foundation, CC BY)
        }

        public static void Save_Online_BestBeatsV14() {
            Check.RequireOnline();
            var info = Mv(); string d = OnlineDir("best");
            try {
                var r = new SaveRequest { Info = info, Folder = d, Mode = "video", Quality = info.Qualities[0], Cookies = new CookieOptions() };
                var res = Downloader.Save(r, p => { }, CancellationToken.None);
                Check.Equal(1, res.Files.Count, "one file");
                var f = res.Files[0];
                Console.WriteLine("     best: fmt " + info.Qualities[0].VideoFormatId + " -> " + Path.GetFileName(f.Path) + " " + f.Bytes / 1048576 + "MB");
                Check.True(info.Qualities[0].VideoFormatId != "137", "not v1.4's pick");
                Check.Equal(info.Qualities[0].Codec, f.Codec, "codec matches option");
                Check.Equal(1, BackupIndex.Read(d).Count, "indexed");
            } finally { Directory.Delete(d, true); }
        }

        public static void Save_Online_CompatIsH264() {
            Check.RequireOnline();
            var info = Mv(); string d = OnlineDir("compat");
            try {
                var q = info.Qualities.First(o => o.Key == "compat");
                var res = Downloader.Save(new SaveRequest { Info = info, Folder = d, Mode = "video", Quality = q, Cookies = new CookieOptions() }, p => { }, CancellationToken.None);
                Check.Equal("H.264", res.Files[0].Codec, "compat codec");
            } finally { Directory.Delete(d, true); }
        }

        public static void Save_Online_AudioThreeFormats() {
            Check.RequireOnline();
            var info = Mv(); string d = OnlineDir("audio");
            try {
                var expect = new Dictionary<string, string[]> { { "mp3", new[] { "MP3" } }, { "wav", new[] { "WAV" } }, { "original", new[] { "Opus", "AAC" } } };
                foreach (var kv in expect) {
                    var res = Downloader.Save(new SaveRequest { Info = info, Folder = d, Mode = "audio", AudioFormat = kv.Key, Quality = info.Qualities[0], Cookies = new CookieOptions() }, p => { }, CancellationToken.None);
                    Console.WriteLine("     " + kv.Key + ": " + Path.GetFileName(res.Files[0].Path));
                    Check.True(kv.Value.Contains(res.Files[0].Codec), kv.Key + " codec " + res.Files[0].Codec);
                }
            } finally { Directory.Delete(d, true); }
        }

        public static void Save_Online_CancelThenResume() {
            Check.RequireOnline();
            var info = Mv(); string d = OnlineDir("cancel");
            var started = DateTime.Now;
            try {
                var q = info.Qualities.First(o => o.Key == "720" || o.Key == "720-60");
                var r = new SaveRequest { Info = info, Folder = d, Mode = "video", Quality = q, Cookies = new CookieOptions() };
                var cts = new CancellationTokenSource();
                Check.Throws<OperationCanceledException>(() => Downloader.Save(r, p => { if (p.Percent > 5) cts.Cancel(); }, cts.Token), "cancelled");
                Thread.Sleep(500);
                var left = new[] { "yt-dlp", "ffmpeg", "deno" }.SelectMany(Process.GetProcessesByName)
                    .Where(p => { try { return p.StartTime > started; } catch (Exception) { return false; } }).ToList();
                Check.Equal(0, left.Count, "children left: " + string.Join(",", left.Select(p => p.ProcessName)));
                Check.True(Directory.GetFiles(Path.Combine(d, Downloader.WorkDirName)).Length > 0, "partial kept");
                var res = Downloader.Save(r, p => { }, CancellationToken.None);
                Check.Equal(720, Math.Min(res.Files[0].Width, res.Files[0].Height), "resumed 720p");
            } finally { Directory.Delete(d, true); }
        }
    }
}
