using System;
using System.Windows.Input;
using System.Windows.Threading;
using HKTMVisionMachine.Application.Interfaces;
using HKTMVisionMachine.Domain.Models;
using HKTMVisionMachine.Domain.Enums;
using HKTMVisionMachine.UI.Mvvm;

namespace HKTMVisionMachine.UI.ViewModels
{
    /// <summary>Thanh menu + den trang thai + dieu huong trang. Trang thai ket noi duoc doc lai dinh ky tu IMachineService.</summary>
    public sealed class MainViewModel : ObservableObject
    {
        private readonly IMachineService _machineService;
        private readonly IGmesService _gmesService;
        private readonly IVisionService _visionService;
        private readonly PageFactory _pages;
        private readonly DispatcherTimer _statusTimer;

        private object _currentPage;
        private string _currentPageKey;
        private ConnectionStatus _plcStatus;
        private ConnectionStatus _camStatus;
        private ConnectionStatus _robotStatus;
        private ConnectionStatus _gmesStatus;
        private bool _isAutoRunning;

        public MainViewModel(
            IMachineService machineService,
            ISettingsService settingsService,
            IGmesService gmesService,
            IVisionService visionService,
            HomeViewModel home,
            GmesViewModel gmes,
            CycleViewModel cycle,
            PageFactory pages)
        {
            _machineService = machineService;
            _gmesService = gmesService;
            _visionService = visionService;
            _pages = pages;
            Home = home;

            StationSettings settings = settingsService.Load();
            ModelName = settings.ModelName;
            MachineName = settings.MachineName;

            StartAutoCommand = home.StartAutoCommand;
            StopAutoCommand = home.StopAutoCommand;
            ShowHomeCommand = new RelayCommand(() => Navigate("Home", Home));
            ShowGmesCommand = new RelayCommand(() => Navigate("Gmes", gmes));
            ShowCycleCommand = new RelayCommand(() => Navigate("Cycle", cycle));
            ShowPlcCommand = new RelayCommand(() => Navigate("Plc", _pages.Create<PlcViewModel>()));
            ShowVisionCommand = new RelayCommand(() => Navigate("Vision", _pages.Create<VisionProViewModel>()));
            ShowRobotCommand = new RelayCommand(() => Navigate("Robot", _pages.Create<RobotViewModel>()));
            ShowModelCommand = new RelayCommand(() => Navigate("Model", _pages.Create<ModelViewModel>()));
            ShowSettingsCommand = new RelayCommand(() => Navigate("Settings", _pages.Create<SettingsViewModel>()));

            Navigate("Home", Home);
            RefreshStatus();

            _statusTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
            _statusTimer.Tick += (s, e) => RefreshStatus();
            _statusTimer.Start();

            // Ket noi camera ngay khi mo app va tu ket noi lai khi mat ket noi; den CAM doi mau theo timer o tren
            _visionService.StartConnectionMonitor();

            // Tuong tu cho PLC: ket noi luc mo app, doc thu PlcAlive moi 2 s, mat lien lac thi tu ket noi lai
            _machineService.StartPlcMonitor();

            // UseGmes = true thi ket noi GMES ngay khi mo app (loi ket noi chi ghi log, khong chan app)
            if (_gmesService.IsEnabled)
            {
                var connecting = ConnectGmesAsync();
            }
        }

        public HomeViewModel Home { get; }

        public ICommand StartAutoCommand { get; }
        public ICommand StopAutoCommand { get; }
        public ICommand ShowHomeCommand { get; }
        public ICommand ShowPlcCommand { get; }
        public ICommand ShowVisionCommand { get; }
        public ICommand ShowRobotCommand { get; }
        public ICommand ShowGmesCommand { get; }
        public ICommand ShowCycleCommand { get; }
        public ICommand ShowModelCommand { get; }
        public ICommand ShowSettingsCommand { get; }

        public string ModelName { get; }
        public string MachineName { get; }

        public string WindowTitle
        {
            get { return "TopRun Tape Inspection"; }
        }

        public string ModelText
        {
            get { return "MODEL: " + ModelName; }
        }

        public object CurrentPage
        {
            get { return _currentPage; }
            private set { SetProperty(ref _currentPage, value); }
        }

        /// <summary>Ten trang dang mo (Home, Vision, Plc...), dung de to sang muc menu.</summary>
        public string CurrentPageKey
        {
            get { return _currentPageKey; }
            private set { SetProperty(ref _currentPageKey, value); }
        }

        public ConnectionStatus PlcStatus
        {
            get { return _plcStatus; }
            private set { SetProperty(ref _plcStatus, value); }
        }

        public ConnectionStatus CamStatus
        {
            get { return _camStatus; }
            private set { SetProperty(ref _camStatus, value); }
        }

        public ConnectionStatus RobotStatus
        {
            get { return _robotStatus; }
            private set { SetProperty(ref _robotStatus, value); }
        }

        public ConnectionStatus GmesStatus
        {
            get { return _gmesStatus; }
            private set { SetProperty(ref _gmesStatus, value); }
        }

        public bool IsAutoRunning
        {
            get { return _isAutoRunning; }
            private set
            {
                if (SetProperty(ref _isAutoRunning, value))
                {
                    OnPropertyChanged(nameof(ModeText));
                }
            }
        }

        public string ModeText
        {
            get { return IsAutoRunning ? "AUTO" : "STOP"; }
        }

        public void Shutdown()
        {
            _statusTimer.Stop();
            _visionService.StopConnectionMonitor();
            // Dung Auto, ghi Alive/Ready = 0 cho PLC roi ngat PLC
            _machineService.Shutdown();
        }

        private async System.Threading.Tasks.Task ConnectGmesAsync()
        {
            try
            {
                await _gmesService.ConnectAsync();
            }
            catch (Exception)
            {
                // GmesService da ghi log; trang GMES hien trang thai Error
            }
        }

        private void Navigate(string key, object page)
        {
            CurrentPageKey = key;
            CurrentPage = page;
        }

        private void RefreshStatus()
        {
            MachineStatus status = _machineService.GetStatus();
            PlcStatus = status.PlcStatus;
            CamStatus = status.VisionStatus;
            RobotStatus = status.RobotStatus;
            GmesStatus = _gmesService.Status;
            IsAutoRunning = status.IsAutoRunning;
        }
    }
}
