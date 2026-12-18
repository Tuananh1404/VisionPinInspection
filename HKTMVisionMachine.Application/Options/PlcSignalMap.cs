namespace HKTMVisionMachine.Application.Options
{
    /// <summary>
    /// Dia chi tin hieu handshake giua PLC va PC (doc tu muc "PlcAddresses" trong appsettings.json).
    /// </summary>
    public sealed class PlcSignalMap
    {
        /// <summary>Gia tri ghi vao thanh ghi Result khi OK.</summary>
        public const short ResultOk = 1;

        /// <summary>Gia tri ghi vao thanh ghi Result khi NG hoac loi.</summary>
        public const short ResultNg = 2;

        public string PlcAlive { get; set; }
        public string TriggerCapture { get; set; }
        public string PlcConfirm { get; set; }
        public string LoadModel { get; set; }
        public string BcrSend { get; set; }
        public string LogFileSaveRequest { get; set; }
        public string VisionAlive { get; set; }
        public string VisionReady { get; set; }
        public string VisionTriggerAck { get; set; }
        public string TriggerComplete { get; set; }
        public string LoadModelComplete { get; set; }
        public string BcrReceiveConfirm { get; set; }
        public string LogFileSaveComplete { get; set; }
        public string ModelNumber { get; set; }
        public string BcrCode { get; set; }
        public string Result { get; set; }

        /// <summary>Word PC ghi so model (program Keyence) dang chay sau moi lan doi model thanh cong, vd. D2453.</summary>
        public string CurrentModel { get; set; }
    }
}
