using System;
using System.Threading;
using System.Threading.Tasks;
using HKTMVisionMachine.Application.Abstractions;
using HKTMVisionMachine.Application.Interfaces;
using HKTMVisionMachine.Domain.Models;
using HKTMVisionMachine.Application.Options;
using HKTMVisionMachine.Domain.Enums;

namespace HKTMVisionMachine.Application.Services
{
    public class MachineService : IMachineService
    {
        private const string LogSource = "MACHINE";

        private const int MonitorIntervalMs = 2000;
        private const int FirstRetryMs = 3000;
        private const int MaxRetryMs = 30000;
        private const int PlcAliveTimeoutMs = 10000;

        private readonly IPlcGateway _plc;
        private readonly IVisionService _visionService;
        private readonly IRobotGateway _robot;
        private readonly IAutoRunService _autoRunService;
        private readonly PlcSignalMap _signals;
        private readonly IAppLogger _logger;
        private MachineMode _mode = MachineMode.Manual;
        private string _message = "Machine ready";
        private CancellationTokenSource _monitorCts;
        private volatile bool _userDisconnected;
        private bool _healthWarned;
        private bool _aliveToggle;
        private string _heartbeatError;
        private bool _shutDown;

        // PLC alive (D2400.0): PLC dao bit; khong doi trong PlcAliveTimeoutMs = PLC STOP/treo
        private bool? _lastPlcAlive;
        private DateTime _lastPlcAliveChange = DateTime.Now;
        private bool _plcAliveOk = true;
        private string _plcAliveReadError;

        // Di qua IVisionService (khong goi thang IVisionSensor) de moi lenh camera cung mot duong:
        // co log, co co "nguoi dung da Disconnect" cua giam sat camera.
        public MachineService(
            IPlcGateway plc,
            IVisionService visionService,
            IRobotGateway robot,
            IAutoRunService autoRunService,
            PlcSignalMap signals,
            IAppLogger logger)
        {
            _plc = plc;
            _visionService = visionService;
            _robot = robot;
            _autoRunService = autoRunService;
            _signals = signals;
            _logger = logger;

            // Doi model o bat ky dau (trang Vision, trang Model, PLC) deu bao model hien tai ve PLC
            _visionService.ModelChanged += program => { var writing = WriteCurrentModelAsync(program); };
        }

        /// <summary>Ghi so model dang chay vao CurrentModel (D2453) neu PLC dang ket noi.</summary>
        private async Task WriteCurrentModelAsync(int program)
        {
            if (string.IsNullOrWhiteSpace(_signals.CurrentModel) || _plc.Status != ConnectionStatus.Connected)
            {
                return;
            }

            try
            {
                await _plc.WriteWordAsync(_signals.CurrentModel, (short)program);
                _logger.Info(LogSource, "Current model " + program + " written to " + _signals.CurrentModel);
            }
            catch (Exception ex)
            {
                _logger.Error(LogSource, "Write current model to " + _signals.CurrentModel + " failed: " + ex.Message);
            }
        }

        public event Action<MachineStatus> StatusChanged;

        public MachineStatus GetStatus()
        {
            return new MachineStatus(
                _mode,
                _plc.Status,
                _visionService.GetStatus(),
                _robot.Status,
                _autoRunService.IsRunning,
                _message);
        }

        public async Task<OperationResult> ConnectPlcAsync()
        {
            _userDisconnected = false;
            bool connected = await _plc.ConnectAsync();
            return Report(connected
                ? OperationResult.Success("PLC connected successfully")
                : OperationResult.Failure("PLC connection failed"));
        }

        public void DisconnectPlc()
        {
            if (_autoRunService.IsRunning)
            {
                StopAuto();
            }

            _userDisconnected = true;
            WriteVisionOffline();
            _plc.Disconnect();
            ResetPlcAliveWatch();
            Report(OperationResult.Success("PLC disconnected"));
        }

        public void Shutdown()
        {
            if (_shutDown)
            {
                return;
            }

            _shutDown = true;
            StopPlcMonitor();
            if (_autoRunService.IsRunning)
            {
                _autoRunService.Stop();
            }

            WriteVisionOffline();
            _plc.Disconnect();
            _logger.Info(LogSource, "Application closing; PLC disconnected");
        }

