using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;

namespace JupJup.Tests {
    public static class ProbeTests {
        public static void IsDirectImage_Cases() {
            Check.True(Probe.IsDirectImage("https://x.com/a.JPG?w=2"), "jpg with query");
            Check.True(Probe.IsDirectImage("https://x.com/p/b.webp"), "webp");
            Check.True(!Probe.IsDirectImage("https://x.com/a"), "no ext");
            Check.True(!Probe.IsDirectImage("https://x.com/a.jpg.html"), "html");
        }

        public static void Probe_PlaylistUrl_UsesNoPlaylist() {
            var args = Probe.YtDlpLookupArgs("https://www.youtube.com/watch?v=A&list=B", new CookieOptions(), @"C:\d\deno.exe");
            Check.True(args.Contains("--no-playlist"), "no-playlist");
            Check.True(args.Contains("-J"), "-J");
            int i = args.IndexOf("--js-runtimes");
            Check.True(i >= 0 && args[i + 1] == @"deno:C:\d\deno.exe", "deno runtime");
            Check.Equal("--", args[args.Count - 2], "separator");
            Check.Equal("https://www.youtube.com/watch?v=A&list=B", args[args.Count - 1], "url last");
        }

        public static void YtDlpLookupArgs_NonYoutube_NoDeno() {
            var args = Probe.YtDlpLookupArgs("https://www.instagram.com/p/X/", new CookieOptions(), @"C:\d\deno.exe");
            Check.True(!args.Contains("--js-runtimes"), "no deno");
        }

        public static void FromYtDlpJson_Mv() {
            string json = File.ReadAllText(Path.Combine("tests", "fixtures", "mv.json"));
            var info = Probe.FromYtDlpJson(json, "https://youtu.be/SAMPLE00001");
            Check.Equal(LinkKind.Video, info.Kind, "kind");
            Check.Equal("SAMPLE00001", info.Id, "id");
            Check.Equal((string)FormatsTests.Fixture("mv.json")["title"], info.Title, "title");
            Check.Equal("best", info.Qualities[0].Key, "best first");
            Check.True(info.AudioFormatId != null, "audio id");
            Check.True(!string.IsNullOrEmpty(info.ThumbnailUrl), "thumb");
        }

        public static void FromGalleryDlJson_Mixed() {
            string json = File.ReadAllText(Path.Combine("tests", "fixtures", "gallery_images.json"));
            var info = Probe.FromGalleryDlJson(json, "https://www.instagram.com/p/SAMPLEPOST1/");
            Check.Equal(LinkKind.Mixed, info.Kind, "kind");
            Check.Equal(4, info.Items.Count, "items");
            Check.True(info.Items.Select(i => i.Index).SequenceEqual(new[] { 1, 2, 3, 4 }), "indices");
            Check.True(info.Items.All(i => i.Selected), "all selected");
            Check.Equal("video", info.Items[2].Kind, "item 3 is video");
            Check.Equal("SAMPLEPOST1", info.Id, "post id");
            Check.Equal("instagram", info.Site, "site");
            Check.Equal("https://scontent.example.com/v/v3thumb.jpg", info.Items[2].ThumbnailUrl, "video thumb");
        }

        public static void FromGalleryDlJson_ImagesOnly() {
            string json = "[[2,{\"category\":\"x\",\"id\":\"77\"}],[3,\"https://e.com/1.png\",{\"num\":1,\"extension\":\"png\",\"id\":\"77\"}]]";
            var info = Probe.FromGalleryDlJson(json, "https://e.com/post/77");
            Check.Equal(LinkKind.Images, info.Kind, "kind");
            Check.Equal("77", info.Id, "id");
        }

        public static void CookieArgs_FileAndFirefox() {
            var none = new CookieOptions();
            Check.Equal(0, none.YtDlpArgs().Count, "none");
            var file = new CookieOptions { CookiesFile = @"C:\c\cookies.txt", FromFirefox = true };
            Check.True(file.YtDlpArgs().SequenceEqual(new[] { "--cookies", @"C:\c\cookies.txt" }), "file wins (yt-dlp)");
            Check.True(file.GalleryDlArgs().SequenceEqual(new[] { "--cookies", @"C:\c\cookies.txt" }), "file wins (gallery-dl)");
            var ff = new CookieOptions { FromFirefox = true };
            Check.True(ff.YtDlpArgs().SequenceEqual(new[] { "--cookies-from-browser", "firefox" }), "firefox");
        }

        public static void LooksLikeLoginRequired_Instagram() {
            Check.True(Probe.LooksLikeLoginRequired(new[] { "ERROR: [Instagram] X: Requested content is not available, rate-limit reached or login required" }), "instagram");
            Check.True(!Probe.LooksLikeLoginRequired(new[] { "ERROR: Unsupported URL: https://example.com" }), "unsupported");
        }

        public static void Lookup_DirectImage_NoProcess() {
            var info = Probe.Lookup("https://example.com/pics/cat.PNG?x=1", new CookieOptions(), CancellationToken.None);
            Check.Equal(LinkKind.Images, info.Kind, "kind");
            Check.Equal(1, info.Items.Count, "one item");
            Check.Equal("png", info.Items[0].Extension, "ext");
            Check.Equal("cat", info.Id, "id from file name");
        }

        public static void Probe_Online_YoutubeMv() {
            Check.RequireOnline();
            var info = Probe.Lookup("https://www.youtube.com/watch?v=aqz-KE-bpKQ", new CookieOptions(), CancellationToken.None); // Big Buck Bunny (Blender Foundation, CC BY)
            Check.Equal(LinkKind.Video, info.Kind, "kind: " + info.Error);
            var best = info.Qualities[0];
            Check.True(best.VideoFormatId != "137", "best is not v1.4's 1080 H.264 DASH pick (137): " + best.VideoFormatId + " " + best.Detail);
        }
    }
}
