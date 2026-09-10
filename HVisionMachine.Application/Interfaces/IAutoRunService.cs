using System;
using System.Threading.Tasks;
using HVisionMachine.Domain.Models;

namespace HVisionMachine.Application.Interfaces
{
    public interface IAutoRunService
    {
        bool IsRunning { get; }
        event Action<VisionResult> InspectionCompleted;
        Task StartAsync(PlcAddressConfig plcAddresses);
        void Stop();
    }
}
