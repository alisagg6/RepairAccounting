using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows;
using RepairAccounting.Connection;

namespace RepairAccounting.Views
{
    public partial class RequestDetailsView : Window
    {
        private int _requestId;

        public RequestDetailsView(int requestId)
        {
            InitializeComponent();
            _requestId = requestId;
            LoadData();
            LoadLogs();

            string roleName = App.CurrentUser?.RoleName ?? "Клиент";
            bool canEdit = (roleName == "Администратор" || roleName == "Ремонтный специалист" || roleName == "Менеджер");

            cmbStatus.IsEnabled = canEdit;
            cmbPriority.IsEnabled = canEdit;
            cmbSpecialist.IsEnabled = (roleName == "Администратор");
            btnAddComment.IsEnabled = canEdit;
        }

        private void LoadData()
        {
            try
            {
                if (Connect.db.Database.Connection.State != ConnectionState.Open)
                    Connect.db.Database.Connection.Open();

                string query = @"
                    SELECT 
                        r.RequestNumber,
                        r.DescriptionProblem,
                        r.StatusID,
                        r.PriorityID,
                        r.AssignedSpecialistID,
                        r.CreatedAt,
                        c.LastName + ' ' + c.FirstName AS ClientName,
                        e.Model + ' (' + e.SerialNumber + ')' AS EquipmentInfo
                    FROM RepairRequests r
                    JOIN Clients c ON r.ClientID = c.ID
                    JOIN Equipment e ON r.EquipmentID = e.ID
                    WHERE r.ID = @RequestID";

                using (var cmd = new SqlCommand(query, Connect.db.Database.Connection as SqlConnection))
                {
                    cmd.Parameters.AddWithValue("@RequestID", _requestId);

                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                          
                            lblNumber.Text = $"Заявка №{reader["RequestNumber"]}";
                            txtDescription.Text = reader["DescriptionProblem"]?.ToString() ?? "";
                            lblClient.Text = reader["ClientName"]?.ToString() ?? "";
                            lblEquipment.Text = reader["EquipmentInfo"]?.ToString() ?? "";

                            if (reader["CreatedAt"] != DBNull.Value)
                                lblCreatedDate.Text = Convert.ToDateTime(reader["CreatedAt"]).ToString("dd.MM.yyyy HH:mm");
                            else
                                lblCreatedDate.Text = "";

                            
                            LoadStatuses(reader["StatusID"]);
                            LoadPriorities(reader["PriorityID"]);
                            LoadSpecialists(reader["AssignedSpecialistID"]);
                        }
                        else
                        {
                            MessageBox.Show("Заявка не найдена!", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Error);
                            this.Close();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                this.Close();
            }
        }

        private void LoadStatuses(object selectedStatusId)
        {
            try
            {
                string query = "SELECT ID, Name FROM RequestStatuses";
                using (var cmd = new SqlCommand(query, Connect.db.Database.Connection as SqlConnection))
                {
                    var dt = new DataTable();
                    dt.Load(cmd.ExecuteReader());
                    cmbStatus.ItemsSource = dt.DefaultView;
                    cmbStatus.DisplayMemberPath = "Name";
                    cmbStatus.SelectedValuePath = "ID";

                    if (selectedStatusId != DBNull.Value && selectedStatusId != null)
                        cmbStatus.SelectedValue = selectedStatusId;

                   
                    string statusName = GetStatusName(selectedStatusId);
                    lblStatusBadge.Text = statusName;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка статусов: {ex.Message}");
            }
        }

        private void LoadPriorities(object selectedPriorityId)
        {
            try
            {
                string query = "SELECT ID, Name FROM Priorities";
                using (var cmd = new SqlCommand(query, Connect.db.Database.Connection as SqlConnection))
                {
                    var dt = new DataTable();
                    dt.Load(cmd.ExecuteReader());
                    cmbPriority.ItemsSource = dt.DefaultView;
                    cmbPriority.DisplayMemberPath = "Name";
                    cmbPriority.SelectedValuePath = "ID";

                    if (selectedPriorityId != DBNull.Value && selectedPriorityId != null)
                        cmbPriority.SelectedValue = selectedPriorityId;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка приоритетов: {ex.Message}");
            }
        }

        private void LoadSpecialists(object selectedSpecialistId)
        {
            try
            {
                string query = "SELECT ID, LastName + ' ' + FirstName AS FullName FROM RepairSpecialists";
                using (var cmd = new SqlCommand(query, Connect.db.Database.Connection as SqlConnection))
                {
                    var dt = new DataTable();
                    dt.Load(cmd.ExecuteReader());
                    cmbSpecialist.ItemsSource = dt.DefaultView;
                    cmbSpecialist.DisplayMemberPath = "FullName";
                    cmbSpecialist.SelectedValuePath = "ID";

                    if (selectedSpecialistId != DBNull.Value && selectedSpecialistId != null)
                        cmbSpecialist.SelectedValue = selectedSpecialistId;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка специалистов: {ex.Message}");
            }
        }

        private void LoadLogs()
        {
            try
            {
                string query = @"
                    SELECT ActionDate, ActionDescription 
                    FROM RequestLogs 
                    WHERE RequestID = @RequestID 
                    ORDER BY ActionDate DESC";

                using (var cmd = new SqlCommand(query, Connect.db.Database.Connection as SqlConnection))
                {
                    cmd.Parameters.AddWithValue("@RequestID", _requestId);

                    var dt = new DataTable();
                    dt.Load(cmd.ExecuteReader());

                    lstLogs.Items.Clear();

                    foreach (DataRow row in dt.Rows)
                    {
                        string date = Convert.ToDateTime(row["ActionDate"]).ToString("dd.MM.yyyy HH:mm");
                        string desc = row["ActionDescription"].ToString();
                        lstLogs.Items.Add($"[{date}] {desc}");
                    }

                    if (lstLogs.Items.Count == 0)
                        lstLogs.Items.Add("Нет комментариев");
                }
            }
            catch (Exception ex)
            {
                lstLogs.Items.Clear();
                lstLogs.Items.Add($"Ошибка загрузки: {ex.Message}");
            }
        }

        private void CmbStatus_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (cmbStatus.SelectedItem == null) return;

            try
            {
                int newStatusId = Convert.ToInt32(cmbStatus.SelectedValue);

                string query = "UPDATE RepairRequests SET StatusID = @StatusID WHERE ID = @RequestID";
                using (var cmd = new SqlCommand(query, Connect.db.Database.Connection as SqlConnection))
                {
                    cmd.Parameters.AddWithValue("@StatusID", newStatusId);
                    cmd.Parameters.AddWithValue("@RequestID", _requestId);
                    cmd.ExecuteNonQuery();
                }

                string statusName = GetStatusName(newStatusId);
                lblStatusBadge.Text = statusName;
                AddLog($"Статус изменён на \"{statusName}\"");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}");
            }
        }

        private void CmbPriority_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (cmbPriority.SelectedItem == null) return;

            try
            {
                int newPriorityId = Convert.ToInt32(cmbPriority.SelectedValue);

                string query = "UPDATE RepairRequests SET PriorityID = @PriorityID WHERE ID = @RequestID";
                using (var cmd = new SqlCommand(query, Connect.db.Database.Connection as SqlConnection))
                {
                    cmd.Parameters.AddWithValue("@PriorityID", newPriorityId);
                    cmd.Parameters.AddWithValue("@RequestID", _requestId);
                    cmd.ExecuteNonQuery();
                }

                var view = cmbPriority.SelectedItem as DataRowView;
                string priorityName = view?.Row["Name"]?.ToString() ?? "";
                AddLog($"Приоритет изменён на \"{priorityName}\"");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}");
            }
        }

