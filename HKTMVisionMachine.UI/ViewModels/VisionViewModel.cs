using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using HKTMVisionMachine.Application.Interfaces;
using HKTMVisionMachine.Domain.Models;
using HKTMVisionMachine.Domain.Enums;
using HKTMVisionMachine.Domain.Inspection;
using HKTMVisionMachine.UI.Helpers;
using HKTMVisionMachine.UI.Mvvm;

namespace HKTMVisionMachine.UI.ViewModels
{
    /// <summary>Trang Vision: ket noi camera, chay thu, doi program Keyence, xem anh va ket qua tung tool.</summary>
    public sealed class VisionViewModel : ObservableObject
    {
        private const int MaxCaptures = 12;

        private readonly IVisionService _visionService;

        private ConnectionStatus _status;
        private string _message = "Vision ready";
        private bool? _lastResultOk;
        private BitmapSource _cameraImage;
        private string _programNumber = "0";
        private CaptureItem _selectedCapture;

        public VisionViewModel(IVisionService visionService, ISettingsService settingsService)
        {
            _visionService = visionService;

            StationSettings settings = settingsService.Load();
            ModelName = settings.ModelName;
            CameraName = string.IsNullOrWhiteSpace(settings.CameraName) ? "Keyence IV" : settings.CameraName;
            CameraAddress = settings.CameraIpAddress + " : " + settings.CameraPort;
            TimeoutText = settings.TriggerTimeoutMilliseconds + " ms";

            ToolRows = new ObservableCollection<ResultRowItem>();
            Captures = new ObservableCollection<CaptureItem>();

            // canExecute doc trang thai that cua camera (khong dung ban sao Status cua trang):
            // camera co the bi ngat o noi khac (timeout trigger, vong Auto), khi do nut Connect phai mo lai.
            ConnectCommand = new AsyncRelayCommand(ConnectAsync, () => !IsCameraConnected(), OnError);
            DisconnectCommand = new RelayCommand(Disconnect, () => _visionService.GetStatus() != ConnectionStatus.Disconnected);
            TriggerTestCommand = new AsyncRelayCommand(TriggerTestAsync, null, OnError);
            GrabCommand = new AsyncRelayCommand(GrabAsync, IsCameraConnected, OnError);
            // doi program tu ket noi camera neu can, nen khong khoa nut khi chua ket noi
            ChangeProgramCommand = new AsyncRelayCommand(ChangeProgramAsync, null, OnError);
            ResetCommand = new RelayCommand(Reset);
            ClearCapturesCommand = new RelayCommand(() => Captures.Clear());

            RefreshStatus();
        }

        public ICommand ConnectCommand { get; }
        public ICommand DisconnectCommand { get; }
        public ICommand TriggerTestCommand { get; }
        public ICommand GrabCommand { get; }
        public ICommand ChangeProgramCommand { get; }
        public ICommand ResetCommand { get; }
        public ICommand ClearCapturesCommand { get; }

        public string ModelName { get; }
        public string CameraName { get; }
        public string CameraAddress { get; }
        public string TimeoutText { get; }

        public ObservableCollection<ResultRowItem> ToolRows { get; }
        public ObservableCollection<CaptureItem> Captures { get; }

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
            set { SetProperty(ref _message, value); }
        }

        public bool? LastResultOk
        {
            get { return _lastResultOk; }
            private set
            {
                if (SetProperty(ref _lastResultOk, value))
                {
                    OnPropertyChanged(nameof(ResultText));
                }
            }
        }

        public string ResultText
        {
            get { return LastResultOk.HasValue ? (LastResultOk.Value ? "OK" : "NG") : "-"; }
        }

        public BitmapSource CameraImage
        {
            get { return _cameraImage; }
            private set { SetProperty(ref _cameraImage, value); }
        }

        /// <summary>So program cua cam bien Keyence (lenh PW).</summary>
        public string ProgramNumber
        {
            get { return _programNumber; }
            set { SetProperty(ref _programNumber, value); }
        }

        public CaptureItem SelectedCapture
        {
            get { return _selectedCapture; }
            set
            {
                if (SetProperty(ref _selectedCapture, value) && value != null)
                {
                    CameraImage = value.Image;
                }
            }
        }

