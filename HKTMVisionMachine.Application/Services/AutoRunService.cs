using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using HKTMVisionMachine.Application.Abstractions;
using HKTMVisionMachine.Application.Interfaces;
using HKTMVisionMachine.Domain.Models;
using HKTMVisionMachine.Application.Options;

namespace HKTMVisionMachine.Application.Services
{
    /// <summary>
    /// Vong Auto doc PLC moi 100 ms:
    /// - TriggerCapture len 1: bat Ack, kiem tra, ghi Result (1 OK / 2 NG), bat Complete.
    ///   Thu tu: PC bat Ack -> (PLC tat trigger ngay, PC tat Ack) -> kiem tra, ghi Result
    ///   -> cho PLC Confirm (PlcConfirm, D2401.1) ON -> PC bat Complete -> PLC tat Confirm -> PC tat Complete.
    ///   (Khong cau hinh PlcConfirm thi bat Complete ngay sau Result, tat khi trigger ve 0.)
    /// - LoadModel len 1: doc ModelNumber (word) lam so program Keyence, doi program,
    ///   thanh cong thi bat LoadModelComplete. LoadModel ve 0: tat LoadModelComplete.
    /// </summary>
    public class AutoRunService : IAutoRunService
    {
        private const string LogSource = "AUTO";
        private const int PollIntervalMs = 100;
        private const int ErrorRetryMs = 500;
        private const int ConfirmPollMs = 10;

        private readonly IPlcGateway _plc;
        private readonly IVisionService _visionService;
        private readonly PlcSignalMap _signals;
        private readonly IAppLogger _logger;
        private CancellationTokenSource _cancellationTokenSource;
        private Task _runningTask;
        private bool _ackOn;          // Ack dang bat, tat khi PLC tat trigger
        private bool _triggerSeenOff; // PLC da tat trigger trong luc cho confirm

        public AutoRunService(
            IPlcGateway plc,
            IVisionService visionService,
            PlcSignalMap signals,
            IAppLogger logger)
        {
            _plc = plc;
            _visionService = visionService;
            _signals = signals;
            _logger = logger;
        }

        /// <summary>False ngay khi da yeu cau dung, khong cho vong lap ket thuc han (de nut START bat lai ngay).</summary>
        public event Action<CycleStepEvent> CycleStepChanged;

        public bool IsRunning
        {
            get
            {
                return _runningTask != null
                    && !_runningTask.IsCompleted
                    && _cancellationTokenSource != null
                    && !_cancellationTokenSource.IsCancellationRequested;
            }
        }

        public Task StartAsync()
        {
            if (IsRunning)
            {
                return Task.CompletedTask;
            }

            _cancellationTokenSource = new CancellationTokenSource();
            _runningTask = RunLoopAsync(_cancellationTokenSource.Token);
            _logger.Info(LogSource, "Auto loop started; waiting for PLC trigger " + _signals.TriggerCapture);
            return Task.CompletedTask;
        }

        public void Stop()
        {
            if (_cancellationTokenSource != null && !_cancellationTokenSource.IsCancellationRequested)
            {
                _cancellationTokenSource.Cancel();
                _logger.Info(LogSource, "Auto loop stop requested");
            }
        }

