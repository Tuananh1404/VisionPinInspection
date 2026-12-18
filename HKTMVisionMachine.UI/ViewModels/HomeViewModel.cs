using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using HKTMVisionMachine.Application.Abstractions;
using HKTMVisionMachine.Application.Interfaces;
using HKTMVisionMachine.Domain.Models;
using HKTMVisionMachine.Domain.Inspection;
using HKTMVisionMachine.UI.Helpers;
using HKTMVisionMachine.UI.Mvvm;
using HKTMVisionMachine.UI.Dialogs;
using HKTMVisionMachine.UI.State;

namespace HKTMVisionMachine.UI.ViewModels
{
    /// <summary>Man hinh van hanh chinh: nut dieu khien, thong ke san xuat, anh kiem tra, bang ket qua va log.</summary>
    public sealed class HomeViewModel : ObservableObject
    {
        private const int MaxLogLines = 2000;
        private const string LogSource = "UI";

        private readonly IMachineService _machineService;
        private readonly IVisionService _visionService;
        private readonly IAppLogger _logger;
        private readonly IDialogService _dialogs;
        private readonly IGmesService _gmesService;
        private readonly string _logPath;
        private string _barcode = string.Empty;

        private bool _isAutoRunning;
        private string _message = "Ready";
        private bool? _lastResultOk;
        private BitmapSource _inspectionImage;
        private string _lastInspectionTime = "-";
        private int _totalCount;
        private int _okCount;
        private int _ngCount;
        private bool _isGmesOn;
        private bool _autoScroll = true;
        private string _logFilter = "ALL";

        public HomeViewModel(
            IMachineService machineService,
            IVisionService visionService,
            ISettingsService settingsService,
            IAppLogger logger,
            IDialogService dialogs,
            IGmesService gmesService,
            CurrentModelState currentModel)
        {
            CurrentModel = currentModel;
            _machineService = machineService;
            _visionService = visionService;
            _logger = logger;
            _dialogs = dialogs;
            _gmesService = gmesService;
            _isGmesOn = gmesService.IsEnabled;

            StationSettings settings = settingsService.Load();
            ModelName = settings.ModelName;
            CameraName = string.IsNullOrWhiteSpace(settings.CameraName) ? "Camera" : settings.CameraName;
            _logPath = settings.LogPath;

            ResultRows = new ObservableCollection<ResultRowItem>();
            LogLines = new ObservableCollection<LogLineItem>();
            LogView = CollectionViewSource.GetDefaultView(LogLines);
            LogView.Filter = FilterLog;

            // Doc trang thai Auto truc tiep tu service: Auto co the bi dung o noi khac
            // (vd. Disconnect tren trang PLC), luc do nut START / Single inspection phai mo lai.
            StartAutoCommand = new AsyncRelayCommand(StartAutoAsync, () => !IsAutoActive(), OnError);
            StopAutoCommand = new RelayCommand(StopAuto, IsAutoActive);
            ResetCommand = new RelayCommand(ResetResult);
            InitCommand = new AsyncRelayCommand(InitAsync, () => !IsAutoActive(), OnError);
            ManualTriggerCommand = new AsyncRelayCommand(ManualTriggerAsync, () => !IsAutoActive(), OnError);
            ResetCountsCommand = new RelayCommand(ResetCounts);
            // Nut GMES ON/OFF = UseGmes (luu vao appsettings.json, bat thi ket noi, tat thi ngat)
            ToggleGmesCommand = new AsyncRelayCommand(ToggleGmesAsync, null, OnError);
            ClearLogCommand = new RelayCommand(() => LogLines.Clear());
            OpenLogFolderCommand = new RelayCommand(OpenLogFolder);
            SetLogFilterCommand = new RelayCommand<string>(filter => LogFilter = filter ?? "ALL");

            _visionService.InspectionCompleted += outcome => OnUiThread(() => ShowInspection(outcome));
            _machineService.StatusChanged += status => OnUiThread(() =>
            {
                IsAutoRunning = status.IsAutoRunning;
                CommandManager.InvalidateRequerySuggested();
            });
            _gmesService.StateChanged += () => OnUiThread(() => IsGmesOn = _gmesService.IsEnabled);
            _logger.EntryWritten += entry => OnUiThread(() => AppendLog(entry));
            AppendLog(new LogEntry(DateTime.Now, LogLevel.Info, "SYSTEM", "Ready"));
        }

