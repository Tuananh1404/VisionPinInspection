using System;
using System.Drawing;
using System.Windows.Forms;
using HVisionMachine.Application.Interfaces;
using HVisionMachine.Domain.Models;
using HVisionMachine.Infrastructure.Configuration;
using Microsoft.Extensions.Configuration;

namespace VisionMachine.UI.Pages
{
    public partial class PlcPage : UserControl
    {
        private readonly IMachineService _machineService;
        private readonly IConfiguration _configuration;
        private readonly JsonAppSettingsService _settingsService;

        private Label lblPlcStatus;
        private Label lblMessage;
        private Label lblBitValue;
        private TextBox txtPlcIp;
        private TextBox txtPlcPort;
        private TextBox txtBitAddress;
        private Button btnConnectPlc;
        private Button btnDisconnectPlc;
        private Panel plcStatusLamp;

        public PlcPage(
            IMachineService machineService,
            IConfiguration configuration,
            JsonAppSettingsService settingsService)
        {
            _machineService = machineService;
            _configuration = configuration;
            _settingsService = settingsService;

            InitializeLayout();
            LoadPlcConfigFromConfiguration();
            UpdateStatusToUI();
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
                Text = "PLC Control"
            };

            var subtitle = new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(170, 177, 184),
                Location = new Point(31, 60),
                Text = "Mitsubishi Q03UDV Ethernet MC Protocol"
            };

            var statusCard = CreateCard(new Point(28, 96), new Size(700, 86));
            plcStatusLamp = new Panel
            {
                BackColor = Color.FromArgb(239, 68, 68),
                Location = new Point(18, 24),
                Size = new Size(18, 18)
            };
            lblPlcStatus = CreateValueLabel(new Point(48, 20), "PLC: Disconnected");
            lblMessage = CreateMutedLabel(new Point(48, 48), "Message: Machine ready");
            statusCard.Controls.Add(plcStatusLamp);
            statusCard.Controls.Add(lblPlcStatus);
            statusCard.Controls.Add(lblMessage);

            var configCard = CreateCard(new Point(28, 208), new Size(340, 190));
            configCard.Controls.Add(CreateSectionTitle(new Point(18, 16), "Connection"));
            configCard.Controls.Add(CreateMutedLabel(new Point(20, 58), "PLC IP"));
            txtPlcIp = CreateTextBox(new Point(110, 54), new Size(160, 24));
            configCard.Controls.Add(txtPlcIp);
            configCard.Controls.Add(CreateMutedLabel(new Point(20, 92), "PLC Port"));
            txtPlcPort = CreateTextBox(new Point(110, 88), new Size(160, 24));
            configCard.Controls.Add(txtPlcPort);

            btnConnectPlc = CreatePrimaryButton(new Point(20, 136), new Size(95, 30), "Connect");
            btnConnectPlc.Click += btnConnectPlc_Click;
            configCard.Controls.Add(btnConnectPlc);

            btnDisconnectPlc = CreateDangerButton(new Point(125, 136), new Size(95, 30), "Disconnect");
            btnDisconnectPlc.Click += btnDisconnectPlc_Click;
            configCard.Controls.Add(btnDisconnectPlc);

            var btnSavePlcConfig = CreateSecondaryButton(new Point(230, 136), new Size(90, 30), "Save");
            btnSavePlcConfig.Click += btnSavePlcConfig_Click;
            configCard.Controls.Add(btnSavePlcConfig);

            var bitCard = CreateCard(new Point(392, 208), new Size(336, 190));
            bitCard.Controls.Add(CreateSectionTitle(new Point(18, 16), "Bit Test"));
            bitCard.Controls.Add(CreateMutedLabel(new Point(20, 58), "Address"));
            txtBitAddress = CreateTextBox(new Point(110, 54), new Size(120, 24));
            txtBitAddress.Text = "M1000";
            bitCard.Controls.Add(txtBitAddress);

            var btnReadBit = CreateSecondaryButton(new Point(20, 100), new Size(90, 30), "Read");
            btnReadBit.Click += btnReadBit_Click;
            bitCard.Controls.Add(btnReadBit);

