using HVisionMachine.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HVisionMachine.Application.Interfaces
{
    public interface IRobotService

    {
        ConnectionStatus GetStatus();


        Task<bool> ConnectAsync();

        void Disconnect();
    }
}
