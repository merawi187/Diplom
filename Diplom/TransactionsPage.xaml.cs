using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Text;
using Microsoft.Data.SqlClient;
using Microsoft.Win32;
using System.Windows;
using System.Windows.Controls;

namespace Diplom
{
    public class FullTransactionItem
    {
        public int TransactionId { get; set; }
        public string Date { get; set; } = string.Empty;
        public string Account { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string Amount { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
    }

    public partial class TransactionsPage : Page
    {
        private int _userId;
        private string connectionString = @"Server=.;Database=HouseholdFinanceDB;Trusted_Connection=True;TrustServerCertificate=True;";

        public TransactionsPage(int userId)
        {
            InitializeComponent();
            _userId = userId;

            LoadFilterCategories();
            LoadTransactions();
        }

        private void LoadFilterCategories()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    string query = "SELECT CategoryId, CategoryName FROM Categories WHERE UserId IS NULL OR UserId = @UserId";
                    SqlDataAdapter adapter = new SqlDataAdapter(query, conn);
                    adapter.SelectCommand.Parameters.AddWithValue("@UserId", _userId);
                    DataTable dt = new DataTable();
                    adapter.Fill(dt);

                    cmbCategoryFilter.ItemsSource = dt.DefaultView;
                }
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private void LoadTransactions(DateTime? startDate = null, DateTime? endDate = null, int? categoryId = null)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string query = @"SELECT t.TransactionId, t.TransactionDate, a.AccountName, c.CategoryName, t.Amount, ty.TypeName, t.Description
                                     FROM Transactions t
                                     JOIN Accounts a ON t.AccountId = a.AccountId
                                     JOIN Categories c ON t.CategoryId = c.CategoryId
                                     JOIN TransactionTypes ty ON c.TypeId = ty.TypeId
                                     WHERE a.UserId = @UserId ";

                    if (startDate.HasValue) query += " AND t.TransactionDate >= @StartDate";
                    if (endDate.HasValue) query += " AND t.TransactionDate <= @EndDate";
                    if (categoryId.HasValue) query += " AND t.CategoryId = @CategoryId";

                    query += " ORDER BY t.TransactionDate DESC";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserId", _userId);

                        if (startDate.HasValue) cmd.Parameters.AddWithValue("@StartDate", startDate.Value.Date);
                        if (endDate.HasValue) cmd.Parameters.AddWithValue("@EndDate", endDate.Value.Date.AddDays(1).AddSeconds(-1));
                        if (categoryId.HasValue) cmd.Parameters.AddWithValue("@CategoryId", categoryId.Value);

                        List<FullTransactionItem> list = new List<FullTransactionItem>();
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                list.Add(new FullTransactionItem
                                {
                                    TransactionId = reader.GetInt32(0),
                                    Date = reader.GetDateTime(1).ToString("dd.MM.yyyy"),
                                    Account = reader.GetString(2),
                                    Category = reader.GetString(3),
                                    Amount = reader.GetDecimal(4).ToString("N2") + " ₽",
                                    Type = reader.GetString(5),
                                    Description = reader.IsDBNull(6) ? "" : reader.GetString(6)
                                });
                            }
                        }
                        dgAllTransactions.ItemsSource = list;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки транзакций: {ex.Message}");
            }
        }

        private void BtnApplyFilter_Click(object sender, RoutedEventArgs e)
        {
            DateTime? start = dpStartDate.SelectedDate;
            DateTime? end = dpEndDate.SelectedDate;
            int? catId = cmbCategoryFilter.SelectedValue != null ? (int)cmbCategoryFilter.SelectedValue : (int?)null;

            LoadTransactions(start, end, catId);
        }

        private void BtnResetFilter_Click(object sender, RoutedEventArgs e)
        {
            dpStartDate.SelectedDate = null;
            dpEndDate.SelectedDate = null;
            cmbCategoryFilter.SelectedItem = null;

            LoadTransactions();
        }

        private async void BtnDeleteTransaction_Click(object sender, RoutedEventArgs e)
        {
            if (dgAllTransactions.SelectedItem is FullTransactionItem selectedTrans)
            {
                MessageBoxResult result = MessageBox.Show(
                    $"Вы уверены, что хотите удалить эту операцию на сумму {selectedTrans.Amount}?\nСредства будут возвращены на баланс счета.",
                    "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    try
                    {
                        using (SqlConnection conn = new SqlConnection(connectionString))
                        {
                            await conn.OpenAsync();
                            using (SqlTransaction sqlTrans = conn.BeginTransaction())
                            {
                                try
                                {
                                    string getQuery = "SELECT t.Amount, t.AccountId, c.TypeId FROM Transactions t JOIN Categories c ON t.CategoryId = c.CategoryId WHERE t.TransactionId = @TransactionId";
                                    decimal amount = 0; int accountId = 0; int typeId = 0;

                                    using (SqlCommand cmd = new SqlCommand(getQuery, conn, sqlTrans))
                                    {
                                        cmd.Parameters.AddWithValue("@TransactionId", selectedTrans.TransactionId);
                                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                                        {
                                            if (await reader.ReadAsync())
                                            {
                                                amount = reader.GetDecimal(0);
                                                accountId = reader.GetInt32(1);
                                                typeId = reader.GetInt32(2);
                                            }
                                        }
                                    }

                                    decimal balanceChange = (typeId == 2) ? amount : -amount;
                                    string updateQuery = "UPDATE Accounts SET Balance = Balance + @Change WHERE AccountId = @AccountId";
                                    using (SqlCommand cmd = new SqlCommand(updateQuery, conn, sqlTrans))
                                    {
                                        cmd.Parameters.AddWithValue("@Change", balanceChange);
                                        cmd.Parameters.AddWithValue("@AccountId", accountId);
                                        await cmd.ExecuteNonQueryAsync();
                                    }

                                    string deleteQuery = "DELETE FROM Transactions WHERE TransactionId = @TransactionId";
                                    using (SqlCommand cmd = new SqlCommand(deleteQuery, conn, sqlTrans))
                                    {
                                        cmd.Parameters.AddWithValue("@TransactionId", selectedTrans.TransactionId);
                                        await cmd.ExecuteNonQueryAsync();
                                    }

                                    sqlTrans.Commit();
                                    MessageBox.Show("Операция успешно удалена, баланс пересчитан.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                                    BtnApplyFilter_Click(null, null);
                                }
                                catch (Exception ex)
                                {
                                    sqlTrans.Rollback();
                                    MessageBox.Show($"Ошибка при удалении: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                                }
                            }
                        }
                    }
                    catch (Exception ex) { MessageBox.Show($"Ошибка подключения к БД: {ex.Message}"); }
                }
            }
            else { MessageBox.Show("Пожалуйста, выделите нужную операцию в таблице.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning); }
        }

        private void BtnExport_Click(object sender, RoutedEventArgs e)
        {
            if (dgAllTransactions.Items.Count == 0)
            {
                MessageBox.Show("Нет данных для экспорта.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            SaveFileDialog saveFileDialog = new SaveFileDialog
            {
                Filter = "CSV файл (*.csv)|*.csv",
                FileName = $"Отчет_Транзакции_{DateTime.Now:yyyyMMdd}.csv",
                Title = "Экспорт отчета в Excel"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                try
                {
                    StringBuilder csvContent = new StringBuilder();

                    csvContent.AppendLine("Дата;Счет;Категория;Сумма;Тип;Комментарий");

                    var items = dgAllTransactions.ItemsSource as List<FullTransactionItem>;
                    if (items != null)
                    {
                        foreach (var item in items)
                        {
                            string cleanAmount = item.Amount.Replace(" ₽", "").Trim();

                            csvContent.AppendLine($"{item.Date};{item.Account};{item.Category};{cleanAmount};{item.Type};{item.Description}");
                        }
                    }

                    File.WriteAllText(saveFileDialog.FileName, csvContent.ToString(), new UTF8Encoding(true));

                    MessageBox.Show("Отчет успешно сохранен!\nТеперь вы можете открыть его в Excel.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при сохранении файла: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }
}