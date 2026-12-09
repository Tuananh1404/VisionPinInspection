using System;
using System.Drawing;
using System.Windows.Forms;
using HVisionMachine.Application.Interfaces;
using HVisionMachine.Domain.Models;
using HVisionMachine.Infrastructure.Configuration;
using Microsoft.Extensions.Configuration;

namespace VisionMachine.UI.Pages
{
    public partial class SettingPage : UserControl
    {
        private readonly IMachineService _machineService;
        private readonly IConfiguration _configuration;
        private readonly JsonAppSettingsService _settingsService;

        private Label lblSystemStatus;
        private Label lblMessage;
        private TextBox txtMachineName;
        private TextBox txtModelName;
        private TextBox txtLineNumber;
        private TextBox txtPlcIp;
        private TextBox txtPlcPort;
        private TextBox txtRobotIp;
        private TextBox txtVisionIp;
        private TextBox txtImagePath;
        private TextBox txtLogPath;
        private ComboBox cboLanguage;
        private ComboBox cboStartMode;
        private CheckBox chkAutoStart;
        private CheckBox chkSaveImages;
        private CheckBox chkSaveLogs;
        private Button btnSaveSettings;
        private Button btnResetSettings;
        private Button btnTestConnection;
        private Panel systemStatusLamp;

        public SettingPage(
            IMachineService machineService,
            IConfiguration configuration,
            JsonAppSettingsService settingsService)
        {
            _machineService = machineService;
            _configuration = configuration;
            _settingsService = settingsService;

            InitializeLayout();
            LoadSettingsFromConfiguration();
            UpdateSystemStatus();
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
                Text = "System Settings"
            };

            var subtitle = new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(170, 177, 184),
                Location = new Point(31, 60),
                Text = "Machine configuration and communication settings"
            };

            var statusCard = CreateCard(new Point(28, 96), new Size(760, 86));
            systemStatusLamp = new Panel
            {
                BackColor = Color.FromArgb(239, 68, 68),
                Location = new Point(18, 24),
                Size = new Size(18, 18)
            };
            lblSystemStatus = CreateValueLabel(new Point(48, 20), "System: Offline");
            lblMessage = CreateMutedLabel(new Point(48, 48), "Message: System ready");
            statusCard.Controls.Add(systemStatusLamp);
            statusCard.Controls.Add(lblSystemStatus);
            statusCard.Controls.Add(lblMessage);

            var machineCard = CreateCard(new Point(28, 208), new Size(360, 250));
            machineCard.Controls.Add(CreateSectionTitle(new Point(18, 16), "Machine Info"));
            machineCard.Controls.Add(CreateMutedLabel(new Point(20, 58), "Machine name"));
            txtMachineName = CreateTextBox(new Point(150, 54), new Size(180, 24));
            txtMachineName.Text = "HKTM-FPD-01";
            machineCard.Controls.Add(txtMachineName);

            machineCard.Controls.Add(CreateMutedLabel(new Point(20, 94), "Model name"));
            txtModelName = CreateTextBox(new Point(150, 90), new Size(180, 24));
            txtModelName.Text = "JEA-FPD";
            machineCard.Controls.Add(txtModelName);

            machineCard.Controls.Add(CreateMutedLabel(new Point(20, 130), "Line number"));
            txtLineNumber = CreateTextBox(new Point(150, 126), new Size(180, 24));
            txtLineNumber.Text = "L01";
            machineCard.Controls.Add(txtLineNumber);

            machineCard.Controls.Add(CreateMutedLabel(new Point(20, 166), "Language"));
            cboLanguage = CreateComboBox(new Point(150, 162), new Size(180, 24));
            cboLanguage.Items.AddRange(new[] { "English", "Vietnamese", "Japanese" });
            cboLanguage.SelectedIndex = 0;
            machineCard.Controls.Add(cboLanguage);

            machineCard.Controls.Add(CreateMutedLabel(new Point(20, 202), "Startup mode"));
            cboStartMode = CreateComboBox(new Point(150, 198), new Size(180, 24));
            cboStartMode.Items.AddRange(new[] { "Manual", "Auto", "Auto with PLC" });
            cboStartMode.SelectedIndex = 2;
            machineCard.Controls.Add(cboStartMode);

            var commCard = CreateCard(new Point(408, 208), new Size(380, 250));
            commCard.Controls.Add(CreateSectionTitle(new Point(18, 16), "Communication"));
            commCard.Controls.Add(CreateMutedLabel(new Point(20, 58), "PLC IP"));
            txtPlcIp = CreateTextBox(new Point(140, 54), new Size(200, 24));
            txtPlcIp.Text = _configuration["Plc:IpAddress"] ?? "192.168.1.10";
            commCard.Controls.Add(txtPlcIp);

