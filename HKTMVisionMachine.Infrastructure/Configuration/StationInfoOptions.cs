namespace HKTMVisionMachine.Infrastructure.Configuration
{
    /// <summary>Muc "System" trong appsettings.json.</summary>
    public sealed class StationInfoOptions
    {
        public string MachineName { get; set; }
        public string ModelName { get; set; }
        public string LineNumber { get; set; }
        public string ImagePath { get; set; }
        public string LogPath { get; set; }
    }
}
