using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Microsoft.Win32;

namespace JupJup {
    internal enum WingetOutcome { Ready, Locate, Failed }

    /// <summary>Finds yt-dlp, ffmpeg, ffprobe and deno, and installs missing ones with winget.</summary>
    internal static class Tools {
        public static readonly string[] Names = { "yt-dlp", "ffmpeg", "ffprobe", "deno" };

        private static string PackageId(string tool) {
            switch (tool) {
                case "deno": return "DenoLand.Deno";
                case "ffmpeg": case "ffprobe": return "Gyan.FFmpeg";
                case "yt-dlp": return "yt-dlp.yt-dlp";
                default: return null;
            }
        }

        public static WingetOutcome Outcome(int? code, bool found) {
            if (found) return WingetOutcome.Ready;
            if (code.HasValue && ((uint)code.Value == 0 || (uint)code.Value == 0x8A15002B)) return WingetOutcome.Locate;
            return WingetOutcome.Failed;
        }

        // WinGet portable installs can exist without a working shortcut in its Links directory.
        public static string PackageExecutable(string packagesRoot, string tool) {
            string id = PackageId(tool);
            if (id == null || !Directory.Exists(packagesRoot)) return null;
            string file = tool + ".exe";
            foreach (var dir in SafeDirs(packagesRoot)) {
                string name = Path.GetFileName(dir);
                if (!string.Equals(name.Split('_')[0], id, StringComparison.OrdinalIgnoreCase)) continue;
                foreach (var candidate in new[] { Path.Combine(dir, file), Path.Combine(dir, "bin", file) })
                    if (File.Exists(candidate)) return candidate;
                foreach (var child in SafeDirs(dir)) {
                    string candidate = Path.Combine(child, "bin", file);
                    if (File.Exists(candidate)) return candidate;
                }
            }
            return null;
        }

        private static IEnumerable<string> SafeDirs(string path) {
            try { return Directory.GetDirectories(path); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            return new string[0];
        }

        private static IEnumerable<string> SearchDirs(string name) {
            string exeDir = AppDomain.CurrentDomain.BaseDirectory;
            yield return Path.Combine(exeDir, "tools");
            string local = Environment.GetEnvironmentVariable("LOCALAPPDATA");
            string pf = Environment.GetEnvironmentVariable("ProgramFiles");
            if (!string.IsNullOrEmpty(local)) yield return Path.Combine(local, @"Microsoft\WinGet\Links");
            if (!string.IsNullOrEmpty(pf)) yield return Path.Combine(pf, @"WinGet\Links");
            foreach (var p in SplitPath(Environment.GetEnvironmentVariable("PATH"))) yield return p;
            // A PATH change made by winget after we started is only visible in the registry.
            foreach (var p in SplitPath(Registry.GetValue(@"HKEY_CURRENT_USER\Environment", "Path", null) as string)) yield return p;
            foreach (var p in SplitPath(Registry.GetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Session Manager\Environment", "Path", null) as string)) yield return p;
            if (name == "deno") {
                string di = Environment.GetEnvironmentVariable("DENO_INSTALL");
                if (!string.IsNullOrEmpty(di)) yield return Path.Combine(di, "bin");
                yield return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), @".deno\bin");
            }
        }

        private static IEnumerable<string> SplitPath(string value) {
            if (string.IsNullOrEmpty(value)) yield break;
            foreach (var part in value.Split(';')) {
                string p = Environment.ExpandEnvironmentVariables(part.Trim().Trim('"'));
                if (p.Length > 0) yield return p;
            }
        }

        public static string Find(string name) {
            string file = name + ".exe";
            foreach (var dir in SearchDirs(name)) {
                try {
                    if (!Path.IsPathRooted(dir)) continue;
                    string candidate = Path.Combine(dir, file);
                    if (File.Exists(candidate)) return candidate;
                } catch (ArgumentException) { }
            }
            string local = Environment.GetEnvironmentVariable("LOCALAPPDATA");
            string pf = Environment.GetEnvironmentVariable("ProgramFiles");
            if (!string.IsNullOrEmpty(local)) {
                string found = PackageExecutable(Path.Combine(local, @"Microsoft\WinGet\Packages"), name);
                if (found != null) return found;
            }
            if (!string.IsNullOrEmpty(pf)) return PackageExecutable(Path.Combine(pf, @"WinGet\Packages"), name);
            return null;
        }

        public static List<string> Missing() { return Names.Where(n => Find(n) == null).ToList(); }

        public static string[] WingetArgs(string id) {
            return new[] { "install", "--exact", "--id", id, "--silent", "--disable-interactivity",
                           "--accept-source-agreements", "--accept-package-agreements" };
        }

        private static string FriendlyName(string id) {
            switch (id) { case "yt-dlp.yt-dlp": return "yt-dlp"; case "Gyan.FFmpeg": return "FFmpeg"; case "DenoLand.Deno": return "Deno"; default: return id; }
        }

        /// <summary>Installs missing packages with winget, hidden (no console window), one after another.
        /// step(i, n, name) is called before each. Returns 0 when everything is found afterwards, 2 without winget.</summary>
        public static int InstallMissing(Action<int, int, string> step) {
            string winget = Find("winget");
            if (winget == null) {
                string local = Environment.GetEnvironmentVariable("LOCALAPPDATA");
                string alias = local == null ? null : Path.Combine(local, @"Microsoft\WindowsApps\winget.exe");
                if (alias != null && File.Exists(alias)) winget = alias;
            }
            if (winget == null) return 2;
            var ids = Missing().Select(PackageId).Distinct().ToList();
            for (int i = 0; i < ids.Count; i++) {
                if (step != null) step(i + 1, ids.Count, FriendlyName(ids[i]));
                Proc.Run(winget, WingetArgs(ids[i]), null, null, line => { }, System.Threading.CancellationToken.None);
            }
            return Missing().Count == 0 ? 0 : 1;
        }
    }
}
