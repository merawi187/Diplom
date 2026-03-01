using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using Microsoft.Data.SqlClient;

namespace Diplom
{
    public partial class MainWindow : Window
    {
        private int _userId;
        private string _roleName;
        private bool _isDarkTheme = false;
        private string connectionString = @"Server=.;Database=HouseholdFinanceDB;Trusted_Connection=True;TrustServerCertificate=True;";

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        public MainWindow(int userId, string roleName)
        {
            InitializeComponent();
            _userId = userId;
            _roleName = roleName;

            if (!string.IsNullOrEmpty(_roleName) && _roleName.Trim().Equals("Admin", StringComparison.OrdinalIgnoreCase))
            {
                btnNavAdmin.Visibility = Visibility.Visible;
            }

            if (File.Exists("theme.txt"))
            {
                _isDarkTheme = File.ReadAllText("theme.txt") == "True";
            }

            this.Loaded += MainWindow_Loaded;

            MainFrame.Navigate(new DashboardPage(_userId));
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            ApplyTheme();

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    await conn.OpenAsync();
                    string query = "SELECT Username FROM Users WHERE UserId = @UserId";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserId", _userId);
                        object result = await cmd.ExecuteScalarAsync();

                        if (result != null)
                        {
                            txtCurrentUsername.Text = $"Логин: {result.ToString()}";

                            bool isAdmin = _roleName.Trim().Equals("Admin", StringComparison.OrdinalIgnoreCase);
                            txtCurrentRole.Text = isAdmin ? "👑 Администратор" : "👤 Пользователь";
                        }
                    }
                }
            }
            catch { } 
        }

        private void BtnToggleTheme_Click(object sender, RoutedEventArgs e)
        {
            _isDarkTheme = !_isDarkTheme;
            ApplyTheme();
            File.WriteAllText("theme.txt", _isDarkTheme.ToString());
        }

        private void ApplyTheme()
        {
            string themePath = _isDarkTheme ? "Themes/DarkTheme.xaml" : "Themes/LightTheme.xaml";
            Uri themeUri = new Uri(themePath, UriKind.Relative);
            ResourceDictionary newTheme = new ResourceDictionary() { Source = themeUri };

            Application.Current.Resources.MergedDictionaries.Clear();
            Application.Current.Resources.MergedDictionaries.Add(newTheme);

            try
            {
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                int useImmersiveDarkMode = _isDarkTheme ? 1 : 0;

                int result = DwmSetWindowAttribute(hwnd, 20, ref useImmersiveDarkMode, sizeof(int));
                if (result != 0) DwmSetWindowAttribute(hwnd, 19, ref useImmersiveDarkMode, sizeof(int));
            }
            catch { }
        }

        private void BtnNavDashboard_Click(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new DashboardPage(_userId));
        }

        private void BtnNavCategories_Click(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new CategoriesPage(_userId));
        }

        private void BtnNavTransactions_Click(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new TransactionsPage(_userId));
        }

        private void BtnNavAccounts_Click(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new AccountsPage(_userId));
        }

        private void BtnNavAdmin_Click(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new UsersAdminPage(_userId));
        }

        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            if (File.Exists("session.txt")) File.Delete("session.txt");

            LoginWindow loginWindow = new LoginWindow();
            loginWindow.Show();
            this.Close();
        }
    }
}