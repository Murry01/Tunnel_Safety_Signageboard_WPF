using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Input;

namespace TunnelSafetyDashboardWPF
{
    public partial class IlluminationWindow : Window
    {
        // matches anything _but_ digits
        private static readonly Regex _nonDigitRegex = new("[^0-9]");

        /// <summary>Returns whatever the user typed into the first box.</summary>
        public string LuxArea1Text => txtLuxArea1.Text.Trim();

        /// <summary>Returns whatever the user typed into the second box.</summary>
        public string LuxArea2Text => txtLuxArea2.Text.Trim();

        /// <summary>Returns whatever the user typed into the third box.</summary>
        public string LuxArea3Text => txtLuxArea3.Text.Trim();


        public IlluminationWindow()
        {
            InitializeComponent();

            // 1) Restore last‐saved values (if any)
            var settings = SettingsService.Load<IlluminationSettings>("illumination.json");
            if (settings != null)
            {
                txtLuxArea1.Text = settings.Area1;
                txtLuxArea2.Text = settings.Area2;
                txtLuxArea3.Text = settings.Area3;
            }

            txtLuxArea1.Focus();


        }

        private void NumberOnly_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            if (_nonDigitRegex.IsMatch(e.Text))
            {
                e.Handled = true;
                MessageBox.Show("숫자만 입력하세요.", "입력 오류", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void NumberOnly_Pasting(object sender, DataObjectPastingEventArgs e)
        {
            if (e.DataObject.GetDataPresent(DataFormats.Text))
            {
                var text = (string)e.DataObject.GetData(DataFormats.Text);
                if (_nonDigitRegex.IsMatch(text))
                    e.CancelCommand();
            }
            else
            {
                e.CancelCommand();
            }
        }

        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            txtLuxArea1.Clear();
            txtLuxArea2.Clear();
            txtLuxArea3.Clear();
        }

        private void BtnConfirm_Click(object sender, RoutedEventArgs e)
        {
            // 1) Empty check
            if (string.IsNullOrWhiteSpace(txtLuxArea1.Text) ||
                string.IsNullOrWhiteSpace(txtLuxArea2.Text) ||
                string.IsNullOrWhiteSpace(txtLuxArea3.Text))
            {
                MessageBox.Show("모든 필드를 입력해 주세요.", "경고",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // 2) Numeric check
            if (!int.TryParse(txtLuxArea1.Text, out _) ||
                !int.TryParse(txtLuxArea2.Text, out _) ||
                !int.TryParse(txtLuxArea3.Text, out _))
            {
                MessageBox.Show("숫자만 입력 가능합니다.", "오류",
                                MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // 3) Persist for next app run
            SettingsService.Save(
                "illumination.json",
                new IlluminationSettings
                {
                    Area1 = LuxArea1Text,
                    Area2 = LuxArea2Text,
                    Area3 = LuxArea3Text
                });

            // 4) Close window
            DialogResult = true;
        }
    }
}
