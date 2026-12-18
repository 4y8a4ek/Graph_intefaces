using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.IO.Compression;
using System.Xml.Linq;

namespace лаб2
{
    public partial class Form1 : Form
    {
        private readonly List<TableData> tables = new List<TableData>();
        private TableData currentTable;
        private readonly Color[] seriesColors =
        {
            Color.Red, Color.Blue, Color.Green, Color.DarkOrange,
            Color.Purple, Color.Brown, Color.Cyan, Color.Magenta,
            Color.DarkGoldenrod, Color.DarkCyan, Color.Firebrick, Color.HotPink
        };
        private int colorIndex;

        public Form1()
        {
            InitializeComponent();

            dataGridView1.AutoGenerateColumns = true;
            dataGridView1.AllowUserToAddRows = true;
            dataGridView1.AllowUserToDeleteRows = true;
            dataGridView1.SelectionMode = DataGridViewSelectionMode.CellSelect;
            fileListBox.DisplayMember = nameof(TableData.DisplayName);

            fileListBox.SelectedIndexChanged += FileListBox_SelectedIndexChanged;
            dataGridView1.DataError += (s, e) =>
            {
                e.ThrowException = false;
                MessageBox.Show("Введите корректные числовые значения X и Y.",
                    "Некорректные данные", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            };

            TableData initial = CreateNewTable("Default");
            initial.Points.Add(new Data { X = 0, Y = 0 });
            initial.Points.Add(new Data { X = 1, Y = 1 });
            initial.Points.Add(new Data { X = 2, Y = 4 });
            SelectTable(initial);
            UpdateGraph();
        }

        private TableData CreateNewTable(string fileName)
        {
            string uniqueName = fileName;
            int suffix = 2;
            while (tables.Any(t => string.Equals(t.FileName, uniqueName, StringComparison.OrdinalIgnoreCase)))
                uniqueName = $"{fileName} ({suffix++})";

            var table = new TableData
            {
                FileName = uniqueName,
                Points = new BindingList<Data>(),
                Color = seriesColors[colorIndex++ % seriesColors.Length]
            };
            table.BindingSource = new BindingSource { DataSource = table.Points };
            table.BindingSource.ListChanged += Table_ListChanged;

            tables.Add(table);
            fileListBox.Items.Add(table);
            fileListBox.SelectedItem = table;
            return table;
        }

        private void Table_ListChanged(object sender, ListChangedEventArgs e)
        {
            UpdateGraph();
        }

        private void SelectTable(TableData table)
        {
            currentTable = table;
            if (table != null)
            {
                fileListBox.SelectedItem = table;
                dataGridView1.DataSource = table.BindingSource;
            }
            else
            {
                dataGridView1.DataSource = null;
            }
        }

        private void FileListBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            SelectTable(fileListBox.SelectedItem as TableData);
        }

