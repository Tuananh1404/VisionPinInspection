namespace HVisionMachine.Domain.Models
{
    public class AppSettings
    {
        public SystemConfig System { get; set; }
        public PlcConfig Plc { get; set; }
        public PlcAddressConfig PlcAddresses { get; set; }
        public RobotConfig Robot { get; set; }
        public VisionConfig Vision { get; set; }
    }
}
