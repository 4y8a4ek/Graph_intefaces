using System.Windows.Forms;

namespace лаб2
{
    partial class Form1
    {
        private System.ComponentModel.IContainer components = null;
        private DataGridView dataGridView1;
        private ListBox fileListBox;
        private GraphControl graphControl;  // наш контрол
        private Button addButton;
        private Button loadButton;
        private Button saveButton;
        private Button deleteButton;
        private Button loadAllButton;

        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();

            this.Text = "Graph with Zoom & Pan";
            this.Size = new System.Drawing.Size(900, 600);
            this.StartPosition = FormStartPosition.CenterScreen;

            // ListBox – список загруженных файлов
            fileListBox = new ListBox();
            fileListBox.Location = new System.Drawing.Point(330, 12);
            fileListBox.Size = new System.Drawing.Size(200, 150);
            fileListBox.TabIndex = 0;

            // DataGridView – данные выбранного файла
            dataGridView1 = new DataGridView();
            dataGridView1.Location = new System.Drawing.Point(540, 12);
            dataGridView1.Size = new System.Drawing.Size(240, 200);
            dataGridView1.ReadOnly = false;
            dataGridView1.AllowUserToAddRows = true;
            dataGridView1.AllowUserToDeleteRows = true;
            dataGridView1.TabIndex = 1;

            // Кнопка "Add Point"
            addButton = new Button();
            addButton.Text = "Add Point (4,16)";
            addButton.Location = new System.Drawing.Point(540, 220);
            addButton.Size = new System.Drawing.Size(120, 30);
            addButton.Click += AddButton_Click;

            // Кнопка "Delete Selected"
            deleteButton = new Button();
            deleteButton.Text = "Delete Selected";
            deleteButton.Location = new System.Drawing.Point(670, 220);
            deleteButton.Size = new System.Drawing.Size(110, 30);
            deleteButton.Click += DeleteButton_Click;

            // Кнопка "Load File(s)"
            loadButton = new Button();
            loadButton.Text = "Load File(s)";
            loadButton.Location = new System.Drawing.Point(330, 170);
            loadButton.Size = new System.Drawing.Size(95, 30);
            loadButton.Click += LoadButton_Click;

            // Кнопка "Load All"
            loadAllButton = new Button();
            loadAllButton.Text = "Load All";
            loadAllButton.Location = new System.Drawing.Point(435, 170);
            loadAllButton.Size = new System.Drawing.Size(95, 30);
            loadAllButton.Click += LoadAllButton_Click;

            // Кнопка "Save All"
            saveButton = new Button();
            saveButton.Text = "Save All";
            saveButton.Location = new System.Drawing.Point(330, 210);
            saveButton.Size = new System.Drawing.Size(200, 30);
            saveButton.Click += SaveButton_Click;

            // GraphControl – заменяет Chart
            graphControl = new GraphControl();
            graphControl.Location = new System.Drawing.Point(12, 12);
            graphControl.Size = new System.Drawing.Size(300, 300);
            graphControl.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

            // Добавляем все элементы на форму
            this.Controls.Add(fileListBox);
            this.Controls.Add(dataGridView1);
            this.Controls.Add(addButton);
            this.Controls.Add(deleteButton);
            this.Controls.Add(loadButton);
            this.Controls.Add(loadAllButton);
            this.Controls.Add(saveButton);
            this.Controls.Add(graphControl);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
                components.Dispose();
            base.Dispose(disposing);
        }
    }
}