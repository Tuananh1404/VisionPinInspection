using System;
using System.Threading.Tasks;
using HKTMVisionMachine.Domain.Models;

namespace HKTMVisionMachine.Application.Interfaces
{
    /// <summary>Vong lap Auto: cho trigger tu PLC, kiem tra, ghi ket qua ve PLC.</summary>
    public interface IAutoRunService
    {
        /// <summary>Phat ra o moi buoc cua chu ky Auto (tu thread nen).</summary>
        event Action<CycleStepEvent> CycleStepChanged;

        bool IsRunning { get; }
        Task StartAsync();
        void Stop();
    }
}
