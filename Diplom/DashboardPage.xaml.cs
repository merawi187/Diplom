using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;
using LiveCharts;
using LiveCharts.Wpf;

namespace Diplom
{
    public class TransactionItem
    {
        public string Date { get; set; } = string.Empty;
        public string Account { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string Amount { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
    }

    public partial class DashboardPage : Page
    {
        private int _userId;
        private string connectionString = @"Server=.;Database=HouseholdFinanceDB;Trusted_Connection=True;TrustServerCertificate=True;";

        public DashboardPage(int userId)
        {
            InitializeComponent();
            _userId = userId;
        }

        private async void Page_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadDashboardDataAsync();
        }

        private async Task LoadDashboardDataAsync()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    await conn.OpenAsync();

                    string balanceQuery = "SELECT ISNULL(SUM(Balance), 0) FROM Accounts WHERE UserId = @UserId AND IsActive = 1";
                    using (SqlCommand cmd = new SqlCommand(balanceQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserId", _userId);
                        object? result = await cmd.ExecuteScalarAsync();
                        decimal val = (result != null && result != DBNull.Value) ? Convert.ToDecimal(result) : 0m;
                        txtTotalBalance.Text = $"{val:N2} ₽";
                    }

                    string incomeQuery = @"SELECT ISNULL(SUM(t.Amount), 0) FROM Transactions t JOIN Categories c ON t.CategoryId = c.CategoryId JOIN Accounts a ON t.AccountId = a.AccountId WHERE a.UserId = @UserId AND c.TypeId = 1 AND MONTH(t.TransactionDate) = MONTH(GETDATE()) AND YEAR(t.TransactionDate) = YEAR(GETDATE())";
                    using (SqlCommand cmd = new SqlCommand(incomeQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserId", _userId);
                        object? result = await cmd.ExecuteScalarAsync();
                        decimal val = (result != null && result != DBNull.Value) ? Convert.ToDecimal(result) : 0m;
                        txtTotalIncome.Text = $"+ {val:N2} ₽";
                    }

                    string expenseQuery = @"SELECT ISNULL(SUM(t.Amount), 0) FROM Transactions t JOIN Categories c ON t.CategoryId = c.CategoryId JOIN Accounts a ON t.AccountId = a.AccountId WHERE a.UserId = @UserId AND c.TypeId = 2 AND MONTH(t.TransactionDate) = MONTH(GETDATE()) AND YEAR(t.TransactionDate) = YEAR(GETDATE())";
                    using (SqlCommand cmd = new SqlCommand(expenseQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserId", _userId);
                        object? result = await cmd.ExecuteScalarAsync();
                        decimal val = (result != null && result != DBNull.Value) ? Convert.ToDecimal(result) : 0m;
                        txtTotalExpense.Text = $"- {val:N2} ₽";
                    }

                    string chartQuery = @"
                        SELECT c.CategoryName, SUM(t.Amount) 
                        FROM Transactions t 
                        JOIN Categories c ON t.CategoryId = c.CategoryId 
                        JOIN Accounts a ON t.AccountId = a.AccountId
                        WHERE a.UserId = @UserId 
                        AND c.TypeId = 2 
                        AND MONTH(t.TransactionDate) = MONTH(GETDATE()) 
                        AND YEAR(t.TransactionDate) = YEAR(GETDATE())
                        GROUP BY c.CategoryName";

                    SeriesCollection pieSeries = new SeriesCollection();
                    using (SqlCommand cmd = new SqlCommand(chartQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserId", _userId);
                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                pieSeries.Add(new PieSeries
                                {
                                    Title = reader.GetString(0),
                                    Values = new ChartValues<decimal> { reader.GetDecimal(1) },
                                    DataLabels = true
                                });
                            }
                        }
                    }
                    pieChartExpenses.Series = pieSeries;

                    string transQuery = @"SELECT TOP 15 t.TransactionDate, a.AccountName, c.CategoryName, t.Amount, ty.TypeName FROM Transactions t JOIN Accounts a ON t.AccountId = a.AccountId JOIN Categories c ON t.CategoryId = c.CategoryId JOIN TransactionTypes ty ON c.TypeId = ty.TypeId WHERE a.UserId = @UserId ORDER BY t.TransactionDate DESC";
                    List<TransactionItem> recentTransactions = new List<TransactionItem>();
                    using (SqlCommand cmd = new SqlCommand(transQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserId", _userId);
                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                recentTransactions.Add(new TransactionItem
                                {
                                    Date = reader.GetDateTime(0).ToString("dd.MM.yyyy"),
                                    Account = reader.GetString(1),
                                    Category = reader.GetString(2),
                                    Amount = reader.GetDecimal(3).ToString("N2") + " ₽",
                                    Type = reader.GetString(4)
                                });
                            }
                        }
                    }
                    dgRecentTransactions.ItemsSource = recentTransactions;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}");
            }
        }
        private void BtnAddAccount_Click(object sender, RoutedEventArgs e)
        {
            AddAccountWindow addAccountWin = new AddAccountWindow(_userId);
            addAccountWin.ShowDialog();
            _ = LoadDashboardDataAsync();
        }

        private void BtnAddTransaction_Click(object sender, RoutedEventArgs e)
        {
            AddTransactionWindow addTransWin = new AddTransactionWindow(_userId);
            addTransWin.ShowDialog();
            _ = LoadDashboardDataAsync();
        }
    }
}