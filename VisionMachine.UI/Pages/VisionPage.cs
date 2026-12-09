using System;
using System.Drawing;
using System.Windows.Forms;
using HVisionMachine.Application.Interfaces;

namespace VisionMachine.UI.Pages
{
    public class VisionPage : UserControl
    {
        private readonly IVisionService _visionService;
        private Panel visionStatusLamp;
        private Label lblVisionStatus;
        private Label lblMessage;
        private Label lblGrabResult;
        private TextBox txtControllerIp;
        private TextBox txtProgramNo;
        private PictureBox pictureImage;
        private Button btnConnectVision;
        private Button btnDisconnectVision;
        private Button btnGrab;
        private Button btnInspect;
        private CheckBox chkShowGrid;
        private NumericUpDown numGridColumns;
        private NumericUpDown numGridRows;
        private NumericUpDown numSpecX;
        private NumericUpDown numSpecY;
        private NumericUpDown numSpecTolerance;

        public event Action<Bitmap, bool, string> InspectionUpdated;

        public VisionPage(IVisionService visionService)
        {
            _visionService = visionService;
            InitializeLayout();
            UpdateStatus("Vision ready");
        }

        private void InitializeLayout()
        {
            BackColor = Color.FromArgb(8, 16, 24);
            Dock = DockStyle.Fill;

            var pageLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(8, 16, 24),
                Padding = new Padding(14, 12, 14, 14),
                ColumnCount = 1,
                RowCount = 3
            };
            pageLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 10F));
            pageLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 15F));
            pageLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 75F));

            var heading = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(18, 28, 37) };
            var title = new Label
            {
                AutoSize = false,
                Dock = DockStyle.Left,
                Width = 260,
                Font = new Font("Segoe UI", 18F, FontStyle.Bold),
                ForeColor = Color.FromArgb(232, 240, 246),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(14, 0, 0, 0),
                Text = "VISION CONTROL"
            };
            var subtitle = new Label
            {
                AutoSize = false,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(139, 164, 180),
                TextAlign = ContentAlignment.MiddleLeft,
                Text = "Camera controller and single inspection"
            };
            heading.Controls.Add(subtitle);
            heading.Controls.Add(title);

            var statusCard = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(18, 30, 40),
                BorderStyle = BorderStyle.FixedSingle,
                Padding = new Padding(14, 8, 14, 8)
            };
            visionStatusLamp = new Panel
            {
                BackColor = Color.FromArgb(239, 68, 68),
                Dock = DockStyle.Left,
                Width = 18
            };
            var statusText = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 0, 0, 0) };
            lblVisionStatus = CreateValueLabel(Point.Empty, "Vision: Disconnected");
            lblVisionStatus.Dock = DockStyle.Top;
            lblVisionStatus.Height = 28;
            lblMessage = CreateMutedLabel(Point.Empty, "Message: Vision ready");
            lblMessage.Dock = DockStyle.Fill;
            statusText.Controls.Add(lblMessage);
            statusText.Controls.Add(lblVisionStatus);
            statusCard.Controls.Add(statusText);
            statusCard.Controls.Add(visionStatusLamp);

            var contentLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(8, 16, 24),
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(0, 8, 0, 0)
            };
            contentLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36F));
            contentLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 64F));
            contentLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            var leftLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(8, 16, 24),
                ColumnCount = 1,
                RowCount = 2,
                Padding = new Padding(0, 0, 8, 0)
            };
            leftLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 52F));
            leftLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 48F));

            var configCard = CreateCard();
            configCard.Padding = new Padding(16);
            var configTitle = CreateSectionTitle("CONTROLLER");
            configTitle.Dock = DockStyle.Top;
            configTitle.Height = 28;
            var ipLabel = CreateMutedLabel(Point.Empty, "Controller IP");
            ipLabel.Dock = DockStyle.Top;
            ipLabel.Height = 24;
            txtControllerIp = CreateTextBox();
            txtControllerIp.Text = "192.168.3.20";
            txtControllerIp.Dock = DockStyle.Top;
            txtControllerIp.Height = 28;
            var programLabel = CreateMutedLabel(Point.Empty, "Program No.");
            programLabel.Dock = DockStyle.Top;
            programLabel.Height = 24;
            txtProgramNo = CreateTextBox();
            txtProgramNo.Text = "1";
            txtProgramNo.Dock = DockStyle.Top;
            txtProgramNo.Height = 28;
            var configButtons = CreateButtonTable(3, 38);
            btnConnectVision = CreatePrimaryButton("Connect");
            btnConnectVision.Click += btnConnectVision_Click;
            btnDisconnectVision = CreateDangerButton("Disconnect");
            btnDisconnectVision.Click += btnDisconnectVision_Click;
            var btnSaveVisionConfig = CreateSecondaryButton("Save");
            btnSaveVisionConfig.Click += btnSaveVisionConfig_Click;
            AddTableButtons(configButtons, btnConnectVision, btnDisconnectVision, btnSaveVisionConfig);
            configCard.Controls.Add(configButtons);
            configCard.Controls.Add(txtProgramNo);
            configCard.Controls.Add(programLabel);
            configCard.Controls.Add(txtControllerIp);
            configCard.Controls.Add(ipLabel);
            configCard.Controls.Add(configTitle);

            var inspectCard = CreateCard();
            inspectCard.Padding = new Padding(16);
            var inspectTitle = CreateSectionTitle("INSPECTION TEST");
            inspectTitle.Dock = DockStyle.Top;
            inspectTitle.Height = 28;
            var inspectHint = CreateMutedLabel(Point.Empty, "Run one grab or inspection cycle.");
            inspectHint.Dock = DockStyle.Top;
            inspectHint.Height = 30;
            var inspectButtons = CreateButtonTable(3, 42);
            btnGrab = CreateSecondaryButton("Grab Test");
            btnGrab.Click += btnGrab_Click;
            btnInspect = CreatePrimaryButton("Inspect");
            btnInspect.Click += btnInspect_Click;
            var btnResetResult = CreateSecondaryButton("Reset");
            btnResetResult.Click += btnResetResult_Click;
            AddTableButtons(inspectButtons, btnGrab, btnInspect, btnResetResult);
            lblGrabResult = CreateValueLabel(Point.Empty, "Result: -");
            lblGrabResult.Dock = DockStyle.Fill;
            lblGrabResult.TextAlign = ContentAlignment.MiddleCenter;
            inspectCard.Controls.Add(lblGrabResult);
            inspectCard.Controls.Add(inspectButtons);
            inspectCard.Controls.Add(inspectHint);
            inspectCard.Controls.Add(inspectTitle);

            leftLayout.Controls.Add(configCard, 0, 0);
            leftLayout.Controls.Add(inspectCard, 0, 1);

            var imageCard = CreateCard();
            imageCard.Padding = new Padding(14);
            var imageTitle = CreateSectionTitle("CAMERA IMAGE");
            imageTitle.Dock = DockStyle.Top;
            imageTitle.Height = 30;
            pictureImage = new PictureBox
            {
                BackColor = Color.FromArgb(15, 23, 42),
                BorderStyle = BorderStyle.FixedSingle,
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom
            };
            pictureImage.Paint += pictureImage_Paint;

            var imageTools = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 48,
                AutoScroll = true,
                BackColor = Color.FromArgb(12, 25, 31),
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(8, 7, 8, 5)
            };

            chkShowGrid = new CheckBox
            {
                AutoSize = true,
                Checked = true,
                ForeColor = Color.FromArgb(181, 222, 194),
                Text = "Grid",
                Margin = new Padding(0, 4, 10, 0)
            };
            chkShowGrid.CheckedChanged += (_, __) => pictureImage.Invalidate();

            imageTools.Controls.Add(chkShowGrid);
            imageTools.Controls.Add(CreateToolLabel("Columns"));
            numGridColumns = CreateNumericInput(1, 20, 4, 42);
            imageTools.Controls.Add(numGridColumns);
            imageTools.Controls.Add(CreateToolLabel("Rows"));
            numGridRows = CreateNumericInput(1, 20, 4, 42);
            imageTools.Controls.Add(numGridRows);
            imageTools.Controls.Add(CreateToolLabel("Spec X"));
            numSpecX = CreateNumericInput(-1000, 1000, 0, 52);
            imageTools.Controls.Add(numSpecX);
            imageTools.Controls.Add(CreateToolLabel("Spec Y"));
            numSpecY = CreateNumericInput(-1000, 1000, 0, 52);
            imageTools.Controls.Add(numSpecY);
            imageTools.Controls.Add(CreateToolLabel("Tol.%"));
            numSpecTolerance = CreateNumericInput(1, 50, 5, 48);
            imageTools.Controls.Add(numSpecTolerance);

            var btnApplySpec = CreatePrimaryButton("Apply");
            btnApplySpec.Size = new Size(62, 28);
            btnApplySpec.Margin = new Padding(8, 0, 0, 0);
            btnApplySpec.Click += (_, __) =>
            {
                lblMessage.Text = string.Format(
                    "Message: Alignment spec applied (X {0}, Y {1}, Tol {2}%)",
                    numSpecX.Value,
                    numSpecY.Value,
                    numSpecTolerance.Value);
                pictureImage.Invalidate();
            };
            imageTools.Controls.Add(btnApplySpec);

            numGridColumns.ValueChanged += (_, __) => pictureImage.Invalidate();
            numGridRows.ValueChanged += (_, __) => pictureImage.Invalidate();
            numSpecX.ValueChanged += (_, __) => pictureImage.Invalidate();
            numSpecY.ValueChanged += (_, __) => pictureImage.Invalidate();
            numSpecTolerance.ValueChanged += (_, __) => pictureImage.Invalidate();

            imageCard.Controls.Add(pictureImage);
            imageCard.Controls.Add(imageTools);
            imageCard.Controls.Add(imageTitle);

            contentLayout.Controls.Add(leftLayout, 0, 0);
            contentLayout.Controls.Add(imageCard, 1, 0);
            pageLayout.Controls.Add(heading, 0, 0);
            pageLayout.Controls.Add(statusCard, 0, 1);
            pageLayout.Controls.Add(contentLayout, 0, 2);
            Controls.Add(pageLayout);
        }

        private Panel CreateCard()
        {
            return new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(18, 28, 37),
                BorderStyle = BorderStyle.FixedSingle
            };
        }

        private Label CreateSectionTitle(string text)
        {
            return new Label
            {
                AutoSize = false,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = Color.FromArgb(220, 232, 240),
                TextAlign = ContentAlignment.MiddleLeft,
                Text = text
            };
        }

        private Label CreateMutedLabel(Point location, string text)
        {
            return new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(139, 164, 180),
                Location = location,
                Text = text
            };
        }

        private Label CreateValueLabel(Point location, string text)
        {
            return new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(230, 238, 244),
                Location = location,
                Text = text
            };
        }

        private TextBox CreateTextBox()
        {
            return new TextBox
            {
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.FromArgb(7, 15, 22),
                ForeColor = Color.FromArgb(230, 238, 244),
                Font = new Font("Segoe UI", 10F)
            };
        }

        private Label CreateToolLabel(string text)
        {
            return new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                ForeColor = Color.FromArgb(157, 184, 191),
                Margin = new Padding(4, 6, 2, 0),
                Text = text
            };
        }

        private NumericUpDown CreateNumericInput(int minimum, int maximum, int value, int width)
        {
            var input = new NumericUpDown
            {
                BackColor = Color.FromArgb(7, 15, 22),
                BorderStyle = BorderStyle.FixedSingle,
                DecimalPlaces = 0,
                ForeColor = Color.FromArgb(230, 238, 244),
                Maximum = maximum,
                Minimum = minimum,
                Size = new Size(width, 26),
                Value = value,
                Margin = new Padding(0, 1, 4, 0)
            };
            return input;
        }

        private TableLayoutPanel CreateButtonTable(int columns, int height)
        {
            var table = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = height,
                ColumnCount = columns,
                RowCount = 1,
                Padding = new Padding(0, 4, 0, 4)
            };
            for (int index = 0; index < columns; index++)
            {
                table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / columns));
            }
            return table;
        }

        private void AddTableButtons(TableLayoutPanel table, params Button[] buttons)
        {
            for (int index = 0; index < buttons.Length; index++)
            {
                buttons[index].Dock = DockStyle.Fill;
                table.Controls.Add(buttons[index], index, 0);
            }
        }

        private Button CreatePrimaryButton(string text)
        {
            return CreateButton(text, Color.FromArgb(35, 139, 88), Color.White);
        }

        private Button CreateSecondaryButton(string text)
        {
            return CreateButton(text, Color.FromArgb(39, 57, 70), Color.FromArgb(220, 232, 240));
        }

        private Button CreateDangerButton(string text)
        {
            return CreateButton(text, Color.FromArgb(190, 61, 61), Color.White);
        }

        private Button CreateButton(string text, Color backColor, Color foreColor)
        {
            var button = new Button
            {
                BackColor = backColor,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = foreColor,
                Text = text,
                UseVisualStyleBackColor = false,
                Margin = new Padding(3, 0, 3, 0)
            };
            button.FlatAppearance.BorderSize = 0;
            return button;
        }

        private void UpdateStatus(string message)
        {
            if (_visionService == null)
            {
                lblVisionStatus.Text = "Vision: Not configured";
                lblVisionStatus.ForeColor = Color.FromArgb(239, 88, 88);
                visionStatusLamp.BackColor = Color.FromArgb(239, 68, 68);
                lblMessage.Text = "Message: " + message;
                return;
            }

            var status = _visionService.GetStatus();
            bool connected = status == HVisionMachine.Domain.Enums.ConnectionStatus.Connected;
            lblVisionStatus.Text = "Vision: " + status;
            lblVisionStatus.ForeColor = connected ? Color.FromArgb(139, 200, 160) : Color.FromArgb(239, 88, 88);
            visionStatusLamp.BackColor = connected ? Color.FromArgb(35, 139, 88) : Color.FromArgb(239, 68, 68);
            lblMessage.Text = "Message: " + message;
        }

        private async void btnConnectVision_Click(object sender, EventArgs e)
        {
            if (_visionService == null)
            {
                UpdateStatus("Vision service is not configured");
                return;
            }

            btnConnectVision.Enabled = false;
            btnDisconnectVision.Enabled = false;
            try
            {
                bool result = await _visionService.ConnectAsync();
                UpdateStatus(result ? "Vision connected" : "Vision connection failed");
            }
            finally
            {
                btnConnectVision.Enabled = true;
                btnDisconnectVision.Enabled = true;
            }
        }

        private void btnDisconnectVision_Click(object sender, EventArgs e)
        {
            if (_visionService == null)
            {
                UpdateStatus("Vision service is not configured");
                return;
            }

            _visionService.Disconnect();
            UpdateStatus("Vision disconnected");
        }

        private async void btnGrab_Click(object sender, EventArgs e)
        {
            if (_visionService == null)
            {
                UpdateStatus("Vision service is not configured");
                return;
            }

            btnGrab.Enabled = false;
            try
            {
                Bitmap image = await _visionService.GrabImageAsync();
                bool result = image != null;
                ReplaceImage(image);
                lblGrabResult.Text = result ? "Result: OK" : "Result: NG";
                lblGrabResult.ForeColor = result ? Color.FromArgb(139, 200, 160) : Color.FromArgb(239, 88, 88);
                UpdateStatus(result ? "Grab completed" : "Grab failed");
            }
            finally
            {
                btnGrab.Enabled = true;
            }
        }

        private async void btnInspect_Click(object sender, EventArgs e)
        {
            if (_visionService == null)
            {
                UpdateStatus("Vision service is not configured");
                return;
            }

            btnGrab.Enabled = false;
            btnInspect.Enabled = false;
            try
            {
                var result = await _visionService.InspectOnceAsync();
                ReplaceImage(result.Image);
                lblGrabResult.Text = result.IsOk ? "Result: OK" : "Result: NG";
                lblGrabResult.ForeColor = result.IsOk ? Color.FromArgb(139, 200, 160) : Color.FromArgb(239, 88, 88);
                UpdateStatus(result.Message);
                InspectionUpdated?.Invoke(result.Image, result.IsOk, result.Message);
                if (result.Image != null)
                {
                    result.Image.Dispose();
                }
            }
            finally
            {
                btnGrab.Enabled = true;
                btnInspect.Enabled = true;
            }
        }

        private void ReplaceImage(Bitmap image)
        {
            if (pictureImage.Image != null)
            {
                pictureImage.Image.Dispose();
            }
            pictureImage.Image = image == null ? null : new Bitmap(image);
            pictureImage.Invalidate();
        }

        private void pictureImage_Paint(object sender, PaintEventArgs e)
        {
            if (chkShowGrid == null || !chkShowGrid.Checked || numGridColumns == null || numGridRows == null)
            {
                return;
            }

            var columns = (int)numGridColumns.Value;
            var rows = (int)numGridRows.Value;
            if (columns < 1 || rows < 1)
            {
                return;
            }

            var imageBounds = GetDisplayedImageBounds();
            var offsetX = numSpecX == null ? 0 : (int)numSpecX.Value;
            var offsetY = numSpecY == null ? 0 : (int)numSpecY.Value;
            var tolerance = numSpecTolerance == null ? 5 : (int)numSpecTolerance.Value;

            using (var gridPen = new Pen(Color.FromArgb(150, 90, 190, 125), 1F))
            using (var centerPen = new Pen(Color.FromArgb(220, 180, 230, 195), 2F))
            using (var tolerancePen = new Pen(Color.FromArgb(180, 120, 220, 150), 1F))
            {
                for (int column = 1; column < columns; column++)
                {
                    var x = imageBounds.Left + imageBounds.Width * column / columns + offsetX;
                    e.Graphics.DrawLine(gridPen, x, imageBounds.Top, x, imageBounds.Bottom);
                }

                for (int row = 1; row < rows; row++)
                {
                    var y = imageBounds.Top + imageBounds.Height * row / rows + offsetY;
                    e.Graphics.DrawLine(gridPen, imageBounds.Left, y, imageBounds.Right, y);
                }

                var centerX = imageBounds.Left + imageBounds.Width / 2 + offsetX;
                var centerY = imageBounds.Top + imageBounds.Height / 2 + offsetY;
                e.Graphics.DrawLine(centerPen, centerX - 18, centerY, centerX + 18, centerY);
                e.Graphics.DrawLine(centerPen, centerX, centerY - 18, centerX, centerY + 18);

                var toleranceWidth = Math.Max(12, imageBounds.Width * tolerance / 100);
                var toleranceHeight = Math.Max(12, imageBounds.Height * tolerance / 100);
                e.Graphics.DrawRectangle(
                    tolerancePen,
                    centerX - toleranceWidth / 2,
                    centerY - toleranceHeight / 2,
                    toleranceWidth,
                    toleranceHeight);
            }
        }

        private Rectangle GetDisplayedImageBounds()
        {
            if (pictureImage.Image == null || pictureImage.Image.Width == 0 || pictureImage.Image.Height == 0)
            {
                return pictureImage.ClientRectangle;
            }

            var clientBounds = pictureImage.ClientRectangle;
            var imageRatio = (double)pictureImage.Image.Width / pictureImage.Image.Height;
            var clientRatio = (double)clientBounds.Width / Math.Max(1, clientBounds.Height);
            if (imageRatio > clientRatio)
            {
                var height = (int)(clientBounds.Width / imageRatio);
                return new Rectangle(0, (clientBounds.Height - height) / 2, clientBounds.Width, height);
            }

            var width = (int)(clientBounds.Height * imageRatio);
            return new Rectangle((clientBounds.Width - width) / 2, 0, width, clientBounds.Height);
        }

        private void btnResetResult_Click(object sender, EventArgs e)
        {
            lblGrabResult.Text = "Result: -";
            lblGrabResult.ForeColor = Color.FromArgb(230, 238, 244);
            UpdateStatus("Vision ready");
        }

        private void btnSaveVisionConfig_Click(object sender, EventArgs e)
        {
            MessageBox.Show("Vision config placeholder saved.");
        }
    }
}
