using HVisionMachine.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HVisionMachine.Domain.Models
{
    public class MachineStatus
    {
        public MachineMode Mode { get; set; }
        public ConnectionStatus PlcStatus { get; set; }
        public ConnectionStatus VisionStatus { get; set; }
        public ConnectionStatus RobotStatus { get; set; }
        public string CurrentMessage { get; set; }

    }
}
