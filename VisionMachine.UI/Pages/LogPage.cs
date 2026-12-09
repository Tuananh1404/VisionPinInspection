using System;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace VisionMachine.UI.Pages
{
    public class LogPage : UserControl
    {
        private readonly DataGridView _logGrid;
        private readonly ComboBox _resultFilter;
        private readonly DateTimePicker _dateFilter;
        private readonly Label _totalValue;
        private readonly Label _okValue;
        private readonly Label _ngValue;
        private readonly Label _yieldValue;

        public LogPage()
        {
            BackColor = Color.FromArgb(12, 14, 16);
            Dock = DockStyle.Fill;

            var title = CreateLabel("Inspection Log", new Point(28, 22), 20F, FontStyle.Bold, Color.FromArgb(240, 242, 245));
            var subtitle = CreateLabel("Production history, inspection results and machine events", new Point(31, 60), 9F, FontStyle.Regular, Color.FromArgb(170, 177, 184));
            Controls.Add(title);
            Controls.Add(subtitle);

            var filterPanel = new Panel
            {
                BackColor = Color.FromArgb(28, 30, 32),
                BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(28, 92),
                Size = new Size(900, 58),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            filterPanel.Controls.Add(CreateLabel("DATE", new Point(16, 20), 8F, FontStyle.Bold, Color.FromArgb(170, 177, 184)));
            _dateFilter = new DateTimePicker
            {
                Format = DateTimePickerFormat.Short,
                Location = new Point(62, 14),
                Size = new Size(120, 24),
                Value = DateTime.Today
            };
            filterPanel.Controls.Add(_dateFilter);

            filterPanel.Controls.Add(CreateLabel("RESULT", new Point(204, 20), 8F, FontStyle.Bold, Color.FromArgb(170, 177, 184)));
            _resultFilter = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(18, 20, 22),
                ForeColor = Color.FromArgb(240, 242, 245),
                Location = new Point(260, 14),
                Size = new Size(110, 24)
            };
            _resultFilter.Items.AddRange(new object[] { "ALL", "OK", "NG", "SYSTEM" });
            _resultFilter.SelectedIndex = 0;
            filterPanel.Controls.Add(_resultFilter);

            var refreshButton = CreateButton("REFRESH", new Point(390, 12), new Size(110, 30), Color.FromArgb(58, 62, 68), Color.White);
            refreshButton.Click += (_, __) => LoadLogRows();
            filterPanel.Controls.Add(refreshButton);

            var exportButton = CreateButton("EXPORT CSV", new Point(510, 12), new Size(120, 30), Color.FromArgb(35, 139, 88), Color.White);
            exportButton.Click += OnExportClick;
            filterPanel.Controls.Add(exportButton);

            var clearButton = CreateButton("CLEAR", new Point(640, 12), new Size(100, 30), Color.FromArgb(127, 38, 38), Color.White);
            clearButton.Click += (_, __) => _logGrid.Rows.Clear();
            filterPanel.Controls.Add(clearButton);
            Controls.Add(filterPanel);

            _totalValue = CreateSummaryCard("TOTAL", "0", new Point(28, 166), Color.FromArgb(220, 224, 228));
            _okValue = CreateSummaryCard("OK", "0", new Point(178, 166), Color.FromArgb(116, 221, 126));
            _ngValue = CreateSummaryCard("NG", "0", new Point(328, 166), Color.FromArgb(248, 113, 113));
            _yieldValue = CreateSummaryCard("YIELD", "0.0%", new Point(478, 166), Color.FromArgb(35, 139, 88));

            _logGrid = new DataGridView
            {
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.FromArgb(18, 20, 22),
                BorderStyle = BorderStyle.FixedSingle,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single,
                EnableHeadersVisualStyles = false,
                Location = new Point(28, 244),
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                Size = new Size(900, 360)
            };
            _logGrid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.FromArgb(42, 45, 48),
                ForeColor = Color.FromArgb(240, 242, 245),
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                Alignment = DataGridViewContentAlignment.MiddleLeft
            };
            _logGrid.DefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.FromArgb(24, 26, 28),
                ForeColor = Color.FromArgb(220, 224, 228),
                SelectionBackColor = Color.FromArgb(65, 72, 78),
                SelectionForeColor = Color.White,
                Font = new Font("Segoe UI", 9F)
            };
            _logGrid.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle { BackColor = Color.FromArgb(29, 31, 33) };
            _logGrid.Columns.Add("Time", "TIME");
            _logGrid.Columns.Add("Model", "MODEL");
            _logGrid.Columns.Add("Serial", "SERIAL / LOT");
            _logGrid.Columns.Add("Result", "RESULT");
            _logGrid.Columns.Add("Defect", "DEFECT / MESSAGE");
            _logGrid.Columns.Add("Operator", "OPERATOR");
            Controls.Add(_logGrid);

            Resize += (_, __) => ResizeLayout(filterPanel);
            LoadLogRows();
        }

        private Label CreateSummaryCard(string caption, string value, Point location, Color valueColor)
        {
            var card = new Panel
            {
                BackColor = Color.FromArgb(28, 30, 32),
                BorderStyle = BorderStyle.FixedSingle,
                Location = location,
                Size = new Size(135, 62)
            };
            card.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            card.Controls.Add(CreateLabel(caption, new Point(12, 8), 8F, FontStyle.Bold, Color.FromArgb(170, 177, 184)));
            var valueLabel = CreateLabel(value, new Point(12, 25), 17F, FontStyle.Bold, valueColor);
            card.Controls.Add(valueLabel);
            Controls.Add(card);
            return valueLabel;
        }

        private static Label CreateLabel(string text, Point location, float size, FontStyle style, Color color)
        {
            return new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", size, style),
                ForeColor = color,
                Location = location,
                Text = text
            };
        }

        private static Button CreateButton(string text, Point location, Size size, Color backColor, Color foreColor)
        {
            var button = new Button
            {
                BackColor = backColor,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                ForeColor = foreColor,
                Location = location,
                Size = size,
                Text = text,
                UseVisualStyleBackColor = false
            };
            button.FlatAppearance.BorderSize = 0;
            return button;
        }

        private void ResizeLayout(Control filterPanel)
        {
            filterPanel.Width = Math.Max(650, ClientSize.Width - 56);
            _logGrid.Width = Math.Max(650, ClientSize.Width - 56);
            _logGrid.Height = Math.Max(180, ClientSize.Height - 272);
        }

        private void LoadLogRows()
        {
            _logGrid.Rows.Clear();
            var selectedResult = _resultFilter.SelectedItem == null ? "ALL" : _resultFilter.SelectedItem.ToString();
            var rows = new[]
            {
                new[] { "08:42:16", "JEA-FPD", "LOT-240921-001", "OK", "Pass", "AUTO" },
                new[] { "08:41:58", "JEA-FPD", "LOT-240921-000", "NG", "Pin alignment out of tolerance", "AUTO" },
                new[] { "08:40:27", "JEA-FPD", "LOT-240921-999", "OK", "Pass", "AUTO" },
                new[] { "08:38:04", "JEA-FPD", "LOT-240921-998", "SYSTEM", "PLC trigger received", "SYSTEM" }
            };

            foreach (var row in rows)
            {
                if (selectedResult != "ALL" && row[3] != selectedResult)
                {
                    continue;
                }

                var index = _logGrid.Rows.Add(row);
                _logGrid.Rows[index].Cells[3].Style.ForeColor = row[3] == "OK" ? Color.FromArgb(139, 200, 160) : row[3] == "NG" ? Color.FromArgb(248, 113, 113) : Color.FromArgb(139, 200, 160);
            }

            UpdateSummary();
        }

        private void UpdateSummary()
        {
            var total = _logGrid.Rows.Count;
            var ok = 0;
            var ng = 0;
            foreach (DataGridViewRow row in _logGrid.Rows)
            {
                if (row.Cells[3].Value.ToString() == "OK") ok++;
                if (row.Cells[3].Value.ToString() == "NG") ng++;
            }

            _totalValue.Text = total.ToString();
            _okValue.Text = ok.ToString();
            _ngValue.Text = ng.ToString();
            _yieldValue.Text = ok + ng == 0 ? "0.0%" : (ok * 100.0 / (ok + ng)).ToString("0.0") + "%";
        }

        private void OnExportClick(object sender, EventArgs e)
        {
            using (var dialog = new SaveFileDialog { Filter = "CSV files (*.csv)|*.csv", FileName = "inspection-log-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".csv" })
            {
                if (dialog.ShowDialog() != DialogResult.OK) return;
                var builder = new StringBuilder("TIME,MODEL,SERIAL / LOT,RESULT,DEFECT / MESSAGE,OPERATOR\r\n");
                foreach (DataGridViewRow row in _logGrid.Rows)
                {
                    for (var column = 0; column < row.Cells.Count; column++)
                    {
                        if (column > 0) builder.Append(',');
                        builder.Append('"').Append(row.Cells[column].Value).Append('"');
                    }
                    builder.AppendLine();
                }
                File.WriteAllText(dialog.FileName, builder.ToString(), Encoding.UTF8);
            }
        }
    }
}