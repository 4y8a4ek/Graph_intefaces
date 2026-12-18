using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace лаб3
{
    public partial class MainWindow : Window
    {
        private readonly ObservableCollection<PointData> points = new ObservableCollection<PointData>();
        private string currentFilePath;

        public MainWindow()
        {
            InitializeComponent();

            dataGrid.ItemsSource = points;
            points.CollectionChanged += Points_CollectionChanged;
            dataGrid.CellEditEnding += DataGrid_CellEditEnding;
            dataGrid.RowEditEnding += DataGrid_RowEditEnding;
            points.Add(new PointData { X = 0, Y = 0 });
            points.Add(new PointData { X = 1, Y = 1 });
            points.Add(new PointData { X = 2, Y = 4 });

            statusText.Text = $"Точек: {points.Count}";
            Loaded += (s, e) => DrawGraph();
        }

        private void Points_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.OldItems != null)
                foreach (PointData point in e.OldItems)
                    point.PropertyChanged -= Point_PropertyChanged;

            if (e.NewItems != null)
                foreach (PointData point in e.NewItems)
                    point.PropertyChanged += Point_PropertyChanged;

            UpdateStatus();
            DrawGraph();
        }

        private void Point_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            DrawGraph();
        }

        private void DataGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(DrawGraph),
                System.Windows.Threading.DispatcherPriority.Background);
        }

        private void DataGrid_RowEditEnding(object sender, DataGridRowEditEndingEventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(DrawGraph),
                System.Windows.Threading.DispatcherPriority.Background);
        }

        private void GraphCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            DrawGraph();
        }

        private void UpdateStatus()
        {
            statusText.Text = $"Точек: {points.Count}";
        }

        private void DrawGraph()
        {
            if (graphCanvas == null) return;

            graphCanvas.Children.Clear();
            var validPoints = points
                .Where(p => p != null && IsFinite(p.X) && IsFinite(p.Y))
                .ToList();

            double width = graphCanvas.ActualWidth;
            double height = graphCanvas.ActualHeight;
            if (width <= 1 || height <= 1) return;

            const double paddingLeft = 52;
            const double paddingRight = 20;
            const double paddingTop = 22;
            const double paddingBottom = 42;

            double plotWidth = width - paddingLeft - paddingRight;
            double plotHeight = height - paddingTop - paddingBottom;
            if (plotWidth <= 1 || plotHeight <= 1) return;

            if (validPoints.Count == 0)
            {
                AddText("Нет данных", width / 2 - 35, height / 2 - 10, Brushes.Gray);
                return;
            }

            double minX = validPoints.Min(p => p.X);
            double maxX = validPoints.Max(p => p.X);
            double minY = validPoints.Min(p => p.Y);
            double maxY = validPoints.Max(p => p.Y);

            ExpandRange(ref minX, ref maxX);
            ExpandRange(ref minY, ref maxY);

            double xPadding = (maxX - minX) * 0.08;
            double yPadding = (maxY - minY) * 0.08;
            minX -= xPadding;
            maxX += xPadding;
            minY -= yPadding;
            maxY += yPadding;

            double ScaleX(double x) => paddingLeft + (x - minX) / (maxX - minX) * plotWidth;
            double ScaleY(double y) => paddingTop + (maxY - y) / (maxY - minY) * plotHeight;

            DrawGrid(minX, maxX, minY, maxY, ScaleX, ScaleY,
                paddingLeft, paddingTop, plotWidth, plotHeight);

            double axisY = Math.Max(minY, Math.Min(maxY, 0));
            double axisX = Math.Max(minX, Math.Min(maxX, 0));
            AddLine(paddingLeft, ScaleY(axisY), paddingLeft + plotWidth, ScaleY(axisY),
                Brushes.Black, 1.2);
            AddLine(ScaleX(axisX), paddingTop, ScaleX(axisX), paddingTop + plotHeight,
                Brushes.Black, 1.2);

            var polyline = new Polyline
            {
                Stroke = Brushes.RoyalBlue,
                StrokeThickness = 2,
                StrokeLineJoin = PenLineJoin.Round
            };

            foreach (PointData point in validPoints)
                polyline.Points.Add(new Point(ScaleX(point.X), ScaleY(point.Y)));

            if (polyline.Points.Count >= 2)
                graphCanvas.Children.Add(polyline);

            foreach (PointData point in validPoints)
            {
                double x = ScaleX(point.X);
                double y = ScaleY(point.Y);
                var marker = new Ellipse
                {
                    Width = 8,
                    Height = 8,
                    Fill = Brushes.IndianRed,
                    Stroke = Brushes.White,
                    StrokeThickness = 1,
                    ToolTip = $"X = {point.X:G6}\nY = {point.Y:G6}"
                };
                Canvas.SetLeft(marker, x - 4);
                Canvas.SetTop(marker, y - 4);
                graphCanvas.Children.Add(marker);
            }

            AddText("X", paddingLeft + plotWidth - 8, paddingTop + plotHeight + 10, Brushes.Black);
            AddText("Y", paddingLeft - 28, paddingTop - 8, Brushes.Black);
        }

        private void DrawGrid(double minX, double maxX, double minY, double maxY,
            Func<double, double> scaleX, Func<double, double> scaleY,
            double left, double top, double plotWidth, double plotHeight)
        {
            double stepX = CalcStep(maxX - minX, 8);
            double stepY = CalcStep(maxY - minY, 8);

            int guard = 0;
            for (double x = stepX * Math.Ceiling(minX / stepX);
                 x <= maxX && guard++ < 500; x += stepX)
            {
                double sx = scaleX(x);
                AddLine(sx, top, sx, top + plotHeight, new SolidColorBrush(Color.FromRgb(225, 225, 225)), 0.7);
                AddText(x.ToString("G4", CultureInfo.InvariantCulture), sx - 15, top + plotHeight + 5, Brushes.DimGray);
            }

            guard = 0;
            for (double y = stepY * Math.Ceiling(minY / stepY);
                 y <= maxY && guard++ < 500; y += stepY)
            {
                double sy = scaleY(y);
                AddLine(left, sy, left + plotWidth, sy, new SolidColorBrush(Color.FromRgb(225, 225, 225)), 0.7);
                AddText(y.ToString("G4", CultureInfo.InvariantCulture), 3, sy - 8, Brushes.DimGray);
            }
        }

        private static double CalcStep(double range, int targetTicks)
        {
            if (!IsFinite(range) || range <= 0) return 1;
            double raw = range / targetTicks;
            double magnitude = Math.Pow(10, Math.Floor(Math.Log10(raw)));
            double normalized = raw / magnitude;
            if (normalized <= 1) return magnitude;
            if (normalized <= 2) return 2 * magnitude;
            if (normalized <= 5) return 5 * magnitude;
            return 10 * magnitude;
        }

        private static void ExpandRange(ref double min, ref double max)
        {
            if (Math.Abs(max - min) < 1e-9)
            {
                double delta = Math.Max(0.5, Math.Abs(min) * 0.1);
                min -= delta;
                max += delta;
            }
        }

        private void AddLine(double x1, double y1, double x2, double y2, Brush brush, double thickness)
        {
            graphCanvas.Children.Add(new Line
            {
                X1 = x1, Y1 = y1, X2 = x2, Y2 = y2,
                Stroke = brush, StrokeThickness = thickness,
                SnapsToDevicePixels = true
            });
        }

        private void AddText(string text, double x, double y, Brush brush)
        {
            var label = new TextBlock { Text = text, Foreground = brush, FontSize = 11 };
            Canvas.SetLeft(label, x);
            Canvas.SetTop(label, y);
            graphCanvas.Children.Add(label);
        }

        private static bool IsFinite(double value) =>
            !double.IsNaN(value) && !double.IsInfinity(value);

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            points.Add(new PointData { X = 4, Y = 16 });
            dataGrid.ScrollIntoView(points[points.Count - 1]);
        }

        private void LoadButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "Файлы данных (*.csv;*.txt)|*.csv;*.txt|Все файлы (*.*)|*.*",
                Title = "Открыть файл с координатами"
            };

            if (dialog.ShowDialog() == true)
                LoadFile(dialog.FileName);
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(currentFilePath))
                SaveAs();
            else
                SaveFile(currentFilePath);
        }

        private void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            foreach (PointData point in points)
                point.PropertyChanged -= Point_PropertyChanged;
            points.Clear();
            currentFilePath = null;
            UpdateStatus();
            DrawGraph();
        }

        private void OpenMenuItem_Click(object sender, RoutedEventArgs e) => LoadButton_Click(sender, e);
        private void SaveMenuItem_Click(object sender, RoutedEventArgs e) => SaveButton_Click(sender, e);
        private void SaveAsMenuItem_Click(object sender, RoutedEventArgs e) => SaveAs();
        private void ExitMenuItem_Click(object sender, RoutedEventArgs e) => Close();
        private void AddMenuItem_Click(object sender, RoutedEventArgs e) => AddButton_Click(sender, e);
        private void ClearMenuItem_Click(object sender, RoutedEventArgs e) => ClearButton_Click(sender, e);

        private void LoadFile(string filePath)
        {
            try
            {
                var loaded = new ObservableCollection<PointData>();
                int skipped = 0;

                foreach (string rawLine in File.ReadLines(filePath))
                {
                    string line = rawLine.Trim();
                    if (line.Length == 0) continue;
                    if (line.StartsWith("X", StringComparison.OrdinalIgnoreCase) &&
                        line.Contains("Y", StringComparison.OrdinalIgnoreCase))
                        continue;

                    if (TryParsePoint(line, out double x, out double y))
                        loaded.Add(new PointData { X = x, Y = y });
                    else
                        skipped++;
                }

                if (loaded.Count == 0)
                {
                    MessageBox.Show("В выбранном файле не найдено корректных точек. Текущие данные сохранены.",
                        "Нет данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                foreach (PointData point in points)
                    point.PropertyChanged -= Point_PropertyChanged;
                points.Clear();
                foreach (PointData point in loaded) points.Add(point);
                currentFilePath = filePath;
                UpdateStatus();
                DrawGraph();

                statusText.Text = skipped == 0
                    ? $"Загружено точек: {loaded.Count}"
                    : $"Загружено: {loaded.Count}; пропущено строк: {skipped}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке файла:\n{ex.Message}",
                    "Ошибка загрузки", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static bool TryParsePoint(string line, out double x, out double y)
        {
            x = y = 0;
            char separator = line.Contains(';') ? ';' :
                             line.Contains('\t') ? '\t' : ',';
            string[] parts = line.Split(separator);
            return parts.Length == 2 &&
                   TryParseNumber(parts[0], out x) &&
                   TryParseNumber(parts[1], out y) &&
                   IsFinite(x) && IsFinite(y);
        }

        private static bool TryParseNumber(string value, out double number)
        {
            value = (value ?? string.Empty).Trim();
            return double.TryParse(value, NumberStyles.Float,
                       CultureInfo.InvariantCulture, out number)
                   || double.TryParse(value, NumberStyles.Float,
                       CultureInfo.CurrentCulture, out number)
                   || double.TryParse(value, NumberStyles.Float,
                       CultureInfo.GetCultureInfo("ru-RU"), out number);
        }

        private void SaveFile(string filePath)
        {
            try
            {
                dataGrid.CommitEdit(DataGridEditingUnit.Cell, true);
                dataGrid.CommitEdit(DataGridEditingUnit.Row, true);

                using (var writer = new StreamWriter(filePath, false, new UTF8Encoding(true)))
                {
                    writer.WriteLine("X,Y");
                    foreach (PointData point in points)
                    {
                        if (!IsFinite(point.X) || !IsFinite(point.Y)) continue;
                        writer.WriteLine(
                            $"{point.X.ToString("R", CultureInfo.InvariantCulture)},{point.Y.ToString("R", CultureInfo.InvariantCulture)}");
                    }
                }

                currentFilePath = filePath;
                statusText.Text = $"Сохранено точек: {points.Count}";
                MessageBox.Show("Данные успешно сохранены.", "Сохранение",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении файла:\n{ex.Message}",
                    "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SaveAs()
        {
            var dialog = new SaveFileDialog
            {
                Filter = "CSV (*.csv)|*.csv|Текстовые файлы (*.txt)|*.txt|Все файлы (*.*)|*.*",
                DefaultExt = "csv",
                AddExtension = true,
                Title = "Сохранить координаты"
            };

            if (dialog.ShowDialog() == true)
                SaveFile(dialog.FileName);
        }
    }
}