            commCard.Controls.Add(CreateMutedLabel(new Point(20, 94), "PLC Port"));
            txtPlcPort = CreateTextBox(new Point(140, 90), new Size(200, 24));
            txtPlcPort.Text = _configuration["Plc:Port"] ?? "502";
            commCard.Controls.Add(txtPlcPort);

            commCard.Controls.Add(CreateMutedLabel(new Point(20, 130), "Robot IP"));
            txtRobotIp = CreateTextBox(new Point(140, 126), new Size(200, 24));
            txtRobotIp.Text = "192.168.2.20";
            commCard.Controls.Add(txtRobotIp);

            commCard.Controls.Add(CreateMutedLabel(new Point(20, 166), "Vision IP"));
            txtVisionIp = CreateTextBox(new Point(140, 162), new Size(200, 24));
            txtVisionIp.Text = _configuration["Vision:CameraIpAddress"] ?? "100.100.1.100";
            commCard.Controls.Add(txtVisionIp);

            var systemCard = CreateCard(new Point(28, 480), new Size(760, 180));
            systemCard.Controls.Add(CreateSectionTitle(new Point(18, 16), "System Options"));

            chkAutoStart = CreateCheckBox(new Point(20, 58), "Auto start after boot");
            chkAutoStart.Checked = true;
            systemCard.Controls.Add(chkAutoStart);

            chkSaveImages = CreateCheckBox(new Point(220, 58), "Save inspection images");
            chkSaveImages.Checked = true;
            systemCard.Controls.Add(chkSaveImages);

            chkSaveLogs = CreateCheckBox(new Point(450, 58), "Save operation logs");
            chkSaveLogs.Checked = true;
            systemCard.Controls.Add(chkSaveLogs);

            systemCard.Controls.Add(CreateMutedLabel(new Point(20, 96), "Image path"));
            txtImagePath = CreateTextBox(new Point(110, 92), new Size(280, 24));
            txtImagePath.Text = @"C:\VisionMachine\Images";
            systemCard.Controls.Add(txtImagePath);

            systemCard.Controls.Add(CreateMutedLabel(new Point(420, 96), "Log path"));
            txtLogPath = CreateTextBox(new Point(500, 92), new Size(220, 24));
            txtLogPath.Text = @"C:\VisionMachine\Logs";
            systemCard.Controls.Add(txtLogPath);

            btnSaveSettings = CreatePrimaryButton(new Point(20, 132), new Size(120, 30), "Save");
            btnSaveSettings.Click += btnSaveSettings_Click;
            systemCard.Controls.Add(btnSaveSettings);

            btnResetSettings = CreateSecondaryButton(new Point(155, 132), new Size(120, 30), "Reset");
            btnResetSettings.Click += btnResetSettings_Click;
            systemCard.Controls.Add(btnResetSettings);

            btnTestConnection = CreateDangerButton(new Point(290, 132), new Size(140, 30), "Test Connection");
            btnTestConnection.Click += btnTestConnection_Click;
            systemCard.Controls.Add(btnTestConnection);

