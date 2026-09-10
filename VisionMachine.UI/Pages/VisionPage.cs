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

        public event Action<Bitmap, bool, string> InspectionUpdated;

        public VisionPage(IVisionService visionService)
        {
            _visionService = visionService;
            InitializeLayout();
            UpdateStatus("Vision ready");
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

            btnGrab = CreateSecondaryButton(new Point(20, 94), new Size(100, 32), "Grab Test");
            btnGrab.Click += btnGrab_Click;
            inspectCard.Controls.Add(btnGrab);

            btnInspect = CreatePrimaryButton(new Point(130, 94), new Size(90, 32), "Inspect");
            btnInspect.Click += btnInspect_Click;
            inspectCard.Controls.Add(btnInspect);

            var btnResetResult = CreateSecondaryButton(new Point(230, 94), new Size(86, 32), "Reset");
            btnResetResult.Click += btnResetResult_Click;
            inspectCard.Controls.Add(btnResetResult);

            lblGrabResult = CreateValueLabel(new Point(20, 148), "Result: -");
            inspectCard.Controls.Add(lblGrabResult);

            var imageCard = CreateCard(new Point(28, 424), new Size(700, 220));
            imageCard.Controls.Add(CreateSectionTitle(new Point(18, 14), "Camera Image"));
            pictureImage = new PictureBox
            {
                BackColor = Color.FromArgb(15, 23, 42),
                BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(20, 48),
                Size = new Size(660, 150),
                SizeMode = PictureBoxSizeMode.Zoom
            };
            imageCard.Controls.Add(pictureImage);

            Controls.Add(title);
            Controls.Add(subtitle);
            Controls.Add(statusCard);
            Controls.Add(configCard);
            Controls.Add(inspectCard);
            Controls.Add(imageCard);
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
            if (_visionService == null)
            {
                lblVisionStatus.Text = "Vision: Not configured";
                lblVisionStatus.ForeColor = Color.FromArgb(220, 38, 38);
                visionStatusLamp.BackColor = Color.FromArgb(239, 68, 68);
                lblMessage.Text = "Message: " + message;
                return;
            }

            var status = _visionService.GetStatus();
            bool connected = status == HVisionMachine.Domain.Enums.ConnectionStatus.Connected;

            lblVisionStatus.Text = "Vision: " + status;
            lblVisionStatus.ForeColor = connected ? Color.FromArgb(22, 163, 74) : Color.FromArgb(220, 38, 38);
            visionStatusLamp.BackColor = connected ? Color.FromArgb(22, 163, 74) : Color.FromArgb(239, 68, 68);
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

                if (pictureImage.Image != null)
                {
                    pictureImage.Image.Dispose();
                }

                pictureImage.Image = image;

                lblGrabResult.Text = result ? "Result: OK" : "Result: NG";
                lblGrabResult.ForeColor = result ? Color.FromArgb(22, 163, 74) : Color.FromArgb(220, 38, 38);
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

                if (pictureImage.Image != null)
                {
                    pictureImage.Image.Dispose();
                }

                pictureImage.Image = result.Image == null ? null : new Bitmap(result.Image);

                lblGrabResult.Text = result.IsOk ? "Result: OK" : "Result: NG";
                lblGrabResult.ForeColor = result.IsOk ? Color.FromArgb(22, 163, 74) : Color.FromArgb(220, 38, 38);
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
