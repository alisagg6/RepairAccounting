using System;
using System.Linq;
using System.Windows;
using RepairAccounting.Connection;

namespace RepairAccounting.Views
{
    public partial class RegisterView : Window
    {
        public RegisterView()
        {
            InitializeComponent();
        }

        private void BtnRegister_Click(object sender, RoutedEventArgs e)
        {
            string login = txtLogin.Text.Trim();
            string password = txtPassword.Password;
            string confirmPassword = txtConfirmPassword.Password;
            string email = txtEmail.Text.Trim();
            string lastName = txtLastName.Text.Trim();
            string firstName = txtFirstName.Text.Trim();
            string middleName = txtMiddleName.Text.Trim();
            string phone = txtPhone.Text.Trim();

            if (string.IsNullOrEmpty(login)) { ShowError("Введите логин"); return; }
            if (string.IsNullOrEmpty(password)) { ShowError("Введите пароль"); return; }
            if (password.Length < 6) { ShowError("Пароль должен быть не менее 6 символов"); return; }
            if (password != confirmPassword) { ShowError("Пароли не совпадают"); return; }
            if (string.IsNullOrEmpty(email) || !email.Contains("@")) { ShowError("Введите корректный email"); return; }
            if (string.IsNullOrEmpty(lastName)) { ShowError("Введите фамилию"); return; }
            if (string.IsNullOrEmpty(firstName)) { ShowError("Введите имя"); return; }

            try
            {
                var users = Connect.db.Users;
                var roles = Connect.db.Roles;

                var existingUser = ((System.Collections.IEnumerable)users).Cast<dynamic>().FirstOrDefault(u => u.Login == login);
                if (existingUser != null)
                { ShowError("Пользователь с таким логином уже существует"); return; }

                var existingEmail = ((System.Collections.IEnumerable)users).Cast<dynamic>().FirstOrDefault(u => u.Email == email);
                if (existingEmail != null)
                { ShowError("Пользователь с таким email уже существует"); return; }

                var role = ((System.Collections.IEnumerable)roles).Cast<dynamic>().FirstOrDefault(r => r.Name == "Клиент");
                int roleId = role != null ? role.ID : 3;

                dynamic newUser = Activator.CreateInstance(users.GetType().GetGenericArguments()[0]);
                newUser.Login = login;
                newUser.Password = password;
                newUser.Email = email;
                newUser.LastName = lastName;
                newUser.FirstName = firstName;
                newUser.MiddleName = string.IsNullOrEmpty(middleName) ? null : middleName;
                newUser.Phone = string.IsNullOrEmpty(phone) ? null : phone;
                newUser.RoleID = roleId;
                newUser.IsActive = true;
                newUser.CreatedAt = DateTime.Now;

                users.Add(newUser);
                Connect.db.SaveChanges();

                var clients = Connect.db.Clients;
                dynamic newClient = Activator.CreateInstance(clients.GetType().GetGenericArguments()[0]);
                newClient.LastName = lastName;
                newClient.FirstName = firstName;
                newClient.MiddleName = string.IsNullOrEmpty(middleName) ? null : middleName;
                newClient.Phone = phone;
                newClient.Email = email;
                newClient.UserID = newUser.ID;

                clients.Add(newClient);
                Connect.db.SaveChanges();

                MessageBox.Show("Регистрация прошла успешно!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);

                LoginView loginView = new LoginView();
                loginView.Show();
                this.Close();
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка: {ex.Message}");
            }
        }

        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            LoginView loginView = new LoginView();
            loginView.Show();
            this.Close();
        }

        private void ShowError(string message)
        {
            txtError.Text = message;
            txtError.Visibility = Visibility.Visible;
        }
    }
}