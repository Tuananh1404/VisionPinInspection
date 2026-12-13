using System.Threading.Tasks;
using HVisionMachine.Domain.Enums;

namespace HVisionMachine.Application.Interfaces
{
    public interface IRobotService
    {
        ConnectionStatus GetStatus();
        Task<bool> ConnectAsync();
        void Disconnect();
    }
}
