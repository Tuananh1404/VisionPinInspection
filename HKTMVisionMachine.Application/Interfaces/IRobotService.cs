using System.Threading.Tasks;
using HKTMVisionMachine.Domain.Enums;

namespace HKTMVisionMachine.Application.Interfaces
{
    public interface IRobotService
    {
        ConnectionStatus GetStatus();
        Task<bool> ConnectAsync();
        void Disconnect();
    }
}
