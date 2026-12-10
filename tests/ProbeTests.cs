using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;

namespace JupJup.Tests {
    public static class ProbeTests {
        public static void Probe_PlaylistUrl_UsesNoPlaylist() {
            var args = Probe.YtDlpLookupArgs("https://www.youtube.com/watch?v=A&list=B", @"C:\d\deno.exe");
            Check.True(args.Contains("--no-playlist"), "no-playlist");
            Check.True(args.Contains("-J"), "-J");
            int i = args.IndexOf("--js-runtimes");
            Check.True(i >= 0 && args[i + 1] == @"deno:C:\d\deno.exe", "deno runtime");
            Check.Equal("--", args[args.Count - 2], "separator");
            Check.Equal("https://www.youtube.com/watch?v=A&list=B", args[args.Count - 1], "url last");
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

        public static void LooksBlocked_YouTube() {
            Check.True(Probe.LooksBlocked(new[] { "ERROR: [youtube] X: Sign in to confirm you're not a bot. Use --cookies-from-browser" }), "bot check");
            Check.True(Probe.LooksBlocked(new[] { "ERROR: [youtube] X: Sign in to confirm your age. This video may be inappropriate for some users." }), "age");
            Check.True(Probe.LooksBlocked(new[] { "ERROR: [youtube] X: Private video. Sign in if you've been granted access to this video" }), "private");
            Check.True(Probe.LooksBlocked(new[] { "ERROR: [youtube] X: Join this channel to get access to members-only content like this video" }), "members");
            Check.True(!Probe.LooksBlocked(new[] { "ERROR: [youtube] X: Video unavailable. This video has been removed by the uploader" }), "removed");
            Check.True(!Probe.LooksBlocked(new[] { "ERROR: Unable to download webpage: image page message" }), "no false hit on page/image/message");
        }

        public static void Probe_IsYouTube_Variants() {
            foreach (var u in new[] { "https://www.youtube.com/watch?v=A", "https://m.youtube.com/watch?v=A", "https://music.youtube.com/watch?v=A",
                                      "https://www.youtube.com/shorts/A", "https://youtu.be/A", "https://www.youtube-nocookie.com/embed/A" })
                Check.True(Probe.IsYouTube(u), u);
            foreach (var u in new[] { "https://www.instagram.com/p/X/", "https://notyoutube.com/watch?v=A", "https://youtube.com.evil.example/x" })
                Check.True(!Probe.IsYouTube(u), u);
        }

        public static void Probe_NonYoutube_Rejected() {
            var info = Probe.Lookup("https://www.instagram.com/p/X/", CancellationToken.None);
            Check.Equal(LinkKind.Error, info.Kind, "kind");
            Check.Equal(Strings.YouTubeOnly, info.Error, "message");
        }

        public static void Probe_Online_YoutubeMv() {
            Check.RequireOnline();
            var info = Probe.Lookup("https://www.youtube.com/watch?v=aqz-KE-bpKQ", CancellationToken.None); // Big Buck Bunny (Blender Foundation, CC BY)
            Check.Equal(LinkKind.Video, info.Kind, "kind: " + info.Error);
            var best = info.Qualities[0];
            Check.True(best.VideoFormatId != "137", "best is not v1.4's 1080 H.264 DASH pick (137): " + best.VideoFormatId + " " + best.Detail);
        }
    }
}
