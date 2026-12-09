

using HVisionMachine.Domain.Enums;
using HVisionMachine.Domain.Models;
using System.Threading.Tasks;

namespace HVisionMachine.Domain.Interfaces
{
    public interface IPlcClient
    {
        ConnectionStatus Status { get; }
        bool Connect(PlcConfig plcConfig);
        void Disconnect();
        Task<bool> ConnectAsync(PlcConfig plcConfig);
        Task<bool>ReadBitAsync(string address);
        Task WriteBitAsync(string address, bool value);
        Task<short> ReadWordAsync(string address);
        Task WriteWordAsync(string address, short value);

    }
}
