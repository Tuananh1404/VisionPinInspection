using System.Threading.Tasks;
using HVisionMachine.Domain.Enums;

namespace HVisionMachine.Application.Abstractions
{
    /// <summary>Cong giao tiep PLC. Infrastructure cai dat (vi du MX Component).</summary>
    public interface IPlcGateway
    {
        ConnectionStatus Status { get; }
        Task<bool> ConnectAsync();
        void Disconnect();
        Task<bool> ReadBitAsync(string address);
        Task WriteBitAsync(string address, bool value);
        Task<short> ReadWordAsync(string address);
        Task WriteWordAsync(string address, short value);
    }
}