        public ICommand StartAutoCommand { get; }
        public ICommand StopAutoCommand { get; }
        public ICommand ResetCommand { get; }
        public ICommand InitCommand { get; }
        public ICommand ManualTriggerCommand { get; }
        public ICommand ResetCountsCommand { get; }
        public ICommand ToggleGmesCommand { get; }
        public ICommand ClearLogCommand { get; }
        public ICommand OpenLogFolderCommand { get; }
        public ICommand SetLogFilterCommand { get; }

        public string ModelName { get; }

        /// <summary>Model dang chay, cap nhat realtime khi doi model.</summary>
        public CurrentModelState CurrentModel { get; }

        /// <summary>Barcode san pham. Hien dang nhap tay/may quet; sau nay nhan tu PLC (BcrCode).</summary>
        public string Barcode
        {
            get { return _barcode; }
            set { SetProperty(ref _barcode, value); }
        }

        public string CameraName { get; }

        public string StationTitle
        {
            get { return "Station 1  (" + CameraName + ")"; }
        }

        public ObservableCollection<ResultRowItem> ResultRows { get; }
        public ObservableCollection<LogLineItem> LogLines { get; }
        public ICollectionView LogView { get; }

        public bool IsAutoRunning
        {
            get { return _isAutoRunning; }
            private set { SetProperty(ref _isAutoRunning, value); }
        }

        public string Message
        {
            get { return _message; }
            private set { SetProperty(ref _message, value); }
        }

        /// <summary>null = chua co ket qua.</summary>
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
            get { return LastResultOk.HasValue ? (LastResultOk.Value ? "OK" : "NG") : "READY"; }
        }

        public BitmapSource InspectionImage
        {
            get { return _inspectionImage; }
            private set { SetProperty(ref _inspectionImage, value); }
        }

        public string LastInspectionTime
        {
            get { return _lastInspectionTime; }
            private set { SetProperty(ref _lastInspectionTime, value); }
        }

        public int TotalCount
        {
            get { return _totalCount; }
            private set { SetProperty(ref _totalCount, value); }
        }

        public int OkCount
        {
            get { return _okCount; }
            private set { SetProperty(ref _okCount, value); }
        }

        public int NgCount
        {
            get { return _ngCount; }
            private set { SetProperty(ref _ngCount, value); }
        }

        public string YieldText
        {
            get
            {
                return TotalCount == 0
                    ? "0.0%"
                    : (OkCount * 100.0 / TotalCount).ToString("0.0", CultureInfo.InvariantCulture) + "%";
            }
        }

        public bool IsGmesOn
        {
            get { return _isGmesOn; }
            private set
            {
                if (SetProperty(ref _isGmesOn, value))
                {
                    OnPropertyChanged(nameof(GmesText));
                }
            }
        }

        public string GmesText
        {
            get { return IsGmesOn ? "GMES  ON" : "GMES  OFF"; }
        }

        public bool AutoScroll
        {
            get { return _autoScroll; }
            set { SetProperty(ref _autoScroll, value); }
        }

        public string LogFilter
        {
            get { return _logFilter; }
            set
            {
                if (SetProperty(ref _logFilter, value))
                {
                    LogView.Refresh();
                }
            }
        }

        private bool IsAutoActive()
        {
            return _machineService.GetStatus().IsAutoRunning;
        }

        private async System.Threading.Tasks.Task StartAutoAsync()
        {
            var progress = new Progress<string>(message => Message = message);
            OperationResult result = await _machineService.StartAutoAsync(progress);
            IsAutoRunning = _machineService.GetStatus().IsAutoRunning;
            Message = result.Message;
        }

        private void StopAuto()
        {
            OperationResult result = _machineService.StopAuto();
            IsAutoRunning = _machineService.GetStatus().IsAutoRunning;
            Message = result.Message;
        }

        /// <summary>Ket noi PLC va camera nhung chua chay Auto.</summary>
        private async System.Threading.Tasks.Task InitAsync()
        {
            Message = "Connecting PLC...";
            OperationResult plc = await _machineService.ConnectPlcAsync();

            Message = "Connecting camera...";
            bool camera = await _visionService.ConnectAsync();

            string text = (plc.Succeeded ? "PLC OK" : "PLC FAIL") + " / " + (camera ? "Camera OK" : "Camera FAIL");
            if (_gmesService.IsEnabled && _gmesService.Status != HKTMVisionMachine.Domain.Enums.ConnectionStatus.Connected)
            {
                Message = "Connecting GMES...";
                bool gmes = await _gmesService.ConnectAsync();
                text += " / " + (gmes ? "GMES OK" : "GMES FAIL");
            }

            Message = text;
        }