        /// <summary>
        /// Tat Vision Alive va Ready (D2450.0, D2450.1) truoc khi ngat PLC, de PLC khong thay Ready treo.
        /// MX Component chay dong bo nen cho xong ngay tai day (goi tu luong UI khi dong cua so).
        /// </summary>
        private void WriteVisionOffline()
        {
            if (_plc.Status != ConnectionStatus.Connected)
            {
                return;
            }

            try
            {
                if (!string.IsNullOrWhiteSpace(_signals.VisionReady))
                {
                    _plc.WriteBitAsync(_signals.VisionReady, false).GetAwaiter().GetResult();
                }

                if (!string.IsNullOrWhiteSpace(_signals.VisionAlive))
                {
                    _aliveToggle = false;
                    _plc.WriteBitAsync(_signals.VisionAlive, false).GetAwaiter().GetResult();
                }

                _logger.Info(LogSource, "Vision alive/ready OFF written (" + _signals.VisionAlive + ", " + _signals.VisionReady + ")");
            }
            catch (Exception ex)
            {
                _logger.Warn(LogSource, "Vision alive/ready OFF write failed: " + ex.Message);
            }
        }

        public void StartPlcMonitor()
        {
            if (_monitorCts != null)
            {
                return;
            }

            _monitorCts = new CancellationTokenSource();
            var running = MonitorLoopAsync(_monitorCts.Token);
        }

        public void StopPlcMonitor()
        {
            if (_monitorCts != null)
            {
                _monitorCts.Cancel();
                _monitorCts = null;
            }
        }

