
using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace TunnelSafetyDashboardWPF
{
    /// <summary>
    /// Interaction logic for WorkProgressWindow.xaml
    /// </summary>
    public partial class WorkProgressWindow : Window
    {
        

        // Exposed properties for MainWindow to read
        public double TotalLength { get; private set; }
        public double WorkedLength { get; private set; }
        public int WorkPercentage
            => TotalLength > 0
               ? (int)Math.Round(WorkedLength / TotalLength * 100, MidpointRounding.AwayFromZero)
               : 0;

        public WorkProgressWindow()
        {
            InitializeComponent();



            // 1) Restore last‐saved progress (if any)
            // 1) Restore last‐saved progress (if any)
            var last = SettingsService.Load<WorkProgressSettings>("workprogress.json");
            if (last != null)
            {
                txtTotalLength.Text = last.TotalLength.ToString(CultureInfo.InvariantCulture);
                txtWorkedLength.Text = last.WorkedLength.ToString(CultureInfo.InvariantCulture);
            }

            txtTotalLength.Focus();
        }

        

        private void BtnClear_Click(object sender, RoutedEventArgs e)
        {
            txtTotalLength.Clear();
            txtWorkedLength.Clear();
            txtTotalLength.Focus();
        }

        private void BtnOK_Click(object sender, RoutedEventArgs e)
        {
            // Parse total length
            if (!double.TryParse(txtTotalLength.Text.Trim(),
                                 NumberStyles.Number,
                                 CultureInfo.InvariantCulture,
                                 out double total) || total <= 0)
            {
                MessageBox.Show("유효한 총연장(m) 값을 입력하세요.",
                                "입력 오류",
                                MessageBoxButton.OK,
                                MessageBoxImage.Warning);
                txtTotalLength.Focus();
                return;
            }

            // Parse worked length
            if (!double.TryParse(txtWorkedLength.Text.Trim(),
                                 NumberStyles.Number,
                                 CultureInfo.InvariantCulture,
                                 out double worked) || worked < 0)
            {
                MessageBox.Show("유효한 작업연장(m) 값을 입력하세요.",
                                "입력 오류",
                                MessageBoxButton.OK,
                                MessageBoxImage.Warning);
                txtWorkedLength.Focus();
                return;
            }

            // Clamp to [0, total]
            worked = Math.Min(worked, total);

            // Set exposed properties
            TotalLength = total;
            WorkedLength = worked;

            // 2) Persist for next app run
            SettingsService.Save(
                "workprogress.json",
                new WorkProgressSettings
                {
                    TotalLength = total,
                    WorkedLength = worked
                });

            DialogResult = true;
        }
    }
}
