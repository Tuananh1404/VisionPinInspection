namespace HKTMVisionMachine.Infrastructure.Vision
{
    /// <summary>Muc "Vision" trong appsettings.json: ket noi TCP toi cam bien Keyence IV.</summary>
    public sealed class KeyenceOptions
    {
        public string CameraIpAddress { get; set; }
        public int CameraPort { get; set; }
        public string NetworkInterfaceIp { get; set; }
        public string CameraName { get; set; }
        public int TriggerTimeoutMilliseconds { get; set; }

        /// <summary>Thoi gian toi da cho ket noi TCP; 0 hoac bo trong = 3000 ms.</summary>
        public int ConnectTimeoutMilliseconds { get; set; }

        /// <summary>
        /// Thu muc nhan anh Keyence day qua FTP (Image output -> FTP tren cam bien). Bo trong = khong hien anh.
        /// Cong 8500 chi tra ket qua OK/NG, khong tra anh.
        /// </summary>
        public string ImageFolder { get; set; }

        /// <summary>Thoi gian toi da cho file anh moi xuat hien sau trigger; 0 hoac bo trong = 2000 ms.</summary>
        public int ImageWaitMilliseconds { get; set; }
    }
}
