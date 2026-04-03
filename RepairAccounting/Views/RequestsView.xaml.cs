using System;
using System.Data;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using RepairAccounting.Connection;

namespace RepairAccounting.Views
{
    public partial class RequestsView : Page
    {
        private DataTable allRequestsTable;
        private DataTable filteredRequestsTable;
        private int selectedRequestId;

        public RequestsView()
        {
            InitializeComponent();
            LoadFilters();
            LoadRequests();

            string roleName = App.CurrentUser?.RoleName ?? "Клиент";

            if (roleName == "Клиент")
            {
                btnAdd.Visibility = Visibility.Visible;
                btnEdit.Visibility = Visibility.Collapsed;
                btnView.Visibility = Visibility.Visible;
            }
            else if (roleName == "Администратор" || roleName == "Менеджер" || roleName == "Ремонтный специалист")
            {
                btnAdd.Visibility = Visibility.Visible;
                btnEdit.Visibility = Visibility.Visible;
                btnView.Visibility = Visibility.Visible;
            }
        }

        private void LoadFilters()
        {
            try
            {
                var statusCmd = Connect.db.Database.Connection.CreateCommand();
                statusCmd.CommandText = "SELECT ID, Name FROM RequestStatuses";
                var statusDt = new DataTable();
                statusDt.Load(statusCmd.ExecuteReader());

                DataRow newRow = statusDt.NewRow();
                newRow["ID"] = 0;
                newRow["Name"] = "Все статусы";
                statusDt.Rows.InsertAt(newRow, 0);

                cmbStatusFilter.ItemsSource = statusDt.DefaultView;
                cmbStatusFilter.DisplayMemberPath = "Name";
                cmbStatusFilter.SelectedValuePath = "ID";
                cmbStatusFilter.SelectedIndex = 0;

                var priorityCmd = Connect.db.Database.Connection.CreateCommand();
                priorityCmd.CommandText = "SELECT ID, Name FROM Priorities";
                var priorityDt = new DataTable();
                priorityDt.Load(priorityCmd.ExecuteReader());

                DataRow newPriorityRow = priorityDt.NewRow();
                newPriorityRow["ID"] = 0;
                newPriorityRow["Name"] = "Все приоритеты";
                priorityDt.Rows.InsertAt(newPriorityRow, 0);

                cmbPriorityFilter.ItemsSource = priorityDt.DefaultView;
                cmbPriorityFilter.DisplayMemberPath = "Name";
                cmbPriorityFilter.SelectedValuePath = "ID";
                cmbPriorityFilter.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки фильтров: {ex.Message}");
            }
        }

