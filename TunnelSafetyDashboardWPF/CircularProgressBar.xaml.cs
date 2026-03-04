using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace TunnelSafetyDashboardWPF
{
    public partial class CircularProgressBar : UserControl, INotifyPropertyChanged
    {
        public CircularProgressBar()
        {
            InitializeComponent();
            SizeChanged += (s, e) => UpdateArc();
        }

        // 1) Value (0–100) DependencyProperty
        public static readonly DependencyProperty ValueProperty =
          DependencyProperty.Register(
            nameof(Value),
            typeof(double),
            typeof(CircularProgressBar),
            new PropertyMetadata(0.0, (d, _) => ((CircularProgressBar)d).UpdateArc()));

        public double Value
        {
            get => (double)GetValue(ValueProperty);
            set => SetValue(ValueProperty, value);
        }

        // 2) ArcData bound to the Path.Data
        private Geometry _arcData = Geometry.Empty;
        public Geometry ArcData
        {
            get => _arcData;
            private set
            {
                _arcData = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ArcData)));
            }
        }

        
        private void UpdateArc()
        {
            // 1) Do not draw until we actually have positive size
            if (ActualWidth <= 0 || ActualHeight <= 0)
                return;

            double pct = Math.Max(0, Math.Min(100, Value));
            double angle = pct / 100.0 * 360.0;

            double stroke = PART_Path.StrokeThickness;
            double minSide = Math.Min(ActualWidth, ActualHeight);
            double radius = minSide / 2 - stroke / 2;

            // 2) Also guard against radius <= 0
            if (radius <= 0)
                return;

            Point center = new(ActualWidth / 2, ActualHeight / 2);
            Point start = new(center.X, center.Y - radius);
            double radians = (angle - 90) * Math.PI / 180;
            Point end = new(
                center.X + radius * Math.Cos(radians),
                center.Y + radius * Math.Sin(radians));

            bool large = angle > 180.0;

            // 3) Build your PathFigure and ArcSegment now that radius>0
            var fig = new PathFigure { StartPoint = start, IsClosed = false };
            fig.Segments.Add(new ArcSegment
            {
                Point = end,
                Size = new Size(radius, radius),
                SweepDirection = SweepDirection.Clockwise,
                IsLargeArc = large
            });

            var geo = new PathGeometry();
            geo.Figures.Add(fig);
            ArcData = geo;
        }


        public event PropertyChangedEventHandler? PropertyChanged;
    }
}
