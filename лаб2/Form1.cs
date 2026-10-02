using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using OfficeOpenXml;

namespace лаб2
{
    public partial class Form1 : Form
    {
        private List<TableData> tables = new List<TableData>();
        private TableData currentTable = null;

        private Color[] seriesColors = new Color[]
        {
            Color.Red, Color.Blue, Color.Green, Color.Orange,
            Color.Purple, Color.Brown, Color.Cyan, Color.Magenta,
            Color.DarkGoldenrod, Color.DarkCyan, Color.Firebrick, Color.HotPink
        };
        private int colorIndex = 0;

        public Form1()
        {


            InitializeComponent();

            dataGridView1.ReadOnly = false;
            dataGridView1.AllowUserToAddRows = true;
            dataGridView1.AllowUserToDeleteRows = true;

            fileListBox.SelectedIndexChanged += FileListBox_SelectedIndexChanged;

            // Создаём таблицу по умолчанию
            CreateNewTable("Default");
            currentTable.Points.Add(new Data { X = 0, Y = 0 });
            currentTable.Points.Add(new Data { X = 1, Y = 1 });
            currentTable.Points.Add(new Data { X = 2, Y = 4 });
            currentTable.BindingSource.ResetBindings(false);

            // Обновляем график
            UpdateGraph();
        }

        private TableData CreateNewTable(string fileName)
        {
            TableData table = new TableData
            {
                FileName = fileName,
                Points = new List<Data>()
            };
            table.BindingSource = new BindingSource();
            table.BindingSource.DataSource = table.Points;
            table.BindingSource.ListChanged += (s, e) => UpdateGraph();

            tables.Add(table);
            fileListBox.Items.Add(fileName);
            fileListBox.SelectedItem = fileName;
            return table;
        }

        private void DeleteTable(TableData table)
        {
            if (table == null) return;
            tables.Remove(table);
            fileListBox.Items.Remove(table.FileName);
            if (currentTable == table)
            {
                currentTable = tables.FirstOrDefault();
                dataGridView1.DataSource = currentTable?.BindingSource;
                if (currentTable == null) dataGridView1.DataSource = null;
            }
            table.BindingSource.ListChanged -= (s, e) => UpdateGraph();
            UpdateGraph();
        }

        private void FileListBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (fileListBox.SelectedItem == null) return;
            string fileName = fileListBox.SelectedItem.ToString();
            currentTable = tables.FirstOrDefault(t => t.FileName == fileName);
            if (currentTable != null)
                dataGridView1.DataSource = currentTable.BindingSource;
            else
                dataGridView1.DataSource = null;
        }

        // Обновление графика: преобразуем данные всех таблиц в серии для контрола
        private void UpdateGraph()
        {
            List<SeriesInfo> seriesList = new List<SeriesInfo>();
            foreach (var table in tables)
            {
                var points = table.Points.Select(p => new PointF((float)p.X, (float)p.Y)).ToList();
                // Находим цвет (уже сохранён где-то?) – сохраним цвет в таблице
                // Для этого добавим поле Color в TableData
                seriesList.Add(new SeriesInfo
                {
                    Name = table.FileName,
                    Color = table.Color,
                    Points = points
                });
            }
            graphControl.SetData(seriesList);
        }

