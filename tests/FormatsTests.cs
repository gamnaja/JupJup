using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace JupJup.Tests {
    public static class FormatsTests {
        internal static Dictionary<string, object> Fixture(string name) {
            return Json.Parse(File.ReadAllText(Path.Combine("tests", "fixtures", name)));
        }
        private static Dictionary<string, object> F(string id, string vcodec, int w, int h, double fps, double tbr, string range = "SDR") {
            return new Dictionary<string, object> {
                { "format_id", id }, { "vcodec", vcodec }, { "acodec", "none" }, { "width", w }, { "height", h },
                { "fps", fps }, { "tbr", tbr }, { "dynamic_range", range }, { "has_drm", false }, { "ext", "mp4" } };
        }
        private static ArrayList List(params object[] items) { return new ArrayList(items); }

        public static void BuildOptions_FirstIsBestSdrHighest() {
            var formats = Json.Arr(Fixture("mv.json"), "formats");
            var options = Formats.BuildOptions(formats);
            var best = options[0];
            Check.Equal("best", best.Key, "first key");
            Check.Equal("최고 화질", best.Label, "best label");
            Check.Equal(1080, best.ShortEdge, "max SDR edge of the MV");
            Check.True(!best.IsHdr, "best is SDR");
            Check.True(best.Detail.StartsWith("1080p · ", StringComparison.Ordinal), "detail " + best.Detail);
        }

        private static Dictionary<string, object> Hls(Dictionary<string, object> f) { f["protocol"] = "m3u8_native"; return f; }

        public static void BuildOptions_ModernCodecFirst_DashBeforeHls() {
            var options = Formats.BuildOptions(List(F("avc", "avc1.640028", 1920, 1080, 24, 6000), F("vp9", "vp9", 1920, 1080, 24, 2500)));
            Check.Equal("vp9", options.First(o => o.Key == "1080").VideoFormatId, "VP9 over higher-bitrate H.264");
            options = Formats.BuildOptions(List(F("vp9", "vp9", 1920, 1080, 24, 1800), F("av1", "av01.0.08M.08", 1920, 1080, 24, 1400)));
            Check.Equal("av1", options.First(o => o.Key == "1080").VideoFormatId, "AV1 first");
            options = Formats.BuildOptions(List(Hls(F("614", "vp09.00.40.08", 1920, 1080, 24, 2730)), F("248", "vp9", 1920, 1080, 24, 1665)));
            Check.Equal("248", options.First(o => o.Key == "1080").VideoFormatId, "HLS peak tbr is not compared with DASH average");
            options = Formats.BuildOptions(List(Hls(F("614", "vp09.00.40.08", 1920, 1080, 24, 2730))));
            Check.Equal("614", options.First(o => o.Key == "1080").VideoFormatId, "HLS used when it is all there is");
            options = Formats.BuildOptions(List(F("v1", "vp9", 1920, 1080, 24, 1500), F("v2", "vp9", 1920, 1080, 24, 2500)));
            Check.Equal("v2", options.First(o => o.Key == "1080").VideoFormatId, "same codec: higher bitrate");
        }

        public static void BuildOptions_Mv_BestIsAv1() {
            var options = Formats.BuildOptions(Json.Arr(Fixture("mv.json"), "formats"));
            Check.Equal("399", options[0].VideoFormatId, "best = AV1 399, not H.264 270/137");
            Check.Equal("AV1", options[0].Codec, "codec");
        }

        public static void BestAudioId_Mv_PrefersOpusOnNearTie() {
            Check.Equal("251", Formats.BestAudioId(Json.Arr(Fixture("mv.json"), "formats")), "Opus 129.05 over AAC 129.51");
        }

        public static void BestAudioId_SkipsDrcAndDubs() {
            var orig = new Dictionary<string, object> { { "format_id", "251" }, { "vcodec", "none" }, { "acodec", "opus" }, { "abr", 128.0 }, { "language_preference", 10 } };
            var drc = new Dictionary<string, object> { { "format_id", "251-drc" }, { "vcodec", "none" }, { "acodec", "opus" }, { "abr", 140.0 }, { "language_preference", 10 } };
            var dub = new Dictionary<string, object> { { "format_id", "251-1" }, { "vcodec", "none" }, { "acodec", "opus" }, { "abr", 160.0 }, { "language_preference", -1 } };
            Check.Equal("251", Formats.BestAudioId(List(dub, drc, orig)), "original track, no DRC");
        }

        public static void BuildOptions_SixtyFpsSeparate() {
            var options = Formats.BuildOptions(List(F("a", "vp9", 1920, 1080, 30, 2000), F("b", "vp9", 1920, 1080, 60, 3000)));
            var o60 = options.First(o => o.Key == "1080-60");
            var o30 = options.First(o => o.Key == "1080");
            Check.Equal("1080p 60", o60.Label, "60 label");
            Check.Equal("1080p", o30.Label, "30 label");
            Check.True(options.IndexOf(o60) < options.IndexOf(o30), "60fps listed first");
        }

        public static void BuildOptions_HdrSeparateNotBest() {
            var options = Formats.BuildOptions(List(F("hdr", "vp09.02.51.10", 3840, 2160, 24, 20000, "HDR10"), F("sdr", "vp9", 2560, 1440, 24, 9000)));
            Check.Equal("sdr", options[0].VideoFormatId, "best is SDR 1440");
            var hdr = options.First(o => o.Key == "2160-hdr");
            Check.Equal("2160p HDR", hdr.Label, "hdr label");
            Check.True(hdr.IsHdr, "flag");
            Check.True(options.IndexOf(hdr) > options.IndexOf(options.First(o => o.Key == "1440")), "HDR after SDR");
        }

        public static void BuildOptions_CompatIsHighestH264AndLast() {
            var options = Formats.BuildOptions(Json.Arr(Fixture("mv.json"), "formats"));
            var last = options[options.Count - 1];
            Check.Equal("compat", last.Key, "key");
            Check.Equal("호환용 1080p", last.Label, "label");
            Check.Equal("H.264", last.Detail, "detail");
            Check.True(last.VideoFormatId == "270" || last.VideoFormatId == "137", "1080 avc1 id, got " + last.VideoFormatId);
        }

        public static void BuildOptions_SkipsDrmMhtmlAudioOnly() {
            var drm = F("drm", "vp9", 1920, 1080, 24, 9999); drm["has_drm"] = true;
            var mh = F("sb0", "none", 160, 90, 1, 0); mh["ext"] = "mhtml";
            var audio = F("251", "none", 0, 0, 0, 130);
            var ok = F("ok", "vp9", 1280, 720, 24, 1000);
            var options = Formats.BuildOptions(List(drm, mh, audio, ok));
            Check.True(options.All(o => o.VideoFormatId == "ok"), "only ok: " + string.Join(",", options.Select(o => o.VideoFormatId)));
        }

        public static void BuildOptions_Vertical_UsesShortEdge() {
            var options = Formats.BuildOptions(Json.Arr(Fixture("vertical.json"), "formats"));
            Check.True(options.Any(o => o.Key == "1080" && o.Label == "1080p"), "1080 option");
            Check.True(options.All(o => o.ShortEdge != 1920), "no 1920 edge");
        }

        public static void Pick_RememberedMissing_FallsToNextLower() {
            var options = Formats.BuildOptions(List(F("a", "vp9", 3840, 2160, 24, 9000), F("b", "vp9", 2560, 1440, 24, 6000), F("c", "vp9", 1280, 720, 24, 1500)));
            bool fell;
            var picked = Formats.Pick(options, "1080", out fell);
            Check.Equal("720", picked.Key, "fallback");
            Check.True(fell, "fell back");
            picked = Formats.Pick(options, "best", out fell);
            Check.Equal("best", picked.Key, "best");
            Check.True(!fell, "no fallback");
            picked = Formats.Pick(options, "1440", out fell);
            Check.Equal("1440", picked.Key, "exact");
        }

        public static void BestAudioId_PrefersHighestAbr() {
            var a1 = new Dictionary<string, object> { { "format_id", "140" }, { "vcodec", "none" }, { "acodec", "mp4a.40.2" }, { "abr", 129.5 } };
            var a2 = new Dictionary<string, object> { { "format_id", "251" }, { "vcodec", "none" }, { "acodec", "opus" }, { "abr", 135.0 } };
            var v = F("137", "avc1", 1920, 1080, 24, 3000);
            Check.Equal("251", Formats.BestAudioId(List(a1, v, a2)), "best audio");
            Check.Equal<string>(null, Formats.BestAudioId(List(v)), "no audio");
        }

        public static void CodecLabel_Cases() {
            Check.Equal("AV1", Formats.CodecLabel("av01.0.08M.08"), "av1");
            Check.Equal("VP9", Formats.CodecLabel("vp09.00.40.08"), "vp09");
            Check.Equal("VP9", Formats.CodecLabel("vp9"), "vp9");
            Check.Equal("H.264", Formats.CodecLabel("avc1.640028"), "avc1");
            Check.Equal("H.264", Formats.CodecLabel("h264"), "ffprobe h264");
            Check.Equal("AV1", Formats.CodecLabel("av1"), "ffprobe av1");
            Check.Equal("HEVC", Formats.CodecLabel("hev1.1.6"), "hevc");
        }
    }
}
