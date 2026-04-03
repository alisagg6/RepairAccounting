using System;
using System.Windows;
using System.Windows.Controls;
using RepairAccounting.Views;

namespace RepairAccounting
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            if (App.CurrentUser != null)
            {
                string roleName = App.CurrentUser.RoleName ?? "Клиент";
                lblUser.Text = $"{App.CurrentUser.FirstName} {App.CurrentUser.LastName} ({roleName})";

                if (roleName != "Ремонтный специалист")
                {
                    tabStatistics.Visibility = Visibility.Visible;
                }
            }

            frameRequests.Navigate(new RequestsView());
            lblStatus.Text = "Заявки загружены";

            frameStatistics.Navigate(new StatisticsView());
            frameQRCode.Navigate(new QRCodeView());
        }

        private void TabControl_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (e.AddedItems.Count > 0)
            {
                TabItem selectedTab = e.AddedItems[0] as TabItem;
                if (selectedTab != null)
                {
                    string header = selectedTab.Header.ToString();
                    if (header.Contains("Статистика"))
                    {
                        lblStatus.Text = "Загрузка статистики...";
                        if (frameStatistics.Content is StatisticsView statisticsView)
                        {
                            statisticsView.LoadStatistics();
                        }
                        else
                        {
                            frameStatistics.Navigate(new StatisticsView());
                        }
                        lblStatus.Text = "Статистика загружена";
                    }
                    else if (header.Contains("Оценка"))
                    {
                        lblStatus.Text = "Загрузка оценки качества...";
                        if (frameQRCode.Content == null)
                        {
                            frameQRCode.Navigate(new QRCodeView());
                        }
                        lblStatus.Text = "Оценка качества загружена";
                    }
                    else if (header.Contains("Заявки"))
                    {
                        lblStatus.Text = "Заявки загружены";
                    }
                }
            }
        }

        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            App.CurrentUser = null;
            LoginView loginView = new LoginView();
            loginView.Show();
            this.Close();
        }
    }
}