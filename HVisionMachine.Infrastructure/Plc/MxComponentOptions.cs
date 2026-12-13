namespace HVisionMachine.Infrastructure.Plc
{
    /// <summary>Muc "Plc" trong appsettings.json: tham so ket noi MX Component (ActProgType64).</summary>
    public sealed class MxComponentOptions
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
