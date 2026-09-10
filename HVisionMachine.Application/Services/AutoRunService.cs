using System;
using System.Threading;
using System.Threading.Tasks;
using HVisionMachine.Application.Interfaces;
using HVisionMachine.Domain.Models;

namespace HVisionMachine.Application.Services
{
    public class AutoRunService : IAutoRunService
    {
        private readonly IMachineService _machineService;
        private readonly IVisionService _visionService;
        private CancellationTokenSource _cancellationTokenSource;
        private Task _runningTask;

        public AutoRunService(IMachineService machineService, IVisionService visionService)
        {
            _machineService = machineService;
            _visionService = visionService;
        }

        public bool IsRunning
        {
            get { return _runningTask != null && !_runningTask.IsCompleted; }
        }

        public event Action<VisionResult> InspectionCompleted;

        public Task StartAsync(PlcAddressConfig plcAddresses)
        {
            if (IsRunning)
            {
                return Task.CompletedTask;
            }

            _cancellationTokenSource = new CancellationTokenSource();
            _runningTask = RunLoopAsync(plcAddresses, _cancellationTokenSource.Token);
            return Task.CompletedTask;
        }

        public void Stop()
        {
            if (_cancellationTokenSource != null)
            {
                _cancellationTokenSource.Cancel();
            }
        }

        private async Task RunLoopAsync(PlcAddressConfig plcAddresses, CancellationToken token)
        {
            bool lastTrigger = false;

            while (!token.IsCancellationRequested)
            {
                try
                {
                    bool trigger = await _machineService.ReadBitAsync(plcAddresses.TriggerCapture);

                    if (trigger && !lastTrigger)
                    {
                        await RunOneCycleAsync(plcAddresses);
                    }

                    lastTrigger = trigger;
                    await Task.Delay(100, token);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    RaiseInspectionCompleted(VisionResult.Ng("Auto error: " + ex.Message));
                    await Task.Delay(500, token);
                }
            }
        }

        private async Task RunOneCycleAsync(PlcAddressConfig plcAddresses)
        {
            await _machineService.WriteBitAsync(plcAddresses.VisionBusy, true);
            await _machineService.WriteBitAsync(plcAddresses.VisionOk, false);
            await _machineService.WriteBitAsync(plcAddresses.VisionNg, false);

            VisionResult result = await _visionService.InspectOnceAsync();

            await _machineService.WriteBitAsync(plcAddresses.VisionOk, result.IsOk);
            await _machineService.WriteBitAsync(plcAddresses.VisionNg, !result.IsOk);
            await _machineService.WriteBitAsync(plcAddresses.VisionBusy, false);

            RaiseInspectionCompleted(result);
        }

        private void RaiseInspectionCompleted(VisionResult result)
        {
            var handler = InspectionCompleted;
            if (handler != null)
            {
                handler(result);
            }
        }
    }
}