        private void CmbSpecialist_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (cmbSpecialist.SelectedItem == null) return;

            try
            {
                int newSpecialistId = Convert.ToInt32(cmbSpecialist.SelectedValue);

                string query = "UPDATE RepairRequests SET AssignedSpecialistID = @SpecialistID WHERE ID = @RequestID";
                using (var cmd = new SqlCommand(query, Connect.db.Database.Connection as SqlConnection))
                {
                    cmd.Parameters.AddWithValue("@SpecialistID", newSpecialistId > 0 ? (object)newSpecialistId : DBNull.Value);
                    cmd.Parameters.AddWithValue("@RequestID", _requestId);
                    cmd.ExecuteNonQuery();
                }

                var view = cmbSpecialist.SelectedItem as DataRowView;
                string specialistName = view?.Row["FullName"]?.ToString() ?? "";
                AddLog($"Назначен специалист \"{specialistName}\"");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}");
            }
        }

        private void AddLog(string description)
        {
            try
            {
                int userId = App.CurrentUser?.ID ?? 0;

                string query = @"
                    INSERT INTO RequestLogs (RequestID, ActionDate, ActionDescription, UserID)
                    VALUES (@RequestID, GETDATE(), @Description, @UserID)";

                using (var cmd = new SqlCommand(query, Connect.db.Database.Connection as SqlConnection))
                {
                    cmd.Parameters.AddWithValue("@RequestID", _requestId);
                    cmd.Parameters.AddWithValue("@Description", description);
                    cmd.Parameters.AddWithValue("@UserID", userId > 0 ? (object)userId : DBNull.Value);
                    cmd.ExecuteNonQuery();
                }

                LoadLogs();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка лога: {ex.Message}");
            }
        }

        private void BtnAddComment_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(txtComment.Text))
            {
                AddLog($"Комментарий: {txtComment.Text}");
                txtComment.Text = "";
            }
            else
            {
                MessageBox.Show("Введите комментарий", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private string GetStatusName(object statusId)
        {
            if (statusId == null || statusId == DBNull.Value) return "Неизвестно";

            int id = Convert.ToInt32(statusId);
            switch (id)
            {
                case 1: return "Новая";
                case 2: return "В работе";
                case 3: return "На проверке";
                case 4: return "Выполнена";
                case 5: return "Отменена";
                default: return "Неизвестно";
            }
        }
    }
}