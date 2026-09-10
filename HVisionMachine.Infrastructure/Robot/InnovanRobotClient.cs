using HVisionMachine.Domain.Enums;
using HVisionMachine.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HVisionMachine.Infrastructure.Robot
{
    public class InnovanRobotClient: IRobotClient
    {
        public ConnectionStatus Status { get; private set; }

        public InnovanRobotClient()
        {
            Status = ConnectionStatus.Disconnected;
        }

        public Task<bool> ConnectAsync()
        {
            Status = ConnectionStatus.Connected;
            return Task.FromResult(true);
        }

        public void Disconnect()
        {
            Status = ConnectionStatus.Disconnected;
        }

    }
}
