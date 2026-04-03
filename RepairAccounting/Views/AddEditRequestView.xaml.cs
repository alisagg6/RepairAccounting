using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows;
using RepairAccounting.Connection;

namespace RepairAccounting.Views
{
    public partial class AddEditRequestView : Window
    {
        private int _requestId;
        private int _selectedClientId = 0;

        public AddEditRequestView(int requestId)
        {
            InitializeComponent();
            _requestId = requestId;

            LoadComboBoxes();

            if (_requestId > 0)
            {
                lblTitle.Text = "✏️ Редактирование заявки";
                LoadRequestData();
            }
            else
            {
                lblTitle.Text = "➕ Новая заявка";
                if (cmbPriority.Items.Count > 0)
                    cmbPriority.SelectedIndex = 0;
            }

            string roleName = App.CurrentUser?.RoleName ?? "Клиент";

            cmbSpecialist.IsEnabled = true;

            if (roleName != "Клиент")
            {
                cmbClient.Visibility = Visibility.Visible;
                lblClient.Visibility = Visibility.Visible;
                LoadClients();
            }

            if (roleName == "Клиент" && _requestId > 0)
            {
                cmbPriority.IsEnabled = false;
                cmbEquipment.IsEnabled = false;
                txtDescription.IsEnabled = false;
                cmbSpecialist.IsEnabled = false;
                btnSave.IsEnabled = false;
                MessageBox.Show("У вас нет прав на редактирование заявок!", "Доступ запрещен",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void LoadComboBoxes()
        {
            try
            {
                if (Connect.db.Database.Connection.State != ConnectionState.Open)
                    Connect.db.Database.Connection.Open();

                string equipQuery = "SELECT ID, Model + ' (' + SerialNumber + ')' AS DisplayName FROM Equipment";
                using (var cmd = new SqlCommand(equipQuery, Connect.db.Database.Connection as SqlConnection))
                {
                    var equipDt = new DataTable();
                    equipDt.Load(cmd.ExecuteReader());
                    cmbEquipment.ItemsSource = equipDt.DefaultView;
                    cmbEquipment.DisplayMemberPath = "DisplayName";
                    cmbEquipment.SelectedValuePath = "ID";
                }

                string priorityQuery = "SELECT ID, Name FROM Priorities";
                using (var cmd = new SqlCommand(priorityQuery, Connect.db.Database.Connection as SqlConnection))
                {
                    var priorityDt = new DataTable();
                    priorityDt.Load(cmd.ExecuteReader());
                    cmbPriority.ItemsSource = priorityDt.DefaultView;
                    cmbPriority.DisplayMemberPath = "Name";
                    cmbPriority.SelectedValuePath = "ID";
                }

                string specQuery = "SELECT ID, LastName + ' ' + FirstName AS FullName FROM RepairSpecialists";
                using (var cmd = new SqlCommand(specQuery, Connect.db.Database.Connection as SqlConnection))
                {
                    var specDt = new DataTable();
                    specDt.Load(cmd.ExecuteReader());
                    cmbSpecialist.ItemsSource = specDt.DefaultView;
                    cmbSpecialist.DisplayMemberPath = "FullName";
                    cmbSpecialist.SelectedValuePath = "ID";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadClients()
        {
            try
            {
                string query = "SELECT ID, LastName + ' ' + FirstName + ' (' + Email + ')' AS FullName FROM Clients ORDER BY LastName";
                using (var cmd = new SqlCommand(query, Connect.db.Database.Connection as SqlConnection))
                {
                    var dt = new DataTable();
                    dt.Load(cmd.ExecuteReader());
                    cmbClient.ItemsSource = dt.DefaultView;
                    cmbClient.DisplayMemberPath = "FullName";
                    cmbClient.SelectedValuePath = "ID";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки клиентов: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadRequestData()
        {
            try
            {
                string query = "SELECT EquipmentID, DescriptionProblem, PriorityID, AssignedSpecialistID, ClientID FROM RepairRequests WHERE ID = @ID";
                using (var cmd = new SqlCommand(query, Connect.db.Database.Connection as SqlConnection))
                {
                    cmd.Parameters.AddWithValue("@ID", _requestId);

                    if (cmd.Connection.State != ConnectionState.Open)
                        cmd.Connection.Open();

                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            txtDescription.Text = reader["DescriptionProblem"].ToString();

                            if (reader["EquipmentID"] != DBNull.Value)
                                cmbEquipment.SelectedValue = reader["EquipmentID"];

                            if (reader["PriorityID"] != DBNull.Value)
                                cmbPriority.SelectedValue = reader["PriorityID"];

                            if (reader["AssignedSpecialistID"] != DBNull.Value)
                                cmbSpecialist.SelectedValue = reader["AssignedSpecialistID"];

                            string roleName = App.CurrentUser?.RoleName ?? "Клиент";
                            if (roleName != "Клиент" && reader["ClientID"] != DBNull.Value)
                            {
                                cmbClient.SelectedValue = reader["ClientID"];
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки заявки: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (cmbEquipment.SelectedValue == null)
            {
                MessageBox.Show("Выберите оборудование", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                cmbEquipment.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(txtDescription.Text))
            {
                MessageBox.Show("Введите описание проблемы", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                txtDescription.Focus();
                return;
            }

            if (cmbPriority.SelectedValue == null)
            {
                MessageBox.Show("Выберите приоритет", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                cmbPriority.Focus();
                return;
            }

            try
            {
                if (Connect.db.Database.Connection.State != ConnectionState.Open)
                    Connect.db.Database.Connection.Open();

                int specialistId = cmbSpecialist.SelectedValue != null ? Convert.ToInt32(cmbSpecialist.SelectedValue) : 0;
                string roleName = App.CurrentUser?.RoleName ?? "Клиент";

                if (_requestId > 0)
                {
                    UpdateRequest(specialistId, roleName);
                }
                else
                {
                    CreateNewRequest(specialistId, roleName);
                }

                this.DialogResult = true;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateRequest(int specialistId, string roleName)
        {
            string updateQuery = @"
                UPDATE RepairRequests 
                SET EquipmentID = @EquipmentID,
                    DescriptionProblem = @Description,
                    PriorityID = @PriorityID,
                    AssignedSpecialistID = @SpecialistID";

            if (roleName != "Клиент" && cmbClient.SelectedValue != null)
            {
                updateQuery += ", ClientID = @ClientID";
            }

            updateQuery += " WHERE ID = @RequestID";

            using (var cmd = new SqlCommand(updateQuery, Connect.db.Database.Connection as SqlConnection))
            {
                cmd.Parameters.AddWithValue("@EquipmentID", cmbEquipment.SelectedValue);
                cmd.Parameters.AddWithValue("@Description", txtDescription.Text.Trim());
                cmd.Parameters.AddWithValue("@PriorityID", cmbPriority.SelectedValue);
                cmd.Parameters.AddWithValue("@SpecialistID", specialistId > 0 ? (object)specialistId : DBNull.Value);
                cmd.Parameters.AddWithValue("@RequestID", _requestId);

                if (roleName != "Клиент" && cmbClient.SelectedValue != null)
                {
                    cmd.Parameters.AddWithValue("@ClientID", cmbClient.SelectedValue);
                }

                cmd.ExecuteNonQuery();
            }

            MessageBox.Show("Заявка успешно обновлена!", "Успех",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void CreateNewRequest(int specialistId, string roleName)
        {
            try
            {
                int userId = App.CurrentUser?.ID ?? 0;

                if (userId == 0)
                {
                    MessageBox.Show("Ошибка: пользователь не авторизован", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                int clientId = 0;

                if (roleName != "Клиент" && cmbClient.SelectedValue != null)
                {
                    clientId = Convert.ToInt32(cmbClient.SelectedValue);
                }
                else
                {
                    clientId = GetOrCreateClientId(userId);
                }

                if (clientId == 0)
                {
                    MessageBox.Show("Не удалось найти или создать клиента. Обратитесь к администратору.", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                string requestNumber = GenerateRequestNumber();

                string insertQuery = @"
                    INSERT INTO RepairRequests (
                        RequestNumber, ClientID, EquipmentID, DescriptionProblem, 
                        PriorityID, StatusID, CreatedAt, RegisteredAt, 
                        AssignedSpecialistID, CreatedByUserID
                    ) VALUES (
                        @RequestNumber, @ClientID, @EquipmentID, @Description, 
                        @PriorityID, 1, GETDATE(), GETDATE(), 
                        @SpecialistID, @UserID
                    )";

                using (var cmd = new SqlCommand(insertQuery, Connect.db.Database.Connection as SqlConnection))
                {
                    cmd.Parameters.AddWithValue("@RequestNumber", requestNumber);
                    cmd.Parameters.AddWithValue("@ClientID", clientId);
                    cmd.Parameters.AddWithValue("@EquipmentID", cmbEquipment.SelectedValue);
                    cmd.Parameters.AddWithValue("@Description", txtDescription.Text.Trim());
                    cmd.Parameters.AddWithValue("@PriorityID", cmbPriority.SelectedValue);
                    cmd.Parameters.AddWithValue("@SpecialistID", specialistId > 0 ? (object)specialistId : DBNull.Value);
                    cmd.Parameters.AddWithValue("@UserID", userId);

                    cmd.ExecuteNonQuery();
                }

                MessageBox.Show($"Заявка {requestNumber} успешно создана!", "Успех",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка создания заявки: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private int GetOrCreateClientId(int userId)
        {
            try
            {
                string findQuery = "SELECT ID FROM Clients WHERE UserID = @UserID";
                using (var cmd = new SqlCommand(findQuery, Connect.db.Database.Connection as SqlConnection))
                {
                    cmd.Parameters.AddWithValue("@UserID", userId);
                    var result = cmd.ExecuteScalar();
                    if (result != null && result != DBNull.Value)
                        return Convert.ToInt32(result);
                }

                string getUserQuery = "SELECT LastName, FirstName, MiddleName, Email, Phone FROM Users WHERE ID = @UserID";
                using (var cmd = new SqlCommand(getUserQuery, Connect.db.Database.Connection as SqlConnection))
                {
                    cmd.Parameters.AddWithValue("@UserID", userId);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            string insertQuery = @"
                                INSERT INTO Clients (LastName, FirstName, MiddleName, Phone, Email, UserID)
                                VALUES (@LastName, @FirstName, @MiddleName, @Phone, @Email, @UserID);
                                SELECT SCOPE_IDENTITY();";

                            using (var insertCmd = new SqlCommand(insertQuery, Connect.db.Database.Connection as SqlConnection))
                            {
                                insertCmd.Parameters.AddWithValue("@LastName", reader["LastName"].ToString());
                                insertCmd.Parameters.AddWithValue("@FirstName", reader["FirstName"].ToString());
                                insertCmd.Parameters.AddWithValue("@MiddleName", reader["MiddleName"] ?? DBNull.Value);
                                insertCmd.Parameters.AddWithValue("@Phone", reader["Phone"] ?? DBNull.Value);
                                insertCmd.Parameters.AddWithValue("@Email", reader["Email"].ToString());
                                insertCmd.Parameters.AddWithValue("@UserID", userId);

                                return Convert.ToInt32(insertCmd.ExecuteScalar());
                            }
                        }
                    }
                }
                return 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при работе с клиентом: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return 0;
            }
        }

        private string GenerateRequestNumber()
        {
            try
            {
                string query = "SELECT ISNULL(MAX(CAST(SUBSTRING(RequestNumber, 5, LEN(RequestNumber)) AS INT)), 0) + 1 FROM RepairRequests";
                using (var cmd = new SqlCommand(query, Connect.db.Database.Connection as SqlConnection))
                {
                    int nextNumber = Convert.ToInt32(cmd.ExecuteScalar());
                    return $"REQ-{nextNumber:D4}";
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка генерации номера: {ex.Message}");
                return $"REQ-{DateTime.Now.Ticks:D4}";
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}