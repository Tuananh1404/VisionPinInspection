using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;
using HKTMVisionMachine.Application.Interfaces;
using HKTMVisionMachine.Domain.Models;
using HKTMVisionMachine.Application.Options;
using HKTMVisionMachine.Domain.Enums;
using HKTMVisionMachine.UI.Mvvm;

namespace HKTMVisionMachine.UI.ViewModels
{
    /// <summary>Trang PLC: ket noi, thu doc/ghi bit, xem trang thai cac tin hieu handshake.</summary>
    public sealed class PlcViewModel : ObservableObject
    {
        private readonly IMachineService _machineService;
        private readonly IPlcDiagnosticsService _diagnostics;

        private ConnectionStatus _status;
        private string _message;
        private string _bitAddress = "M1000";
        private bool? _bitValue;
        private PlcSignalItem _selectedSignal;

        public PlcViewModel(
            IMachineService machineService,
            IPlcDiagnosticsService diagnostics,
            ISettingsService settings,
            PlcSignalMap signals)
        {
            _machineService = machineService;
            _diagnostics = diagnostics;

            StationSettings current = settings.Load();
            PlcIp = current.PlcIpAddress;
            PlcPort = current.PlcPort.ToString();

            Signals = new ObservableCollection<PlcSignalItem>
            {
                new PlcSignalItem("PLC alive", signals.PlcAlive, "PLC → PC", "PLC heartbeat"),
                new PlcSignalItem("Trigger capture", signals.TriggerCapture, "PLC → PC", "Request one inspection"),
                new PlcSignalItem("PLC confirm", signals.PlcConfirm, "PLC → PC", "PLC confirmed the result"),
                new PlcSignalItem("Load model", signals.LoadModel, "PLC → PC", "Request model change"),
                new PlcSignalItem("BCR send", signals.BcrSend, "PLC → PC", "Barcode is ready"),
                new PlcSignalItem("Log save request", signals.LogFileSaveRequest, "PLC → PC", "Request log file save"),
                new PlcSignalItem("Model number", signals.ModelNumber, "PLC → PC", "Model number (word)"),
                new PlcSignalItem("BCR code", signals.BcrCode, "PLC → PC", "Barcode data (word)"),
                new PlcSignalItem("Vision alive", signals.VisionAlive, "PC → PLC", "PC heartbeat"),
                new PlcSignalItem("Vision ready", signals.VisionReady, "PC → PLC", "Vision ready for trigger"),
                new PlcSignalItem("Trigger ack", signals.VisionTriggerAck, "PC → PLC", "Trigger received"),
                new PlcSignalItem("Trigger complete", signals.TriggerComplete, "PC → PLC", "Result written"),
                new PlcSignalItem("Load model complete", signals.LoadModelComplete, "PC → PLC", "Model change done"),
                new PlcSignalItem("BCR receive confirm", signals.BcrReceiveConfirm, "PC → PLC", "Barcode received"),
                new PlcSignalItem("Log save complete", signals.LogFileSaveComplete, "PC → PLC", "Log file saved"),
                new PlcSignalItem("Result", signals.Result, "PC → PLC", "1 = OK, 2 = NG (word)"),
                new PlcSignalItem("Current model", signals.CurrentModel, "PC → PLC", "Model running after change (word)")
            };

            // doc trang thai that cua PLC thay vi ban sao Status cua trang (PLC co the doi trang thai o trang khac)
            ConnectCommand = new AsyncRelayCommand(ConnectAsync, () => !IsConnected(), OnError);
            DisconnectCommand = new RelayCommand(Disconnect, () => _machineService.GetStatus().PlcStatus != ConnectionStatus.Disconnected);
            ReadCommand = new AsyncRelayCommand(ReadAsync, IsConnected, OnError);
            WriteOnCommand = new AsyncRelayCommand(() => WriteAsync(true), IsConnected, OnError);
            WriteOffCommand = new AsyncRelayCommand(() => WriteAsync(false), IsConnected, OnError);
            ReadAllCommand = new AsyncRelayCommand(ReadAllAsync, IsConnected, OnError);

            RefreshStatus();
        }