        private async Task RunLoopAsync(CancellationToken token)
        {
            bool lastTrigger = false;
            bool lastLoadModel = false;
            string lastError = null;

            await ResetOutputsAsync();

            while (!token.IsCancellationRequested)
            {
                try
                {
                    bool trigger = await _plc.ReadBitAsync(_signals.TriggerCapture);
                    bool rising = trigger && !lastTrigger;
                    bool falling = !trigger && lastTrigger;

                    // cap nhat truoc khi chay chu ky: neu chu ky loi, khong chay lai lien tuc khi bit van con 1
                    lastTrigger = trigger;

                    if (rising)
                    {
                        try
                        {
                            _ackOn = true;
                            _triggerSeenOff = false;
                            await RunOneCycleAsync();
                            if (string.IsNullOrWhiteSpace(_signals.PlcConfirm))
                            {
                                await WriteCompleteAsync();
                            }
                            else
                            {
                                await ConfirmHandshakeAsync(token);
                                if (_triggerSeenOff)
                                {
                                    // trigger da ve 0 trong luc cho: lan len 1 tiep theo la chu ky moi
                                    lastTrigger = false;
                                }
                            }
                        }
                        catch (Exception ex) when (!(ex is OperationCanceledException))
                        {
                            RaiseStep(CycleStep.Error, null, ex.Message);
                            throw;
                        }
                    }
                    else if (falling)
                    {
                        await TriggerOffAsync();
                        if (string.IsNullOrWhiteSpace(_signals.PlcConfirm))
                        {
                            await WriteBitIfSetAsync(_signals.TriggerComplete, false);
                        }
                    }


                    if (!string.IsNullOrWhiteSpace(_signals.LoadModel))
                    {
                        bool loadModel = await _plc.ReadBitAsync(_signals.LoadModel);
                        bool loadRising = loadModel && !lastLoadModel;
                        bool loadFalling = !loadModel && lastLoadModel;
                        lastLoadModel = loadModel;

                        if (loadRising)
                        {
                            await RunModelChangeAsync();
                        }
                        else if (loadFalling)
                        {
                            await WriteBitIfSetAsync(_signals.LoadModelComplete, false);
                            RaiseStep(CycleStep.ModelLoadOff);
                        }
                    }

                    if (lastError != null)
                    {
                        _logger.Info(LogSource, "PLC communication recovered");
                        lastError = null;
                    }

                    await Task.Delay(PollIntervalMs, token);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    // chi ghi log khi loi doi noi dung, tranh 2 dong log/giay khi PLC mat ket noi
                    if (ex.Message != lastError)
                    {
                        _logger.Error(LogSource, "Auto error: " + ex.Message);
                        lastError = ex.Message;
                    }

                    try
                    {
                        await Task.Delay(ErrorRetryMs, token);
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                }
            }

            _logger.Info(LogSource, "Auto loop stopped");
        }

        private async Task RunOneCycleAsync()
        {
            RaiseStep(CycleStep.TriggerOn);
            _logger.Info(LogSource, "PLC trigger " + _signals.TriggerCapture + " ON");

            // xoa Complete cu (neu PLC chua tat trigger o lan truoc) roi bao PLC la PC da nhan trigger
            await WriteBitIfSetAsync(_signals.TriggerComplete, false);
            await _plc.WriteBitAsync(_signals.VisionTriggerAck, true);
            RaiseStep(CycleStep.AckSent);

            InspectionOutcome outcome = await _visionService.InspectAsync(InspectionSource.Auto);
            RaiseStep(CycleStep.Inspected, outcome.IsOk, outcome.Message);

            await _plc.WriteWordAsync(
                _signals.Result,
                outcome.IsOk ? PlcSignalMap.ResultOk : PlcSignalMap.ResultNg);
            RaiseStep(CycleStep.ResultWritten, outcome.IsOk);
            _logger.Info(LogSource, "Result " + (outcome.IsOk ? "OK (1)" : "NG (2)") + " written to " + _signals.Result
                + (string.IsNullOrWhiteSpace(_signals.PlcConfirm) ? string.Empty : "; waiting PLC confirm " + _signals.PlcConfirm));
        }

        /// <summary>
        /// Sau khi ghi Result (doc moi 10 ms):
        /// 1. Cho PLC Confirm ON -> bat Complete. PLC tat trigger luc nao cung duoc (thiet ke PLC tat ngay sau Ack).
        /// 2. Cho PLC Confirm OFF -> tat Complete.
        /// Khong gioi han thoi gian: cho toi khi PLC confirm (hoac bam STOP).
        /// </summary>
        private async Task ConfirmHandshakeAsync(CancellationToken token)
        {
            while (true)
            {
                if (await _plc.ReadBitAsync(_signals.PlcConfirm))
                {
                    _logger.Info(LogSource, "PLC confirm " + _signals.PlcConfirm + " ON");
                    RaiseStep(CycleStep.PlcConfirmed);
                    await WriteCompleteAsync();
                    break;
                }

                await CheckTriggerOffAsync();
                await Task.Delay(ConfirmPollMs, token);
            }

            while (await _plc.ReadBitAsync(_signals.PlcConfirm))
            {
                await CheckTriggerOffAsync();
                await Task.Delay(ConfirmPollMs, token);
            }

            await _plc.WriteBitAsync(_signals.TriggerComplete, false);
            _logger.Info(LogSource, "PLC confirm OFF; " + _signals.TriggerComplete + " OFF");
            await CheckTriggerOffAsync();
        }

        /// <summary>Trong luc cho confirm: PLC tat trigger thi tat Ack ngay.</summary>
        private async Task CheckTriggerOffAsync()
        {
            if (_ackOn && !await _plc.ReadBitAsync(_signals.TriggerCapture))
            {
                _triggerSeenOff = true;
                await TriggerOffAsync();
            }
        }

        private async Task TriggerOffAsync()
        {
            if (!_ackOn)
            {
                return;
            }

            _ackOn = false;
            await WriteBitIfSetAsync(_signals.VisionTriggerAck, false);
            RaiseStep(CycleStep.TriggerOff);
        }

        private async Task WriteCompleteAsync()
        {
            await _plc.WriteBitAsync(_signals.TriggerComplete, true);
            RaiseStep(CycleStep.Complete);
            _logger.Info(LogSource, "Complete " + _signals.TriggerComplete + " ON");
        }

        private async Task RunModelChangeAsync()
        {
            RaiseStep(CycleStep.ModelLoadOn);
            try
            {
                await WriteBitIfSetAsync(_signals.LoadModelComplete, false);

                short number = await _plc.ReadWordAsync(_signals.ModelNumber);
                string program = number.ToString(CultureInfo.InvariantCulture);
                RaiseStep(CycleStep.ModelRead, null, program);
                _logger.Info(LogSource, "PLC requested model change: program " + program + " (" + _signals.ModelNumber + ")");

                if (await _visionService.ChangeModelAsync(program))
                {
                    RaiseStep(CycleStep.ModelChanged, true, program);
                    await WriteBitIfSetAsync(_signals.LoadModelComplete, true);
                    RaiseStep(CycleStep.ModelComplete, true, program);
                    _logger.Info(LogSource, "Model change complete; " + _signals.LoadModelComplete + " ON");
                }
                else
                {
                    // khong bat Complete: PLC se bao timeout doi model
                    RaiseStep(CycleStep.ModelError, false, "program " + program);
                    _logger.Error(LogSource, "Model change to program " + program + " failed; " + _signals.LoadModelComplete + " not set");
                }
            }
            catch (Exception ex)
            {
                RaiseStep(CycleStep.ModelError, false, ex.Message);
                throw;
            }
        }

        /// <summary>Dua cac bit PC -> PLC ve 0 khi bat dau Auto, tranh PLC doc nham trang thai cu.</summary>
        private async Task ResetOutputsAsync()
        {
            try
            {
                await WriteBitIfSetAsync(_signals.VisionTriggerAck, false);
                await WriteBitIfSetAsync(_signals.TriggerComplete, false);
                await WriteBitIfSetAsync(_signals.LoadModelComplete, false);
            }
            catch (Exception ex)
            {
                _logger.Error(LogSource, "Could not reset PLC handshake bits: " + ex.Message);
            }
        }

        /// <summary>Bao buoc chu ky cho man hinh theo doi; loi o phia nghe khong duoc lam dung vong Auto.</summary>
        private void RaiseStep(CycleStep step, bool? isOk = null, string detail = null)
        {
            var handler = CycleStepChanged;
            if (handler == null)
            {
                return;
            }

            try
            {
                handler(new CycleStepEvent(step, DateTime.Now, isOk, detail));
            }
            catch (Exception ex)
            {
                _logger.Error(LogSource, "Cycle monitor error: " + ex.Message);
            }
        }

        /// <summary>Bo qua dia chi trong (chua cau hinh) thay vi loi.</summary>
        private Task WriteBitIfSetAsync(string address, bool value)
        {
            return string.IsNullOrWhiteSpace(address)
                ? Task.CompletedTask
                : _plc.WriteBitAsync(address, value);
        }
    }
}
