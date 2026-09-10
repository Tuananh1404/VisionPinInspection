using System;
using System.IO;
using System.Windows.Forms;
using HVisionMachine.Application.Interfaces;
using HVisionMachine.Application.Services;
using HVisionMachine.Infrastructure.Configuration;
using HVisionMachine.Infrastructure.Plc;
using Microsoft.Extensions.Configuration;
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

        public MainForm()
            : this(
                  new MachineService(new FakePlcClient()),
                  new ConfigurationBuilder()
                      .SetBasePath(AppDomain.CurrentDomain.BaseDirectory)
                      .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                      .Build(),
                  null,
                  new JsonAppSettingsService(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appsettings.json")))
        {
        }

        public MainForm(
            IMachineService machineService,
            IConfiguration configuration,
            IVisionService visionService,
            JsonAppSettingsService settingsService,
            IAutoRunService autoRunService = null)
        {
            InitializeComponent();

            _machineService = machineService;
            _configuration = configuration;
            _settingsService = settingsService;
            _visionService = visionService;
            _autoRunService = autoRunService;

            _homePage = new HomePage();
            _homePage.StartAutoRequested += OnStartAutoRequested;
            _homePage.StopAutoRequested += OnStopAutoRequested;

            if (_autoRunService != null)
            {
                _autoRunService.InspectionCompleted += OnAutoInspectionCompleted;
            }

            ShowPage(_homePage);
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
