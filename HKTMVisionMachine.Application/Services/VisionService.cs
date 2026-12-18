using System;
using System.Threading;
using System.Threading.Tasks;
using HKTMVisionMachine.Application.Abstractions;
using HKTMVisionMachine.Application.Interfaces;
using HKTMVisionMachine.Domain.Models;
using HKTMVisionMachine.Domain.Enums;

namespace HKTMVisionMachine.Application.Services
{
    public class VisionService : IVisionService
    {
        private const string ManualSource = "MANUAL";
        private const string LogSource = "VISION";

        private const int MonitorIntervalMs = 2000;
        private const int MaxRetryMs = 30000;

        private readonly IVisionSensor _sensor;
        private readonly IAppLogger _logger;
        private CancellationTokenSource _monitorCts;
        private volatile bool _userDisconnected;

        public VisionService(IVisionSensor sensor, IAppLogger logger)
        {
            _sensor = sensor;
            _logger = logger;
        }

        public event Action<InspectionOutcome> InspectionCompleted;

        public event Action<int> ModelChanged;

        public ConnectionStatus GetStatus()
        {
            return _sensor.Status;
        }

        public Task<bool> ConnectAsync()
        {
            _userDisconnected = false;
            return _sensor.ConnectAsync();
        }

        public void Disconnect()
        {
            _userDisconnected = true;
            _sensor.Disconnect();
        }

        public void StartConnectionMonitor()
        {
            if (_monitorCts != null)
            {
                return;
            }

            _monitorCts = new CancellationTokenSource();
            var running = MonitorLoopAsync(_monitorCts.Token);
        }

        public void StopConnectionMonitor()
        {
            if (_monitorCts != null)
            {
                _monitorCts.Cancel();
                _monitorCts = null;
            }
        }

        /// <summary>
        /// Lan dau chay ngay (ket noi luc mo app). Sau do moi 2 s kiem tra socket;
        /// neu mat ket noi thi thu lai voi gian cach 3 s, 6 s, 12 s... toi da 30 s de log khong bi tran.
        /// </summary>
        private async Task MonitorLoopAsync(CancellationToken token)
        {
            int delay = 0;
            int retry = 3000;

            while (!token.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(delay, token);
                }
                catch (OperationCanceledException)
                {
                    break;
                }

                delay = MonitorIntervalMs;
                try
                {
                    if (_userDisconnected || _sensor.Status == ConnectionStatus.Connecting)
                    {
                        continue;
                    }

                    if (_sensor.Status == ConnectionStatus.Connected)
                    {
                        _sensor.CheckConnection();
                        retry = 3000;
                        continue;
                    }

                    if (await _sensor.ConnectAsync())
                    {
                        retry = 3000;
                    }
                    else
                    {
                        delay = retry;
                        _logger.Info(LogSource, "Camera offline; next retry in " + (retry / 1000) + " s");
                        retry = Math.Min(retry * 2, MaxRetryMs);
                    }
                }
                catch (Exception ex)
                {
                    _logger.Error(LogSource, "Camera monitor error: " + ex.Message);
                }
            }
        }

        /// <summary>
        /// Kiem tra mot lan. Neu camera vua bi ngat (vd. lan truoc timeout lam dong socket),
        /// thu ket noi lai mot lan truoc khi bao loi, de vong Auto khong bao NG mai mai.
        /// </summary>
        public async Task<InspectionOutcome> InspectAsync(InspectionSource source)
        {
            InspectionOutcome outcome;
            if (!await EnsureConnectedAsync(source == InspectionSource.Manual ? ManualSource : LogSource))
            {
                outcome = InspectionOutcome.Failure("Keyence camera connection failed");
            }
            else
            {
                outcome = await _sensor.InspectAsync(CancellationToken.None);
            }

            outcome = outcome.WithSource(source);
            RaiseInspectionCompleted(outcome);
            return outcome;
        }

        public async Task<InspectionOutcome> RunManualInspectionAsync()
        {
            _logger.Info(ManualSource, "Trigger test started");
            InspectionOutcome outcome = await InspectAsync(InspectionSource.Manual);
            _logger.Info(
                ManualSource,
                "Inspection finished: " + (outcome.IsSuccess ? (outcome.IsOk ? "OK" : "NG") : "ERROR") + " - " + outcome.Message);
            return outcome;
        }

        public Task<ImageFrame> GrabImageAsync()
        {
            return _sensor.GrabImageAsync();
        }

        /// <summary>Doi program Keyence; tu ket noi camera neu chua ket noi.</summary>
        public async Task<bool> ChangeModelAsync(string model)
        {
            string program = (model ?? string.Empty).Trim();
            if (program.Length == 0)
            {
                _logger.Error(LogSource, "Change program: program number is empty");
                return false;
            }

            if (!await EnsureConnectedAsync(LogSource))
            {
                _logger.Error(LogSource, "Change program cancelled: camera connection failed");
                return false;
            }

            bool changed = await _sensor.ChangeModelAsync(program);
            int number;
            if (changed && int.TryParse(program, out number))
            {
                var handler = ModelChanged;
                if (handler != null)
                {
                    handler(number);
                }
            }

            return changed;
        }

        private async Task<bool> EnsureConnectedAsync(string logSource)
        {
            if (_sensor.Status == ConnectionStatus.Connected)
            {
                return true;
            }

            _logger.Info(logSource, "Camera is disconnected; connecting...");
            if (await _sensor.ConnectAsync())
            {
                _userDisconnected = false;
                return true;
            }

            _logger.Error(logSource, "Camera connection failed");
            return false;
        }

        private void RaiseInspectionCompleted(InspectionOutcome outcome)
        {
            var handler = InspectionCompleted;
            if (handler != null)
            {
                handler(outcome);
            }
        }
    }
}
