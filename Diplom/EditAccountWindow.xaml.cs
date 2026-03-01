using System;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Data.SqlClient;
using System.Windows;
using System.Windows.Interop;

namespace Diplom
{
    public partial class EditAccountWindow : Window
    {
        private int _accountId;
        private int _userId;
        private string connectionString = @"Server=.;Database=HouseholdFinanceDB;Trusted_Connection=True;TrustServerCertificate=True;";
        private bool _isDarkTheme = false;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        public EditAccountWindow(int accountId, string currentName, int userId)
        {
            InitializeComponent();

            _accountId = accountId;
            _userId = userId;

            txtAccountName.Text = currentName;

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
                if (result != 0) DwmSetWindowAttribute(hwnd, 19, ref useImmersiveDarkMode, sizeof(int));
            }
            catch { }
        }

        private async void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            string newName = txtAccountName.Text.Trim();

            if (string.IsNullOrEmpty(newName))
            {
                MessageBox.Show("Название счета не может быть пустым.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    await conn.OpenAsync();
                    string query = "UPDATE Accounts SET AccountName = @Name WHERE AccountId = @AccountId AND UserId = @UserId";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Name", newName);
                        cmd.Parameters.AddWithValue("@AccountId", _accountId);
                        cmd.Parameters.AddWithValue("@UserId", _userId);
                        await cmd.ExecuteNonQueryAsync();
                    }
                }

                MessageBox.Show("Название счета успешно обновлено!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}