        private void LoadRequests()
        {
            try
            {
                string roleName = App.CurrentUser?.RoleName ?? "Клиент";
                int userId = App.CurrentUser?.ID ?? 0;

                string query = @"
                    SELECT 
                        r.ID,
                        r.RequestNumber,
                        c.LastName + ' ' + c.FirstName AS ClientName,
                        e.Model + ' (' + et.Name + ')' AS EquipmentModel,
                        LEFT(r.DescriptionProblem, 50) AS DescriptionProblem,
                        s.Name AS StatusName,
                        p.Name AS PriorityName,
                        ISNULL(rs.LastName + ' ' + rs.FirstName, 'Не назначен') AS SpecialistName,
                        r.CreatedAt,
                        r.ClientID
                    FROM RepairRequests r
                    JOIN Clients c ON r.ClientID = c.ID
                    JOIN Equipment e ON r.EquipmentID = e.ID
                    JOIN EquipmentTypes et ON e.EquipmentTypeID = et.ID
                    JOIN RequestStatuses s ON r.StatusID = s.ID
                    JOIN Priorities p ON r.PriorityID = p.ID
                    LEFT JOIN RepairSpecialists rs ON r.AssignedSpecialistID = rs.ID";

                if (roleName == "Клиент")
                {
                    string getClientIdQuery = $"SELECT ID FROM Clients WHERE UserID = {userId}";
                    using (var cmd = Connect.db.Database.Connection.CreateCommand())
                    {
                        cmd.CommandText = getClientIdQuery;
                        if (cmd.Connection.State != ConnectionState.Open)
                            cmd.Connection.Open();
                        var result = cmd.ExecuteScalar();
                        if (result != null)
                        {
                            int clientId = Convert.ToInt32(result);
                            query += $" WHERE r.ClientID = {clientId}";
                        }
                    }
                }

                query += " ORDER BY r.CreatedAt DESC";

                using (var cmd = Connect.db.Database.Connection.CreateCommand())
                {
                    cmd.CommandText = query;
                    if (cmd.Connection.State != ConnectionState.Open)
                        cmd.Connection.Open();

                    var dt = new DataTable();
                    dt.Load(cmd.ExecuteReader());
                    allRequestsTable = dt;
                    ApplyFilters();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки: {ex.Message}");
            }
        }

        private void ApplyFilters()
        {
            if (allRequestsTable == null) return;

            string searchText = txtSearch.Text.ToLower();

            string statusFilter = null;
            if (cmbStatusFilter.SelectedItem != null && cmbStatusFilter.SelectedIndex > 0)
            {
                var row = (cmbStatusFilter.SelectedItem as DataRowView)?.Row;
                if (row != null)
                    statusFilter = row["Name"].ToString();
            }

            string priorityFilter = null;
            if (cmbPriorityFilter.SelectedItem != null && cmbPriorityFilter.SelectedIndex > 0)
            {
                var row = (cmbPriorityFilter.SelectedItem as DataRowView)?.Row;
                if (row != null)
                    priorityFilter = row["Name"].ToString();
            }

            var filtered = allRequestsTable.AsEnumerable();

            if (!string.IsNullOrEmpty(searchText))
            {
                filtered = filtered.Where(row =>
                    row["RequestNumber"].ToString().ToLower().Contains(searchText) ||
                    row["ClientName"].ToString().ToLower().Contains(searchText) ||
                    row["DescriptionProblem"].ToString().ToLower().Contains(searchText));
            }

            if (!string.IsNullOrEmpty(statusFilter))
            {
                filtered = filtered.Where(row => row["StatusName"].ToString() == statusFilter);
            }

            if (!string.IsNullOrEmpty(priorityFilter))
            {
                filtered = filtered.Where(row => row["PriorityName"].ToString() == priorityFilter);
            }

            if (filtered.Any())
            {
                filteredRequestsTable = filtered.CopyToDataTable();
                dgRequests.ItemsSource = filteredRequestsTable.DefaultView;
            }
            else
            {
                dgRequests.ItemsSource = null;
            }
        }

        private void Filter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void DgRequests_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgRequests.SelectedItem != null)
            {
                var row = (dgRequests.SelectedItem as DataRowView)?.Row;
                if (row != null)
                {
                    selectedRequestId = Convert.ToInt32(row["ID"]);
                    btnView.IsEnabled = true;

                    string roleName = App.CurrentUser?.RoleName ?? "Клиент";
                    if (roleName != "Клиент")
                    {
                        btnEdit.IsEnabled = true;
                    }
                }
            }
            else
            {
                btnEdit.IsEnabled = false;
                btnView.IsEnabled = false;
            }
        }

        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            var addWindow = new AddEditRequestView(0);
            addWindow.Owner = Window.GetWindow(this);
            if (addWindow.ShowDialog() == true)
            {
                LoadRequests();
            }
        }

        private void BtnEdit_Click(object sender, RoutedEventArgs e)
        {
            if (selectedRequestId > 0)
            {
                var editWindow = new AddEditRequestView(selectedRequestId);
                editWindow.Owner = Window.GetWindow(this);
                if (editWindow.ShowDialog() == true)
                {
                    LoadRequests();
                }
            }
        }

        private void BtnView_Click(object sender, RoutedEventArgs e)
        {
            if (selectedRequestId > 0)
            {
                var detailsWindow = new RequestDetailsView(selectedRequestId);
                detailsWindow.Owner = Window.GetWindow(this);
                detailsWindow.ShowDialog();
            }
        }

        private void BtnRefresh_Click(object sender, RoutedEventArgs e)
        {
            LoadRequests();
        }
    }
}