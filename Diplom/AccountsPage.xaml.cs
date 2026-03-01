using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;

namespace Diplom
{
    public class AccountItem
    {
        public int AccountId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Balance { get; set; } = string.Empty;
        public string Currency { get; set; } = string.Empty;
    }

    public partial class AccountsPage : Page
    {
        private int _userId;
        private string connectionString = @"Server=localhost;Database=HouseholdFinanceDB;Trusted_Connection=True;TrustServerCertificate=True;";

        public AccountsPage(int userId)
        {
            InitializeComponent();
            _userId = userId;
        }

        private async void Page_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadAccountsAsync();
        }

        private async Task LoadAccountsAsync()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    await conn.OpenAsync();
                    // Загружаем только АКТИВНЫЕ счета
                    string query = "SELECT AccountId, AccountName, Balance, Currency FROM Accounts WHERE UserId = @UserId AND IsActive = 1 ORDER BY AccountId DESC";

                    List<AccountItem> list = new List<AccountItem>();

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserId", _userId);

                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                list.Add(new AccountItem
                                {
                                    AccountId = reader.GetInt32(0),
                                    Name = reader.GetString(1),
                                    Balance = reader.GetDecimal(2).ToString("N2") + " ₽",
                                    Currency = reader.GetString(3)
                                });
                            }
                        }
                    }
                    dgAccounts.ItemsSource = list;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки счетов: {ex.Message}");
            }
        }

        private void BtnAddAccount_Click(object sender, RoutedEventArgs e)
        {
            AddAccountWindow addAccountWin = new AddAccountWindow(_userId);
            addAccountWin.ShowDialog();

            _ = LoadAccountsAsync();
        }
        private void BtnEditAccount_Click(object sender, RoutedEventArgs e)
        {
            if (dgAccounts.SelectedItem is AccountItem selectedAccount)
            {
                EditAccountWindow editWin = new EditAccountWindow(selectedAccount.AccountId, selectedAccount.Name, _userId);
                editWin.ShowDialog();

                _ = LoadAccountsAsync();
            }
            else
            {
                MessageBox.Show("Пожалуйста, выберите счет из списка для переименования.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
        private async void BtnDeleteAccount_Click(object sender, RoutedEventArgs e)
        {
            if (dgAccounts.SelectedItem is AccountItem selectedAccount)
            {
                MessageBoxResult result = MessageBox.Show(
                    $"Вы уверены, что хотите удалить счет '{selectedAccount.Name}'?\nИстория транзакций по нему будет сохранена.",
                    "Подтверждение",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    try
                    {
                        using (SqlConnection conn = new SqlConnection(connectionString))
                        {
                            await conn.OpenAsync();
                            string query = "UPDATE Accounts SET IsActive = 0 WHERE AccountId = @AccountId AND UserId = @UserId";

                            using (SqlCommand cmd = new SqlCommand(query, conn))
                            {
                                cmd.Parameters.AddWithValue("@AccountId", selectedAccount.AccountId);
                                cmd.Parameters.AddWithValue("@UserId", _userId);
                                await cmd.ExecuteNonQueryAsync();
                            }
                        }

                        MessageBox.Show("Счет успешно удален (скрыт).", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                        await LoadAccountsAsync();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка при удалении: {ex.Message}");
                    }
                }
            }
            else
            {
                MessageBox.Show("Пожалуйста, выберите счет из списка для удаления.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}