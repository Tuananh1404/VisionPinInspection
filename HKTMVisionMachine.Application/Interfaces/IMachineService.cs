using System;
using System.Threading.Tasks;
using HKTMVisionMachine.Domain.Models;

namespace HKTMVisionMachine.Application.Interfaces
{
    /// <summary>Dieu khien may: ket noi PLC, chay/dung Auto, trang thai chung.</summary>
    public interface IMachineService
    {
        event Action<MachineStatus> StatusChanged;

        MachineStatus GetStatus();
        Task<OperationResult> ConnectPlcAsync();

        /// <summary>Ngat PLC theo yeu cau nguoi dung; giam sat se khong tu ket noi lai cho toi khi Connect/INIT/START.</summary>
        void DisconnectPlc();

        /// <summary>
        /// Giam sat PLC nen: ket noi ngay, moi 2 s doc thu mot bit (PlcAlive) de biet con lien lac,
        /// mat lien lac thi dong va tu ket noi lai (gian cach 3 s, 6 s... toi 30 s).
        /// </summary>
        void StartPlcMonitor();

        void StopPlcMonitor();

        /// <summary>
        /// Dong app/tat PC: dung giam sat va Auto, ghi Vision Alive + Ready = 0 (D2450) de PLC biet PC da tat,
        /// roi ngat PLC. Goi nhieu lan khong sao.
        /// </summary>
        void Shutdown();

        /// <summary>Ket noi PLC, ket noi camera roi chay vong lap Auto.</summary>
        Task<OperationResult> StartAutoAsync(IProgress<string> progress);

        OperationResult StopAuto();
    }
}
