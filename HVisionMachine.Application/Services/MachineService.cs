using HVisionMachine.Application.Interfaces;
using HVisionMachine.Domain.Enums;
using HVisionMachine.Domain.Interfaces;
using HVisionMachine.Domain.Models;
using System.Threading.Tasks;

namespace HVisionMachine.Application.Services
{
    public class MachineService : IMachineService
    {
        private readonly IPlcClient _plcClient;
        private readonly MachineStatus _status;

        public MachineService(IPlcClient plcClient)
        {
            _plcClient = plcClient;
            _status = new MachineStatus
            {
                Mode = MachineMode.Manual,
                PlcStatus = _plcClient.Status,
                VisionStatus = ConnectionStatus.Disconnected,
                RobotStatus = ConnectionStatus.Disconnected,
                CurrentMessage = "Machine ready",
            };
        }

        public MachineStatus GetStatus()
        {
            return _status;
        }

        public void SetAutoMode()
        {
            _status.Mode = MachineMode.Auto;
            _status.CurrentMessage = "Machine switched to Auto mode";
        }

        public void SetManualMode()
        {
            _status.Mode = MachineMode.Manual;
            _status.CurrentMessage = "Machine switched to Manual mode";
        }

        public async Task ConnectPlcAsync(PlcConfig config)
        {
            bool result = await _plcClient.ConnectAsync(config);
            _status.PlcStatus = _plcClient.Status;
            _status.CurrentMessage = result ? "PLC connected successfully" : "PLC connection failed";
        }

        public void DisconnectPlc()
        {
            _plcClient.Disconnect();
            _status.PlcStatus = _plcClient.Status;
            _status.CurrentMessage = "PLC disconnected";
        }
        public async Task<bool> ReadBitAsync(string address)
        {
            return await _plcClient.ReadBitAsync(address);
        }

        public async Task WriteBitAsync(string address, bool value)
        {
           await _plcClient.WriteBitAsync(address, value);
        }

        public async Task<short> ReadWordAsync(string address)
        {
            return await _plcClient.ReadWordAsync(address);
        }

        public async Task WriteWordAsync(string address, short value)
        {
            await _plcClient.WriteWordAsync(address, value);
        }
    }
}
