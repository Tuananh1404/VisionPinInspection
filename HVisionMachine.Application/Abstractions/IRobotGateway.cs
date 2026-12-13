using System.Threading.Tasks;
using HVisionMachine.Domain.Enums;

namespace HVisionMachine.Application.Abstractions
{
    /// <summary>Cong giao tiep robot. Infrastructure cai dat.</summary>
    public interface IRobotGateway
    {
        ConnectionStatus Status { get; }
        Task<bool> ConnectAsync();
        void Disconnect();
    }
}
