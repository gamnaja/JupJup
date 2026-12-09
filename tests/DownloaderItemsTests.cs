using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading;

namespace JupJup.Tests {
    public static class DownloaderItemsTests {
        private static SavedFile F(string kind) { return new SavedFile { Kind = kind }; }

        public static void ItemsSummary_Mixed() {
            var r = new SaveResult();
            r.Files.Add(F("video")); r.Files.Add(F("image")); r.Files.Add(F("image")); r.Files.Add(F("image"));
            Check.Equal("4개 · 영상 1 · 이미지 3", Downloader.ItemsSummary(r), "mixed");
            var imgs = new SaveResult(); imgs.Files.Add(F("image")); imgs.Files.Add(F("image")); imgs.Files.Add(F("image"));
            Check.Equal("이미지 3장", Downloader.ItemsSummary(imgs), "images only");
        }

        public static void GalleryArgs_RangeFromSelected() {
            var info = Probe.FromGalleryDlJson(File.ReadAllText(Path.Combine("tests", "fixtures", "gallery_images.json")), "https://www.instagram.com/p/SAMPLEPOST1/");
            info.Items[1].Selected = false;
            var r = new SaveRequest { Info = info, Folder = @"C:\x", Mode = "items", Cookies = new CookieOptions { CookiesFile = @"C:\c.txt" } };
            var a = Downloader.GalleryArgs(r, @"C:\x\.JupJup-partial");
            Check.Equal("1,3,4", a[a.IndexOf("--range") + 1], "range");
            Check.Equal(@"C:\x\.JupJup-partial", a[a.IndexOf("-D") + 1], "dest dir");
            Check.Equal("{num:>02}.{extension}", a[a.IndexOf("-f") + 1], "file pattern");
            Check.True(a.Contains("--cookies"), "cookies");
            Check.Equal("https://www.instagram.com/p/SAMPLEPOST1/", a[a.Count - 1], "url last");
        }

        public static void Save_Online_DirectImage() {
            Check.RequireOnline();
            string html;
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            using (var wc = new WebClient()) { wc.Encoding = System.Text.Encoding.UTF8; wc.Headers[HttpRequestHeader.UserAgent] = "JupJup-tests"; html = wc.DownloadString("https://www.wikipedia.org/"); }
            var m = Regex.Match(html, "<img[^>]+src=\"([^\"]+\\.(?:jpg|jpeg|png|webp))\"", RegexOptions.IgnoreCase);
            Check.True(m.Success, "found an img");
            string url = new Uri(new Uri("https://www.wikipedia.org/"), m.Groups[1].Value).ToString();
            string d = Path.Combine(Path.GetTempPath(), "jupjup-img-" + Guid.NewGuid().ToString("N").Substring(0, 6));
            try {
                var info = Probe.Lookup(url, new CookieOptions(), CancellationToken.None);
                var res = Downloader.Save(new SaveRequest { Info = info, Folder = d, Mode = "items", Cookies = new CookieOptions() }, p => { }, CancellationToken.None);
                Check.Equal(1, res.Files.Count, "one file");
                Check.True(res.Files[0].Bytes > 0, "non-empty");
                Check.Equal("image", BackupIndex.Read(d)[0].kind, "index kind");
                Console.WriteLine("     image: " + Path.GetFileName(res.Files[0].Path) + " " + res.Files[0].Bytes + " bytes");
            } finally { if (Directory.Exists(d)) Directory.Delete(d, true); }
        }
    }
}
