using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Principal;
using Microsoft.Win32;

namespace JupJup {
    /// <summary>Self-install into Program Files with a desktop shortcut, update in place, uninstall.</summary>
    internal static class Installer {
        public static readonly string InstallDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "JupJup");
        public const string ExeName = "JupJup.exe";
        public static string ShortcutName { get { return Strings.ShortcutFile; } }
        public const string UninstallKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\JupJup";

        public static string ExplorerPath { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"); } }

        public static string InstalledExe { get { return Path.Combine(InstallDir, ExeName); } }

        public static bool RunningInstalled(string exePath) {
            if (string.IsNullOrEmpty(exePath)) return false;
            try { return string.Equals(Path.GetFullPath(exePath), InstalledExe, StringComparison.OrdinalIgnoreCase); }
            catch (ArgumentException) { return false; }
        }

        public static string UninstallCommand(string exe) { return Proc.Quote(exe) + " --uninstall"; }

        public const string Version = "2.1.0";

        /// <summary>Desktop and Start-menu shortcuts. all = both language names, so a language switch leaves nothing behind.</summary>
        public static List<string> ShortcutPaths(bool all) {
            var names = all ? Strings.AllShortcutFiles : new[] { ShortcutName };
            var dirs = new[] { Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Environment.GetFolderPath(Environment.SpecialFolder.Programs) };
            return dirs.SelectMany(d => names.Select(n => Path.Combine(d, n))).ToList();
        }

        private static void DeleteQuietly(string file) { try { if (File.Exists(file)) File.Delete(file); } catch (Exception) { } }

        public static bool IsAdmin() {
            using (var id = WindowsIdentity.GetCurrent()) return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
        }

        /// <summary>Re-runs this exe elevated with one argument. Returns false if the user declined UAC.</summary>
        public static bool RunElevated(string argument) {
            try {
                var p = Process.Start(new ProcessStartInfo(Process.GetCurrentProcess().MainModule.FileName, argument) { UseShellExecute = true, Verb = "runas" });
                if (p != null) p.WaitForExit();
                return p != null && p.ExitCode == 0;
            } catch (Win32Exception) { return false; }  // 1223 = user said no
        }

        public static int Install() {
            if (!IsAdmin()) return RunElevated("--install") ? 0 : 1;
            string self = Process.GetCurrentProcess().MainModule.FileName;
            string exe = InstalledExe;
            Directory.CreateDirectory(InstallDir);
            if (!RunningInstalled(self)) {
                // An open copy of the installed app would lock the file; give it a moment to close, then overwrite.
                foreach (var p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(ExeName))) {
                    try { if (RunningInstalled(p.MainModule.FileName)) { p.CloseMainWindow(); p.WaitForExit(3000); } } catch (Exception) { }
                }
                File.Copy(self, exe, true);
            }
            var mine = ShortcutPaths(false);
            foreach (var lnk in ShortcutPaths(true).Except(mine)) DeleteQuietly(lnk);
            foreach (var lnk in mine) CreateShortcut(lnk, exe);
            using (var k = Registry.LocalMachine.CreateSubKey(UninstallKey)) {
                k.SetValue("DisplayName", Strings.AppName);
                k.SetValue("DisplayVersion", Version);
                k.SetValue("Publisher", Strings.AppName);
                k.SetValue("DisplayIcon", exe + ",0");
                k.SetValue("InstallLocation", InstallDir);
                k.SetValue("UninstallString", UninstallCommand(exe));
                k.SetValue("EstimatedSize", (int)Math.Max(1, new FileInfo(exe).Length / 1024), RegistryValueKind.DWord);
                k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            }
            try { Process.Start(new ProcessStartInfo(ExplorerPath, Proc.Quote(exe)) { UseShellExecute = false }); } catch (Exception) { }
            return 0;
        }

        public static int Uninstall() {
            if (!IsAdmin()) return RunElevated("--uninstall") ? 0 : 1;
            foreach (var lnk in ShortcutPaths(true)) DeleteQuietly(lnk);
            Registry.LocalMachine.DeleteSubKeyTree(UninstallKey, false);
            // The running exe cannot delete its own folder; a detached cmd does it after we exit.
            Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"), "/c ping -n 3 127.0.0.1 >nul & rd /s /q " + Proc.Quote(InstallDir))
                { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Path.GetTempPath() });
            return 0;
        }

        private static void CreateShortcut(string lnk, string target) {
            Directory.CreateDirectory(Path.GetDirectoryName(lnk));
            dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
            dynamic s = shell.CreateShortcut(lnk);
            s.TargetPath = target;
            s.WorkingDirectory = Path.GetDirectoryName(target);
            s.IconLocation = target + ",0";
            s.Description = Strings.ShortcutDescription;
            s.Save();
        }
    }
}
