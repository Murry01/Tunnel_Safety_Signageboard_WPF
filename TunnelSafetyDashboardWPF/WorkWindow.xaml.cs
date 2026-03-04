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
    /// Interaction logic for WorkWindow.xaml
    /// </summary>
    public partial class WorkWindow : Window
    {
        // Publicly exposed lists for MainWindow to consume
        public List<string> StartItems { get; private set; } = [];
        public List<string> EndItems { get; private set; } = [];

        // Tracks which ListBox the user last clicked
        private ListBox? _activeListBox;

        public WorkWindow()
        {
            InitializeComponent();


            // 1) Restore last‐saved work contents (if any)
            var settings = SettingsService.Load<WorkContentsSettings>("workcontents.json");
            if (settings != null)
            {
                foreach (var item in settings.StartItems)
                    listBoxStart.Items.Add(item);
                foreach (var item in settings.EndItems)
                    listBoxEnd.Items.Add(item);
            }

            txtWorkInput.Focus();

            // Whenever the user clicks inside one of the ListBoxes, record it
            listBoxStart.PreviewMouseDown += (_, __) => _activeListBox = listBoxStart;
            listBoxEnd.PreviewMouseDown += (_, __) => _activeListBox = listBoxEnd;

        }

        private void BtnAddWork_Click(object sender, RoutedEventArgs e)
        {
            string text = txtWorkInput.Text.Trim();
            if (string.IsNullOrEmpty(text))
            {
                MessageBox.Show("추가할 작업을 입력하세요.", "알림", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var target = _activeListBox ?? listBoxStart;

            if (target.Items.Count >= 4)
            {
                MessageBox.Show("최대 4개까지만 추가할 수 있습니다.", "알림", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (target.Items.OfType<string>().Any(item => item == text))
            {
                MessageBox.Show("이미 존재하는 항목입니다.", "알림", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            target.Items.Add(text);
            txtWorkInput.Clear();
            txtWorkInput.Focus();
        }
        private void BtnDeleteWork_Click(object sender, RoutedEventArgs e)
        {
            // Remove the unnecessary "= null" initializer
            ListBox? target;

            if (listBoxStart.SelectedItems.Count > 0)
            {
                target = listBoxStart;
            }
            else if (listBoxEnd.SelectedItems.Count > 0)
            {
                target = listBoxEnd;
            }
            else
            {
                target = _activeListBox;
            }

            if (target == null || target.SelectedItems.Count == 0)
            {
                MessageBox.Show("삭제할 항목을 선택하세요.", "알림", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var toRemove = target.SelectedItems.Cast<string>().ToList();
            foreach (var item in toRemove)
                target.Items.Remove(item);
        }

        
        private void BtnConfirmWork_Click(object sender, RoutedEventArgs e)
        {
            // 1) Copy out final items
            StartItems = listBoxStart.Items.Cast<string>().ToList();
            EndItems = listBoxEnd.Items.Cast<string>().ToList();

            // 2) Persist for next startup
            SettingsService.Save(
                "workcontents.json",
                new WorkContentsSettings
                {
                    StartItems = StartItems,
                    EndItems = EndItems
                });

            // 3) Close dialog with OK
            DialogResult = true;
        }
    }
}