        public string PlcIp { get; }
        public string PlcPort { get; }
        public ObservableCollection<PlcSignalItem> Signals { get; }

        public ICommand ConnectCommand { get; }
        public ICommand DisconnectCommand { get; }
        public ICommand ReadCommand { get; }
        public ICommand WriteOnCommand { get; }
        public ICommand WriteOffCommand { get; }
        public ICommand ReadAllCommand { get; }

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

        public string BitAddress
        {
            get { return _bitAddress; }
            set { SetProperty(ref _bitAddress, value); }
        }

        /// <summary>null = chua doc.</summary>
        public bool? BitValue
        {
            get { return _bitValue; }
            private set
            {
                if (SetProperty(ref _bitValue, value))
                {
                    OnPropertyChanged(nameof(BitValueText));
                }
            }
        }

        public string BitValueText
        {
            get { return BitValue.HasValue ? (BitValue.Value ? "ON" : "OFF") : "-"; }
        }

        /// <summary>Chon mot tin hieu trong bang thi dien dia chi vao o Bit test.</summary>
        public PlcSignalItem SelectedSignal
        {
            get { return _selectedSignal; }
            set
            {
                if (SetProperty(ref _selectedSignal, value) && value != null && value.IsBit)
                {
                    BitAddress = value.Address;
                }
            }
        }

        private bool IsConnected()
        {
            return _machineService.GetStatus().PlcStatus == ConnectionStatus.Connected;
        }

        private async Task ConnectAsync()
        {
            Message = "Connecting PLC...";
            OperationResult result = await _machineService.ConnectPlcAsync();
            RefreshStatus();
            Message = result.Message;
        }

        private void Disconnect()
        {
            _machineService.DisconnectPlc();
            RefreshStatus();
        }

        private async Task ReadAsync()
        {
            BitValue = await _diagnostics.ReadBitAsync(BitAddress);
            Message = BitAddress + " = " + BitValueText;
        }

        private async Task WriteAsync(bool value)
        {
            BitValue = await _diagnostics.WriteBitAsync(BitAddress, value);
            Message = BitAddress + " written, read back " + BitValueText;
        }

        private async Task ReadAllAsync()
        {
            Message = "Reading handshake bits...";
            foreach (PlcSignalItem signal in Signals)
            {
                if (signal.IsBit)
                {
                    signal.Value = await _diagnostics.ReadBitAsync(signal.Address);
                }
            }

            Message = "Handshake bits read at " + DateTime.Now.ToString("HH:mm:ss");
        }

        private void RefreshStatus()
        {
            MachineStatus status = _machineService.GetStatus();
            Status = status.PlcStatus;
            Message = status.CurrentMessage;
        }

        private void OnError(Exception ex)
        {
            Status = _machineService.GetStatus().PlcStatus;
            Message = "Error: " + ex.Message;
        }
    }

    /// <summary>Mot tin hieu handshake PLC trong bang tren trang PLC.</summary>
    public sealed class PlcSignalItem : ObservableObject
    {
        private bool? _value;

        public PlcSignalItem(string name, string address, string direction, string description)
        {
            Name = name;
            Address = address ?? string.Empty;
            Direction = direction;
            Description = description;
        }

        public string Name { get; }
        public string Address { get; }
        public string Direction { get; }
        public string Description { get; }

        /// <summary>Thanh ghi word (D, W, R) khong doc bang ReadBit.</summary>
        public bool IsBit
        {
            get
            {
                string upper = Address.Trim().ToUpperInvariant();
                if (upper.Contains("."))
                {
                    return true; // bit trong word, vd. D2401.0
                }

                return upper.Length > 0 && !upper.StartsWith("D") && !upper.StartsWith("W") && !upper.StartsWith("R");
            }
        }

        public bool? Value
        {
            get { return _value; }
            set
            {
                if (SetProperty(ref _value, value))
                {
                    OnPropertyChanged(nameof(ValueText));
                }
            }
        }

        public string ValueText
        {
            get
            {
                if (!IsBit)
                {
                    return "word";
                }

                return Value.HasValue ? (Value.Value ? "ON" : "OFF") : "-";
            }
        }
    }
}
