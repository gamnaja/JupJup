using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Forms = System.Windows.Forms;

namespace JupJup {
    /// <summary>Login connection popup. Stores only a path or a flag.</summary>
    internal static class CookieDialog {
        public static bool FirefoxInstalled() {
            foreach (var v in new[] { "ProgramFiles", "ProgramFiles(x86)", "LOCALAPPDATA" }) {
                string root = Environment.GetEnvironmentVariable(v);
                if (string.IsNullOrEmpty(root)) continue;
                string sub = v == "LOCALAPPDATA" ? @"Mozilla Firefox\firefox.exe" : @"Mozilla Firefox\firefox.exe";
                if (File.Exists(Path.Combine(root, sub))) return true;
            }
            return false;
        }

        public static bool Show(Window owner, Settings s) {
            var w = new Window { Title = Strings.LoginConnect, Owner = owner, SizeToContent = SizeToContent.WidthAndHeight, ResizeMode = ResizeMode.NoResize,
                WindowStartupLocation = WindowStartupLocation.CenterOwner, FontFamily = owner.FontFamily, FontSize = 12.5, ShowInTaskbar = false };
            var panel = new StackPanel { Margin = new Thickness(16), Width = 340 };
            panel.Children.Add(new TextBlock { Text = Strings.CookieIntro,
                TextWrapping = TextWrapping.Wrap, Foreground = Brushes.DimGray, Margin = new Thickness(0, 0, 0, 10) });
            bool ff = FirefoxInstalled();
            var none = new RadioButton { Content = Strings.NoConnection, GroupName = "c", Margin = new Thickness(0, 3, 0, 3) };
            var fox = new RadioButton { Content = Strings.FromFirefox(ff), GroupName = "c", IsEnabled = ff, Margin = new Thickness(0, 3, 0, 3) };
            var file = new RadioButton { Content = Strings.CookiesFile, GroupName = "c", Margin = new Thickness(0, 3, 0, 3) };
            var path = new TextBox { Text = s.CookiesFile ?? "", Margin = new Thickness(20, 2, 6, 0), MinWidth = 220 };
            var browse = new Button { Content = Strings.Browse, Padding = new Thickness(8, 1, 8, 1), Margin = new Thickness(0, 2, 0, 0) };
            browse.Click += delegate {
                var dlg = new Microsoft.Win32.OpenFileDialog { Filter = "cookies.txt|*.txt|" + Strings.AllFiles + "|*.*" };
                if (dlg.ShowDialog(w) == true) { path.Text = dlg.FileName; file.IsChecked = true; }
            };
            var row = new DockPanel(); DockPanel.SetDock(browse, Dock.Right); row.Children.Add(browse); row.Children.Add(path);
            panel.Children.Add(none); panel.Children.Add(fox); panel.Children.Add(file); panel.Children.Add(row);
            if (!string.IsNullOrEmpty(s.CookiesFile)) file.IsChecked = true; else if (s.CookiesFromFirefox && ff) fox.IsChecked = true; else none.IsChecked = true;
            var err = new TextBlock { Foreground = Brushes.Firebrick, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) };
            panel.Children.Add(err);
            var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
            var ok = new Button { Content = Strings.SaveSettings, Padding = new Thickness(14, 3, 14, 3), IsDefault = true, Margin = new Thickness(0, 0, 6, 0) };
            var cancel = new Button { Content = Strings.Close, Padding = new Thickness(14, 3, 14, 3), IsCancel = true };
            buttons.Children.Add(ok); buttons.Children.Add(cancel); panel.Children.Add(buttons);
            ok.Click += delegate {
                if (file.IsChecked == true && !File.Exists(path.Text.Trim())) { err.Text = Strings.CookiesFileMissing; return; }
                s.CookiesFile = file.IsChecked == true ? path.Text.Trim() : null;
                s.CookiesFromFirefox = fox.IsChecked == true;
                w.DialogResult = true;
            };
            w.Content = panel;
            return w.ShowDialog() == true;
        }
    }
}
