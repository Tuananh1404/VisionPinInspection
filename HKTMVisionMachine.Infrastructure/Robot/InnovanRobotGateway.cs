using System.Threading.Tasks;
using HKTMVisionMachine.Application.Abstractions;
using HKTMVisionMachine.Domain.Enums;

namespace HKTMVisionMachine.Infrastructure.Robot
{
    /// <summary>Chua co giao thuc robot: ConnectAsync chi kiem tra cau hinh roi bao Connected.</summary>
    public class InnovanRobotGateway : IRobotGateway
    {
        private readonly RobotOptions _options;

        public InnovanRobotGateway(RobotOptions options)
        {
            _options = options;
            Status = ConnectionStatus.Disconnected;
        }

        public ConnectionStatus Status { get; private set; }

        public Task<bool> ConnectAsync()
        {
            if (_options == null || string.IsNullOrWhiteSpace(_options.IpAddress) || _options.Port <= 0)
            {
                Status = ConnectionStatus.Error;
                return Task.FromResult(false);
            }

            Status = ConnectionStatus.Connected;
            return Task.FromResult(true);
        }

        public void Disconnect()
        {
            Status = ConnectionStatus.Disconnected;
        }
    }
}
