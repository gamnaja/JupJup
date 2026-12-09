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
[assembly: AssemblyFileVersion("2.1.0.0")]
[assembly: AssemblyVersion("2.1.0.0")]

namespace JupJup {
    internal static class Program {
        [STAThread]
        private static int Main(string[] args) {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            AppContext.SetSwitch("Switch.System.Windows.DoNotScaleForDpiChanges", false);
            if ((args.Length == 2 || args.Length == 4) && args[0] == "--screenshot") {
                if (args.Length == 4) {
                    if (args[2] != "--lang" || (args[3] != "ko" && args[3] != "en")) { MessageBox.Show("--screenshot <dir> [--lang ko|en]", "JupJup"); return 2; }
                    Strings.Korean = args[3] == "ko";
                }
                return Screenshots(args[1]);
            }
            if (args.Length == 1 && args[0] == "--install") return Guarded(Installer.Install);
            if (args.Length == 1 && args[0] == "--uninstall") return Guarded(Installer.Uninstall);
            var app = new Application();
            try {
                var settings = Settings.Load(Settings.KeyPath);
                var main = new MainWindow(settings);
                bool installed = Installer.RunningInstalled(System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName);
                main.Window.ContentRendered += delegate { if (installed) main.CheckTools(); else main.OfferInstall(); };
                return app.Run(main.Window);
            } catch (Exception ex) { MessageBox.Show(ex.GetBaseException().Message, Strings.AppName); return 1; }
        }

        private static int Guarded(Func<int> action) {
            try { return action(); }
            catch (Exception ex) { MessageBox.Show(ex.GetBaseException().Message, Strings.AppName); return 1; }
        }

        // Renders screens ①–⑥ with sample data so the look can be checked without network or clicks.
        private static int Screenshots(string dir) {
            Directory.CreateDirectory(dir);
            var app = new Application();
            app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            try {
            for (int n = 1; n <= 7; n++) {
                var m = new MainWindow(new Settings { Folder = Settings.DefaultFolder() });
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