        private void UpdateGraph()
        {
            if (graphControl == null || graphControl.IsDisposed) return;

            var series = tables.Select(table => new SeriesInfo
            {
                Name = table.FileName,
                Color = table.Color,
                Points = table.Points
                    .Where(p => p != null && IsFinite(p.X) && IsFinite(p.Y))
                    .Select(p => new PointF((float)p.X, (float)p.Y))
                    .ToList()
            }).ToList();

            graphControl.SetData(series);
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        private static bool TryParseNumber(string value, out double result)
        {
            value = (value ?? string.Empty).Trim();
            return double.TryParse(value, NumberStyles.Float,
                       CultureInfo.InvariantCulture, out result)
                   || double.TryParse(value, NumberStyles.Float,
                       CultureInfo.CurrentCulture, out result)
                   || double.TryParse(value, NumberStyles.Float,
                       CultureInfo.GetCultureInfo("ru-RU"), out result);
        }

        private static bool TryParsePoint(string line, out Data point)
        {
            point = null;
            if (string.IsNullOrWhiteSpace(line)) return false;

            char separator = line.Contains(';') ? ';' :
                             line.Contains('\t') ? '\t' : ',';
            string[] parts = line.Split(separator);
            if (parts.Length != 2) return false;

            if (!TryParseNumber(parts[0], out double x) ||
                !TryParseNumber(parts[1], out double y) ||
                !IsFinite(x) || !IsFinite(y))
                return false;

            point = new Data { X = x, Y = y };
            return true;
        }

        private List<Data> ReadTextPoints(string path)
        {
            var result = new List<Data>();
            foreach (string line in File.ReadLines(path))
            {
                string trimmed = line.Trim();
                if (trimmed.Length == 0) continue;
                if (trimmed.StartsWith("X", StringComparison.OrdinalIgnoreCase) &&
                    trimmed.Contains("Y", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (TryParsePoint(trimmed, out Data point))
                    result.Add(point);
            }
            return result;
        }

        // Чтение XLSX без сторонних NuGet-пакетов.
        // Поддерживаются числовые ячейки, shared strings и inline strings.
        private List<Data> ReadExcelPoints(string path)
        {
            var result = new List<Data>();
            using (var archive = ZipFile.OpenRead(path))
            {
                XNamespace main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
                var sheetEntry = archive.GetEntry("xl/worksheets/sheet1.xml");
                if (sheetEntry == null)
                    throw new InvalidDataException("В XLSX не найден первый лист (sheet1.xml).");

                var sharedStrings = new List<string>();
                var stringsEntry = archive.GetEntry("xl/sharedStrings.xml");
                if (stringsEntry != null)
                {
                    using (var stream = stringsEntry.Open())
                    {
                        var stringsDoc = XDocument.Load(stream);
                        foreach (var item in stringsDoc.Descendants(main + "si"))
                            sharedStrings.Add(string.Concat(item.Descendants(main + "t").Select(t => t.Value)));
                    }
                }

                XDocument sheetDoc;
                using (var stream = sheetEntry.Open()) sheetDoc = XDocument.Load(stream);

                foreach (var row in sheetDoc.Descendants(main + "row"))
                {
                    string xText = null;
                    string yText = null;
                    foreach (var cell in row.Elements(main + "c"))
                    {
                        string reference = (string)cell.Attribute("r") ?? string.Empty;
                        int column = GetExcelColumnNumber(reference);
                        if (column != 1 && column != 2) continue;

                        string type = (string)cell.Attribute("t") ?? string.Empty;
                        string value = cell.Element(main + "v")?.Value;
                        if (type == "s" && int.TryParse(value, out int sharedIndex) &&
                            sharedIndex >= 0 && sharedIndex < sharedStrings.Count)
                            value = sharedStrings[sharedIndex];
                        else if (type == "inlineStr")
                            value = string.Concat(cell.Descendants(main + "t").Select(t => t.Value));

                        if (column == 1) xText = value;
                        else yText = value;
                    }

                    if (TryParseNumber(xText, out double x) &&
                        TryParseNumber(yText, out double y) && IsFinite(x) && IsFinite(y))
                        result.Add(new Data { X = x, Y = y });
                }
            }
            return result;
        }

        private static int GetExcelColumnNumber(string cellReference)
        {
            int number = 0;
            foreach (char ch in cellReference)
            {
                if (ch < 'A' || ch > 'Z') break;
                number = number * 26 + (ch - 'A' + 1);
            }
            return number;
        }

        private void LoadButton_Click(object sender, EventArgs e)
        {
            using (var dialog = new OpenFileDialog
            {
                Multiselect = true,
                Filter = "Файлы данных (*.csv;*.txt;*.xlsx)|*.csv;*.txt;*.xlsx|CSV (*.csv)|*.csv|Текст (*.txt)|*.txt|Excel (*.xlsx)|*.xlsx|Все файлы (*.*)|*.*",
                Title = "Загрузить наборы точек"
            })
            {
                if (dialog.ShowDialog() != DialogResult.OK) return;

                int loaded = 0;
                foreach (string path in dialog.FileNames)
                {
                    try
                    {
                        string extension = Path.GetExtension(path).ToLowerInvariant();
                        List<Data> points = extension == ".xlsx"
                            ? ReadExcelPoints(path)
                            : ReadTextPoints(path);

                        if (points.Count == 0)
                        {
                            MessageBox.Show($"В файле «{Path.GetFileName(path)}» не найдено корректных точек.",
                                "Нет данных", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            continue;
                        }

                        TableData table = CreateNewTable(Path.GetFileName(path));
                        foreach (Data point in points) table.Points.Add(point);
                        loaded++;
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Не удалось загрузить «{Path.GetFileName(path)}»:\n{ex.Message}",
                            "Ошибка загрузки", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }

                UpdateGraph();
                if (loaded > 0)
                    MessageBox.Show($"Успешно загружено наборов: {loaded}.", "Загрузка завершена",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void LoadAllButton_Click(object sender, EventArgs e)
        {
            using (var dialog = new OpenFileDialog
            {
                Filter = "Текстовые файлы (*.txt)|*.txt|Все файлы (*.*)|*.*",
                Title = "Загрузить все таблицы"
            })
            {
                if (dialog.ShowDialog() != DialogResult.OK) return;

                try
                {
                    string name = null;
                    var points = new List<Data>();
                    int loaded = 0;

                    Action commit = () =>
                    {
                        if (string.IsNullOrWhiteSpace(name) || points.Count == 0) return;
                        TableData table = CreateNewTable(name);
                        foreach (Data point in points) table.Points.Add(point);
                        loaded++;
                    };

                    foreach (string rawLine in File.ReadLines(dialog.FileName))
                    {
                        string line = rawLine.Trim();
                        if (line.Length == 0) continue;

                        if (line.StartsWith("[") && line.EndsWith("]") && line.Length > 2)
                        {
                            commit();
                            name = line.Substring(1, line.Length - 2).Trim();
                            points = new List<Data>();
                        }
                        else if (TryParsePoint(line, out Data point))
                        {
                            points.Add(point);
                        }
                    }
                    commit();
                    UpdateGraph();

                    MessageBox.Show($"Загружено таблиц: {loaded}.", "Загрузка завершена",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка загрузки:\n{ex.Message}", "Ошибка",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void SaveButton_Click(object sender, EventArgs e)
        {
            if (tables.Count == 0)
            {
                MessageBox.Show("Нет данных для сохранения.", "Сохранение",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var dialog = new SaveFileDialog
            {
                Filter = "Текстовые файлы (*.txt)|*.txt|Все файлы (*.*)|*.*",
                DefaultExt = "txt",
                AddExtension = true,
                Title = "Сохранить все таблицы"
            })
            {
                if (dialog.ShowDialog() != DialogResult.OK) return;

                try
                {
                    using (var writer = new StreamWriter(dialog.FileName, false))
                    {
                        foreach (TableData table in tables)
                        {
                            writer.WriteLine($"[{table.FileName}]");
                            foreach (Data point in table.Points)
                            {
                                writer.WriteLine(
                                    $"{point.X.ToString("R", CultureInfo.InvariantCulture)},{point.Y.ToString("R", CultureInfo.InvariantCulture)}");
                            }
                            writer.WriteLine();
                        }
                    }

                    MessageBox.Show("Все таблицы успешно сохранены.", "Сохранение",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка сохранения:\n{ex.Message}", "Ошибка",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void AddButton_Click(object sender, EventArgs e)
        {
            if (currentTable == null)
            {
                MessageBox.Show("Сначала выберите таблицу.", "Нет выбранной таблицы",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            currentTable.Points.Add(new Data { X = 4, Y = 16 });
            int newRowIndex = dataGridView1.AllowUserToAddRows
                ? dataGridView1.Rows.Count - 2
                : dataGridView1.Rows.Count - 1;
            if (newRowIndex >= 0)
                dataGridView1.CurrentCell = dataGridView1.Rows[newRowIndex].Cells[0];
        }

        private void DeleteButton_Click(object sender, EventArgs e)
        {
            if (currentTable == null) return;

            if (MessageBox.Show($"Удалить набор «{currentTable.FileName}»?", "Подтверждение",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            TableData toDelete = currentTable;
            toDelete.BindingSource.ListChanged -= Table_ListChanged;
            tables.Remove(toDelete);
            fileListBox.Items.Remove(toDelete);
            currentTable = null;

            if (tables.Count > 0)
                SelectTable(tables[0]);
            else
                dataGridView1.DataSource = null;

            UpdateGraph();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            foreach (TableData table in tables)
                table.BindingSource.ListChanged -= Table_ListChanged;
            base.OnFormClosed(e);
        }

        public sealed class TableData
        {
            public string FileName { get; set; }
            public string DisplayName => FileName;
            public BindingList<Data> Points { get; set; }
            public BindingSource BindingSource { get; set; }
            public Color Color { get; set; }
        }
    }
}
