using HVisionMachine.Application.Interfaces;
using System;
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
        private Button btnGrab;

        public RobotPage(IRobotService robotService)
        {
            _robotService = robotService;
            InitializeLayout();
            UpdateStatus("Robot ready");
        }

        private void InitializeLayout()
        {
            BackColor = Color.FromArgb(242, 245, 248);

            var title = new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 20F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                Location = new Point(28, 22),
                Text = "Vision Control"
            };

            var subtitle = new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(100, 116, 139),
                Location = new Point(31, 60),
                Text = "Keyence vision controller placeholder"
            };

            var statusCard = CreateCard(new Point(28, 96), new Size(700, 86));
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

            var configCard = CreateCard(new Point(28, 208), new Size(340, 190));
            configCard.Controls.Add(CreateSectionTitle(new Point(18, 16), "Controller"));
            configCard.Controls.Add(CreateMutedLabel(new Point(20, 58), "Controller IP"));
            txtControllerIp = CreateTextBox(new Point(125, 54), new Size(150, 24));
            txtControllerIp.Text = "192.168.3.20";
            configCard.Controls.Add(txtControllerIp);
            configCard.Controls.Add(CreateMutedLabel(new Point(20, 92), "Program No."));
            txtProgramNo = CreateTextBox(new Point(125, 88), new Size(80, 24));
            txtProgramNo.Text = "1";
            configCard.Controls.Add(txtProgramNo);

            btnConnectVision = CreatePrimaryButton(new Point(20, 136), new Size(95, 30), "Connect");
            btnConnectVision.Click += btnConnectVision_Click;
            configCard.Controls.Add(btnConnectVision);

            btnDisconnectVision = CreateDangerButton(new Point(125, 136), new Size(95, 30), "Disconnect");
            btnDisconnectVision.Click += btnDisconnectVision_Click;
            configCard.Controls.Add(btnDisconnectVision);

            var btnSaveVisionConfig = CreateSecondaryButton(new Point(230, 136), new Size(90, 30), "Save");
            btnSaveVisionConfig.Click += btnSaveVisionConfig_Click;
            configCard.Controls.Add(btnSaveVisionConfig);

            var inspectCard = CreateCard(new Point(392, 208), new Size(336, 190));
            inspectCard.Controls.Add(CreateSectionTitle(new Point(18, 16), "Inspection Test"));
            inspectCard.Controls.Add(CreateMutedLabel(new Point(20, 58), "Trigger a single grab/inspection cycle."));

            //btnGrab = CreatePrimaryButton(new Point(20, 94), new Size(110, 32), "Grab Test");
            //btnGrab.Click += btnGrab_Click;
            //inspectCard.Controls.Add(btnGrab);

            var btnResetResult = CreateSecondaryButton(new Point(140, 94), new Size(110, 32), "Reset Result");
            btnResetResult.Click += btnResetResult_Click;
            inspectCard.Controls.Add(btnResetResult);

            lblGrabResult = CreateValueLabel(new Point(20, 148), "Result: -");
            inspectCard.Controls.Add(lblGrabResult);

            Controls.Add(title);
            Controls.Add(subtitle);
            Controls.Add(statusCard);
            Controls.Add(configCard);
            Controls.Add(inspectCard);
        }

        private Panel CreateCard(Point location, Size size)
        {
            return new Panel
            {
                BackColor = Color.White,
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
                ForeColor = Color.FromArgb(30, 41, 59),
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
                ForeColor = Color.FromArgb(100, 116, 139),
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
                ForeColor = Color.FromArgb(30, 41, 59),
                Location = location,
                Text = text
            };
        }

        private TextBox CreateTextBox(Point location, Size size)
        {
            return new TextBox
            {
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 10F),
                Location = location,
                Size = size
            };
        }

        private Button CreatePrimaryButton(Point location, Size size, string text)
        {
            return CreateButton(location, size, text, Color.FromArgb(37, 99, 235), Color.White);
        }

        private Button CreateSecondaryButton(Point location, Size size, string text)
        {
            return CreateButton(location, size, text, Color.FromArgb(226, 232, 240), Color.FromArgb(30, 41, 59));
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

        //private async void btnGrab_Click(object sender, EventArgs e)
        //{
        //    if (_robotService == null)
        //    {
        //        UpdateStatus("Vision service is not configured");
        //        return;
        //    }

        //    btnGrab.Enabled = false;

        //    try
        //    {
        //        bool result = await _robotService.GrabAsync();
        //        lblGrabResult.Text = result ? "Result: OK" : "Result: NG";
        //        lblGrabResult.ForeColor = result ? Color.FromArgb(22, 163, 74) : Color.FromArgb(220, 38, 38);
        //        UpdateStatus(result ? "Grab completed" : "Grab failed");
        //    }
        //    finally
        //    {
        //        btnGrab.Enabled = true;
        //    }
        //}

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

