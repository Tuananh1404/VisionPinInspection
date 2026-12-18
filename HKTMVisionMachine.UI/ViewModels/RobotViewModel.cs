using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;
using HKTMVisionMachine.Application.Interfaces;
using HKTMVisionMachine.Domain.Models;
using HKTMVisionMachine.Domain.Enums;
using HKTMVisionMachine.UI.Mvvm;
using HKTMVisionMachine.UI.Dialogs;

namespace HKTMVisionMachine.UI.ViewModels
{
    /// <summary>Trang robot. Diem day va ket qua van la du lieu mau, chua co giao thuc robot.</summary>
    public sealed class RobotViewModel : ObservableObject
    {
        private readonly IRobotService _robotService;
        private readonly IDialogService _dialogs;

        private ConnectionStatus _status;
        private string _message;
        private string _programNo = "1";
        private string _resultText = "-";
        private TeachingPointItem _selectedPoint;

        public RobotViewModel(IRobotService robotService, ISettingsService settings, IDialogService dialogs)
        {
            _robotService = robotService;
            _dialogs = dialogs;
            StationSettings current = settings.Load();
            ControllerIp = current.RobotIpAddress + " : " + current.RobotPort;

            TeachingPoints = new ObservableCollection<TeachingPointItem>
            {
                new TeachingPointItem { No = 1, Name = "PICK_01", X = "180.5", Y = "-50.2", Z = "25.0", Rx = "0.0", Ry = "90.0", Rz = "0.0", Type = "Pick" },
                new TeachingPointItem { No = 2, Name = "PLACE_01", X = "420.0", Y = "75.0", Z = "30.0", Rx = "0.0", Ry = "-90.0", Rz = "0.0", Type = "Place" },
                new TeachingPointItem { No = 3, Name = "HOME", X = "0.0", Y = "0.0", Z = "230.0", Rx = "0.0", Ry = "0.0", Rz = "0.0", Type = "Home" },
                new TeachingPointItem { No = 4, Name = "CHECK_01", X = "250.8", Y = "-10.7", Z = "18.0", Rx = "0.0", Ry = "45.0", Rz = "180.0", Type = "Check" }
            };

            ConnectCommand = new AsyncRelayCommand(ConnectAsync, null, ex => UpdateStatus(ex.Message));
            DisconnectCommand = new RelayCommand(Disconnect);
            SaveCommand = new RelayCommand(() => _dialogs.ShowInfo("Robot", "Robot config placeholder saved."));
            ResetCommand = new RelayCommand(Reset);
            AddPointCommand = new RelayCommand(AddPoint);
            TeachCommand = new RelayCommand(Teach);
            DeleteCommand = new RelayCommand(DeletePoint);

            UpdateStatus("Robot ready");
        }

        public ObservableCollection<TeachingPointItem> TeachingPoints { get; }

        public ICommand ConnectCommand { get; }
        public ICommand DisconnectCommand { get; }
        public ICommand SaveCommand { get; }
        public ICommand ResetCommand { get; }
        public ICommand AddPointCommand { get; }
        public ICommand TeachCommand { get; }
        public ICommand DeleteCommand { get; }

        public ConnectionStatus Status
        {
            get { return _status; }
            private set
            {
                if (SetProperty(ref _status, value))
                {
                    OnPropertyChanged(nameof(StatusText));
                }
            }
        }

        public string StatusText
        {
            get { return Status.ToString(); }
        }

        public string Message
        {
            get { return _message; }
            private set { SetProperty(ref _message, value); }
        }

        /// <summary>IP : port cua robot, chi de xem. Sua o trang Settings.</summary>
        public string ControllerIp { get; }

        public string ProgramNo
        {
            get { return _programNo; }
            set { SetProperty(ref _programNo, value); }
        }

        public string ResultText
        {
            get { return _resultText; }
            private set { SetProperty(ref _resultText, value); }
        }

        public TeachingPointItem SelectedPoint
        {
            get { return _selectedPoint; }
            set { SetProperty(ref _selectedPoint, value); }
        }

        private async Task ConnectAsync()
        {
            bool connected = await _robotService.ConnectAsync();
            UpdateStatus(connected ? "Robot connected" : "Robot connection failed");
        }

        private void Disconnect()
        {
            _robotService.Disconnect();
            UpdateStatus("Robot disconnected");
        }

        private void Reset()
        {
            ResultText = "-";
            UpdateStatus("Robot ready");
        }

        private void AddPoint()
        {
            int nextNo = TeachingPoints.Count + 1;
            TeachingPoints.Add(new TeachingPointItem
            {
                No = nextNo,
                Name = "NEW_POINT_0" + nextNo,
                X = "0.0",
                Y = "0.0",
                Z = "0.0",
                Rx = "0.0",
                Ry = "0.0",
                Rz = "0.0",
                Type = "Teach"
            });
            UpdateStatus("New teaching point added");
        }

        private void Teach()
        {
            if (SelectedPoint == null)
            {
                _dialogs.ShowInfo("Teaching Point", "Please select a point to teach.");
                return;
            }

            _dialogs.ShowInfo("Teaching Point", "Teaching action started for " + SelectedPoint.Name + ".");
            UpdateStatus("Point " + SelectedPoint.Name + " is being taught");
        }

        private void DeletePoint()
        {
            if (SelectedPoint == null)
            {
                _dialogs.ShowInfo("Teaching Point", "Please select a point to delete.");
                return;
            }

            TeachingPoints.Remove(SelectedPoint);
            UpdateStatus("Teaching point deleted");
        }

        private void UpdateStatus(string message)
        {
            Status = _robotService.GetStatus();
            Message = message;
        }
    }

    public sealed class TeachingPointItem
    {
        public int No { get; set; }
        public string Name { get; set; }
        public string X { get; set; }
        public string Y { get; set; }
        public string Z { get; set; }
        public string Rx { get; set; }
        public string Ry { get; set; }
        public string Rz { get; set; }
        public string Type { get; set; }
    }
}
