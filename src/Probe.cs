using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace JupJup {
    /// <summary>Looks at a link without downloading: direct image, yt-dlp video, or gallery-dl post.</summary>
    internal static class Probe {
        private static readonly string[] ImageExts = { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
        private static readonly Regex LoginHint = new Regex(@"login|log in|cookies|private|rate-limit|\b429\b|\b401\b|\b403\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        public static bool IsDirectImage(string url) {
            Uri uri;
            if (!Uri.TryCreate(url, UriKind.Absolute, out uri)) return false;
            string path = uri.AbsolutePath.ToLowerInvariant();
            return ImageExts.Any(e => path.EndsWith(e, StringComparison.Ordinal));
        }

        public static bool IsYouTube(string url) {
            Uri uri;
            if (!Uri.TryCreate(url, UriKind.Absolute, out uri)) return false;
            string host = uri.Host.ToLowerInvariant();
            return new[] { "youtube.com", "youtu.be", "youtube-nocookie.com" }.Any(b => host == b || host.EndsWith("." + b, StringComparison.Ordinal));
        }

        public static bool LooksLikeLoginRequired(IEnumerable<string> errorLines) {
            return errorLines.Any(l => LoginHint.IsMatch(l ?? ""));
        }

        public static List<string> YtDlpLookupArgs(string url, CookieOptions c, string denoPath) {
            var args = new List<string> { "--ignore-config", "--no-playlist", "--no-warnings", "-J", "--encoding", "utf-8" };
            if (IsYouTube(url) && denoPath != null) { args.Add("--js-runtimes"); args.Add("deno:" + denoPath); }
            args.AddRange((c ?? new CookieOptions()).YtDlpArgs());
            args.Add("--"); args.Add(url);
            return args;
        }

        public static List<string> GalleryDlLookupArgs(string url, CookieOptions c) {
            var args = new List<string> { "--quiet", "-j" };
            args.AddRange((c ?? new CookieOptions()).GalleryDlArgs());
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
            if (info.AudioFormatId != null) {
                foreach (var o in formats) {
                    var f = o as IDictionary<string, object>;
                    if (f != null && Json.Str(f, "format_id") == info.AudioFormatId) info.AudioCodec = Json.Str(f, "acodec");
                }
            }
            // Formats without sizes (direct .mp4, generic pages, audio-only sites): one automatic option.
            if (info.Qualities.Count == 0 && (formats.Count > 0 || Json.Str(d, "url") != null))
                info.Qualities.Add(new QualityOption { Key = "best", Label = Strings.BestQuality, Detail = Strings.Auto, Codec = "" });
            info.Kind = info.Qualities.Count > 0 ? LinkKind.Video : LinkKind.Error;
            if (info.Kind == LinkKind.Error) info.Error = Strings.NoVideoFound;
            return info;
        }

        public static LinkInfo FromGalleryDlJson(string json, string url) {
            var info = new LinkInfo { Url = url };
            var messages = Json.ParseAny(json) as object[];
            if (messages == null) { var al = Json.ParseAny(json) as ArrayList; if (al != null) messages = al.ToArray(); }
            int n = 0;
            foreach (var m in messages ?? new object[0]) {
                var msg = m as object[] ?? ((m is ArrayList) ? ((ArrayList)m).ToArray() : null);
                if (msg == null || msg.Length < 2) continue;
                int type = Convert.ToInt32(msg[0]);
                if (type == 2) {
                    var meta = msg[1] as IDictionary<string, object>;
                    if (info.Site == null) info.Site = Json.Str(meta, "category");
                    if (info.Id == null) info.Id = Json.Str(meta, "post_shortcode") ?? Json.Str(meta, "shortcode") ?? Json.Str(meta, "id");
                    if (info.Title == null) info.Title = FirstLine(Json.Str(meta, "description") ?? Json.Str(meta, "title"));
                } else if (type == 3 && msg.Length >= 3) {
                    var meta = msg[2] as IDictionary<string, object>;
                    string itemUrl = Convert.ToString(msg[1]);
                    string ext = (Json.Str(meta, "extension") ?? Path.GetExtension(new Uri(itemUrl).AbsolutePath).TrimStart('.')).ToLowerInvariant();
                    bool video = new[] { "mp4", "webm", "mov", "m4v", "mkv" }.Contains(ext) || Json.Str(meta, "video_url") != null;
                    n++;
                    int index = (int)Json.Num(meta, "num", n);
                    info.Items.Add(new MediaItem {
                        Kind = video ? "video" : "image", Url = itemUrl, Extension = ext, Index = index,
                        Id = Json.Str(meta, "post_shortcode") ?? Json.Str(meta, "id"),
                        ThumbnailUrl = video ? (Json.Str(meta, "display_url") ?? Json.Str(meta, "thumbnail")) : itemUrl
                    });
                    if (info.Site == null) info.Site = Json.Str(meta, "category");
                    if (info.Id == null) info.Id = Json.Str(meta, "post_shortcode") ?? Json.Str(meta, "id");
                }
            }
            info.Items = info.Items.OrderBy(i => i.Index).ToList();
            if (info.Items.Count == 0) { info.Kind = LinkKind.Error; info.Error = Strings.NothingToSave; }
            else info.Kind = info.Items.Any(i => i.Kind == "video") ? (info.Items.Any(i => i.Kind == "image") ? LinkKind.Mixed : LinkKind.Images) : LinkKind.Images;
            if (info.Id == null) info.Id = "post";
            if (string.IsNullOrEmpty(info.Title)) info.Title = (info.Site ?? Strings.Post);
            info.ThumbnailUrl = info.Items.Select(i => i.ThumbnailUrl).FirstOrDefault();
            return info;
        }

        private static string FirstLine(string s) {
            if (string.IsNullOrEmpty(s)) return s;
            string line = s.Split('\n')[0].Trim();
            return line.Length > 80 ? line.Substring(0, 80) : line;
        }

        private static LinkInfo DirectImage(string url) {
            var uri = new Uri(url);
            string file = Path.GetFileName(uri.AbsolutePath);
            string ext = Path.GetExtension(file).TrimStart('.').ToLowerInvariant();
            string id = Path.GetFileNameWithoutExtension(file);
            var item = new MediaItem { Kind = "image", Url = url, ThumbnailUrl = url, Id = id, Extension = ext, Index = 1 };
            return new LinkInfo { Kind = LinkKind.Images, Url = url, Id = id, Title = file, Site = uri.Host, ThumbnailUrl = url,
                Items = new List<MediaItem> { item } };
        }

        public static LinkInfo Lookup(string url, CookieOptions cookies, CancellationToken ct) {
            if (IsDirectImage(url)) return DirectImage(url);
            var errors = new List<string>();
            string ytdlp = Tools.Find("yt-dlp");
            if (ytdlp != null) {
                var output = new StringBuilder();
                int code = Proc.Run(ytdlp, YtDlpLookupArgs(url, cookies, Tools.Find("deno")), null, null,
                    line => { lock (output) output.Append(line); },
                    line => { if (line.StartsWith("ERROR", StringComparison.Ordinal)) lock (errors) errors.Add(line); }, ct);
                if (code == 0 && output.Length > 0) {
                    var info = FromYtDlpJson(output.ToString(), url);
                    if (info.Kind == LinkKind.Video) return info;
                }
            }
            string gallery = Tools.Find("gallery-dl");
            if (gallery != null) {
                var output = new StringBuilder();
                int code = Proc.Run(gallery, GalleryDlLookupArgs(url, cookies), null, null,
                    line => { lock (output) output.AppendLine(line); },
                    line => { lock (errors) errors.Add(line); }, ct);
                if (code == 0 && output.Length > 0) {
                    try {
                        var info = FromGalleryDlJson(output.ToString(), url);
                        if (info.Kind != LinkKind.Error) return info;
                    } catch (ArgumentException) { }
                }
            }
            var fail = new LinkInfo { Kind = LinkKind.Error, Url = url, NeedsLogin = LooksLikeLoginRequired(errors) };
            if (ytdlp == null && gallery == null) fail.Error = Strings.ToolsMissing;
            else if (fail.NeedsLogin) fail.Error = Strings.NeedsLogin;
            else fail.Error = Strings.NothingFound + (errors.Count > 0 ? "\n" + errors[errors.Count - 1] : "");
            return fail;
        }
    }
}
