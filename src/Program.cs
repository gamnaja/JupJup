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
            // As under app.Run: awaits come back to this thread.
            System.Threading.SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
            app.DispatcherUnhandledException += (s, e) => { bad = true; log("UNHANDLED " + e.Exception); ErrorLog.Write(e.Exception); e.Handled = true; };
            // The last case forces playback inside the window even without Windows Media Player, to see how WPF fails there.
            // A second of silence, to see whether a file on disk plays inside the window.
            string wav = Path.Combine(dir, "silence.wav");
            using (var w = new BinaryWriter(File.Create(wav))) {
                int rate = 8000, n = rate * 2;
                w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + n); w.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
                w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
                w.Write(new[] { 'd', 'a', 't', 'a' }); w.Write(n); w.Write(new byte[n]);
            }
            foreach (string c in new[] { "https://example.invalid/preview.mp4", "", "force:https://example.invalid/preview.mp4", "clip:" }) {
                try {
                    bool force = c.StartsWith("force:", StringComparison.Ordinal), clip = c == "clip:";
                    string url = force ? c.Substring(6) : clip ? "" : c;
                    var m = new MainWindow(new Settings { Folder = Path.GetTempPath() });
                    m.Window.ShowActivated = false; m.Window.Left = -3000; m.Window.Show();
                    log("== preview url: " + (url == "" ? "(none)" : url) + (force ? " (forced inside the window)" : "") + (clip ? " (local clip)" : ""));
                    log(m.CheckPreview(url == "" ? null : url, clip ? 4 : 14, force, clip ? wav : null));
                    m.Window.Close();
                    GC.Collect(); GC.WaitForPendingFinalizers();
                    log("closed");
                } catch (Exception ex) { bad = true; log("THROWN " + ex); }
            }
            return bad ? 3 : 0;
        }

        // Renders screens 1-8 with sample data so the look can be checked without network or clicks.
        private static int Screenshots(string dir) {
            Directory.CreateDirectory(dir);
            var app = new Application();
            app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            try {
            for (int n = 1; n <= 8; n++) {
                var m = new MainWindow(new Settings { Folder = @"D:\Videos" });
                m.Window.ShowActivated = false; m.Window.Left = -3000; m.Window.Show();
                m.Demo(n);
                m.Window.UpdateLayout();
                m.Window.Dispatcher.Invoke(new Action(() => { }), DispatcherPriority.ContextIdle);
                var root = (FrameworkElement)m.Window.Content;
                double w = root.ActualWidth + root.Margin.Left + root.Margin.Right, h = root.ActualHeight + root.Margin.Top + root.Margin.Bottom;
                Console.WriteLine("state-" + n + ": " + root.ActualWidth + " x " + root.ActualHeight + " DIP");
                foreach (double scale in new[] { 1.0, 1.5 }) {
                    var bmp = new RenderTargetBitmap((int)Math.Ceiling(scale * w), (int)Math.Ceiling(scale * h), 96 * scale, 96 * scale, PixelFormats.Pbgra32);
                    var bg = new DrawingVisual();
                    using (var dc = bg.RenderOpen()) dc.DrawRectangle(new LinearGradientBrush(Color.FromRgb(0x5B, 0x6C, 0xFF), Color.FromRgb(0xB0, 0x6A, 0xB3), 45), null, new Rect(0, 0, w, h));
                    bmp.Render(bg); bmp.Render(root);
                    var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(bmp));
                    using (var f = File.Create(Path.Combine(dir, "state-" + n + "-" + (int)(scale * 100) + ".png"))) enc.Save(f);
                }
                m.Window.Close();
            }
            } catch (Exception ex) { File.WriteAllText(Path.Combine(dir, "error.txt"), ex.ToString()); return 2; }
            return 0;
        }
    }
}
