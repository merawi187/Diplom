using System;
using System.Data;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;

namespace Diplom
{
    public partial class AddTransactionWindow : Window
    {
        private int _userId;
        private string connectionString = @"Server=.;Database=HouseholdFinanceDB;Trusted_Connection=True;TrustServerCertificate=True;";
        private decimal _currentAccountBalance = 0;
        private bool _isDarkTheme = false;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;

        public AddTransactionWindow(int userId)
        {
            InitializeComponent();
            _userId = userId;
            dpDate.SelectedDate = DateTime.Now;

            if (File.Exists("theme.txt"))
            {
                _isDarkTheme = File.ReadAllText("theme.txt") == "True";
            }

            this.Loaded += Window_Loaded;

            LoadAccounts();
            LoadCategories();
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

        private void LoadAccounts()
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                string query = "SELECT AccountId, AccountName FROM Accounts WHERE UserId = @UserId AND IsActive = 1";
                SqlDataAdapter adapter = new SqlDataAdapter(query, conn);
                adapter.SelectCommand.Parameters.AddWithValue("@UserId", _userId);
                DataTable dt = new DataTable();
                adapter.Fill(dt);
                cmbAccount.ItemsSource = dt.DefaultView;
            }
        }

        private void LoadCategories()
        {
            if (cmbType == null || cmbCategory == null) return;

            int typeId = cmbType.SelectedIndex == 0 ? 2 : 1;

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                string query = "SELECT CategoryId, CategoryName FROM Categories WHERE TypeId = @TypeId AND (UserId IS NULL OR UserId = @UserId)";
                SqlDataAdapter adapter = new SqlDataAdapter(query, conn);
                adapter.SelectCommand.Parameters.AddWithValue("@TypeId", typeId);
                adapter.SelectCommand.Parameters.AddWithValue("@UserId", _userId);
                DataTable dt = new DataTable();
                adapter.Fill(dt);
                cmbCategory.ItemsSource = dt.DefaultView;
            }
        }

        private void CmbType_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            LoadCategories();
        }

        private void CmbAccount_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbAccount.SelectedValue == null) return;
            int accountId = (int)cmbAccount.SelectedValue;

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string query = "SELECT Balance FROM Accounts WHERE AccountId = @AccountId";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@AccountId", accountId);
                        _currentAccountBalance = (decimal)cmd.ExecuteScalar();

                        txtAccountBalance.Text = $"Доступно: {_currentAccountBalance:N2} ₽";
                        txtAccountBalance.Foreground = _currentAccountBalance >= 0 ?
                            new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#27AE60")) :
                            new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#E74C3C"));
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (cmbAccount.SelectedValue == null || cmbCategory.SelectedValue == null || string.IsNullOrWhiteSpace(txtAmount.Text))
            {
                MessageBox.Show("Заполните счет, категорию и сумму!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!decimal.TryParse(txtAmount.Text.Replace(".", ","), out decimal amount) || amount <= 0)
            {
                MessageBox.Show("Введите корректную сумму больше нуля.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            bool isExpense = cmbType.SelectedIndex == 0;

            if (isExpense && amount > _currentAccountBalance)
            {
                MessageBox.Show($"Недостаточно средств на счете!\nДоступно: {_currentAccountBalance:N2} ₽\nПопытка списать: {amount:N2} ₽",
                                "Превышение лимита", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int accountId = (int)cmbAccount.SelectedValue;
            int categoryId = (int)cmbCategory.SelectedValue;
            DateTime date = dpDate.SelectedDate ?? DateTime.Now;
            string description = txtDescription.Text.Trim();
            decimal balanceChange = isExpense ? -amount : amount;

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                using (SqlTransaction sqlTrans = conn.BeginTransaction())
                {
                    try
                    {
                        string insertQuery = @"INSERT INTO Transactions (AccountId, CategoryId, Amount, TransactionDate, Description) 
                                               VALUES (@AccountId, @CategoryId, @Amount, @Date, @Description)";
                        using (SqlCommand cmd = new SqlCommand(insertQuery, conn, sqlTrans))
                        {
                            cmd.Parameters.AddWithValue("@AccountId", accountId);
                            cmd.Parameters.AddWithValue("@CategoryId", categoryId);
                            cmd.Parameters.AddWithValue("@Amount", amount);
                            cmd.Parameters.AddWithValue("@Date", date);
                            cmd.Parameters.AddWithValue("@Description", string.IsNullOrEmpty(description) ? DBNull.Value : (object)description);
                            cmd.ExecuteNonQuery();
                        }

                        string updateQuery = "UPDATE Accounts SET Balance = Balance + @Change WHERE AccountId = @AccountId";
                        using (SqlCommand cmd = new SqlCommand(updateQuery, conn, sqlTrans))
                        {
                            cmd.Parameters.AddWithValue("@Change", balanceChange);
                            cmd.Parameters.AddWithValue("@AccountId", accountId);
                            cmd.ExecuteNonQuery();
                        }

                        sqlTrans.Commit();
                        MessageBox.Show("Операция успешно сохранена!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                        this.Close();
                    }
                    catch (Exception ex)
                    {
                        sqlTrans.Rollback();
                        MessageBox.Show($"Ошибка при сохранении: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
        }
    }
}