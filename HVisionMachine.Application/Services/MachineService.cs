using System;
using System.Threading.Tasks;
using HVisionMachine.Application.Abstractions;
using HVisionMachine.Application.Interfaces;
using HVisionMachine.Application.Models;
using HVisionMachine.Domain.Enums;

namespace HVisionMachine.Application.Services
{
    public class MachineService : IMachineService
    {
        private const string LogSource = "MACHINE";

        private readonly IPlcGateway _plc;
        private readonly IVisionSensor _visionSensor;
        private readonly IRobotGateway _robot;
        private readonly IAutoRunService _autoRunService;
        private readonly IAppLogger _logger;
        private MachineMode _mode = MachineMode.Manual;
        private string _message = "Machine ready";

        public MachineService(
            IPlcGateway plc,
            IVisionSensor visionSensor,
            IRobotGateway robot,
            IAutoRunService autoRunService,
            IAppLogger logger)
        {
            _plc = plc;
            _visionSensor = visionSensor;
            _robot = robot;
            _autoRunService = autoRunService;
            _logger = logger;
        }

        public event Action<MachineStatus> StatusChanged;

        public MachineStatus GetStatus()
        {
            return new MachineStatus(
                _mode,
                _plc.Status,
                _visionSensor.Status,
                _robot.Status,
                _autoRunService.IsRunning,
                _message);
        }

        public async Task<OperationResult> ConnectPlcAsync()
        {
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

            _plc.Disconnect();
            Report(OperationResult.Success("PLC disconnected"));
        }

        public async Task<OperationResult> StartAutoAsync(IProgress<string> progress)
        {
            if (_autoRunService.IsRunning)
            {
                return Report(OperationResult.Success("Auto running - waiting for PLC trigger"));
            }

            Notify(progress, "Connecting PLC...");
            if (!await _plc.ConnectAsync())
            {
                return Report(OperationResult.Failure("PLC connection failed"));
            }

            Notify(progress, "Connecting Keyence camera...");
            if (!await _visionSensor.ConnectAsync())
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
