using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;
using RepairAccounting.Connection;

namespace RepairAccounting.Views
{
    public partial class StatisticsView : Page
    {
        public StatisticsView()
        {
            InitializeComponent();
            LoadStatistics();
        }

        public void LoadStatistics()
        {
            try
            {
                if (Connect.db.Database.Connection.State != ConnectionState.Open)
                    Connect.db.Database.Connection.Open();

                
                LoadMainStats();

                
                LoadStatusStats();


                LoadPriorityStats();

                
                LoadTopSpecialists();

                
                LoadRecentRequests();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки статистики: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadMainStats()
        {
            string query = @"
                SELECT 
                    (SELECT COUNT(*) FROM RepairRequests) AS Total,
                    (SELECT COUNT(*) FROM RepairRequests WHERE StatusID = 4) AS Completed,
                    (SELECT COUNT(*) FROM RepairRequests WHERE StatusID NOT IN (4, 5)) AS InProgress,
                    ISNULL((SELECT AVG(TimeSpentHours) FROM RepairReports WHERE TimeSpentHours > 0), 0) AS AvgTime";

            using (var cmd = new SqlCommand(query, Connect.db.Database.Connection as SqlConnection))
            {
                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        int total = Convert.ToInt32(reader["Total"]);
                        int completed = Convert.ToInt32(reader["Completed"]);
                        int inProgress = Convert.ToInt32(reader["InProgress"]);
                        double avgTime = Convert.ToDouble(reader["AvgTime"]);

                        lblTotal.Text = total.ToString();
                        lblCompleted.Text = completed.ToString();
                        lblInProgress.Text = inProgress.ToString();

                        if (avgTime > 0)
                        {
                            if (avgTime < 1)
                                lblAvgTime.Text = $"{avgTime * 60:F0} мин";
                            else if (avgTime < 24)
                                lblAvgTime.Text = $"{avgTime:F1} ч";
                            else
                                lblAvgTime.Text = $"{avgTime / 24:F1} дн";
                        }
                        else
                        {
                            lblAvgTime.Text = "Нет данных";
                        }
                    }
                }
            }
        }

