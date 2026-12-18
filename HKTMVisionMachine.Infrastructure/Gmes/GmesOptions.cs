namespace HKTMVisionMachine.Infrastructure.Gmes
{
    /// <summary>Muc "Gmes" trong appsettings.json. Gia tri mac dinh dung khi file chua co muc nay.</summary>
    public sealed class GmesOptions
    {
        public GmesOptions()
        {
            HostMes = "127.0.0.1";
            PortMes = 40000;
            UseGmes = true;
            ConnectTimeoutMilliseconds = 3000;
        }

        public string HostMes { get; set; }
        public int PortMes { get; set; }
        public bool UseGmes { get; set; }
        public int ConnectTimeoutMilliseconds { get; set; }
    }
}
