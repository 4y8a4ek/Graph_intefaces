using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace лаб3
{
    public partial class MainWindow : Window
    {
        private ObservableCollection<PointData> points = new ObservableCollection<PointData>();
        private string? currentFilePath = null;

        public MainWindow()
        {
            InitializeComponent();

            dataGrid.ItemsSource = points;
            points.CollectionChanged += Points_CollectionChanged;

            // Начальные точки
            points.Add(new PointData { X = 0, Y = 0 });
            points.Add(new PointData { X = 1, Y = 1 });
            points.Add(new PointData { X = 2, Y = 4 });

            DrawGraph();
        }

        private void Points_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            DrawGraph();
        }

        // === Отрисовка графика (та же, что была) ===
        private void DrawGraph()
        {
            graphCanvas.Children.Clear();

            if (points.Count == 0) return;

            double minX = points.Min(p => p.X);
            double maxX = points.Max(p => p.X);
            double minY = points.Min(p => p.Y);
            double maxY = points.Max(p => p.Y);

            if (maxX - minX < 0.1) { minX -= 0.5; maxX += 0.5; }
            if (maxY - minY < 0.1) { minY -= 0.5; maxY += 0.5; }

            double padding = 20;
            double width = graphCanvas.ActualWidth - 2 * padding;
            double height = graphCanvas.ActualHeight - 2 * padding;

            if (width <= 0 || height <= 0) return;

            double ScaleX(double x) => padding + (x - minX) / (maxX - minX) * width;
            double ScaleY(double y) => padding + (maxY - y) / (maxY - minY) * height;

            // Оси
            Line axisX = new Line
            {
                X1 = padding,
                Y1 = ScaleY(0),
                X2 = padding + width,
                Y2 = ScaleY(0),
                Stroke = Brushes.Black,
                StrokeThickness = 1
            };
            Line axisY = new Line
            {
                X1 = ScaleX(0),
                Y1 = padding,
                X2 = ScaleX(0),
                Y2 = padding + height,
                Stroke = Brushes.Black,
                StrokeThickness = 1
            };
            graphCanvas.Children.Add(axisX);
            graphCanvas.Children.Add(axisY);

            // Полилиния
            Polyline polyline = new Polyline
            {
                Stroke = Brushes.Blue,
                StrokeThickness = 2
            };
            foreach (var p in points)
            {
                polyline.Points.Add(new System.Windows.Point(ScaleX(p.X), ScaleY(p.Y)));
            }
            graphCanvas.Children.Add(polyline);

            // Точки
            foreach (var p in points)
            {
                Ellipse ellipse = new Ellipse
                {
                    Width = 6,
                    Height = 6,
                    Fill = Brushes.Red
                };
                double x = ScaleX(p.X) - 3;
                double y = ScaleY(p.Y) - 3;
                Canvas.SetLeft(ellipse, x);
                Canvas.SetTop(ellipse, y);
                graphCanvas.Children.Add(ellipse);
            }

            // Подписи осей
            TextBlock labelX = new TextBlock { Text = "X", Foreground = Brushes.Black };
            Canvas.SetLeft(labelX, padding + width - 10);
            Canvas.SetTop(labelX, padding + height + 5);
            graphCanvas.Children.Add(labelX);

            TextBlock labelY = new TextBlock { Text = "Y", Foreground = Brushes.Black };
            Canvas.SetLeft(labelY, padding - 15);
            Canvas.SetTop(labelY, padding - 5);
            graphCanvas.Children.Add(labelY);
        }

        // === Обработчики кнопок ===
        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            points.Add(new PointData { X = 4, Y = 16 });
        }

        private void LoadButton_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog();
            ofd.Filter = "CSV files (*.csv)|*.csv|Text files (*.txt)|*.txt|All files (*.*)|*.*";
            ofd.Title = "Открыть файл с данными";
            if (ofd.ShowDialog() == true)
            {
                LoadFile(ofd.FileName);
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(currentFilePath))
                SaveAs();
            else
                SaveFile(currentFilePath);
        }

        private void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            points.Clear();
            currentFilePath = null;
        }

        // === Обработчики меню ===
        private void OpenMenuItem_Click(object sender, RoutedEventArgs e)
        {
            LoadButton_Click(sender, e);
        }

        private void SaveMenuItem_Click(object sender, RoutedEventArgs e)
        {
            SaveButton_Click(sender, e);
        }

        private void SaveAsMenuItem_Click(object sender, RoutedEventArgs e)
        {
            SaveAs();
        }

        private void ExitMenuItem_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }

        private void AddMenuItem_Click(object sender, RoutedEventArgs e)
        {
            AddButton_Click(sender, e);
        }

        private void ClearMenuItem_Click(object sender, RoutedEventArgs e)
        {
            ClearButton_Click(sender, e);
        }

        // === Вспомогательные методы для работы с файлами ===
        private void LoadFile(string filePath)
        {
            try
            {
                var lines = File.ReadAllLines(filePath);
                points.Clear();
                foreach (string line in lines)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    if (line.StartsWith("X") && line.Contains("Y")) continue; // пропуск заголовка
                    var parts = line.Split(',');
                    if (parts.Length == 2 &&
                        double.TryParse(parts[0], out double x) &&
                        double.TryParse(parts[1], out double y))
                    {
                        points.Add(new PointData { X = x, Y = y });
                    }
                }
                currentFilePath = filePath;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке файла: {ex.Message}");
            }
        }

        private void SaveFile(string filePath)
        {
            try
            {
                using (var sw = new StreamWriter(filePath))
                {
                    sw.WriteLine("X,Y");
                    foreach (var p in points)
                    {
                        sw.WriteLine($"{p.X},{p.Y}");
                    }
                }
                currentFilePath = filePath;
                MessageBox.Show("Данные успешно сохранены.");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении: {ex.Message}");
            }
        }

        private void SaveAs()
        {
            SaveFileDialog sfd = new SaveFileDialog();
            sfd.Filter = "CSV files (*.csv)|*.csv|Text files (*.txt)|*.txt|All files (*.*)|*.*";
            sfd.Title = "Сохранить данные как";
            if (sfd.ShowDialog() == true)
            {
                SaveFile(sfd.FileName);
            }
        }
    }
}