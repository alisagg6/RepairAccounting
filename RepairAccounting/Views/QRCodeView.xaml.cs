using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace RepairAccounting.Views
{
    public partial class QRCodeView : Page
    {
        
        private const string FeedbackUrl = "https://forms.gle/ваша-ссылка";

        public QRCodeView()
        {
            InitializeComponent();
            txtUrl.Text = FeedbackUrl;
        }

        private void BtnCopy_Click(object sender, RoutedEventArgs e)
        {
            Clipboard.SetText(FeedbackUrl);
            MessageBox.Show("Ссылка скопирована!", "Успех",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void TxtUrl_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            Process.Start(new ProcessStartInfo(FeedbackUrl) { UseShellExecute = true });
        }
    }
}