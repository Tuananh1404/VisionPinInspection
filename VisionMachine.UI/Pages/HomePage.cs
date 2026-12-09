using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace VisionMachine.UI.Pages
{
    public class HomePage : UserControl
    {
        private PictureBox pictureImage;
        private Label lblResult;
        private Label lblMessage;
        private Label lblTotalCount;
        private Label lblOkCount;
        private Label lblNgCount;
        private Button btnStartAuto;
        private Button btnStopAuto;
        private int totalCount;
        private int okCount;
        private int ngCount;
        private readonly List<Panel> imageCells = new List<Panel>();

        public HomePage()
        {
            InitializeLayout();
        }

        public event Action StartAutoRequested;
        public event Action StopAutoRequested;

        private void InitializeLayout()
        {
            BackColor = Color.FromArgb(36, 37, 38);
            Dock = DockStyle.Fill;

            var outerFrame = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(45, 46, 47),
                Padding = new Padding(12, 10, 12, 12),
                BorderStyle = BorderStyle.FixedSingle
            };

            var machinePanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(36, 37, 38),
                BorderStyle = BorderStyle.FixedSingle
            };

            var midBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 30,
                BackColor = Color.FromArgb(48, 49, 50),
                Padding = new Padding(4, 0, 4, 0),
                FlowDirection = FlowDirection.LeftToRight
            };

            var tabMain = CreateTabButton("▤  Main", true);
            var tabWork = CreateTabButton("▦  Work", false);
            var tabModel = CreateTabButton("◇  Model", false);
            var tabGmes = CreateTabButton("◎  GMES", false);
            var tabConfig = CreateTabButton("⚙  Config", false);
            var tabCallRobot = CreateTabButton("↗  Call Robot", false);
            var tabLight = CreateTabButton("☼  Light", false);
            var tabLog = CreateTabButton("≡  Log", false);
            var tabClear = CreateTabButton("×  Clear", false);

            midBar.Controls.AddRange(new Control[]
            {
                tabMain,
                tabWork,
                tabModel,
                tabGmes,
                tabConfig,
                tabCallRobot,
                tabLight,
                tabLog,
                tabClear
            });

            var workArea = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(43, 44, 45),
                Padding = new Padding(8, 6, 8, 8),
                ColumnCount = 2,
                RowCount = 1
            };

            workArea.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 75F));
            workArea.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            workArea.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            var imageArea = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(55, 56, 57),
                BorderStyle = BorderStyle.FixedSingle,
                Padding = new Padding(6)
            };

            var grid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Color.FromArgb(47, 48, 49),
                Padding = new Padding(4),
                Margin = new Padding(0)
            };

            grid.ColumnStyles.Clear();
            grid.RowStyles.Clear();
            for (int i = 0; i < 2; i++)
            {
                grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            }

            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            for (int i = 0; i < 2; i++)
            {
                var cell = new Panel
                {
                    BackColor = Color.FromArgb(67, 68, 69),
                    BorderStyle = BorderStyle.FixedSingle,
                    Margin = new Padding(4),
                    Padding = new Padding(2),
                    Dock = DockStyle.Fill
                };

                var imagePanel = new PictureBox
                {
                    Dock = DockStyle.Fill,
                    BackColor = Color.FromArgb(58, 59, 60),
                    BorderStyle = BorderStyle.FixedSingle,
                    SizeMode = PictureBoxSizeMode.Zoom,
                    Margin = new Padding(0)
                };

                var cameraTitle = new Label
                {
                    AutoSize = false,
                    BackColor = Color.FromArgb(69, 70, 71),
                    Dock = DockStyle.Top,
                    Height = 28,
                    Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(232, 233, 230),
                    Padding = new Padding(8, 0, 0, 0),
                    TextAlign = ContentAlignment.MiddleLeft,
                    Text = i == 0 ? "[AOI-01] PIN-01" : "[AOI-02] PIN-02"
                };

                var badge = new Label
                {
                    AutoSize = false,
                    Font = new Font("Segoe UI", 21F, FontStyle.Bold),
                    ForeColor = i % 2 == 0 ? Color.FromArgb(162, 222, 83) : Color.FromArgb(232, 104, 93),
                    BackColor = Color.FromArgb(73, 74, 75),
                    Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
                    Location = new Point(0, 0),
                    Size = new Size(72, 66),
                    TextAlign = ContentAlignment.MiddleCenter,
                    Text = i % 2 == 0 ? "OK" : "NG"
                };

                imagePanel.Controls.Add(cameraTitle);
                imagePanel.Controls.Add(badge);
                imagePanel.Resize += (_, __) =>
                {
                    badge.Location = new Point(imagePanel.ClientSize.Width - badge.Width - 10, imagePanel.ClientSize.Height - badge.Height - 10);
                };
                cell.Controls.Add(imagePanel);
                grid.Controls.Add(cell, i % 2, i / 2);
                imageCells.Add(cell);
            }

            imageArea.Controls.Add(grid);

            var rightPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(43, 44, 45),
                Padding = new Padding(8, 6, 8, 6)
            };

            var statusCard = new Panel
            {
                Dock = DockStyle.Top,
                Height = 136,
                BackColor = Color.FromArgb(61, 62, 63),
                BorderStyle = BorderStyle.FixedSingle
            };

            var statusTitle = new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(225, 226, 222),
                Location = new Point(12, 10),
                Text = "Inspection"
            };

            lblResult = new Label
            {
                AutoSize = false,
                BackColor = Color.FromArgb(174, 82, 75),
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 27F, FontStyle.Bold),
                ForeColor = Color.FromArgb(250, 250, 248),
                Location = new Point(12, 34),
                Size = new Size(180, 74),
                Text = "NG",
                TextAlign = ContentAlignment.MiddleCenter
            };

            statusCard.Controls.Add(statusTitle);
            statusCard.Controls.Add(lblResult);

            var infoTable = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(48, 49, 50),
                Padding = new Padding(0, 10, 0, 0)
            };

            var dataRows = new[]
            {
                new { Title = "Model", Value = "MODEL-A" },
                new { Title = "Barcode", Value = "WAITING" },
                new { Title = "Total Count", Value = "0" },
                new { Title = "OK Count", Value = "0" },
                new { Title = "NG Count", Value = "0" }
            };

            lblTotalCount = new Label();
            lblOkCount = new Label();
            lblNgCount = new Label();
            var infoRows = new List<Panel>();

            int rowY = 0;
            foreach (var item in dataRows)
            {
                var row = new Panel
                {
                    Location = new Point(0, rowY),
                    Height = 24,
                    BackColor = Color.FromArgb(14, 26, 36),
                    BorderStyle = BorderStyle.FixedSingle
                };

                var title = new Label
                {
                    AutoSize = false,
                    Font = new Font("Segoe UI", 9F),
                    ForeColor = Color.FromArgb(150, 170, 184),
                    TextAlign = ContentAlignment.MiddleLeft,
                    Text = item.Title
                };

                var value = new Label
                {
                    AutoSize = false,
                    Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(230, 234, 242),
                    TextAlign = ContentAlignment.MiddleLeft,
                    Text = item.Value
                };

                if (item.Title == "Total Count") lblTotalCount = value;
                if (item.Title == "OK Count") lblOkCount = value;
                if (item.Title == "NG Count") lblNgCount = value;

                row.Controls.Add(title);
                row.Controls.Add(value);
                infoTable.Controls.Add(row);
                infoRows.Add(row);
                rowY += 26;
            }

            var gmesPanel = new Panel
            {
                Location = new Point(0, rowY + 8),
                Height = 38,
                BackColor = Color.FromArgb(17, 31, 41),
                BorderStyle = BorderStyle.FixedSingle
            };

            var gmesTitle = new Label
            {
                AutoSize = false,
                Dock = DockStyle.Left,
                Width = 90,
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                ForeColor = Color.FromArgb(178, 196, 208),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(6, 0, 0, 0),
                Text = "GMES"
            };

            var gmesToggle = CreateActionButton("ON", Color.FromArgb(65, 185, 120));
            gmesToggle.Dock = DockStyle.Right;
            gmesToggle.Width = 72;
            gmesToggle.Height = 28;
            gmesToggle.Margin = new Padding(0);
            gmesToggle.Click += (_, __) =>
            {
                var isOnline = gmesToggle.Text == "ON";
                gmesToggle.Text = isOnline ? "OFF" : "ON";
                gmesToggle.BackColor = isOnline ? Color.FromArgb(100, 108, 116) : Color.FromArgb(65, 185, 120);
            };

            gmesPanel.Controls.Add(gmesToggle);
            gmesPanel.Controls.Add(gmesTitle);
            infoTable.Controls.Add(gmesPanel);

            var logTitle = new Label
            {
                AutoSize = false,
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                ForeColor = Color.FromArgb(214, 225, 235),
                BackColor = Color.FromArgb(24, 39, 50),
                Dock = DockStyle.Top,
                Height = 22,
                Padding = new Padding(7, 0, 0, 0),
                TextAlign = ContentAlignment.MiddleLeft,
                Text = "●  PROGRAM LOG"
            };

            var logPanel = new Panel
            {
                Location = new Point(0, rowY + 8),
                Height = 108,
                BackColor = Color.FromArgb(5, 12, 18),
                BorderStyle = BorderStyle.FixedSingle,
                Padding = new Padding(1)
            };

            var programLog = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.FromArgb(7, 13, 19),
                ForeColor = Color.FromArgb(184, 204, 216),
                BorderStyle = BorderStyle.None,
                Font = new Font("Consolas", 7F),
                Dock = DockStyle.Fill,
                Padding = new Padding(5, 4, 2, 4),
                Text = "[SYSTEM] Ready\r\n[ MES ] Waiting for barcode\r\n[PLC] Connected"
            };

            logPanel.Controls.Add(programLog);
            logPanel.Controls.Add(logTitle);
            infoTable.Controls.Add(logPanel);

            lblMessage = new Label
            {
                AutoSize = false,
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(164, 180, 196),
                Location = new Point(0, rowY + 120),
                Height = 30,
                Text = "Waiting for inspection"
            };

            infoTable.Controls.Add(lblMessage);

            var actionPanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 58,
                BackColor = Color.FromArgb(12, 20, 28),
                Padding = new Padding(0, 4, 0, 0)
            };

            btnStartAuto = CreateActionButton("Start", Color.FromArgb(65, 185, 120));
            btnStopAuto = CreateActionButton("Stop", Color.FromArgb(234, 82, 82));
            btnStartAuto.Click += btnStartAuto_Click;
            btnStopAuto.Click += btnStopAuto_Click;
            actionPanel.Controls.Add(btnStartAuto);
            actionPanel.Controls.Add(btnStopAuto);

            rightPanel.Controls.Add(actionPanel);
            rightPanel.Controls.Add(infoTable);
            rightPanel.Controls.Add(statusCard);

            rightPanel.Resize += (_, __) => UpdateRightPanelLayout(
                rightPanel,
                statusCard,
                statusTitle,
                lblResult,
                infoTable,
                infoRows,
                gmesPanel,
                logPanel,
                programLog,
                lblMessage,
                actionPanel,
                btnStartAuto,
                btnStopAuto);

            workArea.Controls.Add(imageArea, 0, 0);
            workArea.Controls.Add(rightPanel, 1, 0);

            machinePanel.Controls.Add(workArea);
            machinePanel.Controls.Add(midBar);

            this.Resize += (_, __) => UpdateResponsiveLayout(workArea);
            UpdateResponsiveLayout(workArea);
            UpdateRightPanelLayout(
                rightPanel,
                statusCard,
                statusTitle,
                lblResult,
                infoTable,
                infoRows,
                gmesPanel,
                logPanel,
                programLog,
                lblMessage,
                actionPanel,
                btnStartAuto,
                btnStopAuto);

            outerFrame.Controls.Add(machinePanel);
            Controls.Add(outerFrame);

            pictureImage = new PictureBox
            {
                BackColor = Color.FromArgb(18, 34, 48),
                SizeMode = PictureBoxSizeMode.Zoom,
                Dock = DockStyle.Fill
            };

            imageCells[0].Controls.Clear();
            imageCells[0].Controls.Add(pictureImage);
            SetAutoState(false, "Waiting for inspection");
        }

        private void UpdateResponsiveLayout(TableLayoutPanel workArea)
        {
            if (workArea == null || workArea.ColumnStyles.Count < 2)
            {
                return;
            }

            var leftPercent = this.Width < 1200 ? 76F : 80F;
            var rightPercent = 100F - leftPercent;

            workArea.ColumnStyles[0].SizeType = SizeType.Percent;
            workArea.ColumnStyles[0].Width = leftPercent;
            workArea.ColumnStyles[1].SizeType = SizeType.Percent;
            workArea.ColumnStyles[1].Width = rightPercent;
        }

        private void UpdateRightPanelLayout(
            Panel rightPanel,
            Panel statusCard,
            Label statusTitle,
            Label resultLabel,
            Panel infoTable,
            List<Panel> infoRows,
            Panel gmesPanel,
            Panel logPanel,
            TextBox programLog,
            Label messageLabel,
            Panel actionPanel,
            Button startButton,
            Button stopButton)
        {
            var contentWidth = Math.Max(120, rightPanel.ClientSize.Width - rightPanel.Padding.Horizontal);
            var contentHeight = Math.Max(180, rightPanel.ClientSize.Height - rightPanel.Padding.Vertical);
            var sidePadding = Math.Max(6, (int)(contentWidth * 0.06F));
            var tableWidth = Math.Max(120, infoTable.ClientSize.Width - infoTable.Padding.Horizontal);
            var valueColumnX = Math.Max(70, (int)(tableWidth * 0.68F));
            var statusHeight = Math.Max(96, (int)(contentHeight * 0.22F));
            var rowHeight = Math.Max(20, (int)(contentHeight * 0.045F));
            var resultHeight = Math.Max(50, statusHeight - 48);

            statusCard.Height = statusHeight;
            statusTitle.Location = new Point(sidePadding, 8);
            resultLabel.Location = new Point(sidePadding, 32);
            resultLabel.Size = new Size(Math.Max(80, contentWidth - sidePadding * 2), resultHeight);
            resultLabel.Font = new Font("Segoe UI", Math.Max(18F, Math.Min(30F, resultHeight * 0.42F)), FontStyle.Bold);

            infoTable.Padding = new Padding(sidePadding, 8, sidePadding, 0);
            for (int i = 0; i < infoRows.Count; i++)
            {
                var row = infoRows[i];
                row.Location = new Point(0, i * rowHeight);
                row.Size = new Size(tableWidth, rowHeight);
                row.Controls[0].Location = new Point(4, 0);
                row.Controls[0].Size = new Size(valueColumnX - 4, rowHeight);
                row.Controls[1].Location = new Point(valueColumnX, 0);
                row.Controls[1].Size = new Size(Math.Max(50, tableWidth - valueColumnX), rowHeight);
            }

            var rowsBottom = infoRows.Count * rowHeight;
            gmesPanel.Location = new Point(0, rowsBottom + 8);
            gmesPanel.Size = new Size(tableWidth, Math.Max(32, rowHeight + 8));
            var logTop = rowsBottom + gmesPanel.Height + 16;
            var logHeight = Math.Max(70, Math.Min(124, (int)(contentHeight * 0.20F)));
            logPanel.Location = new Point(0, logTop);
            logPanel.Size = new Size(contentWidth, logHeight);
            programLog.Font = new Font("Consolas", Math.Max(6.5F, Math.Min(8F, contentWidth * 0.025F)));
            messageLabel.Location = new Point(0, logTop + logHeight + 8);
            messageLabel.Size = new Size(contentWidth, 30);

            actionPanel.Height = Math.Max(48, (int)(contentHeight * 0.10F));
            var buttonGap = Math.Max(6, (int)(contentWidth * 0.04F));
            var buttonWidth = Math.Max(50, (contentWidth - buttonGap) / 2);
            var buttonHeight = Math.Max(30, actionPanel.Height - 16);
            startButton.Location = new Point(0, 8);
            stopButton.Location = new Point(buttonWidth + buttonGap, 8);
            startButton.Size = new Size(buttonWidth, buttonHeight);
            stopButton.Size = new Size(buttonWidth, buttonHeight);
        }

        private Button CreateTabButton(string text, bool selected)
        {
            var btn = new Button
            {
                FlatStyle = FlatStyle.Flat,
                ForeColor = selected ? Color.White : Color.FromArgb(201, 215, 228),
                BackColor = selected ? Color.FromArgb(21, 42, 58) : Color.FromArgb(32, 38, 45),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Size = new Size(110, 28),
                Text = text,
                Margin = new Padding(2, 0, 2, 0)
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        private Button CreateActionButton(string text, Color color)
        {
            var btn = new Button
            {
                FlatStyle = FlatStyle.Flat,
                BackColor = color,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Size = new Size(90, 38),
                Text = text,
                UseVisualStyleBackColor = false
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        public void SetAutoState(bool isRunning, string message)
        {
            if (btnStartAuto != null)
            {
                btnStartAuto.Enabled = !isRunning;
                btnStopAuto.Enabled = isRunning;
            }

            if (lblMessage != null)
            {
                lblMessage.Text = message;
            }
        }

        public void UpdateInspection(Bitmap image, bool isOk, string message)
        {
            totalCount++;
            if (isOk)
            {
                okCount++;
            }
            else
            {
                ngCount++;
            }

            if (pictureImage != null)
            {
                if (pictureImage.Image != null)
                {
                    pictureImage.Image.Dispose();
                }

                pictureImage.Image = image == null ? null : new Bitmap(image);
            }

            if (lblResult != null)
            {
                lblResult.Text = isOk ? "OK" : "NG";
                lblResult.BackColor = isOk ? Color.FromArgb(47, 181, 84) : Color.FromArgb(224, 46, 46);
            }

            if (lblMessage != null)
            {
                lblMessage.Text = message;
            }

            if (lblTotalCount != null)
            {
                lblTotalCount.Text = totalCount.ToString();
            }

            if (lblOkCount != null)
            {
                lblOkCount.Text = okCount.ToString();
            }

            if (lblNgCount != null)
            {
                lblNgCount.Text = ngCount.ToString();
            }
        }

        private void btnStartAuto_Click(object sender, EventArgs e)
        {
            StartAutoRequested?.Invoke();
        }

        private void btnStopAuto_Click(object sender, EventArgs e)
        {
            StopAutoRequested?.Invoke();
        }
    }
}
