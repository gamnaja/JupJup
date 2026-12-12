using System;
using System.IO;
using System.Net;
using System.Reflection;
using System.Runtime.Versioning;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

[assembly: TargetFramework(".NETFramework,Version=v4.8")]
[assembly: AssemblyTitle("JupJup")]
[assembly: AssemblyProduct("JupJup")]
[assembly: AssemblyFileVersion("1.0.1.0")]
[assembly: AssemblyVersion("1.0.1.0")]

namespace JupJup {
    internal static class Program {
        [STAThread]
        private static int Main(string[] args) {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            AppContext.SetSwitch("Switch.System.Windows.DoNotScaleForDpiChanges", false);
            if ((args.Length == 2 || args.Length == 4) && args[0] == "--screenshot") {
                if (args.Length == 4) {
                    if (args[2] != "--lang" || (args[3] != "ko" && args[3] != "en")) { MessageBox.Show("--screenshot <dir> [--lang ko|en]", "JupJup"); return 2; }
                    Strings.Apply(args[3]);
                }
                return Screenshots(args[1]);
            }
            if (args.Length == 2 && args[0] == "--check-preview") return CheckPreview(args[1]);
            var app = new Application();
            AppDomain.CurrentDomain.UnhandledException += (s, e) => { var ex = e.ExceptionObject as Exception; if (ex != null) ErrorLog.Write(ex); };
            app.DispatcherUnhandledException += (s, e) => {
                // Report and keep going; only a run of errors in quick succession (an error every frame) closes the app.
                var now = DateTime.UtcNow;
                if ((now - lastError).TotalSeconds > 10) errorRun = 0;
                lastError = now; errorRun++;
                string log = ErrorLog.Write(e.Exception);
                MessageBox.Show(Strings.Crashed(e.Exception.Message, ErrorLog.Where(e.Exception), log), Strings.AppName, MessageBoxButton.OK, MessageBoxImage.Warning);
                e.Handled = errorRun <= 3;
            };
            try {
                var settings = Settings.Load(Settings.DefaultPath);
                Strings.Apply(settings.Language);
                var main = new MainWindow(settings);
                main.Window.ContentRendered += delegate { main.Start(); };
                return app.Run(main.Window);
            } catch (Exception ex) {
                string log = ErrorLog.Write(ex);
                MessageBox.Show(Strings.Crashed(ex.GetBaseException().Message, ErrorLog.Where(ex.GetBaseException()), log), Strings.AppName);
                return 1;
            }
        }

        private static DateTime lastError = DateTime.MinValue;
        private static int errorRun;

        // Presses "Play part" on sample data with links that can't play, so the preview's error paths run on a real Windows.
        // Writes what happened to <dir>/check-preview.txt; errors also go to the usual error.log.
        private static int CheckPreview(string dir) {
            Directory.CreateDirectory(dir);
            string file = Path.Combine(dir, "check-preview.txt");
            File.WriteAllText(file, "");
            bool bad = false;
            Action<string> log = t => File.AppendAllText(file, t + Environment.NewLine);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => { log("FATAL " + e.ExceptionObject); var ex = e.ExceptionObject as Exception; if (ex != null) ErrorLog.Write(ex); };
            var app = new Application();
            app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            app.DispatcherUnhandledException += (s, e) => { bad = true; log("UNHANDLED " + e.Exception); ErrorLog.Write(e.Exception); e.Handled = true; };
            // The last case forces playback inside the window even without Windows Media Player, to see how WPF fails there.
            foreach (string c in new[] { "https://example.invalid/preview.mp4", "", "force:https://example.invalid/preview.mp4" }) {
                try {
                    bool force = c.StartsWith("force:", StringComparison.Ordinal);
                    string url = force ? c.Substring(6) : c;
                    var m = new MainWindow(new Settings { Folder = Path.GetTempPath() });
                    m.Window.ShowActivated = false; m.Window.Left = -3000; m.Window.Show();
                    log("== preview url: " + (url == "" ? "(none)" : url) + (force ? " (forced inside the window)" : ""));
                    log(m.CheckPreview(url == "" ? null : url, 14, force));
                    m.Window.Close();
                    GC.Collect(); GC.WaitForPendingFinalizers();
                    log("closed");
                } catch (Exception ex) { bad = true; log("THROWN " + ex); }
            }
            return bad ? 3 : 0;
        }
    }
}
