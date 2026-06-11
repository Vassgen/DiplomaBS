using System.Windows;
using System.Windows.Media;
using Newtonsoft.Json;
using System.IO;
using BusinessSimulator.Models;

namespace BusinessSimulator
{
    public static class ThemeService
    {
        private const string SaveFile = "save.json";

        public static void ToggleTheme(Window window)
        {
            var isDark = GetCurrentTheme(window) == Theme.Dark;
            ApplyTheme(window, isDark ? Theme.Light : Theme.Dark);
            SaveTheme(isDark ? Theme.Light : Theme.Dark);
        }

        public static void ApplySavedTheme(Window window)
        {
            var theme = LoadSavedTheme() ?? Theme.Light;
            ApplyTheme(window, theme);
        }

        private static void ApplyTheme(Window window, Theme theme)
        {
            if (theme == Theme.Dark)
            {
                window.Resources["BackgroundBrush"] = new SolidColorBrush(Color.FromRgb(30, 30, 45));
                window.Resources["PanelBrush"] = new SolidColorBrush(Color.FromRgb(45, 45, 60));
                window.Resources["TextBrush"] = new SolidColorBrush(Colors.White);
                if (window.FindName("ThemeButton") is System.Windows.Controls.Button btn)
                    btn.Content = "🌙";
            }
            else
            {
                window.Resources["BackgroundBrush"] = new SolidColorBrush(Colors.White);
                window.Resources["PanelBrush"] = new SolidColorBrush(Color.FromRgb(240, 240, 240));
                window.Resources["TextBrush"] = new SolidColorBrush(Colors.Black);
                if (window.FindName("ThemeButton") is System.Windows.Controls.Button btn)
                    btn.Content = "☀";
            }
        }

        private enum Theme { Light, Dark }

        private static Theme? LoadSavedTheme()
        {
            if (!File.Exists(SaveFile)) return null;
            var data = JsonConvert.DeserializeObject<Models.SaveData>(File.ReadAllText(SaveFile));
            return data?.IsDarkTheme == true ? Theme.Dark : Theme.Light;
        }

        private static void SaveTheme(Theme theme)
        {
            Models.SaveData data;
            if (File.Exists(SaveFile))
                data = JsonConvert.DeserializeObject<Models.SaveData>(File.ReadAllText(SaveFile));
            else
                data = new Models.SaveData();
            data.IsDarkTheme = theme == Theme.Dark;
            File.WriteAllText(SaveFile, JsonConvert.SerializeObject(data));
        }

        private static Theme GetCurrentTheme(Window w) =>
            ((SolidColorBrush)w.Resources["BackgroundBrush"]).Color == Colors.White ? Theme.Light : Theme.Dark;
    }
}