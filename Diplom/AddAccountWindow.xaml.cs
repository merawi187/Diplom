using System;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Data.SqlClient;
using System.Windows;
using System.Windows.Interop;

namespace Diplom
{
    public partial class AddAccountWindow : Window
    {
        private int _userId;
        private string connectionString = @"Server=.;Database=HouseholdFinanceDB;Trusted_Connection=True;TrustServerCertificate=True;";
        private bool _isDarkTheme = false;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;

        public AddAccountWindow(int userId)
        {
            InitializeComponent();
            _userId = userId;

            if (File.Exists("theme.txt"))
            {
                _isDarkTheme = File.ReadAllText("theme.txt") == "True";
            }

            this.Loaded += Window_Loaded;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                int useImmersiveDarkMode = _isDarkTheme ? 1 : 0;

                int result = DwmSetWindowAttribute(hwnd, 20, ref useImmersiveDarkMode, sizeof(int));
                if (result != 0)
                {
                    DwmSetWindowAttribute(hwnd, 19, ref useImmersiveDarkMode, sizeof(int));
                }
            }
            catch { }
        }

        private void BtnSaveAccount_Click(object sender, RoutedEventArgs e)
        {
            string accountName = txtAccountName.Text.Trim();

            if (string.IsNullOrEmpty(accountName))
            {
                MessageBox.Show("Введите название счета.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!decimal.TryParse(txtInitialBalance.Text.Replace(".", ","), out decimal balance))
            {
                MessageBox.Show("Введите корректный начальный баланс.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string query = "INSERT INTO Accounts (UserId, AccountName, Balance) VALUES (@UserId, @AccountName, @Balance)";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserId", _userId);
                        cmd.Parameters.AddWithValue("@AccountName", accountName);
                        cmd.Parameters.AddWithValue("@Balance", balance);
                        cmd.ExecuteNonQuery();
                    }
                }

                MessageBox.Show("Счет успешно добавлен!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка базы данных: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}