using System.Windows;
using System.Windows.Controls;

namespace JupJup {
    /// <summary>The ⚙ window: language only.</summary>
    internal static class SettingsDialog {
        /// <summary>Returns true when the user saved a change.</summary>
        public static bool Show(Window owner, Settings settings) {
            var w = new Window { Title = Strings.WindowTitle + " · " + Strings.Settings, Owner = owner, SizeToContent = SizeToContent.WidthAndHeight,
                ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterOwner, ShowInTaskbar = false,
                FontFamily = owner.FontFamily, FontSize = 12.5 };
            var panel = new StackPanel { Margin = new Thickness(18, 14, 18, 14), MinWidth = 260 };
            panel.Children.Add(new TextBlock { Text = Strings.Language, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 6) });
            var auto = new RadioButton { Content = Strings.LanguageAuto, GroupName = "lang", Margin = new Thickness(0, 3, 0, 3) };
            var ko = new RadioButton { Content = Strings.LanguageKorean, GroupName = "lang", Margin = new Thickness(0, 3, 0, 3) };
            var en = new RadioButton { Content = Strings.LanguageEnglish, GroupName = "lang", Margin = new Thickness(0, 3, 0, 3) };
            (settings.Language == "ko" ? ko : settings.Language == "en" ? en : auto).IsChecked = true;
            panel.Children.Add(auto); panel.Children.Add(ko); panel.Children.Add(en);

            var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0) };
            var ok = new Button { Content = Strings.SaveSettings, Padding = new Thickness(14, 3, 14, 3), IsDefault = true, Margin = new Thickness(0, 0, 6, 0) };
            var cancel = new Button { Content = Strings.Close, Padding = new Thickness(14, 3, 14, 3), IsCancel = true };
            buttons.Children.Add(ok); buttons.Children.Add(cancel);
            panel.Children.Add(buttons);
            w.Content = panel;

            ok.Click += delegate {
                string picked = ko.IsChecked == true ? "ko" : en.IsChecked == true ? "en" : "auto";
                bool changed = picked != settings.Language;
                settings.Language = picked;
                w.DialogResult = changed;
            };
            return w.ShowDialog() == true;
        }
    }
}
