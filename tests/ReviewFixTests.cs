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

        // C1
        public static void ResolveItemName_DifferentUrlSameName_GetsSuffix() {
            string d = TempDir();
            try {
                File.WriteAllText(Path.Combine(d, "cover_01.webp"), "A");
                BackupIndex.Append(d, new IndexEntry { url = "https://s/a/cover.webp", file = "cover_01.webp", kind = "image" });
                Check.Equal("cover_01.webp", Downloader.ResolveItemName(d, "cover_01.webp", "https://s/a/cover.webp"), "same url = already saved");
                Check.Equal("cover_01 (2).webp", Downloader.ResolveItemName(d, "cover_01.webp", "https://s/b/cover.webp"), "other url = new name");
                File.WriteAllText(Path.Combine(d, "cover_01 (2).webp"), "B");
                Check.Equal("cover_01 (3).webp", Downloader.ResolveItemName(d, "cover_01.webp", "https://s/c/cover.webp"), "next free");
                Check.Equal("new_01.jpg", Downloader.ResolveItemName(d, "new_01.jpg", "https://s/x.jpg"), "free name kept");
            } finally { Directory.Delete(d, true); }
        }

        // I3
        public static void BackupIndex_TryAppend_LockedFile_ReturnsFalse() {
            string d = TempDir();
            try {
                BackupIndex.Append(d, new IndexEntry { url = "u0", file = "f0", kind = "image" });
                string p = Path.Combine(d, BackupIndex.FileName);
                File.SetAttributes(p, FileAttributes.Normal);
                using (new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.None))
                    Check.True(!BackupIndex.TryAppend(d, new IndexEntry { url = "u1", file = "f1", kind = "image" }, 2, 10), "locked -> false, no throw");
                Check.True(BackupIndex.TryAppend(d, new IndexEntry { url = "u1", file = "f1", kind = "image" }, 2, 10), "unlocked -> true");
                Check.Equal(2, BackupIndex.Read(d).Count, "entry written after unlock");
            } finally { Directory.Delete(d, true); }
        }

        public static void FolderLock_SecondHolderRefused() {
            string d = TempDir();
            try {
                using (FolderLock.Acquire(d)) {
                    Exception seen = null;
                    var t = new Thread(() => { try { FolderLock.Acquire(d.ToUpperInvariant() + "\\").Dispose(); } catch (Exception ex) { seen = ex; } });
                    t.Start(); t.Join();
                    Check.True(seen is InvalidOperationException && seen.Message.Contains("다른 줍줍 창"), "second holder refused: " + seen);
                }
                Exception after = null;
                var t2 = new Thread(() => { try { FolderLock.Acquire(d).Dispose(); } catch (Exception ex) { after = ex; } });
                t2.Start(); t2.Join();
                Check.True(after == null, "free after dispose: " + after);
            } finally { Directory.Delete(d, true); }
        }

        public static void Done_IndexFailed_AddsNote() {
            var r = new SaveResult { IndexFailed = true };
            r.Files.Add(new SavedFile { Kind = "audio", Codec = "MP3", Bytes = 5 * 1048576 });
            Check.Equal("주웠어! · MP3 · 5MB\n기록 파일(.jupjup-index.json)은 남기지 못했어.", UiText.Done(r, "audio"), "note");
        }

        // I4
        public static void FromYtDlpJson_NoHeights_OffersAuto() {
            string json = "{\"id\":\"clip\",\"title\":\"clip\",\"extractor_key\":\"Generic\",\"formats\":[{\"format_id\":\"mp4\",\"url\":\"https://h/clip.mp4\",\"ext\":\"mp4\"}]}";
            var info = Probe.FromYtDlpJson(json, "https://h/clip.mp4");
            Check.Equal(LinkKind.Video, info.Kind, "kind");
            Check.Equal(1, info.Qualities.Count, "one option");
            Check.Equal("best", info.Qualities[0].Key, "key");
            Check.Equal<string>(null, info.Qualities[0].VideoFormatId, "auto format");
            var r = new SaveRequest { Info = info, Folder = @"C:\x", Mode = "video", Quality = info.Qualities[0], Cookies = new CookieOptions() };
            var a = Downloader.VideoArgs(r, @"C:\f\ffmpeg.exe", null);
            Check.Equal("bv*+ba/b", a[a.IndexOf("-f") + 1], "auto -f");
        }

        // installer hardening
        public static void Installer_ExplorerPath_IsSystemOne() {
            Check.Equal(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), Installer.ExplorerPath, "absolute explorer");
        }
    }
}
