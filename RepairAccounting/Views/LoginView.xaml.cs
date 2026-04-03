using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows;
using RepairAccounting.Connection;
using RepairAccounting.Models;

namespace RepairAccounting.Views
{
    public partial class LoginView : Window
    {
        public LoginView()
        {
            InitializeComponent();
        }

        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            string login = txtLogin.Text.Trim();
            string password = txtPassword.Password;

            if (string.IsNullOrEmpty(login))
            {
                ShowError("Введите логин");
                return;
            }

            if (string.IsNullOrEmpty(password))
            {
                ShowError("Введите пароль");
                return;
            }

            try
            {
                if (Connect.db.Database.Connection.State != ConnectionState.Open)
                    Connect.db.Database.Connection.Open();

                string query = @"
                    SELECT u.ID, u.Login, u.Password, u.LastName, u.FirstName, u.MiddleName, 
                           u.Email, u.Phone, u.RoleID, u.IsActive, u.CreatedAt, u.LastLogin,
                           r.Name AS RoleName
                    FROM Users u
                    LEFT JOIN Roles r ON u.RoleID = r.ID
                    WHERE u.Login = @Login";

                using (SqlCommand cmd = new SqlCommand(query, Connect.db.Database.Connection as SqlConnection))
                {
                    cmd.Parameters.AddWithValue("@Login", login);

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            string storedPassword = reader["Password"].ToString();
                            bool isActive = Convert.ToBoolean(reader["IsActive"]);
                            int userId = Convert.ToInt32(reader["ID"]);
                            string roleName = reader["RoleName"]?.ToString() ?? "Клиент";

                            if (!isActive)
                            {
                                ShowError("Учетная запись заблокирована");
                                return;
                            }

                            if (storedPassword == password)
                            {
                                User user = new User
                                {
                                    ID = userId,
                                    Login = reader["Login"].ToString(),
                                    Password = storedPassword,
                                    LastName = reader["LastName"].ToString(),
                                    FirstName = reader["FirstName"].ToString(),
                                    MiddleName = reader["MiddleName"]?.ToString(),
                                    Email = reader["Email"].ToString(),
                                    Phone = reader["Phone"]?.ToString(),
                                    RoleID = Convert.ToInt32(reader["RoleID"]),
                                    RoleName = roleName,
                                    IsActive = isActive,
                                    CreatedAt = Convert.ToDateTime(reader["CreatedAt"]),
                                    LastLogin = reader["LastLogin"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["LastLogin"])
                                };

                                App.CurrentUser = user;

                                reader.Close();

                                string updateQuery = "UPDATE Users SET LastLogin = GETDATE() WHERE ID = @UserID";
                                using (SqlCommand updateCmd = new SqlCommand(updateQuery, Connect.db.Database.Connection as SqlConnection))
                                {
                                    updateCmd.Parameters.AddWithValue("@UserID", userId);
                                    updateCmd.ExecuteNonQuery();
                                }

                                MainWindow mainWindow = new MainWindow();
                                mainWindow.Show();
                                this.Close();
                            }
                            else
                            {
                                reader.Close();
                                ShowError("Неверный логин или пароль");
                            }
                        }
                        else
                        {
                            ShowError("Пользователь не найден");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Ошибка входа: {ex.ToString()}");
            }
            finally
            {
                if (Connect.db.Database.Connection.State == ConnectionState.Open)
                    Connect.db.Database.Connection.Close();
            }
        }

        private void BtnRegister_Click(object sender, RoutedEventArgs e)
        {
            RegisterView registerView = new RegisterView();
            registerView.Show();
            this.Close();
        }

        private void ShowError(string message)
        {
            txtError.Text = message;
            txtError.Visibility = Visibility.Visible;
        }
    }
}