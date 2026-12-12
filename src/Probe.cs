using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace JupJup {
    /// <summary>Looks at a YouTube link with yt-dlp without downloading.</summary>
    internal static class Probe {
        private static readonly Regex LoginHint = new Regex(@"login|log in|sign in|cookies|private|members[- ]only|join this channel|age[- ]restricted|confirm your age|not a bot|rate-limit|\b429\b|\b401\b|\b403\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        public static bool IsYouTube(string url) {
            Uri uri;
            if (!Uri.TryCreate(url, UriKind.Absolute, out uri)) return false;
            string host = uri.Host.ToLowerInvariant();
            return new[] { "youtube.com", "youtu.be", "youtube-nocookie.com" }.Any(b => host == b || host.EndsWith("." + b, StringComparison.Ordinal));
        }

        public static bool LooksBlocked(IEnumerable<string> errorLines) {
            return errorLines.Any(l => LoginHint.IsMatch(l ?? ""));
        }

        public static List<string> YtDlpLookupArgs(string url, string denoPath) {
            var args = new List<string> { "--ignore-config", "--no-playlist", "--no-warnings", "-J", "--encoding", "utf-8" };
            if (denoPath != null) { args.Add("--js-runtimes"); args.Add("deno:" + denoPath); }
            args.Add("--"); args.Add(url);
            return args;
        }

        public static LinkInfo FromYtDlpJson(string json, string url) {
            var d = Json.Parse(json);
            var formats = Json.Arr(d, "formats");
            var info = new LinkInfo {
                Url = url, Id = Json.Str(d, "id"), Title = Json.Str(d, "title"), Site = Json.Str(d, "extractor_key"),
                DurationSec = Json.Num(d, "duration", 0), ThumbnailUrl = Json.Str(d, "thumbnail"),
                Qualities = Formats.BuildOptions(formats), AudioFormatId = Formats.BestAudioId(formats)
            };
            info.PreviewUrl = PreviewStreamUrl(formats);
            info.Storyboard = Storyboard.FromFormats(formats);
            if (info.AudioFormatId != null) {
                foreach (var o in formats) {
                    var f = o as IDictionary<string, object>;
                    if (f != null && Json.Str(f, "format_id") == info.AudioFormatId) info.AudioCodec = Json.Str(f, "acodec");
                }
            }
            // Formats without sizes: one automatic option.
            if (info.Qualities.Count == 0 && (formats.Count > 0 || Json.Str(d, "url") != null))
                info.Qualities.Add(new QualityOption { Key = "best", Label = Strings.BestQuality, Detail = Strings.Auto, Codec = "" });
            info.Kind = info.Qualities.Count > 0 ? LinkKind.Video : LinkKind.Error;
            if (info.Kind == LinkKind.Error) info.Error = Strings.NoVideoFound;
            return info;
        }

        /// <summary>A single-file H.264+AAC stream of at most 480p, closest to 360p, that the window can play for the preview; null if none.</summary>
        public static string PreviewStreamUrl(ArrayList formats) {
            string best = null; int bestGap = int.MaxValue;
            foreach (var o in formats) {
                var f = o as IDictionary<string, object>;
                if (f == null || Json.Bool(f, "has_drm")) continue;
                string v = Json.Str(f, "vcodec") ?? "", a = Json.Str(f, "acodec") ?? "", url = Json.Str(f, "url");
                if (!v.StartsWith("avc1", StringComparison.OrdinalIgnoreCase) || !a.StartsWith("mp4a", StringComparison.OrdinalIgnoreCase)) continue;
                if (Json.Str(f, "protocol") != "https" || url == null) continue;
                int h = (int)Json.Num(f, "height", 0);
                if (h <= 0 || h > 480) continue;
                int gap = Math.Abs(h - 360);
                if (gap < bestGap) { best = url; bestGap = gap; }
            }
            return best;
        }

        public static LinkInfo Lookup(string url, CancellationToken ct) {
            if (!IsYouTube(url)) return new LinkInfo { Kind = LinkKind.Error, Url = url, Error = Strings.YouTubeOnly };
            var errors = new List<string>();
            string ytdlp = Tools.Find("yt-dlp");
            if (ytdlp == null) return new LinkInfo { Kind = LinkKind.Error, Url = url, Error = Strings.ToolsMissing };
            var output = new StringBuilder();
            int code = Proc.Run(ytdlp, YtDlpLookupArgs(url, Tools.Find("deno")), null, null,
                line => { lock (output) output.Append(line); },
                line => { if (line.StartsWith("ERROR", StringComparison.Ordinal)) lock (errors) errors.Add(line); }, ct);
            if (code == 0 && output.Length > 0) {
                var info = FromYtDlpJson(output.ToString(), url);
                if (info.Kind == LinkKind.Video) return info;
            }
            var fail = new LinkInfo { Kind = LinkKind.Error, Url = url };
            if (LooksBlocked(errors)) fail.Error = Strings.Blocked;
            else fail.Error = Strings.NothingFound + (errors.Count > 0 ? "\n" + errors[errors.Count - 1] : "");
            return fail;
        }
    }
}
