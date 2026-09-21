using HVisionMachine.Application.Interfaces;
using HVisionMachine.Application.Services;
using HVisionMachine.Infrastructure.Configuration;
using HVisionMachine.Infrastructure.Plc;
using Microsoft.Extensions.Configuration;
using System;
using System.Configuration;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using VisionMachine.UI.Pages;

namespace VisionMachine.UI
{
    public partial class MainForm : Form
    {
        private readonly IMachineService _machineService;
        private readonly IConfiguration _configuration;
        private readonly JsonAppSettingsService _settingsService;
        private readonly IVisionService _visionService;
        private readonly IRobotService _robotService;
        private readonly IAutoRunService _autoRunService;
        private readonly HomePage _homePage;
        private readonly LogPage _logPage;
        private readonly SettingPage _settingPage;

        public MainForm()
            : this(
                  new MachineService(new FakePlcClient()),
                  new ConfigurationBuilder()
                      .SetBasePath(AppDomain.CurrentDomain.BaseDirectory)
                      .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                      .Build(),
                  null,
                  null,
                  new JsonAppSettingsService(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appsettings.json")))
        {
        }

        public MainForm(
            IMachineService machineService,
            IConfiguration configuration,
            IVisionService visionService,
            IRobotService robotService,
            JsonAppSettingsService settingsService,
            IAutoRunService autoRunService = null)
        {
            InitializeComponent();
            ApplyApplicationIcon();
            ConfigureMachineHeader();

            _machineService = machineService;
            _configuration = configuration;
            _settingsService = settingsService;
            _visionService = visionService;
            _robotService = robotService;
            _autoRunService = autoRunService;

            _homePage = new HomePage();
            _homePage.StartAutoRequested += OnStartAutoRequested;
            _homePage.StopAutoRequested += OnStopAutoRequested;
            _logPage = new LogPage();
            _settingPage = new SettingPage(_machineService, _configuration, _settingsService);

            if (_autoRunService != null)
            {
                _autoRunService.InspectionCompleted += OnAutoInspectionCompleted;
            }

            ShowPage(_homePage);
        }

        private void ApplyApplicationIcon()
        {
            var iconPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "VisionMachine.ico");
            if (File.Exists(iconPath))
            {
                Icon = new Icon(iconPath);
            }
        }

        private void ConfigureMachineHeader()
        {
            panelMenu.Height = 108;
            panelMenu.Padding = new Padding(0);
            panelMenu.BackColor = System.Drawing.Color.FromArgb(38, 39, 40);

            menuLayout.Dock = DockStyle.Bottom;
            menuLayout.Height = 50;
            menuLayout.Padding = new Padding(8, 4, 8, 4);
            menuLayout.ColumnCount = 9;
            menuLayout.ColumnStyles.Clear();
            for (int index = 0; index < 9; index++)
            {
                menuLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 11.1111F));
            }

            var btnStart = CreateToolbarButton("▷  START", Color.FromArgb(174, 220, 64), Color.Black);
            btnStart.Click += (_, __) => OnStartAutoRequested();
            var btnStop = CreateToolbarButton("■  STOP", Color.FromArgb(48, 49, 50), Color.White);
            btnStop.Click += (_, __) => OnStopAutoRequested();
            var btnLog = CreateToolbarButton("▰  LOG", Color.FromArgb(48, 49, 50), Color.White);
            btnLog.Click += (_, __) => ShowPage(_logPage);
            var btnSetting = CreateToolbarButton("⚙  SETTING", Color.FromArgb(48, 49, 50), Color.White);
            btnSetting.Click += (_, __) => ShowPage(_settingPage);

            btnHome.Text = "⌂  HOME";
            btnPlc.Text = "⚙  PLC";
            btnRobot.Text = "☝  ROBOT";
            btnVision.Text = "△  INSPECTION";
            btnModel.Text = "▤  STORE";
            btnSetting.Text = "⚙  SETTING";

            menuLayout.Controls.Clear();
            menuLayout.Controls.Add(btnStart, 0, 0);
            menuLayout.Controls.Add(btnStop, 1, 0);
            menuLayout.Controls.Add(btnHome, 2, 0);
            menuLayout.Controls.Add(btnPlc, 3, 0);
            menuLayout.Controls.Add(btnRobot, 4, 0);
            menuLayout.Controls.Add(btnVision, 5, 0);
            menuLayout.Controls.Add(btnLog, 6, 0);
            menuLayout.Controls.Add(btnModel, 7, 0);
            menuLayout.Controls.Add(btnSetting, 8, 0);

            StyleToolbarButton(btnHome, Color.FromArgb(48, 49, 50), Color.White);
            StyleToolbarButton(btnPlc, Color.FromArgb(48, 49, 50), Color.White);
            StyleToolbarButton(btnRobot, Color.FromArgb(48, 49, 50), Color.White);
            StyleToolbarButton(btnVision, Color.FromArgb(48, 49, 50), Color.White);
            StyleToolbarButton(btnModel, Color.FromArgb(48, 49, 50), Color.White);
            StyleToolbarButton(btnSetting, Color.FromArgb(48, 49, 50), Color.White);

            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 58,
                BackColor = System.Drawing.Color.FromArgb(38, 39, 40),
                Padding = new Padding(12, 4, 12, 4)
            };

