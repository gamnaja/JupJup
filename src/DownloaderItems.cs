using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;

namespace JupJup {
    /// <summary>Image and mixed posts.</summary>
    internal static partial class Downloader {
        public static string ItemsSummary(SaveResult r) {
            int videos = r.Files.Count(f => f.Kind == "video"), images = r.Files.Count(f => f.Kind == "image");
            if (videos == 0) return Strings.Images(images);
            if (images == 0) return Strings.Videos(videos);
            return Strings.Mixed(r.Files.Count, videos, images);
        }

        public static List<string> GalleryArgs(SaveRequest r, string work) {
            var a = new List<string> { "--range", string.Join(",", r.Info.Items.Where(i => i.Selected).Select(i => i.Index)),
                "-D", work, "-f", "{num:>02}.{extension}", "--no-mtime" };
            a.AddRange((r.Cookies ?? new CookieOptions()).GalleryDlArgs());
            a.Add("--"); a.Add(r.Info.Url);
            return a;
        }

        private static SaveResult SaveItems(SaveRequest r, string work, Action<Progress> onProgress, CancellationToken ct) {
            var selected = r.Info.Items.Where(i => i.Selected).ToList();
            if (selected.Count == 0) throw new InvalidOperationException(Strings.NothingSelected);
            var result = new SaveResult();
            string postId = r.Info.Id ?? "post";
            if (Probe.IsDirectImage(r.Info.Url)) {
                int done = 0;
                foreach (var item in selected) {
                    ct.ThrowIfCancellationRequested();
                    string staged = Path.Combine(work, Naming.ImageName(postId, item.Index, item.Extension));
                    HttpDownload(item.Url, staged, ct);
                    result.Files.Add(PublishItem(r, item, staged, result));
                    onProgress(new Progress { Phase = "download", Percent = 100.0 * ++done / selected.Count });
                }
            } else {
                string gallery = Require("gallery-dl");
                var errors = new List<string>();
                int seen = 0;
                onProgress(new Progress { Phase = "download", Percent = 0 });
                int code = Proc.Run(gallery, GalleryArgs(r, work), work, null,
                    line => { if (line.Trim().Length > 0) onProgress(new Progress { Phase = "download", Percent = Math.Min(99, 100.0 * Interlocked.Increment(ref seen) / selected.Count) }); },
                    line => { lock (errors) { if (errors.Count == 5) errors.RemoveAt(0); errors.Add(line); } }, ct);
                if (code != 0 && !selected.Any(i => File.Exists(Staged(work, i)))) {
                    if (Probe.LooksLikeLoginRequired(errors)) throw new InvalidOperationException(Strings.NeedsLogin);
                    throw new InvalidOperationException(Strings.SaveFailed(errors.LastOrDefault() ?? Strings.ExitCode(code)));
                }
                foreach (var item in selected) {
                    string staged = Staged(work, item);
                    if (File.Exists(staged)) result.Files.Add(PublishItem(r, item, staged, result));
                }
                if (result.Files.Count == 0) throw new InvalidOperationException(Strings.SaveFailed(Strings.NoReceivedFile));
            }
            TryRemoveEmpty(work);
            return result;
        }

        private static string Staged(string work, MediaItem item) {
            return Path.Combine(work, item.Index.ToString("00") + "." + item.Extension);
        }

        // Same name + same URL in the index = already saved. Same name from another URL gets " (2)", " (3)"...
        internal static string ResolveItemName(string folder, string name, string url) {
            if (!File.Exists(Path.Combine(folder, name))) return name;
            List<IndexEntry> index;
            try { index = BackupIndex.Read(folder); } catch (Exception) { index = new List<IndexEntry>(); }
            string stem = Path.GetFileNameWithoutExtension(name), ext = Path.GetExtension(name);
            for (int n = 1; ; n++) {
                string candidate = n == 1 ? name : stem + " (" + n + ")" + ext;
                if (!File.Exists(Path.Combine(folder, candidate))) return candidate;
                if (index.Any(e => e.file == candidate && e.url == url)) return candidate;
            }
        }

        private static SavedFile PublishItem(SaveRequest r, MediaItem item, string staged, SaveResult result) {
            string name = ResolveItemName(r.Folder, Naming.ImageName(r.Info.Id ?? "post", item.Index, item.Extension), r.Info.Url);
            string dest = Path.Combine(r.Folder, name);
            bool already = File.Exists(dest);
            if (already) TryDelete(staged); else File.Move(staged, dest);
            var saved = new SavedFile { Path = dest, Kind = item.Kind, Bytes = new FileInfo(dest).Length };
            if (!already && !BackupIndex.TryAppend(r.Folder, new IndexEntry { url = r.Info.Url, file = name, savedAt = BackupIndex.Now(), kind = item.Kind }))
                result.IndexFailed = true;
            return saved;
        }

        private static void HttpDownload(string url, string file, CancellationToken ct) {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.UserAgent = "JupJup/2.0";
            req.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            using (ct.Register(req.Abort))
            using (var resp = req.GetResponse())
            using (var src = resp.GetResponseStream())
            using (var dst = File.Create(file)) {
                var buf = new byte[81920]; int n;
                while ((n = src.Read(buf, 0, buf.Length)) > 0) { ct.ThrowIfCancellationRequested(); dst.Write(buf, 0, n); }
            }
            ct.ThrowIfCancellationRequested();
        }
    }
}
