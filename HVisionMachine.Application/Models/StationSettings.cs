namespace HVisionMachine.Application.Models
{
    /// <summary>Cac cau hinh tram ma nguoi van hanh sua duoc tren trang Settings.</summary>
    public sealed class StationSettings
    {
        public string MachineName { get; set; }
        public string ModelName { get; set; }
        public string LineNumber { get; set; }
        public string ImagePath { get; set; }
        public string LogPath { get; set; }

        public string PlcIpAddress { get; set; }
        public int PlcPort { get; set; }

        public string RobotIpAddress { get; set; }
        public int RobotPort { get; set; }

        public string CameraIpAddress { get; set; }
        public int CameraPort { get; set; }
        public string NetworkInterfaceIp { get; set; }
        public int TriggerTimeoutMilliseconds { get; set; }
        public string CameraName { get; set; }

        public string GmesHost { get; set; }
        public int GmesPort { get; set; }
        public bool UseGmes { get; set; }
    }
}