            Controls.Add(title);
            Controls.Add(subtitle);
            Controls.Add(statusCard);
            Controls.Add(machineCard);
            Controls.Add(commCard);
            Controls.Add(systemCard);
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
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.FromArgb(18, 20, 22),
                ForeColor = Color.FromArgb(245, 247, 250),
                Font = new Font("Segoe UI", 10F),
                Location = location,
                Size = size
            };
        }

        private ComboBox CreateComboBox(Point location, Size size)
        {
            return new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(18, 20, 22),
                ForeColor = Color.FromArgb(245, 247, 250),
                Font = new Font("Segoe UI", 10F),
                Location = location,
                Size = size
            };
        }

        private CheckBox CreateCheckBox(Point location, string text)
        {
            return new CheckBox
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(235, 239, 243),
                Location = location,
                Text = text
            };
        }

        private Button CreatePrimaryButton(Point location, Size size, string text)
        {
            return CreateButton(location, size, text, Color.FromArgb(35, 139, 88), Color.White);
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

        private void LoadSettingsFromConfiguration()
        {
            AppSettings settings = LoadAppSettingsOrDefault();

            txtMachineName.Text = settings.System?.MachineName ?? "HKTM-FPD-01";
            txtModelName.Text = settings.System?.ModelName ?? "JEA-FPD";
            txtLineNumber.Text = settings.System?.LineNumber ?? "L01";
            txtPlcIp.Text = settings.Plc?.IpAddress ?? "192.168.3.100";
            txtPlcPort.Text = settings.Plc == null ? "2010" : settings.Plc.Port.ToString();
            txtRobotIp.Text = settings.Robot?.IpAddress ?? "192.168.0.10";
            txtVisionIp.Text = settings.Vision?.CameraIpAddress ?? "100.100.1.100";
            txtImagePath.Text = settings.System?.ImagePath ?? @"C:\VisionMachine\Images";
            txtLogPath.Text = settings.System?.LogPath ?? @"C:\VisionMachine\Logs";

            if (cboLanguage != null)
            {
                cboLanguage.SelectedIndex = 0;
            }

            if (cboStartMode != null)
            {
                cboStartMode.SelectedIndex = 2;
            }
        }

        private void UpdateSystemStatus()
        {
            var status = _machineService.GetStatus();
            bool connected = status.PlcStatus == HVisionMachine.Domain.Enums.ConnectionStatus.Connected;

            lblSystemStatus.Text = "System: " + (connected ? "Online" : "Offline");
            lblSystemStatus.ForeColor = connected ? Color.FromArgb(22, 163, 74) : Color.FromArgb(220, 38, 38);
            systemStatusLamp.BackColor = connected ? Color.FromArgb(22, 163, 74) : Color.FromArgb(239, 68, 68);
            lblMessage.Text = "Message: " + status.CurrentMessage;
        }

        private void btnSaveSettings_Click(object sender, EventArgs e)
        {
            try
            {
                int port;
                if (!int.TryParse(txtPlcPort.Text, out port))
                {
                    MessageBox.Show("PLC port must be a valid number.", "System Settings", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                AppSettings settings = LoadAppSettingsOrDefault();

                if (settings.System == null) settings.System = new SystemConfig();
                if (settings.Plc == null) settings.Plc = new PlcConfig();
                if (settings.Robot == null) settings.Robot = new RobotConfig();
                if (settings.Vision == null) settings.Vision = new VisionConfig();

                settings.System.MachineName = txtMachineName.Text.Trim();
                settings.System.ModelName = txtModelName.Text.Trim();
                settings.System.LineNumber = txtLineNumber.Text.Trim();
                settings.System.ImagePath = txtImagePath.Text.Trim();
                settings.System.LogPath = txtLogPath.Text.Trim();
                settings.Plc.IpAddress = txtPlcIp.Text.Trim();
                settings.Plc.Port = port;
                settings.Robot.IpAddress = txtRobotIp.Text.Trim();
                settings.Vision.CameraIpAddress = txtVisionIp.Text.Trim();

                _settingsService.Save(settings);

                MessageBox.Show("System settings saved successfully.", "System Settings", MessageBoxButtons.OK, MessageBoxIcon.Information);
                UpdateSystemStatus();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to save settings: " + ex.Message, "System Settings", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnResetSettings_Click(object sender, EventArgs e)
        {
            LoadSettingsFromConfiguration();
            MessageBox.Show("Settings reset to default values.", "System Settings", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void btnTestConnection_Click(object sender, EventArgs e)
        {
            var status = _machineService.GetStatus();
            var msg = status.PlcStatus == HVisionMachine.Domain.Enums.ConnectionStatus.Connected
                ? "Connection test passed. PLC is online."
                : "Connection test failed. Please check PLC or network settings.";

            MessageBox.Show(msg, "System Settings", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private AppSettings LoadAppSettingsOrDefault()
        {
            AppSettings settings;
            try
            {
                settings = _settingsService.Load();
            }
            catch
            {
                settings = new AppSettings();
            }

            if (settings.System == null)
            {
                settings.System = new SystemConfig
                {
                    MachineName = "HKTM-FPD-01",
                    ModelName = "JEA-FPD",
                    LineNumber = "L01",
                    ImagePath = @"C:\VisionMachine\Images",
                    LogPath = @"C:\VisionMachine\Logs"
                };
            }

            if (settings.Plc == null)
            {
                settings.Plc = new PlcConfig
                {
                    IpAddress = "192.168.3.100",
                    Port = 2010,
                    CpuType = 209,
                    UnitType = 45,
                    ProtocolType = 5,
                    PacketType = 3,
                    LocalPort = 0,
                    NetworkNumber = 0,
                    StationNumber = 255,
                    SourceNetworkNumber = 0,
                    SourceStationNumber = 0,
                    IoNumber = 1023,
                    DestinationIoNumber = 0,
                    UnitNumber = 0,
                    TimeoutMilliseconds = 3000
                };
            }

            if (settings.Robot == null)
            {
                settings.Robot = new RobotConfig
                {
                    IpAddress = "192.168.0.10",
                    Port = 3000
                };
            }

            if (settings.Vision == null)
            {
                settings.Vision = new VisionConfig
                {
                    CameraIpAddress = "100.100.1.100",
                    NetworkInterfaceIp = "100.100.1.200",
                    CameraName = "MV-CE200-10GM",
                    VisionProJobPath = @"D:\CheckInspection.vpp"
                };
            }

            return settings;
        }
    }
}

