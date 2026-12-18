using System;
using System.Threading.Tasks;
using HKTMVisionMachine.Application.Abstractions;
using HKTMVisionMachine.Application.Interfaces;
using HKTMVisionMachine.Domain.Models;
using HKTMVisionMachine.Domain.Enums;

namespace HKTMVisionMachine.Application.Services
{
    /// <summary>
    /// Quan ly ket noi GMES. Chua dong goi ban tin EAYT/EDTS/EIDS/EPDS/EERS/EASR/EARR vi chua co dac ta
    /// dinh dang (khung ban tin, JSON/XML); hien chi gui chuoi tho va ghi nhat ky gui/nhan.
    /// </summary>
    public sealed class GmesService : IGmesService
    {
        private const string LogSource = "GMES";

        private readonly IGmesGateway _gateway;
        private readonly ISettingsStore _settingsStore;
        private readonly IAppLogger _logger;

        public GmesService(IGmesGateway gateway, ISettingsStore settingsStore, IAppLogger logger)
        {
            _gateway = gateway;
            _settingsStore = settingsStore;
            _logger = logger;

            _gateway.MessageReceived += text => Publish(GmesDirection.Received, text);
            _gateway.StatusChanged += status =>
            {
                if (status == ConnectionStatus.Disconnected)
                {
                    Publish(GmesDirection.Info, "Disconnected");
                }

                RaiseStateChanged();
            };
        }

        public event Action<GmesMessage> MessageLogged;
        public event Action StateChanged;

        public ConnectionStatus Status
        {
            get { return _gateway.Status; }
        }

        /// <summary>Doc tu cau hinh dang dung, nen doi UseGmes o trang Settings cung co hieu luc ngay.</summary>
        public bool IsEnabled
        {
            get { return _settingsStore.Load().UseGmes; }
        }

        public string Endpoint
        {
            get { return _gateway.Endpoint; }
        }

        public async Task<bool> ConnectAsync()
        {
            if (!IsEnabled)
            {
                Publish(GmesDirection.Info, "GMES is OFF (UseGmes = false), not connecting");
                return false;
            }

            Publish(GmesDirection.Info, "Connecting to " + Endpoint + "...");
            bool connected = await _gateway.ConnectAsync();
            if (connected)
            {
                Publish(GmesDirection.Info, "Connected to " + Endpoint);
                _logger.Info(LogSource, "Connected to " + Endpoint);
            }
            else
            {
                Publish(GmesDirection.Error, "Could not connect to " + Endpoint);
                _logger.Error(LogSource, "Could not connect to " + Endpoint);
            }

            RaiseStateChanged();
            return connected;
        }

        public void Disconnect()
        {
            _gateway.Disconnect();
            RaiseStateChanged();
        }

        public async Task<OperationResult> SetEnabledAsync(bool enabled)
        {
            try
            {
                StationSettings settings = _settingsStore.Load();
                settings.UseGmes = enabled;
                _settingsStore.Save(settings);
            }
            catch (Exception ex)
            {
                _logger.Error(LogSource, "Could not save UseGmes: " + ex.Message);
                return OperationResult.Failure("Could not save UseGmes: " + ex.Message);
            }

            _logger.Info(LogSource, enabled ? "GMES ON" : "GMES OFF");
            RaiseStateChanged();

            if (!enabled)
            {
                if (_gateway.Status != ConnectionStatus.Disconnected)
                {
                    Disconnect();
                }

                return OperationResult.Success("GMES OFF");
            }

            bool connected = _gateway.Status == ConnectionStatus.Connected || await ConnectAsync();
            return connected
                ? OperationResult.Success("GMES ON, connected to " + Endpoint)
                : OperationResult.Failure("GMES ON, but could not connect to " + Endpoint);
        }

        public async Task<OperationResult> SendRawAsync(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return OperationResult.Failure("Message is empty.");
            }

            if (!IsEnabled)
            {
                return OperationResult.Failure("GMES is OFF.");
            }

            if (_gateway.Status != ConnectionStatus.Connected)
            {
                return OperationResult.Failure("GMES is not connected.");
            }

            bool sent = await _gateway.SendAsync(text);
            if (!sent)
            {
                Publish(GmesDirection.Error, "Send failed: " + text);
                RaiseStateChanged();
                return OperationResult.Failure("Send failed.");
            }

            Publish(GmesDirection.Sent, text);
            return OperationResult.Success("Sent");
        }

        private void Publish(GmesDirection direction, string text)
        {
            var handler = MessageLogged;
            if (handler != null)
            {
                handler(new GmesMessage(DateTime.Now, direction, text));
            }
        }

        private void RaiseStateChanged()
        {
            var handler = StateChanged;
            if (handler != null)
            {
                handler();
            }
        }
    }
}