        private async System.Threading.Tasks.Task ToggleGmesAsync()
        {
            OperationResult result = await _gmesService.SetEnabledAsync(!_gmesService.IsEnabled);
            Message = result.Message;
        }

        /// <summary>Xoa ket qua dang hien thi (anh, bang ket qua), khong dung den bo dem.</summary>
        private void ResetResult()
        {
            LastResultOk = null;
            InspectionImage = null;
            LastInspectionTime = "-";
            ResultRows.Clear();
            Message = "Ready";
        }

        private void ResetCounts()
        {
            TotalCount = 0;
            OkCount = 0;
            NgCount = 0;
            OnPropertyChanged(nameof(YieldText));
            _logger.Info(LogSource, "Production counts reset");
        }

        private async System.Threading.Tasks.Task ManualTriggerAsync()
        {
            Message = "Manual inspection...";
            InspectionOutcome outcome = await _visionService.RunManualInspectionAsync();
            // ShowInspection da cap nhat Message qua su kien InspectionCompleted; dat lai cho chac khi loi
            if (!outcome.IsSuccess)
            {
                Message = outcome.Message;
            }
        }

        private void ShowInspection(InspectionOutcome outcome)
        {
            TotalCount++;
            if (outcome.IsOk)
            {
                OkCount++;
            }
            else
            {
                NgCount++;
            }

            OnPropertyChanged(nameof(YieldText));

            BitmapSource image = ImageConversion.ToBitmapSource(outcome.Image);
            if (image != null)
            {
                InspectionImage = image;
            }

            LastResultOk = outcome.IsOk;
            LastInspectionTime = outcome.CompletedAt.ToString("HH:mm:ss.fff");
            Message = outcome.Message;
            FillResultRows(outcome);
        }

        private void FillResultRows(InspectionOutcome outcome)
        {
            ResultRows.Clear();
            string source = outcome.Source == InspectionSource.Auto ? "AUTO" : "MANUAL";

            if (!outcome.IsSuccess || outcome.Result == null)
            {
                ResultRows.Add(new ResultRowItem("Error", source, "NG", outcome.Message));
                return;
            }

            ResultRows.Add(new ResultRowItem("Result", source, outcome.IsOk ? "OK" : "NG", outcome.Message));
            foreach (ToolResult tool in outcome.Result.Tools)
            {
                ResultRows.Add(new ResultRowItem(
                    "Tool",
                    "Tool " + tool.ToolNumber.ToString("00"),
                    tool.IsOk ? "OK" : "NG",
                    "Value = " + tool.Value.ToString("0.###", CultureInfo.InvariantCulture)));
            }
        }

        private void AppendLog(LogEntry entry)
        {
            LogLines.Add(new LogLineItem(entry));
            while (LogLines.Count > MaxLogLines)
            {
                LogLines.RemoveAt(0);
            }
        }

        private bool FilterLog(object item)
        {
            var line = item as LogLineItem;
            if (line == null || LogFilter == "ALL")
            {
                return true;
            }

            return line.LevelText == LogFilter;
        }

        private void OpenLogFolder()
        {
            if (!_dialogs.OpenFolder(_logPath))
            {
                Message = "Log folder not found: " + _logPath;
            }
        }

        private void OnError(Exception ex)
        {
            Message = "Error: " + ex.Message;
            AppendLog(new LogEntry(DateTime.Now, LogLevel.Error, "ERROR", ex.Message));
        }
    }

    /// <summary>Mot dong trong bang ket qua kiem tra (Kind / Name / Judge / Detail).</summary>
    public sealed class ResultRowItem
    {
        public ResultRowItem(string kind, string name, string judge, string detail)
        {
            Kind = kind;
            Name = name;
            Judge = judge;
            Detail = detail;
        }

        public string Kind { get; }
        public string Name { get; }
        public string Judge { get; }
        public string Detail { get; }
    }

    /// <summary>Mot dong log hien tren man hinh chinh.</summary>
    public sealed class LogLineItem
    {
        public LogLineItem(LogEntry entry)
        {
            Level = entry.Level;
            Text = entry.Time.ToString("HH:mm:ss.fff") + "  [" + entry.Source + "] " + entry.Message;
        }

        public LogLevel Level { get; }
        public string Text { get; }

        public string LevelText
        {
            get
            {
                switch (Level)
                {
                    case LogLevel.Warning:
                        return "WARN";
                    case LogLevel.Error:
                        return "ERROR";
                    default:
                        return "INFO";
                }
            }
        }
    }
}
