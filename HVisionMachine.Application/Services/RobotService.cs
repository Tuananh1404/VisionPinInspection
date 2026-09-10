using HVisionMachine.Application.Interfaces;
using HVisionMachine.Domain.Enums;
using HVisionMachine.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HVisionMachine.Application.Services
{
    public class RobotService : IRobotService
    {
        private readonly IRobotClient  _robotClient;
        public RobotService(IRobotClient robotClient)
        {
            this._robotClient = robotClient;
        }
        public ConnectionStatus GetStatus()
        {
            return _robotClient.Status;
        }
        public async Task<bool> ConnectAsync()
        {
            return await   _robotClient.ConnectAsync();
        }
        public void Disconnect()
        {
             _robotClient.Disconnect();
        }
    }
}
