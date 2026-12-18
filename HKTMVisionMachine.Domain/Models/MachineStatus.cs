using HKTMVisionMachine.Domain.Enums;

namespace HKTMVisionMachine.Domain.Models
{
    /// <summary>Anh chup trang thai may tai mot thoi diem (khong sua duoc tu ben ngoai).</summary>
    public sealed class MachineStatus
    {
        public MachineStatus(
            MachineMode mode,
            ConnectionStatus plcStatus,
            ConnectionStatus visionStatus,
            ConnectionStatus robotStatus,
            bool isAutoRunning,
            string currentMessage)
        {
            Mode = mode;
            PlcStatus = plcStatus;
            VisionStatus = visionStatus;
            RobotStatus = robotStatus;
            IsAutoRunning = isAutoRunning;
            CurrentMessage = currentMessage;
        }

        public MachineMode Mode { get; }
        public ConnectionStatus PlcStatus { get; }
        public ConnectionStatus VisionStatus { get; }
        public ConnectionStatus RobotStatus { get; }
        public bool IsAutoRunning { get; }
        public string CurrentMessage { get; }
    }
}
