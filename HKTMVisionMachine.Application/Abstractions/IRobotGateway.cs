using System.Threading.Tasks;
using HKTMVisionMachine.Domain.Enums;

namespace HKTMVisionMachine.Application.Abstractions
{
    /// <summary>Cong giao tiep robot. Infrastructure cai dat.</summary>
    public interface IRobotGateway
    {
        ConnectionStatus Status { get; }
        Task<bool> ConnectAsync();
        void Disconnect();
    }
}
