using HVisionMachine.Application.Interfaces;
using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace VisionMachine.UI.Pages
{

    public class RobotPage : UserControl
    {
        private readonly IRobotService _robotService;

        private Panel visionStatusLamp;
        private Label lblVisionStatus;
        private Label lblMessage;
        private Label lblGrabResult;
        private TextBox txtControllerIp;
        private TextBox txtProgramNo;
        private Button btnConnectVision;
        private Button btnDisconnectVision;
        private DataGridView dgvTeachingPoints;
        private DataTable teachingPointsTable;

        public RobotPage(IRobotService robotService)
        {
            _robotService = robotService;
            InitializeLayout();
            BindTeachingPoints();
            UpdateStatus("Robot ready");
        }

        private void InitializeLayout()
        {
            BackColor = Color.FromArgb(12, 14, 16);

            var title = new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 20F, FontStyle.Bold),
                ForeColor = Color.FromArgb(240, 242, 245),
                Location = new Point(28, 22),
                Text = "Robot Teaching"
            };

            var subtitle = new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(170, 177, 184),
                Location = new Point(31, 60),
                Text = "Teaching point list for robot positioning"
            };

            var statusCard = CreateCard(new Point(28, 96), new Size(760, 86));
            visionStatusLamp = new Panel
            {
                BackColor = Color.FromArgb(239, 68, 68),
                Location = new Point(18, 24),
                Size = new Size(18, 18)
            };
            lblVisionStatus = CreateValueLabel(new Point(48, 20), "Vision: Disconnected");
            lblMessage = CreateMutedLabel(new Point(48, 48), "Message: Vision ready");
            statusCard.Controls.Add(visionStatusLamp);
            statusCard.Controls.Add(lblVisionStatus);
            statusCard.Controls.Add(lblMessage);

            var configCard = CreateCard(new Point(28, 208), new Size(360, 190));
            configCard.Controls.Add(CreateSectionTitle(new Point(18, 16), "Controller"));
            configCard.Controls.Add(CreateMutedLabel(new Point(20, 58), "Controller IP"));
            txtControllerIp = CreateTextBox(new Point(125, 54), new Size(170, 24));
            txtControllerIp.Text = "192.168.3.20";
            configCard.Controls.Add(txtControllerIp);
            configCard.Controls.Add(CreateMutedLabel(new Point(20, 92), "Program No."));
            txtProgramNo = CreateTextBox(new Point(125, 88), new Size(90, 24));
            txtProgramNo.Text = "1";
            configCard.Controls.Add(txtProgramNo);

            btnConnectVision = CreatePrimaryButton(new Point(20, 136), new Size(100, 30), "Connect");
            btnConnectVision.Click += btnConnectVision_Click;
            configCard.Controls.Add(btnConnectVision);

            btnDisconnectVision = CreateDangerButton(new Point(130, 136), new Size(110, 30), "Disconnect");
            btnDisconnectVision.Click += btnDisconnectVision_Click;
            configCard.Controls.Add(btnDisconnectVision);

            var btnSaveVisionConfig = CreateSecondaryButton(new Point(250, 136), new Size(90, 30), "Save");
            btnSaveVisionConfig.Click += btnSaveVisionConfig_Click;
            configCard.Controls.Add(btnSaveVisionConfig);

            var inspectCard = CreateCard(new Point(408, 208), new Size(380, 190));
            inspectCard.Controls.Add(CreateSectionTitle(new Point(18, 16), "Inspection Test"));
            inspectCard.Controls.Add(CreateMutedLabel(new Point(20, 58), "Trigger a single grab/inspection cycle."));

            var btnResetResult = CreateSecondaryButton(new Point(150, 94), new Size(130, 32), "Reset Result");
            btnResetResult.Click += btnResetResult_Click;
            inspectCard.Controls.Add(btnResetResult);

            lblGrabResult = CreateValueLabel(new Point(20, 148), "Result: -");
            inspectCard.Controls.Add(lblGrabResult);

            var teachingCard = CreateCard(new Point(28, 420), new Size(760, 260));
            teachingCard.Controls.Add(CreateSectionTitle(new Point(18, 16), "Teaching Points"));

            dgvTeachingPoints = new DataGridView
            {
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoGenerateColumns = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.FromArgb(18, 20, 22),
                BorderStyle = BorderStyle.FixedSingle,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                GridColor = Color.FromArgb(58, 62, 68),
                Location = new Point(18, 46),
                MultiSelect = false,
                Name = "dgvTeachingPoints",
                ReadOnly = true,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                Size = new Size(720, 150)
            };

            dgvTeachingPoints.EnableHeadersVisualStyles = false;
            dgvTeachingPoints.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.FromArgb(42, 45, 48),
                ForeColor = Color.FromArgb(240, 242, 245),
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold)
            };
            dgvTeachingPoints.DefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.FromArgb(24, 26, 28),
                ForeColor = Color.FromArgb(220, 224, 228),
                SelectionBackColor = Color.FromArgb(65, 72, 78),
                SelectionForeColor = Color.White,
                Font = new Font("Segoe UI", 9F)
            };
            dgvTeachingPoints.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.FromArgb(29, 31, 33)
            };

            dgvTeachingPoints.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "No.", DataPropertyName = "No", Width = 50 });
            dgvTeachingPoints.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Name", DataPropertyName = "Name", Width = 120 });
            dgvTeachingPoints.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "X", DataPropertyName = "X", Width = 80 });
            dgvTeachingPoints.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Y", DataPropertyName = "Y", Width = 80 });
            dgvTeachingPoints.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Z", DataPropertyName = "Z", Width = 80 });
            dgvTeachingPoints.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Rx", DataPropertyName = "Rx", Width = 80 });
            dgvTeachingPoints.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Ry", DataPropertyName = "Ry", Width = 80 });
            dgvTeachingPoints.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Rz", DataPropertyName = "Rz", Width = 80 });
            dgvTeachingPoints.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Type", DataPropertyName = "Type", Width = 80 });

            teachingCard.Controls.Add(dgvTeachingPoints);

            var btnAddPoint = CreateSecondaryButton(new Point(20, 210), new Size(120, 30), "Add Point");
            btnAddPoint.Click += btnAddPoint_Click;
            teachingCard.Controls.Add(btnAddPoint);

            var btnTeachPoint = CreatePrimaryButton(new Point(155, 210), new Size(120, 30), "Teach");
            btnTeachPoint.Click += btnTeachPoint_Click;
            teachingCard.Controls.Add(btnTeachPoint);

            var btnDeletePoint = CreateDangerButton(new Point(290, 210), new Size(120, 30), "Delete");
            btnDeletePoint.Click += btnDeletePoint_Click;
            teachingCard.Controls.Add(btnDeletePoint);

            Controls.Add(title);
            Controls.Add(subtitle);
            Controls.Add(statusCard);
            Controls.Add(configCard);
            Controls.Add(inspectCard);
            Controls.Add(teachingCard);
        }

        private void BindTeachingPoints()
        {
            teachingPointsTable = new DataTable();
            teachingPointsTable.Columns.Add("No", typeof(int));
            teachingPointsTable.Columns.Add("Name", typeof(string));
            teachingPointsTable.Columns.Add("X", typeof(string));
            teachingPointsTable.Columns.Add("Y", typeof(string));
            teachingPointsTable.Columns.Add("Z", typeof(string));
            teachingPointsTable.Columns.Add("Rx", typeof(string));
            teachingPointsTable.Columns.Add("Ry", typeof(string));
            teachingPointsTable.Columns.Add("Rz", typeof(string));
            teachingPointsTable.Columns.Add("Type", typeof(string));

            teachingPointsTable.Rows.Add(1, "PICK_01", "180.5", "-50.2", "25.0", "0.0", "90.0", "0.0", "Pick");
            teachingPointsTable.Rows.Add(2, "PLACE_01", "420.0", "75.0", "30.0", "0.0", "-90.0", "0.0", "Place");
            teachingPointsTable.Rows.Add(3, "HOME", "0.0", "0.0", "230.0", "0.0", "0.0", "0.0", "Home");
            teachingPointsTable.Rows.Add(4, "CHECK_01", "250.8", "-10.7", "18.0", "0.0", "45.0", "180.0", "Check");

            dgvTeachingPoints.DataSource = teachingPointsTable;
        }

        private Panel CreateCard(Point location, Size size)
        {
            return new Panel
            {
                BackColor = Color.FromArgb(28, 30, 32),
                BorderStyle = BorderStyle.FixedSingle,
                Location = location,
                Size = size
            };
        }

        private Label CreateSectionTitle(Point location, string text)
        {
            return new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(236, 238, 242),
                Location = location,
                Text = text
            };
        }

        private Label CreateMutedLabel(Point location, string text)
        {
            return new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(170, 177, 184),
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
                ForeColor = Color.FromArgb(245, 247, 250),
                Location = location,
                Text = text
            };
        }

        private TextBox CreateTextBox(Point location, Size size)
        {
            return new TextBox
            {
                BackColor = Color.FromArgb(18, 20, 22),
                ForeColor = Color.FromArgb(245, 247, 250),
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 10F),
                Location = location,
                Size = size
            };
        }

        private Button CreatePrimaryButton(Point location, Size size, string text)
        {
            return CreateButton(location, size, text, Color.FromArgb(34, 197, 94), Color.Black);
        }

        private Button CreateSecondaryButton(Point location, Size size, string text)
        {
            return CreateButton(location, size, text, Color.FromArgb(58, 62, 68), Color.FromArgb(233, 236, 240));
        }

        private Button CreateDangerButton(Point location, Size size, string text)
        {
            return CreateButton(location, size, text, Color.FromArgb(220, 38, 38), Color.White);
        }

        private Button CreateButton(Point location, Size size, string text, Color backColor, Color foreColor)
        {
            return new Button
            {
                BackColor = backColor,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = foreColor,
                Location = location,
                Size = size,
                Text = text,
                UseVisualStyleBackColor = false
            };
        }

        private void UpdateStatus(string message)
        {
            if (_robotService == null)
            {
                lblVisionStatus.Text = "Vision: Not configured";
                lblVisionStatus.ForeColor = Color.FromArgb(220, 38, 38);
                visionStatusLamp.BackColor = Color.FromArgb(239, 68, 68);
                lblMessage.Text = "Message: " + message;
                return;
            }

            var status = _robotService.GetStatus();
            bool connected = status == HVisionMachine.Domain.Enums.ConnectionStatus.Connected;

            lblVisionStatus.Text = "Vision: " + status;
            lblVisionStatus.ForeColor = connected ? Color.FromArgb(22, 163, 74) : Color.FromArgb(220, 38, 38);
            visionStatusLamp.BackColor = connected ? Color.FromArgb(22, 163, 74) : Color.FromArgb(239, 68, 68);
            lblMessage.Text = "Message: " + message;
        }

        private async void btnConnectVision_Click(object sender, EventArgs e)
        {
            if (_robotService == null)
            {
                UpdateStatus("Vision service is not configured");
                return;
            }

            btnConnectVision.Enabled = false;
            btnDisconnectVision.Enabled = false;

            try
            {
                bool result = await _robotService.ConnectAsync();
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
            if (_robotService == null)
            {
                UpdateStatus("Vision service is not configured");
                return;
            }

            _robotService.Disconnect();
            UpdateStatus("Vision disconnected");
        }

        private void btnAddPoint_Click(object sender, EventArgs e)
        {
            int nextNo = teachingPointsTable.Rows.Count + 1;
            teachingPointsTable.Rows.Add(nextNo, "NEW_POINT_0" + nextNo, "0.0", "0.0", "0.0", "0.0", "0.0", "0.0", "Teach");
            UpdateStatus("New teaching point added");
        }

        private void btnTeachPoint_Click(object sender, EventArgs e)
        {
            if (dgvTeachingPoints.SelectedRows.Count == 0)
            {
                MessageBox.Show("Please select a point to teach.", "Teaching Point", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var selectedRow = dgvTeachingPoints.SelectedRows[0];
            var pointName = selectedRow.Cells["Name"].Value?.ToString() ?? "Selected point";
            MessageBox.Show($"Teaching action started for {pointName}.", "Teaching Point", MessageBoxButtons.OK, MessageBoxIcon.Information);
            UpdateStatus($"Point {pointName} is being taught");
        }

        private void btnDeletePoint_Click(object sender, EventArgs e)
        {
            if (dgvTeachingPoints.SelectedRows.Count == 0)
            {
                MessageBox.Show("Please select a point to delete.", "Teaching Point", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var selectedRow = dgvTeachingPoints.SelectedRows[0];
            int rowIndex = selectedRow.Index;
            teachingPointsTable.Rows.RemoveAt(rowIndex);
            UpdateStatus("Teaching point deleted");
        }

        private void btnResetResult_Click(object sender, EventArgs e)
        {
            lblGrabResult.Text = "Result: -";
            lblGrabResult.ForeColor = Color.FromArgb(30, 41, 59);
            UpdateStatus("Vision ready");
        }

        private void btnSaveVisionConfig_Click(object sender, EventArgs e)
        {
            MessageBox.Show("Vision config placeholder saved.");
        }
    }
}

