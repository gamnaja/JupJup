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
            Check.Equal("줍줍.lnk", Installer.ShortcutName, "shortcut");
        }

        public static void UninstallString_Quoted() {
            Check.Equal("\"C:\\Program Files\\JupJup\\JupJup.exe\" --uninstall", Installer.UninstallCommand(@"C:\Program Files\JupJup\JupJup.exe"), "uninstall string");
        }
    }
}
