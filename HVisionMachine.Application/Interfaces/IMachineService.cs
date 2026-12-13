using System;
using System.Threading.Tasks;
using HVisionMachine.Application.Models;

namespace HVisionMachine.Application.Interfaces
{
    /// <summary>Dieu khien may: ket noi PLC, chay/dung Auto, trang thai chung.</summary>
    public interface IMachineService
    {
        event Action<MachineStatus> StatusChanged;

        MachineStatus GetStatus();
        Task<OperationResult> ConnectPlcAsync();
        void DisconnectPlc();

        /// <summary>Ket noi PLC, ket noi camera roi chay vong lap Auto.</summary>
        Task<OperationResult> StartAutoAsync(IProgress<string> progress);

        OperationResult StopAuto();
    }
}
