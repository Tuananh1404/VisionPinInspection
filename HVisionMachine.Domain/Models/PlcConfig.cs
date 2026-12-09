using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HVisionMachine.Domain.Models
{
    public class PlcConfig
    {
        public string IpAddress { get; set; }
        public int Port { get; set; }
        public int CpuType { get; set; }
        public int UnitType { get; set; }
        public int ProtocolType { get; set; }
        public int PacketType { get; set; }
        public int LocalPort { get; set; }
        public int NetworkNumber { get; set; }
        public int StationNumber { get; set; }
        public int SourceNetworkNumber { get; set; }
        public int SourceStationNumber { get; set; }
        public int IoNumber { get; set; }
        public int DestinationIoNumber { get; set; }
        public int UnitNumber { get; set; }
        public int TimeoutMilliseconds { get; set; }
    }
}
