using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;
using HKTMVisionMachine.Application.Interfaces;
using HKTMVisionMachine.Domain.Models;
using HKTMVisionMachine.Domain.Enums;
using HKTMVisionMachine.UI.Mvvm;

namespace HKTMVisionMachine.UI.ViewModels
{
    /// <summary>
    /// Trang GMES (thay trang Result): ket noi MES, bat/tat UseGmes, nhat ky ban tin gui/nhan va o gui thu.
    /// Singleton de nhat ky khong mat khi chuyen trang.
    /// </summary>
    public sealed class GmesViewModel : ObservableObject
    {
        private const int MaxMessages = 1000;

        private readonly IGmesService _gmes;
        private ConnectionStatus _status;
        private bool _isEnabled;
        private string _sendText = string.Empty;
        private string _message = "GMES ready";
        private int _sentCount;
        private int _receivedCount;
        private GmesCodeItem _selectedCode;

        public GmesViewModel(IGmesService gmes)
        {
            _gmes = gmes;
            Messages = new ObservableCollection<GmesMessageItem>();
            Codes = new[]
            {
                new GmesCodeItem("EAYT", "Are You There", "Link test (heartbeat)"),
                new GmesCodeItem("EDTS", "Date Time Sync", "Sync PC clock with MES"),
                new GmesCodeItem("EIDS", "Inspection Data Send", "Send inspection result"),
                new GmesCodeItem("EPDS", "Product Data Send", "Send product / serial data"),
                new GmesCodeItem("EERS", "Event Report Send", "Report machine event"),
                new GmesCodeItem("EASR", "Alarm Set Report", "Raise alarm"),
                new GmesCodeItem("EARR", "Alarm Reset Report", "Clear alarm")
            };

            ConnectCommand = new AsyncRelayCommand(ConnectAsync, () => IsEnabled && Status != ConnectionStatus.Connected, OnError);
            DisconnectCommand = new RelayCommand(() => _gmes.Disconnect(), () => Status != ConnectionStatus.Disconnected);
            ToggleEnabledCommand = new AsyncRelayCommand(ToggleEnabledAsync, null, OnError);
            SendCommand = new AsyncRelayCommand(SendAsync, () => IsEnabled && Status == ConnectionStatus.Connected, OnError);
            ClearCommand = new RelayCommand(ClearMessages);

            _gmes.MessageLogged += m => OnUiThread(() => Append(m));
            _gmes.StateChanged += () => OnUiThread(RefreshState);
            RefreshState();
        }

        public ObservableCollection<GmesMessageItem> Messages { get; }
        public GmesCodeItem[] Codes { get; }

        public ICommand ConnectCommand { get; }
        public ICommand DisconnectCommand { get; }
        public ICommand ToggleEnabledCommand { get; }
        public ICommand SendCommand { get; }
        public ICommand ClearCommand { get; }

        public string Endpoint
        {
            get { return _gmes.Endpoint; }
        }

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

        public bool IsEnabled
        {
            get { return _isEnabled; }
            private set
            {
                if (SetProperty(ref _isEnabled, value))
                {
                    OnPropertyChanged(nameof(EnabledText));
                }
            }
        }

        public string EnabledText
        {
            get { return IsEnabled ? "GMES  ON" : "GMES  OFF"; }
        }

        public string SendText
        {
            get { return _sendText; }
            set { SetProperty(ref _sendText, value); }
        }

        /// <summary>Chon ma ban tin thi chen ma vao o gui (dinh dang day du cho khi co dac ta).</summary>
        public GmesCodeItem SelectedCode
        {
            get { return _selectedCode; }
            set
            {
                if (SetProperty(ref _selectedCode, value) && value != null)
                {
                    SendText = value.Code;
                }
            }
        }

        public string Message
        {
            get { return _message; }
            private set { SetProperty(ref _message, value); }
        }

        public int SentCount
        {
            get { return _sentCount; }
            private set { SetProperty(ref _sentCount, value); }
        }

        public int ReceivedCount
        {
            get { return _receivedCount; }
            private set { SetProperty(ref _receivedCount, value); }
        }

        private async Task ConnectAsync()
        {
            bool ok = await _gmes.ConnectAsync();
            Message = ok ? "Connected to " + Endpoint : "Could not connect to " + Endpoint;
        }

        private async Task ToggleEnabledAsync()
        {
            OperationResult result = await _gmes.SetEnabledAsync(!IsEnabled);
            Message = result.Message;
        }

        private async Task SendAsync()
        {
            OperationResult result = await _gmes.SendRawAsync(SendText);
            Message = result.Message;
        }

        private void RefreshState()
        {
            Status = _gmes.Status;
            IsEnabled = _gmes.IsEnabled;
            OnPropertyChanged(nameof(Endpoint));
            CommandManager.InvalidateRequerySuggested();
        }

        private void Append(GmesMessage message)
        {
            if (message.Direction == GmesDirection.Sent)
            {
                SentCount++;
            }
            else if (message.Direction == GmesDirection.Received)
            {
                ReceivedCount++;
            }

            Messages.Add(new GmesMessageItem(message));
            while (Messages.Count > MaxMessages)
            {
                Messages.RemoveAt(0);
            }
        }

        private void ClearMessages()
        {
            Messages.Clear();
            SentCount = 0;
            ReceivedCount = 0;
        }

        private void OnError(Exception ex)
        {
            Message = ex.Message;
        }
    }

    public sealed class GmesMessageItem
    {
        public GmesMessageItem(GmesMessage message)
        {
            Time = message.Time.ToString("HH:mm:ss.fff");
            Direction = message.Direction;
            Text = (message.Text ?? string.Empty).TrimEnd('\r', '\n');
        }

        public string Time { get; }
        public GmesDirection Direction { get; }
        public string Text { get; }

        public string DirectionText
        {
            get
            {
                switch (Direction)
                {
                    case GmesDirection.Sent:
                        return "PC -> MES";
                    case GmesDirection.Received:
                        return "MES -> PC";
                    case GmesDirection.Error:
                        return "ERROR";
                    default:
                        return "INFO";
                }
            }
        }
    }

    public sealed class GmesCodeItem
    {
        public GmesCodeItem(string code, string name, string description)
        {
            Code = code;
            Name = name;
            Description = description;
        }

        public string Code { get; }
        public string Name { get; }
        public string Description { get; }
    }
}
