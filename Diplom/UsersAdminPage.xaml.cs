using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;

namespace Diplom
{
    public class UserItem
    {
        public int UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string RoleName { get; set; } = string.Empty;
    }

    public partial class UsersAdminPage : Page
    {
        private int _currentAdminId;
        private string connectionString = @"Server=.;Database=HouseholdFinanceDB;Trusted_Connection=True;TrustServerCertificate=True;";

        public UsersAdminPage(int currentAdminId)
        {
            InitializeComponent();
            _currentAdminId = currentAdminId;
        }

        private async void Page_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadUsersAsync();
        }

        private async Task LoadUsersAsync()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    await conn.OpenAsync();
                    string query = @"
                        SELECT u.UserId, u.Username, r.RoleName 
                        FROM Users u
                        JOIN Roles r ON u.RoleId = r.RoleId
                        ORDER BY r.RoleName, u.Username";

                    List<UserItem> list = new List<UserItem>();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                list.Add(new UserItem
                                {
                                    UserId = reader.GetInt32(0),
                                    Username = reader.GetString(1),
                                    RoleName = reader.GetString(2)
                                });
                            }
                        }
                    }
                    dgUsers.ItemsSource = list;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки пользователей: {ex.Message}");
            }
        }

        private async void BtnChangeRole_Click(object sender, RoutedEventArgs e)
        {
            if (dgUsers.SelectedItem is UserItem selectedUser)
            {
                if (selectedUser.UserId == _currentAdminId)
                {
                    MessageBox.Show("Вы не можете изменить роль самому себе!", "Защита", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                string newRole = cmbRoles.Text; 

                try
                {
                    using (SqlConnection conn = new SqlConnection(connectionString))
                    {
                        await conn.OpenAsync();
                        string updateQuery = @"
                            UPDATE Users 
                            SET RoleId = (SELECT RoleId FROM Roles WHERE RoleName = @NewRole) 
                            WHERE UserId = @UserId";

                        using (SqlCommand cmd = new SqlCommand(updateQuery, conn))
                        {
                            cmd.Parameters.AddWithValue("@NewRole", newRole);
                            cmd.Parameters.AddWithValue("@UserId", selectedUser.UserId);
                            await cmd.ExecuteNonQueryAsync();
                        }
                    }

                    MessageBox.Show($"Роль пользователя {selectedUser.Username} успешно изменена на {newRole}!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                    await LoadUsersAsync();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при смене роли: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            else
            {
                MessageBox.Show("Пожалуйста, выберите пользователя из списка.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}