using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;

namespace Diplom
{
    public class CategoryItem
    {
        public int CategoryId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string TypeName { get; set; } = string.Empty;
        public string Ownership { get; set; } = string.Empty;
        public bool IsSystem { get; set; }
    }

    public partial class CategoriesPage : Page
    {
        private int _userId;
        private string connectionString = @"Server=.;Database=HouseholdFinanceDB;Trusted_Connection=True;TrustServerCertificate=True;";

        public CategoriesPage(int userId)
        {
            InitializeComponent();
            _userId = userId;
        }

        private async void Page_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadCategoriesAsync();
        }

        private async Task LoadCategoriesAsync()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    await conn.OpenAsync();

                    string query = @"
                        SELECT c.CategoryId, c.CategoryName, ty.TypeName, 
                               CASE WHEN c.UserId IS NULL THEN 1 ELSE 0 END AS IsSystem
                        FROM Categories c
                        JOIN TransactionTypes ty ON c.TypeId = ty.TypeId
                        WHERE c.UserId IS NULL OR c.UserId = @UserId
                        ORDER BY ty.TypeName, IsSystem DESC, c.CategoryName";

                    List<CategoryItem> list = new List<CategoryItem>();

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserId", _userId);
                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                bool isSystem = reader.GetInt32(3) == 1;
                                list.Add(new CategoryItem
                                {
                                    CategoryId = reader.GetInt32(0),
                                    Name = reader.GetString(1),
                                    TypeName = reader.GetString(2),
                                    IsSystem = isSystem,
                                    Ownership = isSystem ? "Общая (Системная)" : "Личная"
                                });
                            }
                        }
                    }
                    dgCategories.ItemsSource = list;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки категорий: {ex.Message}");
            }
        }

        private async void BtnAddCategory_Click(object sender, RoutedEventArgs e)
        {
            string categoryName = txtCategoryName.Text.Trim();

            if (string.IsNullOrEmpty(categoryName))
            {
                MessageBox.Show("Введите название категории.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int typeId = cmbCategoryType.SelectedIndex == 0 ? 2 : 1;

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    await conn.OpenAsync();

                    string checkQuery = "SELECT COUNT(*) FROM Categories WHERE CategoryName = @Name AND (UserId = @UserId OR UserId IS NULL) AND TypeId = @TypeId";
                    using (SqlCommand checkCmd = new SqlCommand(checkQuery, conn))
                    {
                        checkCmd.Parameters.AddWithValue("@Name", categoryName);
                        checkCmd.Parameters.AddWithValue("@UserId", _userId);
                        checkCmd.Parameters.AddWithValue("@TypeId", typeId);

                        int exists = (int)await checkCmd.ExecuteScalarAsync();
                        if (exists > 0)
                        {
                            MessageBox.Show("Категория с таким названием уже существует!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }
                    }

                    string insertQuery = "INSERT INTO Categories (CategoryName, TypeId, UserId) VALUES (@Name, @TypeId, @UserId)";
                    using (SqlCommand cmd = new SqlCommand(insertQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@Name", categoryName);
                        cmd.Parameters.AddWithValue("@TypeId", typeId);
                        cmd.Parameters.AddWithValue("@UserId", _userId);
                        await cmd.ExecuteNonQueryAsync();
                    }
                }

                txtCategoryName.Text = "";
                MessageBox.Show("Категория успешно добавлена!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                await LoadCategoriesAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения: {ex.Message}");
            }
        }

        private async void BtnDeleteCategory_Click(object sender, RoutedEventArgs e)
        {
            if (dgCategories.SelectedItem is CategoryItem selectedCategory)
            {
                if (selectedCategory.IsSystem)
                {
                    MessageBox.Show("Базовые (системные) категории удалять нельзя. Вы можете удалять только созданные вами личные категории.",
                                    "Запрещено", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                MessageBoxResult result = MessageBox.Show(
                    $"Вы уверены, что хотите удалить категорию '{selectedCategory.Name}'?\nЕсли по ней уже есть операции, удалить её не получится.",
                    "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    try
                    {
                        using (SqlConnection conn = new SqlConnection(connectionString))
                        {
                            await conn.OpenAsync();
                            string deleteQuery = "DELETE FROM Categories WHERE CategoryId = @CategoryId AND UserId = @UserId";
                            using (SqlCommand cmd = new SqlCommand(deleteQuery, conn))
                            {
                                cmd.Parameters.AddWithValue("@CategoryId", selectedCategory.CategoryId);
                                cmd.Parameters.AddWithValue("@UserId", _userId);
                                await cmd.ExecuteNonQueryAsync();
                            }
                        }
                        MessageBox.Show("Категория удалена.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                        await LoadCategoriesAsync();
                    }
                    catch (SqlException sqlEx)
                    {
                        if (sqlEx.Number == 547)
                        {
                            MessageBox.Show("Невозможно удалить эту категорию, так как вы уже использовали её в своих операциях (транзакциях).\nСначала удалите операции с этой категорией.",
                                            "Ошибка удаления", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                        else
                        {
                            MessageBox.Show($"Ошибка БД: {sqlEx.Message}");
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка: {ex.Message}");
                    }
                }
            }
            else
            {
                MessageBox.Show("Пожалуйста, выделите категорию в списке.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}