namespace HVisionMachine.Domain.Models
{
    public class AppSettings
    {
        public PlcConfig Plc { get; set; }
        public PlcAddressConfig PlcAddresses { get; set; }
        public VisionConfig Vision { get; set; }
    }
}