        private void LoadStatusStats()
        {
            string query = @"
                SELECT 
                    s.Name AS StatusName,
                    COUNT(r.ID) AS Count,
                    CASE 
                        WHEN (SELECT COUNT(*) FROM RepairRequests) > 0 
                        THEN ROUND(COUNT(r.ID) * 100.0 / (SELECT COUNT(*) FROM RepairRequests), 1)
                        ELSE 0
                    END AS Percentage
                FROM RequestStatuses s
                LEFT JOIN RepairRequests r ON s.ID = r.StatusID
                GROUP BY s.ID, s.Name
                ORDER BY Count DESC";

            var statusStats = new List<StatusStat>();
            using (var cmd = new SqlCommand(query, Connect.db.Database.Connection as SqlConnection))
            {
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        double percentage = Convert.ToDouble(reader["Percentage"]);
                        statusStats.Add(new StatusStat
                        {
                            StatusName = reader["StatusName"].ToString(),
                            Count = Convert.ToInt32(reader["Count"]),
                            PercentageText = $"{percentage:F1}%"
                        });
                    }
                }
            }
            dgStatusStats.ItemsSource = statusStats;
        }

        private void LoadPriorityStats()
        {
            string query = @"
                SELECT 
                    p.Name AS PriorityName,
                    COUNT(r.ID) AS Count,
                    CASE 
                        WHEN (SELECT COUNT(*) FROM RepairRequests) > 0 
                        THEN ROUND(COUNT(r.ID) * 100.0 / (SELECT COUNT(*) FROM RepairRequests), 1)
                        ELSE 0
                    END AS Percentage
                FROM Priorities p
                LEFT JOIN RepairRequests r ON p.ID = r.PriorityID
                GROUP BY p.ID, p.Name
                ORDER BY 
                    CASE p.Name 
                        WHEN 'Высокий' THEN 1
                        WHEN 'Средний' THEN 2
                        WHEN 'Низкий' THEN 3
                        ELSE 4
                    END";

            var priorityStats = new List<PriorityStat>();
            using (var cmd = new SqlCommand(query, Connect.db.Database.Connection as SqlConnection))
            {
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        double percentage = Convert.ToDouble(reader["Percentage"]);
                        priorityStats.Add(new PriorityStat
                        {
                            PriorityName = reader["PriorityName"].ToString(),
                            Count = Convert.ToInt32(reader["Count"]),
                            PercentageText = $"{percentage:F1}%"
                        });
                    }
                }
            }
            dgPriorityStats.ItemsSource = priorityStats;
        }

        private void LoadTopSpecialists()
        {
            string query = @"
                SELECT TOP 5
                    rs.LastName + ' ' + rs.FirstName AS SpecialistName,
                    COUNT(CASE WHEN r.StatusID = 4 THEN 1 END) AS CompletedCount,
                    ISNULL(AVG(CASE WHEN r.StatusID = 4 THEN rep.TimeSpentHours ELSE NULL END), 0) AS AvgTime
                FROM RepairSpecialists rs
                LEFT JOIN RepairRequests r ON rs.ID = r.AssignedSpecialistID
                LEFT JOIN RepairReports rep ON r.ID = rep.RequestID
                GROUP BY rs.ID, rs.LastName, rs.FirstName
                HAVING COUNT(CASE WHEN r.StatusID = 4 THEN 1 END) > 0
                ORDER BY CompletedCount DESC";

            var specialists = new List<SpecialistStat>();
            using (var cmd = new SqlCommand(query, Connect.db.Database.Connection as SqlConnection))
            {
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        double avgTime = Convert.ToDouble(reader["AvgTime"]);
                        string avgTimeText = FormatTime(avgTime);

                        specialists.Add(new SpecialistStat
                        {
                            SpecialistName = reader["SpecialistName"].ToString(),
                            CompletedCount = Convert.ToInt32(reader["CompletedCount"]),
                            AvgTime = avgTimeText
                        });
                    }
                }
            }
            dgTopSpecialists.ItemsSource = specialists;
        }

        private void LoadRecentRequests()
        {
            string query = @"
                SELECT TOP 10
                    r.RequestNumber,
                    c.LastName + ' ' + c.FirstName AS ClientName,
                    s.Name AS StatusName,
                    FORMAT(r.CreatedAt, 'dd.MM.yyyy HH:mm') AS CreatedAt,
                    rep.TimeSpentHours
                FROM RepairRequests r
                JOIN Clients c ON r.ClientID = c.ID
                JOIN RequestStatuses s ON r.StatusID = s.ID
                LEFT JOIN RepairReports rep ON r.ID = rep.RequestID
                ORDER BY r.CreatedAt DESC";

            var requests = new List<RecentRequest>();
            using (var cmd = new SqlCommand(query, Connect.db.Database.Connection as SqlConnection))
            {
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        double? timeSpent = reader["TimeSpentHours"] != DBNull.Value ? Convert.ToDouble(reader["TimeSpentHours"]) : (double?)null;
                        string timeSpentText = timeSpent.HasValue ? FormatTime(timeSpent.Value) : "Не выполнена";

                        requests.Add(new RecentRequest
                        {
                            RequestNumber = reader["RequestNumber"].ToString(),
                            ClientName = reader["ClientName"].ToString(),
                            StatusName = reader["StatusName"].ToString(),
                            CreatedAt = reader["CreatedAt"].ToString(),
                            TimeSpent = timeSpentText
                        });
                    }
                }
            }
            dgRecentRequests.ItemsSource = requests;
        }

        private string FormatTime(double hours)
        {
            if (hours <= 0) return "Нет данных";

            if (hours < 1)
                return $"{hours * 60:F0} мин";
            else if (hours < 24)
                return $"{hours:F1} ч";
            else
                return $"{hours / 24:F1} дн";
        }
    }

    // Классы для данных
    public class StatusStat
    {
        public string StatusName { get; set; }
        public int Count { get; set; }
        public string PercentageText { get; set; }
    }

    public class PriorityStat
    {
        public string PriorityName { get; set; }
        public int Count { get; set; }
        public string PercentageText { get; set; }
    }

    public class SpecialistStat
    {
        public string SpecialistName { get; set; }
        public int CompletedCount { get; set; }
        public string AvgTime { get; set; }
    }

    public class RecentRequest
    {
        public string RequestNumber { get; set; }
        public string ClientName { get; set; }
        public string StatusName { get; set; }
        public string CreatedAt { get; set; }
        public string TimeSpent { get; set; }
    }
}