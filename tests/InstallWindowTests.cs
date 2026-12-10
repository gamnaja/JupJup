using System;
using System.IO;
using System.Linq;

namespace JupJup.Tests {
    /// <summary>Installing tools must not pop up a console window per package.</summary>
    public static class InstallWindowTests {
        public static void Winget_Args_SilentAndNonInteractive() {
            var a = Tools.WingetArgs("Gyan.FFmpeg");
            Check.Equal("install --exact --id Gyan.FFmpeg", string.Join(" ", a.Take(4)), "install by exact id");
            foreach (var flag in new[] { "--silent", "--disable-interactivity", "--accept-source-agreements", "--accept-package-agreements" })
                Check.True(a.Contains(flag), "has " + flag);
        }

        public static void Tools_StartsNoVisibleProcess() {
            string src = File.ReadAllText(Path.Combine("src", "Tools.cs"));
            Check.True(src.IndexOf("ProcessStartInfo", StringComparison.Ordinal) < 0, "winget goes through the hidden Proc.Run, not its own console window");
        }

        public static void InstallCopy_MentionsNoWindow() {
            foreach (bool ko in new[] { true, false })
                Lang.With(ko, () => {
                    foreach (var s in new[] { Strings.InstallingTools, Strings.InstallingStep(2, 3, "FFmpeg"), Strings.ToolsNotInstalled, Strings.WingetMissing })
                        Check.True(s.IndexOf("창", StringComparison.Ordinal) < 0 && s.IndexOf("window", StringComparison.OrdinalIgnoreCase) < 0, "no window talk: " + s);
                });
            Lang.With(false, () => Check.Equal("Installing tools (2/3): FFmpeg…", Strings.InstallingStep(2, 3, "FFmpeg"), "step"));
            Lang.With(true, () => Check.Equal("도구를 설치하고 있어요 (2/3): FFmpeg…", Strings.InstallingStep(2, 3, "FFmpeg"), "step ko"));
        }
    }
}