        private async Task MonitorLoopAsync(CancellationToken token)
        {
            int delay = 0; // lan dau ket noi ngay khi mo app
            int retry = FirstRetryMs;
            ConnectionStatus lastStatus = _plc.Status;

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
                    if (_userDisconnected || _plc.Status == ConnectionStatus.Connecting)
                    {
                        continue;
                    }

                    if (_plc.Status == ConnectionStatus.Connected)
                    {
                        if (!await IsPlcAliveAsync())
                        {
                            _plc.Disconnect();
                            ResetPlcAliveWatch();
                            Report(OperationResult.Failure("PLC communication lost; reconnecting"));
                        }
                        else
                        {
                            await CheckPlcAliveAsync();
                            await WriteHeartbeatAsync();
                        }

                        retry = FirstRetryMs;
                        continue;
                    }

                    bool connected = await _plc.ConnectAsync();
                    if (connected)
                    {
                        retry = FirstRetryMs;
                        ResetPlcAliveWatch();
                        Report(OperationResult.Success("PLC connected successfully"));
                    }
                    else
                    {
                        delay = retry;
                        _logger.Info(LogSource, "PLC offline; next retry in " + (retry / 1000) + " s");
                        retry = Math.Min(retry * 2, MaxRetryMs);
                    }
                }
                catch (Exception ex)
                {
                    _logger.Error(LogSource, "PLC monitor error: " + ex.Message);
                }
                finally
                {
                    if (_plc.Status != lastStatus)
                    {
                        lastStatus = _plc.Status;
                        RaiseStatusChanged();
                    }
                }
            }
        }

        /// <summary>
        /// Doc thu SM400 (bit luon ON tren PLC Mitsubishi Q/R/FX5) de biet con lien lac.
        /// Khong dung bit handshake (B200...) vi neu dia chi do sai/khong co tren PLC, MX tra loi thiet bi
        /// (0x018020xx) chu khong phai mat ket noi, lam giam sat ngat/ket noi lai lien tuc.
        /// Loi thiet bi/dia chi = van con lien lac, chi canh bao mot lan.
        /// </summary>
        private async Task<bool> IsPlcAliveAsync()
        {
            const string address = "SM400";
            try
            {
                await _plc.ReadBitAsync(address);
                _healthWarned = false;
                return true;
            }
            catch (Exception ex)
            {
                if (IsDeviceError(ex.Message))
                {
                    if (!_healthWarned)
                    {
                        _logger.Warn(LogSource, "PLC health check (" + address + "): device error, link is up: " + ex.Message);
                        _healthWarned = true;
                    }

                    return true;
                }

                _logger.Error(LogSource, "PLC health check (" + address + ") failed: " + ex.Message);
                return false;
            }
        }

        private void ResetPlcAliveWatch()
        {
            _lastPlcAlive = null;
            _lastPlcAliveChange = DateTime.Now;
            _plcAliveOk = true;
        }

        /// <summary>
        /// Theo doi PLC alive (D2400.0): PLC phai dao bit. Neu bit khong doi qua 10 s thi coi PLC STOP/treo:
        /// bao loi, Ready (D2450.1) = 0. Vision alive van dao khi Auto chay. Auto van chay, cho PLC.
        /// PLC dao lai thi tu het loi, Alive/Ready chay lai.
        /// </summary>
        private async Task CheckPlcAliveAsync()
        {
            if (string.IsNullOrWhiteSpace(_signals.PlcAlive))
            {
                return;
            }

            bool value;
            try
            {
                value = await _plc.ReadBitAsync(_signals.PlcAlive);
                _plcAliveReadError = null;
            }
            catch (Exception ex)
            {
                if (ex.Message != _plcAliveReadError)
                {
                    _plcAliveReadError = ex.Message;
                    _logger.Warn(LogSource, "PLC alive read (" + _signals.PlcAlive + ") failed: " + ex.Message);
                }

                return;
            }

            DateTime now = DateTime.Now;
            if (_lastPlcAlive != value)
            {
                _lastPlcAlive = value;
                _lastPlcAliveChange = now;
                if (!_plcAliveOk)
                {
                    _plcAliveOk = true;
                    Report(OperationResult.Success("PLC alive " + _signals.PlcAlive + " toggling again"));
                }

                return;
            }

            if (_plcAliveOk && (now - _lastPlcAliveChange).TotalMilliseconds >= PlcAliveTimeoutMs)
            {
                _plcAliveOk = false;
                Report(OperationResult.Failure("PLC alive timeout: " + _signals.PlcAlive + " not toggling for "
                    + (PlcAliveTimeoutMs / 1000) + " s; Vision ready OFF, Auto keeps waiting for PLC"));
            }
        }

        /// <summary>
        /// Vision STATUS (D2450): bit 0 Alive dao trang thai moi lan giam sat (2 s), bit 1 Ready = Auto dang chay, camera dang ket noi va PLC alive con dao. Auto STOP: ca hai = 0.
        /// Loi ghi chi log khi noi dung loi thay doi.
        /// </summary>
        private async Task WriteHeartbeatAsync()
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(_signals.VisionAlive))
                {
                    // Chi dao khi Auto dang chay; STOP: giu 0.
                    // Khong phu thuoc PLC alive: neu PLC chi dao D2400.0 khi thay D2450.0 dao thi se ket vong (ca hai dung 0).
                    _aliveToggle = _autoRunService.IsRunning && !_aliveToggle;
                    await _plc.WriteBitAsync(_signals.VisionAlive, _aliveToggle);
                }

                if (!string.IsNullOrWhiteSpace(_signals.VisionReady))
                {
                    bool ready = _autoRunService.IsRunning && _plcAliveOk
                        && _visionService.GetStatus() == ConnectionStatus.Connected;
                    await _plc.WriteBitAsync(_signals.VisionReady, ready);
                }

                _heartbeatError = null;
            }
            catch (Exception ex)
            {
                if (ex.Message != _heartbeatError)
                {
                    _heartbeatError = ex.Message;
                    _logger.Warn(LogSource, "Vision alive/ready write failed: " + ex.Message);
                }
            }
        }

        /// <summary>Ma loi MX 0x018020xx = loi ten/so thiet bi (PLC van tra loi), khong phai loi truyen thong.</summary>
        private static bool IsDeviceError(string message)
        {
            return message != null && message.IndexOf("0x018020", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public async Task<OperationResult> StartAutoAsync(IProgress<string> progress)
        {
            if (_autoRunService.IsRunning)
            {
                return Report(OperationResult.Success("Auto running - waiting for PLC trigger"));
            }

            _userDisconnected = false;
            Notify(progress, "Connecting PLC...");
            if (_plc.Status != ConnectionStatus.Connected && !await _plc.ConnectAsync())
            {
                return Report(OperationResult.Failure("PLC connection failed"));
            }

            Notify(progress, "Connecting Keyence camera...");
            if (_visionService.GetStatus() != ConnectionStatus.Connected && !await _visionService.ConnectAsync())
            {
                return Report(OperationResult.Failure("Keyence camera connection failed"));
            }

            await _autoRunService.StartAsync();
            _mode = MachineMode.Auto;
            return Report(OperationResult.Success("Auto running - waiting for PLC trigger"));
        }

        public OperationResult StopAuto()
        {
            _autoRunService.Stop();
            _mode = MachineMode.Manual;
            if (_plc.Status == ConnectionStatus.Connected)
            {
                // ghi ngay Vision alive/ready = 0, khong doi lan giam sat sau (2 s)
                var writing = WriteHeartbeatAsync();
            }

            return Report(OperationResult.Success("Auto stopped"));
        }

        private void Notify(IProgress<string> progress, string message)
        {
            _message = message;
            _logger.Info(LogSource, message);
            if (progress != null)
            {
                progress.Report(message);
            }

            RaiseStatusChanged();
        }

        private OperationResult Report(OperationResult result)
        {
            _message = result.Message;
            if (result.Succeeded)
            {
                _logger.Info(LogSource, result.Message);
            }
            else
            {
                _logger.Error(LogSource, result.Message);
            }

            RaiseStatusChanged();
            return result;
        }

        private void RaiseStatusChanged()
        {
            var handler = StatusChanged;
            if (handler != null)
            {
                handler(GetStatus());
            }
        }
    }
}