            var logo = new PictureBox
            {
                Dock = DockStyle.Left,
                Width = 42,
                Height = 42,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.FromArgb(38, 39, 40),
                Margin = new Padding(0, 4, 8, 4)
            };

            var logoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "VisionMachine.ico");
            if (File.Exists(logoPath))
            {
                using (var icon = new Icon(logoPath, 32, 32))
                {
                    logo.Image = icon.ToBitmap();
                }
            }

            var title = new Label
            {
                Dock = DockStyle.Left,
                AutoSize = false,
                Width = 320,
                Font = new System.Drawing.Font("Segoe UI", 11F, System.Drawing.FontStyle.Bold),
                ForeColor = System.Drawing.Color.FromArgb(242, 243, 240),
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft,
                Text = "HKTM VISION MACHINE"
            };

            var model = new Label
            {
                Dock = DockStyle.Left,
                AutoSize = false,
                Width = 220,
                Font = new System.Drawing.Font("Segoe UI", 9F),
                ForeColor = System.Drawing.Color.FromArgb(182, 186, 187),
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft,
                Text = "MODEL: JEA-FPD"
            };

            var status = new Label
            {
                Dock = DockStyle.Fill,
                BackColor = System.Drawing.Color.FromArgb(174, 220, 64),
                Font = new System.Drawing.Font("Segoe UI", 15F, System.Drawing.FontStyle.Bold),
                ForeColor = System.Drawing.Color.Black,
                TextAlign = System.Drawing.ContentAlignment.MiddleCenter,
                Text = "AUTO RUNNING"
            };

            var indicators = new Label
            {
                Dock = DockStyle.Right,
                AutoSize = false,
                Width = 190,
                Font = new System.Drawing.Font("Segoe UI", 8F, System.Drawing.FontStyle.Bold),
                ForeColor = System.Drawing.Color.FromArgb(176, 202, 166),
                TextAlign = System.Drawing.ContentAlignment.MiddleRight,
                Text = "CAM  ●    PLC  ●    GMES  ●"
            };

            header.Controls.Add(status);
            header.Controls.Add(indicators);
            header.Controls.Add(model);
            header.Controls.Add(title);
            header.Controls.Add(logo);
            panelMenu.Controls.Add(header);

            menuLayout.Visible = true;
            menuLayout.Height = 50;
            menuLayout.Dock = DockStyle.Bottom;
            panelMenu.Height = 108;
        }

        private Button CreateToolbarButton(string text, System.Drawing.Color backColor, System.Drawing.Color foreColor)
        {
            var button = new Button();
            button.Text = text;
            StyleToolbarButton(button, backColor, foreColor);
            return button;
        }

        private void StyleToolbarButton(Button button, System.Drawing.Color backColor, System.Drawing.Color foreColor)
        {
            button.Dock = DockStyle.Fill;
            button.Margin = new Padding(1, 0, 1, 0);
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.BackColor = backColor;
            button.ForeColor = foreColor;
            button.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            button.UseVisualStyleBackColor = false;
        }

        private void ShowPage(UserControl page)
        {
            panelContent.Controls.Clear();
            page.Dock = DockStyle.Fill;
            panelContent.Controls.Add(page);
        }

        private void btnHome_Click(object sender, EventArgs e)
        {
            ShowPage(_homePage);
        }

        private void btnPlc_Click(object sender, EventArgs e)
        {
            ShowPage(new PlcPage(_machineService, _configuration, _settingsService));
        }

        private void btnVision_Click(object sender, EventArgs e)
        {
            var visionPage = new VisionPage(_visionService);
            visionPage.InspectionUpdated += OnInspectionUpdated;
            ShowPage(visionPage);
        }

        private void btnRobot_Click(object sender, EventArgs e)
        {
            ShowPage(new RobotPage(_robotService));
        }

        private void btnModel_Click(object sender, EventArgs e)
        {
            ShowPage(new ModelPage());
        }

        private void btnSetting_Click(object sender, EventArgs e)
        {
            ShowPage(_settingPage);
        }
        private void OnInspectionUpdated(System.Drawing.Bitmap image, bool isOk, string message)
        {
            _homePage.UpdateInspection(image, isOk, message);
        }

        private async void OnStartAutoRequested()
        {
            if (_autoRunService == null)
            {
                _homePage.SetAutoState(false, "Auto service is not ready");
                return;
            }

            var settings = _settingsService.Load();
            await _autoRunService.StartAsync(settings.PlcAddresses);
            _homePage.SetAutoState(true, "Auto running - waiting for PLC trigger");
        }

        private void OnStopAutoRequested()
        {
            if (_autoRunService == null)
            {
                return;
            }

            _autoRunService.Stop();
            _homePage.SetAutoState(false, "Auto stopped");
        }

        private void OnAutoInspectionCompleted(HVisionMachine.Domain.Models.VisionResult result)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => OnAutoInspectionCompleted(result)));
                return;
            }

            _homePage.UpdateInspection(result.Image, result.IsOk, result.Message);

            if (result.Image != null)
            {
                result.Image.Dispose();
            }
        }
    }
}
