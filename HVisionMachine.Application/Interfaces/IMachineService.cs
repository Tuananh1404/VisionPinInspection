using HVisionMachine.Domain.Models;
using System.Threading.Tasks;

namespace HVisionMachine.Application.Interfaces
{
    public interface IMachineService
    {
        MachineStatus GetStatus();
        void SetAutoMode();
        void SetManualMode();
        Task ConnectPlcAsync(PlcConfig config);
        void DisconnectPlc();
        Task<bool> ReadBitAsync(string address);
        Task WriteBitAsync(string address, bool value);
        Task<short> ReadWordAsync(string address);
        Task WriteWordAsync(string address, short value);



    }
}
