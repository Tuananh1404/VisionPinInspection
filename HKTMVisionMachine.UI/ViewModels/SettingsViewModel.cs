using System.Windows.Input;
using HKTMVisionMachine.Application.Interfaces;
using HKTMVisionMachine.Domain.Models;
using HKTMVisionMachine.Domain.Enums;
using HKTMVisionMachine.UI.Mvvm;

namespace HKTMVisionMachine.UI.ViewModels
{
    public sealed class SettingsViewModel : ObservableObject
    {
        private readonly ISettingsService _settingsService;
        private readonly IMachineService _machineService;

        private string _machineName;
        private string _modelName;
        private string _lineNumber;
        private string _imagePath;
        private string _logPath;
        private string _plcIp;
        private string _plcPort;
        private string _robotIp;
        private string _robotPort;
        private string _cameraIp;
        private string _cameraPort;
        private string _networkInterfaceIp;
        private string _triggerTimeout;
        private string _cameraName;
        private string _gmesHost;
        private string _gmesPort;
        private bool _useGmes;
        private bool _isOnline;
        private string _message = "Settings are loaded";

        public SettingsViewModel(ISettingsService settingsService, IMachineService machineService)
        {
            _settingsService = settingsService;
            _machineService = machineService;

            CheckStatusCommand = new RelayCommand(UpdateSystemStatus);
            ResetCommand = new RelayCommand(() =>
            {
                LoadFromSettings();
                Message = "Values restored from the current configuration";
            });
            SaveCommand = new RelayCommand(Save);

            LoadFromSettings();
            UpdateSystemStatus();
        }

        public ICommand CheckStatusCommand { get; }
        public ICommand ResetCommand { get; }
        public ICommand SaveCommand { get; }

        public string MachineName { get { return _machineName; } set { SetProperty(ref _machineName, value); } }
        public string ModelName { get { return _modelName; } set { SetProperty(ref _modelName, value); } }
        public string LineNumber { get { return _lineNumber; } set { SetProperty(ref _lineNumber, value); } }
        public string ImagePath { get { return _imagePath; } set { SetProperty(ref _imagePath, value); } }
        public string LogPath { get { return _logPath; } set { SetProperty(ref _logPath, value); } }
        public string PlcIp { get { return _plcIp; } set { SetProperty(ref _plcIp, value); } }
        public string PlcPort { get { return _plcPort; } set { SetProperty(ref _plcPort, value); } }
        public string RobotIp { get { return _robotIp; } set { SetProperty(ref _robotIp, value); } }
        public string RobotPort { get { return _robotPort; } set { SetProperty(ref _robotPort, value); } }
        public string CameraIp { get { return _cameraIp; } set { SetProperty(ref _cameraIp, value); } }
        public string CameraPort { get { return _cameraPort; } set { SetProperty(ref _cameraPort, value); } }
        public string NetworkInterfaceIp { get { return _networkInterfaceIp; } set { SetProperty(ref _networkInterfaceIp, value); } }
        public string TriggerTimeout { get { return _triggerTimeout; } set { SetProperty(ref _triggerTimeout, value); } }
        public string CameraName { get { return _cameraName; } set { SetProperty(ref _cameraName, value); } }
        public string GmesHost { get { return _gmesHost; } set { SetProperty(ref _gmesHost, value); } }
        public string GmesPort { get { return _gmesPort; } set { SetProperty(ref _gmesPort, value); } }
        public bool UseGmes { get { return _useGmes; } set { SetProperty(ref _useGmes, value); } }

        public bool IsOnline
        {
            get { return _isOnline; }
            private set
            {
                if (SetProperty(ref _isOnline, value))
                {
                    OnPropertyChanged(nameof(SystemStatusText));
                }
            }
        }

        public string SystemStatusText
        {
            get { return "System: " + (IsOnline ? "Online" : "Offline"); }
        }

        public string Message
        {
            get { return _message; }
            private set { SetProperty(ref _message, value); }
        }

        private void LoadFromSettings()
        {
            StationSettings s = _settingsService.Load();
            MachineName = s.MachineName;
            ModelName = s.ModelName;
            LineNumber = s.LineNumber;
            ImagePath = s.ImagePath;
            LogPath = s.LogPath;
            PlcIp = s.PlcIpAddress;
            PlcPort = s.PlcPort.ToString();
            RobotIp = s.RobotIpAddress;
            RobotPort = s.RobotPort.ToString();
            CameraIp = s.CameraIpAddress;
            CameraPort = s.CameraPort.ToString();
            NetworkInterfaceIp = s.NetworkInterfaceIp;
            TriggerTimeout = s.TriggerTimeoutMilliseconds.ToString();
            CameraName = s.CameraName;
            GmesHost = s.GmesHost;
            GmesPort = s.GmesPort.ToString();
            UseGmes = s.UseGmes;
        }

        private void Save()
        {
            int plcPort;
            int robotPort;
            int cameraPort;
            int timeout;
            int gmesPort;
            if (!TryParse(PlcPort, "PLC port", 1, 65535, out plcPort)
                || !TryParse(RobotPort, "Robot port", 1, 65535, out robotPort)
                || !TryParse(CameraPort, "Camera port", 1, 65535, out cameraPort)
                || !TryParse(TriggerTimeout, "Trigger timeout", 1, 600000, out timeout)
                || !TryParse(GmesPort, "GMES port", 1, 65535, out gmesPort))
            {
                return;
            }

            var settings = new StationSettings
            {
                MachineName = Trim(MachineName),
                ModelName = Trim(ModelName),
                LineNumber = Trim(LineNumber),
                ImagePath = Trim(ImagePath),
                LogPath = Trim(LogPath),
                PlcIpAddress = Trim(PlcIp),
                PlcPort = plcPort,
                RobotIpAddress = Trim(RobotIp),
                RobotPort = robotPort,
                CameraIpAddress = Trim(CameraIp),
                CameraPort = cameraPort,
                NetworkInterfaceIp = Trim(NetworkInterfaceIp),
                TriggerTimeoutMilliseconds = timeout,
                CameraName = Trim(CameraName),
                GmesHost = Trim(GmesHost),
                GmesPort = gmesPort,
                UseGmes = UseGmes
            };

            OperationResult result = _settingsService.Save(settings);
            Message = result.Message;
            UpdateSystemStatus(keepMessage: true);
        }

        private bool TryParse(string text, string field, int minimum, int maximum, out int value)
        {
            if (int.TryParse(text, out value) && value >= minimum && value <= maximum)
            {
                return true;
            }

            Message = field + " must be between " + minimum + " and " + maximum + ".";
            return false;
        }

        private void UpdateSystemStatus()
        {
            UpdateSystemStatus(false);
        }

        private void UpdateSystemStatus(bool keepMessage)
        {
            MachineStatus status = _machineService.GetStatus();
            IsOnline = status.PlcStatus == ConnectionStatus.Connected;
            if (!keepMessage)
            {
                Message = status.CurrentMessage ?? "System status updated";
            }
        }

        private static string Trim(string value)
        {
            return (value ?? string.Empty).Trim();
        }
    }
}
