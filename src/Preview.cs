using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;

namespace JupJup {
    /// <summary>Low-quality clips of the chosen part, for the trim preview when no stream can be played directly.</summary>
    internal static class Preview {
        public static string Dir {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "JupJup", "preview"); }
        }

        internal static string NewClipDir() { return NewClipDir(Dir); }

        internal static string NewClipDir(string root) {
            string d = Path.Combine(root, Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(d);
            return d;
        }

        /// <summary>Downloads the part at 480p or less and returns the MP4 path. Throws InvalidOperationException with a message for the user.</summary>
        public static string FetchClip(LinkInfo info, SectionRange section, CancellationToken ct) {
            string ytdlp = Downloader.Require("yt-dlp"), ffmpeg = Downloader.Require("ffmpeg");
            string work = NewClipDir();
            string final = null;
            var errors = new List<string>();
            int code = Proc.Run(ytdlp, Downloader.PreviewArgs(info, section, ffmpeg, Tools.Find("deno")), work, null, line => {
                if (line.StartsWith("FINAL ", StringComparison.Ordinal)) {
                    string p = null;
                    try { p = Json.ParseAny(line.Substring(6)) as string; } catch (ArgumentException) { }
                    if (p != null) final = Path.Combine(work, p);
                } else if (line.StartsWith("ERROR:", StringComparison.Ordinal)) lock (errors) errors.Add(line);
            }, ct);
            ct.ThrowIfCancellationRequested();
            if (code != 0) throw new InvalidOperationException(Strings.PreviewFailed(Downloader.ErrorDetail(errors, code)));
            if (final == null || !File.Exists(final)) throw new InvalidOperationException(Strings.PreviewFailed(Strings.NoFinishedFile));
            return final;
        }

        /// <summary>Removes every preview clip. Files still open (playing) are left for next time.</summary>
        public static void Cleanup() { Cleanup(Dir); }

        internal static void Cleanup(string root) {
            try {
                if (!Directory.Exists(root)) return;
                foreach (var d in Directory.GetDirectories(root))
                    try { Directory.Delete(d, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }
}
