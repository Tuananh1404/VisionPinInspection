using HVisionMachine.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HVisionMachine.Domain.Interfaces
{
    public interface IRobotClient
    {
        ConnectionStatus Status { get; }
        Task<bool> ConnectAsync();
        void Disconnect();
    }
}
