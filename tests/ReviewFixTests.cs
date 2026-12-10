using System;
using System.IO;
using System.Threading;

namespace JupJup.Tests {
    /// <summary>Regression tests for the final-review findings.</summary>
    public static class ReviewFixTests {
        private static string TempDir() {
            string d = Path.Combine(Path.GetTempPath(), "jupjup-fix-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(d); return d;
        }

        public static void FolderLock_SecondHolderRefused() {
            string d = TempDir();
            try {
                using (FolderLock.Acquire(d)) {
                    Exception seen = null;
                    var t = new Thread(() => { try { FolderLock.Acquire(d.ToUpperInvariant() + "\\").Dispose(); } catch (Exception ex) { seen = ex; } });
                    t.Start(); t.Join();
                    Check.True(seen is InvalidOperationException && seen.Message == Strings.FolderBusy, "second holder refused: " + seen);
                }
                Exception after = null;
                var t2 = new Thread(() => { try { FolderLock.Acquire(d).Dispose(); } catch (Exception ex) { after = ex; } });
                t2.Start(); t2.Join();
                Check.True(after == null, "free after dispose: " + after);
            } finally { Directory.Delete(d, true); }
        }

        // I4
        public static void FromYtDlpJson_NoHeights_OffersAuto() {
            string json = "{\"id\":\"clip\",\"title\":\"clip\",\"extractor_key\":\"Generic\",\"formats\":[{\"format_id\":\"mp4\",\"url\":\"https://h/clip.mp4\",\"ext\":\"mp4\"}]}";
            var info = Probe.FromYtDlpJson(json, "https://h/clip.mp4");
            Check.Equal(LinkKind.Video, info.Kind, "kind");
            Check.Equal(1, info.Qualities.Count, "one option");
            Check.Equal("best", info.Qualities[0].Key, "key");
            Check.Equal<string>(null, info.Qualities[0].VideoFormatId, "auto format");
            var r = new SaveRequest { Info = info, Folder = @"C:\x", Mode = "video", Quality = info.Qualities[0] };
            var a = Downloader.VideoArgs(r, @"C:\f\ffmpeg.exe", null);
            Check.Equal("bv*+ba/b", a[a.IndexOf("-f") + 1], "auto -f");
        }
    }
}
