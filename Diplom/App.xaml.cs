using System;
using System.IO;
using System.Windows;

namespace Diplom
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            if (File.Exists("theme.txt"))
            {
                try
                {
                    bool isDarkTheme = File.ReadAllText("theme.txt") == "True";
                    string themePath = isDarkTheme ? "Themes/DarkTheme.xaml" : "Themes/LightTheme.xaml";
                    Uri themeUri = new Uri(themePath, UriKind.Relative);
                    ResourceDictionary newTheme = new ResourceDictionary() { Source = themeUri };

                    Current.Resources.MergedDictionaries.Clear();
                    Current.Resources.MergedDictionaries.Add(newTheme);
                }
                catch { } 
            }

            if (File.Exists("session.txt"))
            {
                try
                {
                    string sessionData = File.ReadAllText("session.txt");
                    string[] parts = sessionData.Split('|');

                    if (parts.Length == 2)
                    {
                        int userId = int.Parse(parts[0]);
                        string roleName = parts[1];

                        MainWindow mainWindow = new MainWindow(userId, roleName);
                        mainWindow.Show();
                        return;
                    }
                }
                catch
                {
                    File.Delete("session.txt");
                }
            }

            LoginWindow loginWindow = new LoginWindow();
            loginWindow.Show();
        }
    }
}