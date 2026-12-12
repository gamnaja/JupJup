using System.Linq;

namespace JupJup.Tests {
    public static class SectionDownloadTests {
        private static SaveRequest WithSection(string mode, double start, double end) {
            var r = DownloaderTests.Request(mode, @"C:\x");
            r.Info.DurationSec = 300;
            r.Section = new SectionRange { Start = start, End = end };
            return r;
        }

        private static string After(System.Collections.Generic.List<string> a, string flag) {
            int i = a.IndexOf(flag);
            return i < 0 ? null : a[i + 1];
        }

        public static void VideoArgs_Section_DownloadsOnlyThePart() {
            var a = Downloader.VideoArgs(WithSection("video", 65, 150), @"C:\f\ffmpeg.exe", null);
            Check.Equal("*65-150", After(a, "--download-sections"), "section");
            Check.True(!a.Contains("--force-keyframes-at-cuts"), "no re-encode");
            Check.Equal("%(title).95B [%(id)s] [1m05s-2m30s].%(ext)s", After(a, "-o"), "template");
            Check.Equal("--", a[a.Count - 2], "separator still last but one");
        }

        public static void AudioArgs_Section_DownloadsOnlyThePart() {
            var a = Downloader.AudioArgs(WithSection("audio", 65, 150), @"C:\f\ffmpeg.exe", null);
            Check.Equal("*65-150", After(a, "--download-sections"), "section");
            Check.Equal("%(title).95B [%(id)s] [1m05s-2m30s].%(ext)s", After(a, "-o"), "template");
        }

        public static void Args_WholeSection_SameAsFullSave() {
            var plain = DownloaderTests.Request("video", @"C:\x"); plain.Info.DurationSec = 300;
            var whole = WithSection("video", 0, 300);
            Check.Equal(string.Join("|", Downloader.VideoArgs(plain, "ff", null)), string.Join("|", Downloader.VideoArgs(whole, "ff", null)), "video");
            Check.True(Downloader.EffectiveSection(whole) == null, "no effective section");
            Check.True(Downloader.EffectiveSection(WithSection("video", 1, 300)) != null, "cut start counts");
        }

        public static void Naming_WithTag() {
            Check.Equal("t [id] [1m05s-2m30s] [1920x1080 AV1].mp4", Naming.VideoName("t", "id", 1920, 1080, "AV1", "mp4", "1m05s-2m30s"), "video");
            Check.Equal("t [id] [1m05s-2m30s] [MP3].mp3", Naming.AudioName("t", "id", "MP3", "mp3", "1m05s-2m30s"), "audio");
            Check.Equal(Naming.VideoName("t", "id", 1, 2, "AV1", "mp4"), Naming.VideoName("t", "id", 1, 2, "AV1", "mp4", null), "no tag");
        }

        public static void PreviewArgs_LowQualityH264Clip() {
            var r = WithSection("video", 65, 150);
            var a = Downloader.PreviewArgs(r.Info, r.Section, @"C:\f\ffmpeg.exe", @"C:\d\deno.exe");
            Check.Equal("b[vcodec^=avc1][acodec^=mp4a][height<=360]/bv*[vcodec^=avc1][height<=360]+ba[acodec^=mp4a]"
                + "/b[vcodec^=avc1][acodec^=mp4a][height<=480]/bv*[vcodec^=avc1][height<=480]+ba[acodec^=mp4a]/w", After(a, "-f"), "-f: 360p first");
            Check.Equal("mp4", After(a, "--merge-output-format"), "mp4");
            Check.Equal("*65-150", After(a, "--download-sections"), "section");
            Check.Equal("preview.%(ext)s", After(a, "-o"), "template");
            Check.Equal("deno:C:\\d\\deno.exe", After(a, "--js-runtimes"), "deno");
            Check.True(a.Contains("--no-playlist") && a.Contains("--ignore-config"), "safe defaults");
            Check.Equal(r.Info.Url, a.Last(), "url last");
        }
    }
}
