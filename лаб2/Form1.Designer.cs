using System.Drawing;
using System.Windows.Forms;

namespace лаб2
{
    partial class Form1
    {
        private System.ComponentModel.IContainer components = null;
        private DataGridView dataGridView1;
        private ListBox fileListBox;
        private GraphControl graphControl;
        private Button addButton;
        private Button loadButton;
        private Button saveButton;
        private Button deleteButton;
        private Button loadAllButton;

        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            Text = "Лабораторная работа №2 — работа с графиками";
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(850, 560);
            ClientSize = new Size(1100, 700);
            Font = new Font("Segoe UI", 9F);

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(10),
                ColumnCount = 2,
                RowCount = 1
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58F));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42F));

            graphControl = new GraphControl { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 10, 0) };
            var graphToolTip = new ToolTip(components);
            graphToolTip.SetToolTip(graphControl,
                "Колесо мыши — масштабирование; правая или средняя кнопка — перемещение; двойной щелчок — вписать график.");
            root.Controls.Add(graphControl, 0, 0);

            var right = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 4,
                Margin = Padding.Empty
            };
            right.RowStyles.Add(new RowStyle(SizeType.Absolute, 150F));
            right.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
            right.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            right.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));

            fileListBox = new ListBox
            {
                Dock = DockStyle.Fill,
                IntegralHeight = false,
                Margin = new Padding(0, 0, 0, 8)
            };
            right.Controls.Add(fileListBox, 0, 0);

            var topButtons = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                Margin = new Padding(0, 0, 0, 6)
            };
            loadButton = MakeButton("Загрузить файлы", 125);
            loadButton.Click += LoadButton_Click;
            loadAllButton = MakeButton("Загрузить набор", 125);
            loadAllButton.Click += LoadAllButton_Click;
            topButtons.Controls.Add(loadButton);
            topButtons.Controls.Add(loadAllButton);
            right.Controls.Add(topButtons, 0, 1);

            dataGridView1 = new DataGridView
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 0, 8),
                AutoGenerateColumns = true,
                AllowUserToAddRows = true,
                AllowUserToDeleteRows = true,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            right.Controls.Add(dataGridView1, 0, 2);

            var bottomButtons = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                Margin = Padding.Empty
            };
            addButton = MakeButton("Добавить (4, 16)", 125);
            addButton.Click += AddButton_Click;
            deleteButton = MakeButton("Удалить набор", 120);
            deleteButton.Click += DeleteButton_Click;
            saveButton = MakeButton("Сохранить все", 120);
            saveButton.Click += SaveButton_Click;
            bottomButtons.Controls.Add(addButton);
            bottomButtons.Controls.Add(deleteButton);
            bottomButtons.Controls.Add(saveButton);
            right.Controls.Add(bottomButtons, 0, 3);

            root.Controls.Add(right, 1, 0);
            Controls.Add(root);
        }

        private static Button MakeButton(string text, int width)
        {
            return new Button
            {
                Text = text,
                Width = width,
                Height = 30,
                Margin = new Padding(0, 0, 6, 4),
                UseVisualStyleBackColor = true
            };
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null)
                components.Dispose();
            base.Dispose(disposing);
        }
    }
}
