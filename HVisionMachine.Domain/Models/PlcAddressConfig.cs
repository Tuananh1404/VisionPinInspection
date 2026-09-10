namespace HVisionMachine.Domain.Models
{
    public class PlcAddressConfig
    {
        public string TriggerCapture { get; set; }
        public string VisionBusy { get; set; }
        public string VisionOk { get; set; }
        public string VisionNg { get; set; }
        public string Reset { get; set; }
    }
}
