using System;
using System.IO;

namespace JupJup.Tests {
    public static class ToolsTests {
        public static void Outcome_AlreadyCurrentIsLocate() {
            int code = unchecked((int)0x8A15002B);
            Check.Equal(WingetOutcome.Ready, Tools.Outcome(code, true), "found");
            Check.Equal(WingetOutcome.Locate, Tools.Outcome(code, false), "already current");
            Check.Equal(WingetOutcome.Locate, Tools.Outcome(0, false), "zero");
            Check.Equal(WingetOutcome.Failed, Tools.Outcome(2, false), "failure");
        }

        public static void PackageExecutable_FindsNestedBin() {
            string root = Path.Combine(Path.GetTempPath(), "jupjup-wg-" + Guid.NewGuid().ToString("N"));
            try {
                var cases = new[] {
                    new[] { @"DenoLand.Deno_x\deno.exe", "deno" },
                    new[] { @"Gyan.FFmpeg_x\ffmpeg-7\bin\ffprobe.exe", "ffprobe" },
                    new[] { Tools.GalleryDlId + @"_x\gallery-dl.exe", "gallery-dl" },
                };
                foreach (var c in cases) {
                    string p = Path.Combine(root, c[0]);
                    Directory.CreateDirectory(Path.GetDirectoryName(p));
                    File.WriteAllText(p, "fixture");
                    Check.Equal(p, Tools.PackageExecutable(root, c[1]), c[1]);
                }
                Check.Equal<string>(null, Tools.PackageExecutable(root, "unknown"), "unknown tool");
            } finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
        }

        public static void GalleryDlId_IsWingetId() {
            Check.Equal("mikf.gallery-dl", Tools.GalleryDlId, "winget id");
        }
    }
}
