using System.Threading.Tasks;
using HKTMVisionMachine.Application.Abstractions;
using HKTMVisionMachine.Application.Interfaces;
using HKTMVisionMachine.Domain.Enums;

namespace HKTMVisionMachine.Application.Services
{
    public class RobotService : IRobotService
    {
        private readonly IRobotGateway _robot;

        public RobotService(IRobotGateway robot)
        {
            _robot = robot;
        }

        public ConnectionStatus GetStatus()
        {
            return _robot.Status;
        }

        public Task<bool> ConnectAsync()
        {
            return _robot.ConnectAsync();
        }

        public void Disconnect()
        {
            _robot.Disconnect();
        }
    }
}