        private bool IsCameraConnected()
        {
            return _visionService.GetStatus() == ConnectionStatus.Connected;
        }

        private async Task ConnectAsync()
        {
            Message = "Connecting " + CameraName + "...";
            bool connected = await _visionService.ConnectAsync();
            RefreshStatus();
            Message = connected ? "Camera connected" : "Camera connection failed";
        }

        private void Disconnect()
        {
            _visionService.Disconnect();
            RefreshStatus();
            Message = "Camera disconnected";
        }

        /// <summary>Chay mot chu ky kiem tra ma khong bat vong Auto cua PLC (tu ket noi neu can).</summary>
        private async Task TriggerTestAsync()
        {
            Message = "Sending trigger to " + CameraName + "...";
            InspectionOutcome outcome = await _visionService.RunManualInspectionAsync();
            RefreshStatus();

            LastResultOk = outcome.IsSuccess ? (bool?)outcome.IsOk : false;
            FillToolRows(outcome);
            AddCapture(ImageConversion.ToBitmapSource(outcome.Image), outcome.IsSuccess ? ResultText : "ERR");
            Message = outcome.Message ?? (outcome.IsSuccess ? "Inspection finished" : "Inspection failed");
        }

        private async Task GrabAsync()
        {
            Message = "Grabbing image...";
            ImageFrame frame = await _visionService.GrabImageAsync();
            BitmapSource image = ImageConversion.ToBitmapSource(frame);
            if (image == null)
            {
                Message = "Camera returned no image";
                return;
            }

            AddCapture(image, "GRAB");
            Message = "Image grabbed";
        }

        private async Task ChangeProgramAsync()
        {
            string program = (ProgramNumber ?? string.Empty).Trim();
            if (program.Length == 0)
            {
                Message = "Enter a program number";
                return;
            }

            int number;
            if (!int.TryParse(program, out number) || number < 0)
            {
                Message = "Program number must be a number (0, 1, 2...)";
                return;
            }

            Message = "Changing program to " + number + "...";
            bool changed = await _visionService.ChangeModelAsync(number.ToString(CultureInfo.InvariantCulture));
            RefreshStatus();
            Message = changed ? "Program changed to " + number : "Program change failed (see log)";
        }

        private void Reset()
        {
            LastResultOk = null;
            ToolRows.Clear();
            SelectedCapture = null;
            CameraImage = null;
            RefreshStatus();
            Message = "Vision ready";
        }

        private void FillToolRows(InspectionOutcome outcome)
        {
            ToolRows.Clear();
            if (!outcome.IsSuccess || outcome.Result == null)
            {
                ToolRows.Add(new ResultRowItem("Error", "-", "NG", outcome.Message));
                return;
            }

            foreach (ToolResult tool in outcome.Result.Tools)
            {
                ToolRows.Add(new ResultRowItem(
                    "Tool",
                    "Tool " + tool.ToolNumber.ToString("00"),
                    tool.IsOk ? "OK" : "NG",
                    tool.Value.ToString("0.###", CultureInfo.InvariantCulture)));
            }
        }

        private void AddCapture(BitmapSource image, string label)
        {
            if (image == null)
            {
                return;
            }

            var item = new CaptureItem(image, DateTime.Now.ToString("HH:mm:ss"), label);
            Captures.Insert(0, item);
            while (Captures.Count > MaxCaptures)
            {
                Captures.RemoveAt(Captures.Count - 1);
            }

            SelectedCapture = item;
        }

        private void RefreshStatus()
        {
            Status = _visionService.GetStatus();
        }

        private void OnError(Exception ex)
        {
            RefreshStatus();
            Message = "Error: " + ex.Message;
        }
    }

    /// <summary>Mot anh trong dai anh gan day o cuoi trang Vision.</summary>
    public sealed class CaptureItem
    {
        public CaptureItem(BitmapSource image, string time, string label)
        {
            Image = image;
            Time = time;
            Label = label;
        }

        public BitmapSource Image { get; }
        public string Time { get; }
        public string Label { get; }

        public string Size
        {
            get { return Image.PixelWidth + "x" + Image.PixelHeight; }
        }
    }
}
