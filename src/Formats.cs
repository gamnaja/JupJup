using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace JupJup {
    /// <summary>Turns yt-dlp's format list into the quality dropdown.</summary>
    internal static class Formats {
        public static string CodecLabel(string vcodec) {
            if (string.IsNullOrEmpty(vcodec)) return "";
            string c = vcodec.ToLowerInvariant();
            if (c.StartsWith("av01") || c == "av1") return "AV1";
            if (c.StartsWith("vp09") || c.StartsWith("vp9")) return "VP9";
            if (c.StartsWith("avc1") || c.StartsWith("avc3") || c == "h264") return "H.264";
            if (c.StartsWith("hev1") || c.StartsWith("hvc1") || c == "hevc" || c == "h265") return "HEVC";
            return c.Split('.')[0].ToUpperInvariant();
        }

        private static int CodecRank(string label) {
            switch (label) { case "AV1": return 3; case "VP9": return 2; case "H.264": return 1; default: return 0; }
        }

        private sealed class Candidate {
            public string Id; public string Codec; public int Edge; public int Fps; public bool Hdr; public bool Hls; public double Tbr;
        }

        private static List<Candidate> Candidates(ArrayList formats) {
            var list = new List<Candidate>();
            foreach (var o in formats) {
                var f = o as IDictionary<string, object>;
                if (f == null || Json.Bool(f, "has_drm")) continue;
                string vcodec = Json.Str(f, "vcodec");
                if (vcodec == null || vcodec == "none" || Json.Str(f, "ext") == "mhtml") continue;
                int w = (int)Json.Num(f, "width", 0), h = (int)Json.Num(f, "height", 0);
                if (h <= 0) continue;
                int edge = w > 0 ? Math.Min(w, h) : h;
                string range = Json.Str(f, "dynamic_range");
                string codec = CodecLabel(vcodec);
                list.Add(new Candidate {
                    Id = Json.Str(f, "format_id"), Codec = codec, Edge = edge,
                    Fps = (int)Math.Round(Json.Num(f, "fps", 0)),
                    Hdr = !string.IsNullOrEmpty(range) && !string.Equals(range, "SDR", StringComparison.OrdinalIgnoreCase),
                    Hls = (Json.Str(f, "protocol") ?? "").StartsWith("m3u8", StringComparison.OrdinalIgnoreCase),
                    Tbr = Json.Num(f, "tbr", 0)
                });
            }
            return list;
        }

        // Spec 4.3: AV1 > VP9 > H.264 at the same size. HLS tbr is a nominal peak and DASH tbr an average, so HLS
        // is only used when the group has no DASH format. Within one codec the higher bitrate wins.
        private static Candidate Winner(IEnumerable<Candidate> group) {
            var list = group.ToList();
            if (list.Any(c => !c.Hls)) list = list.Where(c => !c.Hls).ToList();
            return list.OrderByDescending(c => CodecRank(c.Codec)).ThenByDescending(c => c.Tbr).First();
        }

        private static QualityOption Option(Candidate c, bool sixty) {
            string key = c.Edge + (c.Hdr ? "-hdr" : sixty ? "-60" : "");
            string label = c.Edge + "p" + (c.Hdr ? " HDR" : sixty ? " 60" : "");
            return new QualityOption { Key = key, Label = label, Detail = c.Codec, VideoFormatId = c.Id, ShortEdge = c.Edge,
                Fps = c.Fps, IsHdr = c.Hdr, Codec = c.Codec };
        }

        public static List<QualityOption> BuildOptions(ArrayList formats) {
            var all = Candidates(formats);
            var result = new List<QualityOption>();
            if (all.Count == 0) return result;
            var sdr = all.Where(c => !c.Hdr).GroupBy(c => new { c.Edge, Sixty = c.Fps > 30 })
                .Select(g => Option(Winner(g), g.Key.Sixty))
                .OrderByDescending(o => o.ShortEdge).ThenByDescending(o => o.Fps).ToList();
            var hdr = all.Where(c => c.Hdr).GroupBy(c => c.Edge)
                .Select(g => Option(Winner(g), false))
                .OrderByDescending(o => o.ShortEdge).ToList();
            var top = sdr.Count > 0 ? sdr[0] : hdr[0];
            result.Add(new QualityOption { Key = "best", Label = Strings.BestQuality, Detail = top.ShortEdge + "p · " + top.Codec,
                VideoFormatId = top.VideoFormatId, ShortEdge = top.ShortEdge, Fps = top.Fps, IsHdr = top.IsHdr, Codec = top.Codec });
            result.AddRange(sdr);
            result.AddRange(hdr);
            var h264 = all.Where(c => !c.Hdr && c.Codec == "H.264").ToList();
            if (h264.Count > 0) {
                int edge = h264.Max(c => c.Edge);
                var w = Winner(h264.Where(c => c.Edge == edge).OrderByDescending(c => c.Fps));
                result.Add(new QualityOption { Key = "compat", Label = Strings.Compat(edge), Detail = "H.264", VideoFormatId = w.Id,
                    ShortEdge = edge, Fps = w.Fps, IsCompat = true, Codec = "H.264" });
            }
            return result;
        }

        public static QualityOption Pick(List<QualityOption> options, string rememberedKey, out bool fellBack) {
            fellBack = false;
            if (options == null || options.Count == 0) return null;
            var exact = options.FirstOrDefault(o => o.Key == rememberedKey);
            if (exact != null) return exact;
            int edge;
            string digits = new string((rememberedKey ?? "").TakeWhile(char.IsDigit).ToArray());
            if (!int.TryParse(digits, out edge)) return options[0];
            fellBack = true;
            var lower = options.Where(o => !o.IsHdr && !o.IsCompat && o.Key != "best" && o.ShortEdge < edge)
                .OrderByDescending(o => o.ShortEdge).ThenByDescending(o => o.Fps).FirstOrDefault();
            return lower ?? options[0];
        }

        // Original-language track (highest language_preference), never DRC; Opus wins over a bitrate within 5%.
        public static string BestAudioId(ArrayList formats) {
            var list = new List<Tuple<string, double, double, bool>>();
            foreach (var o in formats) {
                var f = o as IDictionary<string, object>;
                if (f == null || Json.Bool(f, "has_drm")) continue;
                string v = Json.Str(f, "vcodec"), a = Json.Str(f, "acodec"), id = Json.Str(f, "format_id") ?? "";
                if (v != "none" || a == null || a == "none") continue;
                if (id.IndexOf("drc", StringComparison.OrdinalIgnoreCase) >= 0 || (Json.Str(f, "format_note") ?? "").IndexOf("DRC", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                list.Add(Tuple.Create(id, Json.Num(f, "language_preference", -1), Json.Num(f, "abr", Json.Num(f, "tbr", 0)), a.StartsWith("opus", StringComparison.OrdinalIgnoreCase)));
            }
            if (list.Count == 0) return null;
            double lang = list.Max(t => t.Item2);
            var same = list.Where(t => t.Item2 == lang).ToList();
            double top = same.Max(t => t.Item3);
            return same.Where(t => t.Item3 >= top * 0.95).OrderByDescending(t => t.Item4).ThenByDescending(t => t.Item3).First().Item1;
        }
    }
}
