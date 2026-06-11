using Newtonsoft.Json;
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace BusinessSimulator
{
    public partial class LoginWindow : Window
    {
        private const string SaveFilePath = "save.json";
        private bool _isDarkTheme = false;

        public LoginWindow()
        {
            InitializeComponent();
            LoadSavedState();
        }

        private void LoadSavedState()
        {
            if (File.Exists(SaveFilePath))
            {
                var saveData = JsonConvert.DeserializeObject<Models.SaveData>(File.ReadAllText(SaveFilePath));
                if (saveData != null)
                {
                    ContinueButton.Visibility = Visibility.Visible;
                    _isDarkTheme = saveData.IsDarkTheme;
                    ApplyTheme();

                    if (!string.IsNullOrEmpty(saveData.BusinessType))
                    {
                        switch (saveData.BusinessType)
                        {
                            case "Cafe":
                                BusinessTypeComboBox.SelectedIndex = 0;
                                break;
                            case "ClothingStore":
                                BusinessTypeComboBox.SelectedIndex = 1;
                                break;
                            case "ITCompany":
                                BusinessTypeComboBox.SelectedIndex = 2;
                                break;
                        }
                    }
                }
            }
        }

        private void ApplyTheme()
        {
            if (_isDarkTheme)
            {
                MainBorder.Background = new SolidColorBrush(Color.FromRgb(30, 30, 45));
                TitleBar.Background = new SolidColorBrush(Color.FromRgb(45, 45, 60));
                TitleText.Foreground = new SolidColorBrush(Colors.White);

                BusinessTypeComboBox.Background = new SolidColorBrush(Color.FromRgb(60, 60, 75));
                BusinessTypeComboBox.BorderBrush = new SolidColorBrush(Color.FromRgb(58, 143, 191));
                BusinessTypeComboBox.Foreground = new SolidColorBrush(Colors.Black);
                BusinessTypeComboBox.BorderThickness = new Thickness(1);

                foreach (ComboBoxItem item in BusinessTypeComboBox.Items)
                {
                    item.Background = new SolidColorBrush(Color.FromRgb(60, 60, 75));
                    item.Foreground = new SolidColorBrush(Colors.Black);
                }

                ThemeButton.Content = "🌙";
            }
            else
            {
                MainBorder.Background = new SolidColorBrush(Colors.White);
                TitleBar.Background = new SolidColorBrush(Color.FromRgb(74, 144, 226));
                TitleText.Foreground = new SolidColorBrush(Color.FromRgb(51, 51, 51));

                BusinessTypeComboBox.Background = new SolidColorBrush(Colors.White);
                BusinessTypeComboBox.BorderBrush = new SolidColorBrush(Color.FromRgb(74, 144, 226));
                BusinessTypeComboBox.Foreground = new SolidColorBrush(Color.FromRgb(51, 51, 51));
                BusinessTypeComboBox.BorderThickness = new Thickness(1);

                foreach (ComboBoxItem item in BusinessTypeComboBox.Items)
                {
                    item.Background = new SolidColorBrush(Colors.White);
                    item.Foreground = new SolidColorBrush(Color.FromRgb(51, 51, 51));
                }

                ThemeButton.Content = "☀";
            }
        }

        private void SaveTheme()
        {
            try
            {
                Models.SaveData saveData;
                if (File.Exists(SaveFilePath))
                {
                    saveData = JsonConvert.DeserializeObject<Models.SaveData>(File.ReadAllText(SaveFilePath));
                    if (saveData == null) saveData = new Models.SaveData();
                }
                else
                {
                    saveData = new Models.SaveData();
                }
                saveData.IsDarkTheme = _isDarkTheme;
                File.WriteAllText(SaveFilePath, JsonConvert.SerializeObject(saveData));
            }
            catch { }
        }

        private void SaveState(string businessType)
        {
            Models.SaveData saveData;
            if (File.Exists(SaveFilePath))
            {
                saveData = JsonConvert.DeserializeObject<Models.SaveData>(File.ReadAllText(SaveFilePath));
                if (saveData == null) saveData = new Models.SaveData();
            }
            else
            {
                saveData = new Models.SaveData();
            }
            saveData.BusinessType = businessType;
            saveData.IsDarkTheme = _isDarkTheme;
            File.WriteAllText(SaveFilePath, JsonConvert.SerializeObject(saveData));
        }

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
                DragMove();
        }

        private void ThemeButton_Click(object sender, RoutedEventArgs e)
        {
            _isDarkTheme = !_isDarkTheme;
            ApplyTheme();
            SaveTheme();
        }

        private void MinimizeButton_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
        private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();

        private void ContinueButton_Click(object sender, RoutedEventArgs e)
        {
            MainWindow.ForceNewGame = false;
            var mainWindow = new MainWindow();
            Application.Current.MainWindow = mainWindow;
            mainWindow.Show();
            Close();
        }

        private void StartButton_Click(object sender, RoutedEventArgs e)
        {
            string selectedBusiness = "";
            switch (BusinessTypeComboBox.SelectedIndex)
            {
                case 0: selectedBusiness = "Cafe"; break;
                case 1: selectedBusiness = "ClothingStore"; break;
                case 2: selectedBusiness = "ITCompany"; break;
            }

            if (!string.IsNullOrEmpty(selectedBusiness))
            {
                SaveState(selectedBusiness);
                MainWindow.ForceNewGame = true;
                var mainWindow = new MainWindow();
                Application.Current.MainWindow = mainWindow;
                mainWindow.Show();
                Close();
            }
            else
            {
                MessageBox.Show("Выберите бизнес!");
            }
        }

        private void ExitButton_Click(object sender, RoutedEventArgs e) => Close();
    }
}