            var btnWriteBitOn = CreatePrimaryButton(new Point(120, 100), new Size(90, 30), "ON");
            btnWriteBitOn.Click += btnWriteBitOn_Click;
            bitCard.Controls.Add(btnWriteBitOn);

            var btnWriteBitOff = CreateDangerButton(new Point(220, 100), new Size(90, 30), "OFF");
            btnWriteBitOff.Click += btnWriteBitOff_Click;
            bitCard.Controls.Add(btnWriteBitOff);

            lblBitValue = CreateValueLabel(new Point(20, 148), "Status: -");
            bitCard.Controls.Add(lblBitValue);

            Controls.Add(title);
            Controls.Add(subtitle);
            Controls.Add(statusCard);
            Controls.Add(configCard);
            Controls.Add(bitCard);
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

        private void LoadPlcConfigFromConfiguration()
        {
            txtPlcIp.Text = _configuration["Plc:IpAddress"];
            txtPlcPort.Text = _configuration["Plc:Port"];
        }

        private PlcConfig GetPlcConfigFromUI()
        {
            int port;
            if (!int.TryParse(txtPlcPort.Text, out port))
            {
                MessageBox.Show("Invalid PLC port number.");
                return null;
            }

            var settings = _settingsService.Load();
            var config = settings.Plc ?? new PlcConfig();
            config.IpAddress = txtPlcIp.Text.Trim();
            config.Port = port;
            return config;
        }

        private void UpdateStatusToUI()
        {
            var status = _machineService.GetStatus();

            lblPlcStatus.Text = "PLC: " + status.PlcStatus;
            lblMessage.Text = "Message: " + status.CurrentMessage;
            bool connected = status.PlcStatus == HVisionMachine.Domain.Enums.ConnectionStatus.Connected;

            lblPlcStatus.ForeColor = connected ? Color.FromArgb(22, 163, 74) : Color.FromArgb(220, 38, 38);
            plcStatusLamp.BackColor = connected ? Color.FromArgb(22, 163, 74) : Color.FromArgb(239, 68, 68);
        }

        private async void btnConnectPlc_Click(object sender, EventArgs e)
        {
            var config = GetPlcConfigFromUI();
            if (config == null)
            {
                return;
            }

            btnConnectPlc.Enabled = false;
            btnDisconnectPlc.Enabled = false;

            try
            {
                await _machineService.ConnectPlcAsync(config);
            }
            finally
            {
                btnConnectPlc.Enabled = true;
                btnDisconnectPlc.Enabled = true;
            }

            UpdateStatusToUI();
        }

        private void btnDisconnectPlc_Click(object sender, EventArgs e)
        {
            _machineService.DisconnectPlc();
            UpdateStatusToUI();
        }

        private void btnSavePlcConfig_Click(object sender, EventArgs e)
        {
            var config = GetPlcConfigFromUI();
            if (config == null)
            {
                return;
            }

            var settings = _settingsService.Load();
            settings.Plc = config;
            _settingsService.Save(settings);
            MessageBox.Show("PLC config saved.");
        }

        private async void btnReadBit_Click(object sender, EventArgs e)
        {
            string address = txtBitAddress.Text.Trim();
            bool value = await _machineService.ReadBitAsync(address);
            lblBitValue.Text = "Status: " + value;
        }

        private async void btnWriteBitOn_Click(object sender, EventArgs e)
        {
            string address = txtBitAddress.Text.Trim();
            await _machineService.WriteBitAsync(address, true);
            bool value = await _machineService.ReadBitAsync(address);
            lblBitValue.Text = "Status: " + value;
        }

        private async void btnWriteBitOff_Click(object sender, EventArgs e)
        {
            string address = txtBitAddress.Text.Trim();
            await _machineService.WriteBitAsync(address, false);
            bool value = await _machineService.ReadBitAsync(address);
            lblBitValue.Text = "Status: " + value;
        }

        private void PlcPage_Load(object sender, EventArgs e)
        {

        }
    }
}
