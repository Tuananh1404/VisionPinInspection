namespace HKTMVisionMachine.Infrastructure.Plc
{
    /// <summary>Muc "Plc" trong appsettings.json: tham so ket noi MX Component (ActProgType64).</summary>
    public sealed class MxComponentOptions
    {
        /// <summary>
        /// Tram logic tao trong Communication Settings Utility cua MX Component (vd. 2).
        /// &gt; 0 thi dung ActUtlType64 va bo qua cac tham so UnitType/CpuType/Port... ben duoi.
        /// </summary>
        public int LogicalStationNumber { get; set; }

        /// <summary>IP PLC: dung de ping kiem tra mang (va cho ActProgType64 khi LogicalStationNumber = 0).</summary>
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

        /// <summary>true = bo qua buoc ping truoc khi Open (dung khi mang chan ICMP). Mac dinh false.</summary>
        public bool SkipPingCheck { get; set; }
    }
}
