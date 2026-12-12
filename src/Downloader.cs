using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace JupJup {
    /// <summary>Saves what a lookup found.</summary>
    internal static class Downloader {
        /// <summary>Partial downloads for one save folder live in %LOCALAPPDATA%\JupJup\partial\&lt;hash&gt;, never in the save folder itself.
        /// The same folder always maps to the same place, so a cancelled download resumes.</summary>
        public static string WorkDirFor(string folder) {
            string key = Path.GetFullPath(folder).TrimEnd('\\').ToUpperInvariant();
            string hash;
            using (var sha = System.Security.Cryptography.SHA1.Create())
                hash = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(key))).Replace("-", "").Substring(0, 16);
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "JupJup", "partial", hash);
        }
        // ASCII-only progress protocol.
        private const string ProgressTemplate = "download:SAVING %(progress._percent_str)s|%(progress._speed_str)s|%(progress._eta_str)s";
        private static readonly Regex EtaPattern = new Regex(@"^\d+(:\d+)+$", RegexOptions.CultureInvariant);

        public static Progress ParseProgress(string line) {
            if (line == "PROCESSING") return new Progress { Phase = "process" };
            if (!line.StartsWith("SAVING", StringComparison.Ordinal)) return null;
            var p = new Progress { Phase = "download" };
            var parts = line.Substring(6).Split('|').Select(s => s.Trim()).ToArray();
            if (parts.Length != 3) return p;
            double n;
            if (parts[0].EndsWith("%") && double.TryParse(parts[0].TrimEnd('%'), NumberStyles.Float, CultureInfo.InvariantCulture, out n)
                && !double.IsNaN(n) && !double.IsInfinity(n)) p.Percent = n;
            if (parts[1].Length > 0 && char.IsDigit(parts[1][0]) && parts[1].EndsWith("/s") && parts[1].All(c => c < 128)) p.Speed = parts[1];
            if (EtaPattern.IsMatch(parts[2])) p.Eta = parts[2];
            return p;
        }

        private static List<string> CommonArgs(SaveRequest r, string ffmpeg, string deno) {
            var a = new List<string> { "--ignore-config", "--no-playlist", "--no-simulate",
                "--no-overwrites", "--continue", "--part", "--abort-on-unavailable-fragments",
                "--windows-filenames", "--encoding", "utf-8", "--color", "never",
                "--progress", "--newline", "--progress-delta", "0.5",
                "--ffmpeg-location", ffmpeg,
                "--progress-template", ProgressTemplate, "--progress-template", "postprocess:PROCESSING",
                "--print", "after_move:FINAL %(filepath)j" };
            var section = EffectiveSection(r);
            if (section != null) {
                // No --force-keyframes-at-cuts: re-encoding 4K VP9/AV1 is very slow, so the part may start a few seconds early.
                a.Add("--download-sections"); a.Add(TimeText.SectionArg(section.Start, section.End));
                a.Add("-o"); a.Add("%(title).95B [%(id)s] [" + TimeText.FileTag(section.Start, section.End) + "].%(ext)s");
            } else { a.Add("-o"); a.Add("%(title).95B [%(id)s].%(ext)s"); }
            if (deno != null) { a.Add("--js-runtimes"); a.Add("deno:" + deno); }
            return a;
        }

        /// <summary>The part to cut, or null when the whole video is saved.</summary>
        public static SectionRange EffectiveSection(SaveRequest r) {
            if (r.Section == null || r.Info == null || r.Info.DurationSec <= 0 || Section.IsWhole(r.Section, r.Info.DurationSec)) return null;
            return r.Section;
        }

        /// <summary>A small H.264/AAC MP4 of just the chosen part, for the preview when no stream can be played directly.</summary>
        public static List<string> PreviewArgs(LinkInfo info, SectionRange section, string ffmpeg, string deno) {
            var a = new List<string> { "--ignore-config", "--no-playlist", "--no-simulate", "--no-warnings",
                "--windows-filenames", "--encoding", "utf-8", "--color", "never", "--no-progress",
                "--ffmpeg-location", ffmpeg,
                "-f", "b[vcodec^=avc1][acodec^=mp4a][height<=360]/bv*[vcodec^=avc1][height<=360]+ba[acodec^=mp4a]"
                    + "/b[vcodec^=avc1][acodec^=mp4a][height<=480]/bv*[vcodec^=avc1][height<=480]+ba[acodec^=mp4a]/w",
                "--merge-output-format", "mp4",
                "--download-sections", TimeText.SectionArg(section.Start, section.End),
                "--print", "after_move:FINAL %(filepath)j",
                "-o", "preview.%(ext)s" };
            if (deno != null) { a.Add("--js-runtimes"); a.Add("deno:" + deno); }
            a.Add("--"); a.Add(info.Url);
            return a;
        }

        public static List<string> VideoArgs(SaveRequest r, string ffmpeg, string deno) {
            var a = CommonArgs(r, ffmpeg, deno);
            string v = r.Quality.VideoFormatId;
            if (v == null) { a.Add("-f"); a.Add("bv*+ba/b"); }   // link without format sizes: let yt-dlp pick
            else { a.Add("-f"); a.Add(r.Info.AudioFormatId != null ? v + "+" + r.Info.AudioFormatId + "/" + v : v); }
            a.Add("--merge-output-format"); a.Add("mp4/mkv");
            a.Add("--"); a.Add(r.Info.Url);
            return a;
        }

        public static List<string> AudioArgs(SaveRequest r, string ffmpeg, string deno) {
            var a = CommonArgs(r, ffmpeg, deno);
            a.Add("-f"); a.Add((r.Info.AudioFormatId ?? "ba") + (r.Info.AudioFormatId != null ? "/ba" : ""));
            a.Add("-x");
            if (r.AudioFormat == "mp3") { a.Add("--audio-format"); a.Add("mp3"); a.Add("--audio-quality"); a.Add("0"); }
            else if (r.AudioFormat == "wav") { a.Add("--audio-format"); a.Add("wav"); }
            a.Add("--"); a.Add(r.Info.Url);
            return a;
        }

        public static string AudioLabel(string codecName) {
            switch ((codecName ?? "").ToLowerInvariant()) {
                case "mp3": return "MP3";
                case "opus": return "Opus";
                case "aac": return "AAC";
                case "vorbis": return "Vorbis";
                case "flac": return "FLAC";
                default: return codecName != null && codecName.StartsWith("pcm_", StringComparison.OrdinalIgnoreCase) ? "WAV" : (codecName ?? "").ToUpperInvariant();
            }
        }

        private static bool IsFolderPath(string p) {
            if (string.IsNullOrWhiteSpace(p)) return false;
            try {
                string root = Path.GetPathRoot(p);
                return !string.IsNullOrEmpty(root) && (root.StartsWith(@"\\", StringComparison.Ordinal) || (root.Length == 3 && root[1] == ':'));
            } catch (ArgumentException) { return false; }
        }

        /// <summary>Checks the save folder (it must still exist and be writable) and returns the partial-download folder, before any tool runs.</summary>
        internal static string PrepareFolder(string folder) {
            if (!IsFolderPath(folder)) throw new FolderProblem(Strings.FolderBadPath);
            try {
                string root = Path.GetPathRoot(folder);
                if (!Directory.Exists(root)) throw new FolderProblem(Strings.DriveMissing(root));
                if (!Directory.Exists(folder)) throw new FolderProblem(Strings.FolderGone);   // never recreate: it may be another drive now
                string probe = Path.Combine(folder, ".jupjup-write-test-" + Guid.NewGuid().ToString("N"));
                File.WriteAllText(probe, "");
                File.Delete(probe);
            } catch (FolderProblem) { throw; }
              catch (IOException ex) { throw new FolderProblem(Strings.FolderCantOpen(ex.Message)); }
              catch (UnauthorizedAccessException) { throw new FolderProblem(Strings.FolderNoWrite); }
            string work = WorkDirFor(folder);
            Directory.CreateDirectory(work);
            return work;
        }

        internal static string Require(string tool) {
            string path = Tools.Find(tool);
            if (path == null) throw new InvalidOperationException(Strings.ToolMissing(tool));
            return path;
        }

        public static SaveResult Save(SaveRequest r, Action<Progress> onProgress, CancellationToken ct) {
            string work = PrepareFolder(r.Folder);
            using (FolderLock.Acquire(r.Folder)) {
                return SaveMedia(r, work, onProgress, ct);
            }
        }

        private static SaveResult SaveMedia(SaveRequest r, string work, Action<Progress> onProgress, CancellationToken ct) {
            string ytdlp = Require("yt-dlp"), ffmpeg = Require("ffmpeg"), ffprobe = Require("ffprobe");
            string deno = Require("deno");
            var args = r.Mode == "audio" ? AudioArgs(r, ffmpeg, deno) : VideoArgs(r, ffmpeg, deno);
            var finals = new List<string>();
            var errors = new List<string>();
            onProgress(new Progress { Phase = "download" });
            Action<string> handle = line => {
                if (line.StartsWith("FINAL ", StringComparison.Ordinal)) {
                    string p = null;
                    try { p = Json.ParseAny(line.Substring(6)) as string; } catch (ArgumentException) { }
                    if (p != null) lock (finals) { string full = Path.Combine(work, p); if (!finals.Contains(full)) finals.Add(full); }
                    return;
                }
                var prog = ParseProgress(line);
                if (prog != null) { onProgress(prog); return; }
                if (line.StartsWith("ERROR:", StringComparison.Ordinal) || line.StartsWith("WARNING:", StringComparison.Ordinal))
                    lock (errors) { if (errors.Count == 5) errors.RemoveAt(0); errors.Add(line); }
            };
            int code = Proc.Run(ytdlp, args, work, null, handle, ct);
            if (code != 0) throw new InvalidOperationException(FailureMessage(errors, code));
            if (finals.Count == 0) throw new InvalidOperationException(Strings.SaveFailed(Strings.NoFinishedFile));
            onProgress(new Progress { Phase = "verify" });
            var result = new SaveResult { Section = EffectiveSection(r) };
            foreach (var staged in finals) result.Files.Add(Publish(r, staged, ffprobe));
            TryRemoveEmpty(work);
            return result;
        }

        internal static string FailureMessage(List<string> errors, int code) {
            if (Probe.LooksBlocked(errors.Where(e => e.StartsWith("ERROR:", StringComparison.Ordinal)))) return Strings.Blocked;
            return Strings.SaveFailed(ErrorDetail(errors, code));
        }

        /// <summary>What went wrong, without the "couldn't save" wording (the preview words it its own way).</summary>
        internal static string ErrorDetail(List<string> errors, int code) {
            if (Probe.LooksBlocked(errors.Where(e => e.StartsWith("ERROR:", StringComparison.Ordinal)))) return Strings.Blocked;
            return errors.LastOrDefault(e => e.StartsWith("ERROR:", StringComparison.Ordinal)) ?? errors.LastOrDefault() ?? Strings.ExitCode(code);
        }

        internal static void TryRemoveEmpty(string dir) {
            try { if (Directory.Exists(dir) && !Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir); }
            catch (IOException) { } catch (UnauthorizedAccessException) { }
        }

        private sealed class MediaFacts { public int Width, Height; public string VideoCodec, AudioCodec; }

        private static MediaFacts ProbeFile(string ffprobe, string file) {
            var output = new StringBuilder();
            int code = Proc.Run(ffprobe, new[] { "-v", "error", "-show_entries", "stream=codec_type,codec_name,width,height:stream_disposition=attached_pic", "-of", "json", file },
                null, null, l => { lock (output) output.Append(l); }, l => { }, CancellationToken.None);
            var facts = new MediaFacts();
            if (code != 0) return facts;
            var d = Json.Parse(output.ToString());
            foreach (var o in Json.Arr(d, "streams")) {
                var s = o as IDictionary<string, object>;
                string type = Json.Str(s, "codec_type");
                if (type == "video" && Json.Num(Json.Obj(s, "disposition"), "attached_pic", 0) != 1 && facts.VideoCodec == null) {
                    facts.VideoCodec = Json.Str(s, "codec_name");
                    facts.Width = (int)Json.Num(s, "width", 0); facts.Height = (int)Json.Num(s, "height", 0);
                } else if (type == "audio" && facts.AudioCodec == null) facts.AudioCodec = Json.Str(s, "codec_name");
            }
            return facts;
        }

        private static SavedFile Publish(SaveRequest r, string staged, string ffprobe) {
            var facts = ProbeFile(ffprobe, staged);
            string ext = Path.GetExtension(staged).TrimStart('.');
            string name; var saved = new SavedFile { Kind = r.Mode };
            var section = EffectiveSection(r);
            string tag = section == null ? null : TimeText.FileTag(section.Start, section.End);
            if (r.Mode == "audio") {
                if (facts.AudioCodec == null) { TryDelete(staged); throw new InvalidOperationException(Strings.NoAudioInFile); }
                saved.Codec = AudioLabel(facts.AudioCodec);
                name = Naming.AudioName(r.Info.Title, r.Info.Id, saved.Codec, ext, tag);
            } else {
                bool needAudio = r.Info.AudioFormatId != null;
                if (facts.VideoCodec == null || facts.Width <= 0 || (needAudio && facts.AudioCodec == null)) {
                    TryDelete(staged); throw new InvalidOperationException(Strings.NoVideoAudioInFile);
                }
                int edge = Math.Min(facts.Width, facts.Height);
                if (r.Quality.Key != "best" && !r.Quality.IsCompat && edge != r.Quality.ShortEdge) {
                    TryDelete(staged);
                    throw new InvalidOperationException(Strings.WrongQuality(r.Quality.ShortEdge, facts.Width, facts.Height));
                }
                saved.Width = facts.Width; saved.Height = facts.Height; saved.Codec = Formats.CodecLabel(facts.VideoCodec);
                name = Naming.VideoName(r.Info.Title, r.Info.Id, facts.Width, facts.Height, saved.Codec, ext, tag);
            }
            string dest = Path.Combine(r.Folder, name);
            if (File.Exists(dest)) TryDelete(staged);      // same name = same resolution, codec and container: already saved
            else File.Move(staged, dest);
            saved.Path = dest; saved.Bytes = new FileInfo(dest).Length;
            return saved;
        }

        internal static void TryDelete(string file) {
            try { if (File.Exists(file)) File.Delete(file); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }
}

namespace JupJup {
    /// <summary>The save folder can't be used; the window offers to pick another. Carries no inner exception so the friendly text is what the user sees.</summary>
    internal sealed class FolderProblem : Exception {
        public FolderProblem(string message) : base(message) { }
    }
}
