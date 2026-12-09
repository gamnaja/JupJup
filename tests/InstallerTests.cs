using System;
using System.IO;
using System.Linq;

namespace JupJup.Tests {
    public static class InstallerTests {
        public static void RunningInstalled_CaseInsensitive() {
            string exe = Path.Combine(Installer.InstallDir, Installer.ExeName);
            Check.True(Installer.RunningInstalled(exe), "exact path");
            Check.True(Installer.RunningInstalled(exe.ToUpperInvariant()), "upper case");
            Check.True(!Installer.RunningInstalled(@"D:\dev\jupjup\out\JupJup.exe"), "dev build is not installed");
            Check.True(!Installer.RunningInstalled(null), "null");
        }

        public static void InstallDir_UnderProgramFiles() {
            Check.Equal(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "JupJup"), Installer.InstallDir, "install dir");
        }

        public static void Installer_ShortcutName_ByLanguage() {
            Lang.With(true, () => Check.Equal("줍줍.lnk", Installer.ShortcutName, "ko"));
            Lang.With(false, () => Check.Equal("JupJup.lnk", Installer.ShortcutName, "en"));
        }

        public static void Installer_ShortcutPaths_BothLanguages() {
            string desk = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            string menu = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
            Lang.With(false, () => {
                var all = Installer.ShortcutPaths(true);
                Check.Equal(4, all.Count, "four paths");
                foreach (var dir in new[] { desk, menu })
                    foreach (var name in new[] { "줍줍.lnk", "JupJup.lnk" })
                        Check.True(all.Contains(Path.Combine(dir, name)), "has " + Path.Combine(dir, name));
                var mine = Installer.ShortcutPaths(false);
                Check.Equal(2, mine.Count, "current language only");
                Check.True(mine.All(p => p.EndsWith("JupJup.lnk", StringComparison.Ordinal)), "english names");
            });
        }

        public static void Installer_Version() {
            Check.Equal("2.1.0", Installer.Version, "version");
        }

        public static void UninstallString_Quoted() {
            Check.Equal("\"C:\\Program Files\\JupJup\\JupJup.exe\" --uninstall", Installer.UninstallCommand(@"C:\Program Files\JupJup\JupJup.exe"), "uninstall string");
        }
    }
}