        // Загрузка файлов (CSV, TXT, XLSX)
        private void LoadButton_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Multiselect = true;
                ofd.Filter = "Data files (*.csv;*.txt;*.xlsx)|*.csv;*.txt;*.xlsx|All files (*.*)|*.*";
                ofd.Title = "Select data files";
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    foreach (string filePath in ofd.FileNames)
                    {
                        string fileName = Path.GetFileName(filePath);
                        if (tables.Any(t => t.FileName == fileName))
                        {
                            MessageBox.Show($"Table '{fileName}' already loaded. Skipping.");
                            continue;
                        }

                        List<Data> points = new List<Data>();
                        try
                        {
                            string ext = Path.GetExtension(filePath).ToLower();
                            if (ext == ".xlsx")
                            {
                                using (var package = new ExcelPackage(new FileInfo(filePath)))
                                {
                                    var worksheet = package.Workbook.Worksheets[0];
                                    int rowCount = worksheet.Dimension.Rows;
                                    for (int row = 1; row <= rowCount; row++)
                                    {
                                        object valX = worksheet.Cells[row, 1].Value;
                                        object valY = worksheet.Cells[row, 2].Value;
                                        if (valX != null && valY != null)
                                        {
                                            if (double.TryParse(valX.ToString(), out double x) &&
                                                double.TryParse(valY.ToString(), out double y))
                                            {
                                                points.Add(new Data { X = x, Y = y });
                                            }
                                        }
                                    }
                                }
                            }
                            else
                            {
                                foreach (string line in File.ReadAllLines(filePath))
                                {
                                    if (string.IsNullOrWhiteSpace(line)) continue;
                                    if (line.StartsWith("X") && line.Contains("Y")) continue;
                                    var parts = line.Split(',');
                                    if (parts.Length == 2 &&
                                        double.TryParse(parts[0], out double x) &&
                                        double.TryParse(parts[1], out double y))
                                    {
                                        points.Add(new Data { X = x, Y = y });
                                    }
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show($"Error reading '{fileName}': {ex.Message}");
                            continue;
                        }

                        if (points.Count == 0)
                        {
                            MessageBox.Show($"No valid data found in '{fileName}'. Skipping.");
                            continue;
                        }

                        var table = CreateNewTable(fileName);
                        table.Points.AddRange(points);
                        table.BindingSource.ResetBindings(false);
                        // Назначаем цвет
                        table.Color = seriesColors[colorIndex % seriesColors.Length];
                        colorIndex++;
                        UpdateGraph();
                    }
                }
            }
        }

        // Загрузка всех таблиц из единого файла
        private void LoadAllButton_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Multiselect = false;
                ofd.Filter = "Data files (*.txt)|*.txt|All files (*.*)|*.*";
                ofd.Title = "Load all tables from file";
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        string[] lines = File.ReadAllLines(ofd.FileName);
                        string currentFileName = null;
                        List<Data> currentPoints = null;

                        foreach (string line in lines)
                        {
                            if (string.IsNullOrWhiteSpace(line)) continue;
                            if (line.StartsWith("[") && line.EndsWith("]"))
                            {
                                if (currentFileName != null && currentPoints != null && currentPoints.Count > 0)
                                {
                                    var table = CreateNewTable(currentFileName);
                                    table.Points.AddRange(currentPoints);
                                    table.BindingSource.ResetBindings(false);
                                    table.Color = seriesColors[colorIndex % seriesColors.Length];
                                    colorIndex++;
                                }
                                currentFileName = line.Substring(1, line.Length - 2);
                                currentPoints = new List<Data>();
                            }
                            else
                            {
                                var parts = line.Split(',');
                                if (parts.Length == 2 &&
                                    double.TryParse(parts[0], out double x) &&
                                    double.TryParse(parts[1], out double y))
                                {
                                    currentPoints?.Add(new Data { X = x, Y = y });
                                }
                            }
                        }
                        if (currentFileName != null && currentPoints != null && currentPoints.Count > 0)
                        {
                            var table = CreateNewTable(currentFileName);
                            table.Points.AddRange(currentPoints);
                            table.BindingSource.ResetBindings(false);
                            table.Color = seriesColors[colorIndex % seriesColors.Length];
                            colorIndex++;
                        }
                        UpdateGraph();
                        MessageBox.Show("All data loaded successfully.");
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Error loading: {ex.Message}");
                    }
                }
            }
        }

        // Сохранение всех таблиц
        private void SaveButton_Click(object sender, EventArgs e)
        {
            if (tables.Count == 0)
            {
                MessageBox.Show("No data to save.");
                return;
            }
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Filter = "Data files (*.txt)|*.txt|All files (*.*)|*.*";
                sfd.Title = "Save all tables";
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        using (StreamWriter sw = new StreamWriter(sfd.FileName))
                        {
                            foreach (var table in tables)
                            {
                                sw.WriteLine($"[{table.FileName}]");
                                foreach (var point in table.Points)
                                    sw.WriteLine($"{point.X},{point.Y}");
                            }
                        }
                        MessageBox.Show("Data saved successfully.");
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Error saving: {ex.Message}");
                    }
                }
            }
        }

        private void AddButton_Click(object sender, EventArgs e)
        {
            if (currentTable == null)
            {
                MessageBox.Show("No file selected.");
                return;
            }
            currentTable.Points.Add(new Data { X = 4, Y = 16 });
            currentTable.BindingSource.ResetBindings(false);
            UpdateGraph();
        }

        private void DeleteButton_Click(object sender, EventArgs e)
        {
            if (currentTable == null) return;
            if (MessageBox.Show($"Delete '{currentTable.FileName}'?", "Confirm", MessageBoxButtons.YesNo) == DialogResult.Yes)
                DeleteTable(currentTable);
        }

        // Класс для хранения данных таблицы (добавлено поле Color)
        public class TableData
        {
            public string FileName { get; set; }
            public List<Data> Points { get; set; }
            public BindingSource BindingSource { get; set; }
            public Color Color { get; set; } = Color.Black;
        }
    }

    public class Data
    {
        public double X { get; set; }
        public double Y { get; set; }
    }
}