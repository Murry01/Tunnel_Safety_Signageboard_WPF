using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace TunnelSafetyDashboardWPF
{

    
    /// <summary>
    /// Interaction logic for NoticeWindow.xaml
    /// </summary>
    public partial class NoticeWindow : Window
    {
        public string NoticeText => txtNotice.Text;

        
        public NoticeWindow()
        {
            InitializeComponent();

            // 1) Load last notice (if any)
            var settings = SettingsService.Load<NoticeSettings>("notice.json");
            if (settings != null)
                txtNotice.Text = settings.NoticeText;
        }

        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            txtNotice.Clear();
        }

        
        private void BtnConfirm_Click(object sender, RoutedEventArgs e)
        {
            var text = txtNotice.Text.Trim();
            if (string.IsNullOrEmpty(text))
            {
                MessageBox.Show(
                    "공지사항을 입력하세요.",
                    "알림",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );
                return;
            }

            // 2) Persist for next startup
            SettingsService.Save(
                "notice.json",
                new NoticeSettings { NoticeText = text }
            );

            // 3) Close dialog with OK result
            DialogResult = true;
        }

        
    }
}
