using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;

namespace TunnelSafetyDashboardWPF
{
    public partial class SectionControl : UserControl
    {
        public SectionControl()
        {
            InitializeComponent();

            // Bind our observable collection to the ItemsControl
            ItemsPresenter.ItemsSource = Items;

            // Update the count text whenever the collection changes
            Items.CollectionChanged += (_, __) =>
                CountText.Text = $"({Items.Count})";
        }

        /// <summary>Header text, e.g. "발주처 및 외부인사"</summary>
        public string SectionName
        {
            get => HeaderButton.Content as string ?? "";
            set => HeaderButton.Content = value;
        }

        /// <summary>Max number of entries allowed</summary>
        public int MaxCount { get; set; } = 16;

        /// <summary>The live list of names</summary>
        public ObservableCollection<string> Items { get; }
            = [];

        /// <summary>Fired when the header is clicked</summary>
        public event EventHandler? EditRequested;

        private void HeaderButton_Click(object sender, RoutedEventArgs e)
            => EditRequested?.Invoke(this, EventArgs.Empty);
    }
}
