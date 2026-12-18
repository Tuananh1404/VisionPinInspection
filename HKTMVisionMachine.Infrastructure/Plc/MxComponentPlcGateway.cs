using System;
using System.Net.NetworkInformation;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using ActProgType64Lib;
using ActUtlType64Lib;
using HKTMVisionMachine.Application.Abstractions;
using HKTMVisionMachine.Domain.Enums;

namespace HKTMVisionMachine.Infrastructure.Plc
{
    /// <summary>
    /// PLC Mitsubishi qua MX Component. Hai che do:
    /// - LogicalStationNumber &gt; 0: dung ActUtlType64 voi tram logic da tao va test OK trong
    ///   Communication Settings Utility (IP, loai CPU, timeout lay tu Utility). Nen dung cach nay.
    /// - LogicalStationNumber = 0: dung ActProgType64, tu gan UnitType/CpuType/Port... tu appsettings.json.
    /// </summary>
    public sealed class MxComponentPlcGateway : IPlcGateway
    {
        private const string LogSource = "PLC";

        private readonly object _syncRoot = new object();
        private readonly MxComponentOptions _options;
        private readonly IAppLogger _logger;
        private object _plc; // IActProgType64 hoac ActUtlType64 (late-bound)
        private volatile ConnectionStatus _status = ConnectionStatus.Disconnected;

        public MxComponentPlcGateway(MxComponentOptions options, IAppLogger logger)
        {
            _options = options;
            _logger = logger;
        }

        public ConnectionStatus Status
        {
            get { return _status; }
            private set { _status = value; }
        }

        /// <summary>
        /// Ping PLC truoc (khong chan UI), chi goi Open() cua MX Component khi PLC tra loi ping.
        /// Open() chay dong bo va co the chan toi ActTimeOut, nen bo qua khi PLC khong co tren mang.
        /// </summary>
        public async Task<bool> ConnectAsync()
        {
            if (_options != null && !_options.SkipPingCheck && !string.IsNullOrWhiteSpace(_options.IpAddress))
            {
                string pingError = await PingAsync(_options.IpAddress.Trim());
                if (pingError != null)
                {
                    lock (_syncRoot)
                    {
                        DisconnectPlcCore();
                        Status = ConnectionStatus.Error;
                    }

                    _logger.Error(LogSource, "PLC " + _options.IpAddress + " not reachable (" + pingError + "). Check cable / IP / PC network card.");
                    return false;
                }
            }

            return Connect();
        }

        private static async Task<string> PingAsync(string ip)
        {
            try
            {
                using (var ping = new Ping())
                {
                    PingReply reply = await ping.SendPingAsync(ip, 1000);
                    return reply.Status == IPStatus.Success ? null : "ping " + reply.Status;
                }
            }
            catch (Exception ex)
            {
                return "ping error: " + ex.Message;
            }
        }

        public void Disconnect()
        {
            bool wasOpen;
            lock (_syncRoot)
            {
                wasOpen = _plc != null;
                DisconnectPlcCore();
                Status = ConnectionStatus.Disconnected;
            }

            if (wasOpen)
            {
                _logger.Info(LogSource, "PLC connection closed");
            }
        }

        /// <summary>
        /// Doc bit. Ho tro bit trong thanh ghi word dang "D2401.0" (bit 0 cua D2401): doc ca word roi tach bit,
        /// theo mapping handshake moi (moi su kien la mot word, moi tin hieu la mot bit).
        /// </summary>
        public Task<bool> ReadBitAsync(string address)
        {
            lock (_syncRoot)
            {
                string word;
                int bit;
                if (TrySplitWordBit(address, out word, out bit))
                {
                    short wordValue;
                    int code = GetDevice(GetConnectedPlc(), word, out wordValue);
                    EnsureSuccess(code, "Read bit", address);
                    return Task.FromResult((wordValue & (1 << bit)) != 0);
                }

                short value;
                int resultCode = GetDevice(GetConnectedPlc(), address, out value);
                EnsureSuccess(resultCode, "Read bit", address);
                return Task.FromResult(value != 0);
            }
        }

        /// <summary>Ghi bit; voi "D2451.1" thi doc word, doi dung bit do roi ghi lai (cac bit khac giu nguyen).</summary>
        public Task WriteBitAsync(string address, bool value)
        {
            lock (_syncRoot)
            {
                string word;
                int bit;
                if (TrySplitWordBit(address, out word, out bit))
                {
                    object plc = GetConnectedPlc();
                    short current;
                    EnsureSuccess(GetDevice(plc, word, out current), "Write bit (read word)", address);
                    int updated = value ? (current | (1 << bit)) : (current & ~(1 << bit));
                    EnsureSuccess(SetDevice(plc, word, unchecked((short)updated)), "Write bit", address);
                    return Task.CompletedTask;
                }

                int resultCode = SetDevice(GetConnectedPlc(), address, value ? (short)1 : (short)0);
                EnsureSuccess(resultCode, "Write bit", address);
                return Task.CompletedTask;
            }
        }

        /// <summary>"D2401.3" -> word "D2401", bit 3 (0..15). Dia chi khong co '.' thi tra false.</summary>
        private static bool TrySplitWordBit(string address, out string word, out int bit)
        {
            word = null;
            bit = -1;
            if (string.IsNullOrWhiteSpace(address))
            {
                return false;
            }

            string trimmed = address.Trim();
            int dot = trimmed.LastIndexOf('.');
            if (dot <= 0 || dot == trimmed.Length - 1)
            {
                return false;
            }

            string bitText = trimmed.Substring(dot + 1);
            int parsed;
            if (!int.TryParse(bitText, System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out parsed)
                || parsed < 0 || parsed > 15)
            {
                throw new ArgumentException("Invalid bit number in PLC address '" + address + "' (use .0 to .F).");
            }

            word = trimmed.Substring(0, dot);
            bit = parsed;
            return true;
        }

        public Task<short> ReadWordAsync(string address)
        {
            lock (_syncRoot)
            {
                short value;
                int resultCode = GetDevice(GetConnectedPlc(), address, out value);
                EnsureSuccess(resultCode, "Read word", address);
                return Task.FromResult(value);
            }
        }

        public Task WriteWordAsync(string address, short value)
        {
            lock (_syncRoot)
            {
                int resultCode = SetDevice(GetConnectedPlc(), address, value);
                EnsureSuccess(resultCode, "Write word", address);
                return Task.CompletedTask;
            }
        }

        private bool Connect()
        {
            if (_options == null || string.IsNullOrWhiteSpace(_options.IpAddress))
            {
                Status = ConnectionStatus.Error;
                _logger.Error(LogSource, "PLC IP address is not configured");
                return false;
            }

            bool useUtl = _options.LogicalStationNumber > 0;
            _logger.Info(LogSource, useUtl
                ? "Connecting to PLC " + _options.IpAddress + " via MX logical station " + _options.LogicalStationNumber + " (ActUtlType64)"
                : "Connecting to PLC at " + _options.IpAddress + ":" + _options.Port + " (ActProgType64)");

            lock (_syncRoot)
            {
                DisconnectPlcCore();
                Status = ConnectionStatus.Connecting;

                object plc = null;
                try
                {
                    string[] candidates = useUtl ? UtlProgIds() : ProgProgIds();
                    string progId;
                    Type comType = FindComType(candidates, out progId);
                    if (comType == null)
                    {
                        Status = ConnectionStatus.Error;
                        _logger.Error(LogSource, "MX Component control not found. Tried ProgID: " + string.Join(", ", candidates)
                            + ". App is " + (Environment.Is64BitProcess ? "64-bit" : "32-bit")
                            + " (64-bit app needs ActUtlType64/ActProgType64, 32-bit app needs ActUtlType/ActProgType).");
                        return false;
                    }

                    _logger.Info(LogSource, "Using MX Component control " + progId
                        + " (" + (Environment.Is64BitProcess ? "64-bit" : "32-bit") + " app)");

                    plc = Activator.CreateInstance(comType);
                    if (useUtl)
                    {
                        // ActUtlWrap (64-bit) khong ho tro IDispatch: phai goi qua interface IActUtlType64
                        var utl = plc as IActUtlType64;
                        if (utl == null)
                        {
                            Status = ConnectionStatus.Error;
                            _logger.Error(LogSource, progId + " does not implement IActUtlType64");
                            return false;
                        }

                        utl.ActLogicalStationNumber = _options.LogicalStationNumber;
                    }
                    else
                    {
                        ConfigureConnection((IActProgType64)plc, _options);
                    }

                    int resultCode = Invoke(plc, "Open");
                    if (resultCode != 0)
                    {
                        Status = ConnectionStatus.Error;
                        _logger.Error(LogSource, "PLC Open failed. MX Component error: 0x" + resultCode.ToString("X8"));
                        return false;
                    }

                    _plc = plc;
                    plc = null;
                    Status = ConnectionStatus.Connected;
                    _logger.Info(LogSource, "PLC connected");
                    return true;
                }
                catch (Exception ex)
                {
                    Status = ConnectionStatus.Error;
                    _logger.Error(LogSource, "PLC connection failed: " + ex.Message);
                    return false;
                }
                finally
                {
                    // Open loi: giai phong doi tuong COM vua tao
                    if (plc != null && Marshal.IsComObject(plc))
                    {
                        Marshal.ReleaseComObject(plc);
                    }
                }
            }
        }

        private static void ConfigureConnection(IActProgType64 plc, MxComponentOptions config)
        {
            plc.ActUnitType = config.UnitType;
            plc.ActProtocolType = config.ProtocolType;
            plc.ActCpuType = config.CpuType;
            plc.ActPacketType = config.PacketType;
            plc.ActHostAddress = config.IpAddress;
            plc.ActDestinationPortNumber = config.Port;
            plc.ActPortNumber = config.LocalPort;
            plc.ActNetworkNumber = config.NetworkNumber;
            plc.ActStationNumber = config.StationNumber;
            plc.ActSourceNetworkNumber = config.SourceNetworkNumber;
            plc.ActSourceStationNumber = config.SourceStationNumber;
            plc.ActIONumber = config.IoNumber;
            plc.ActDestinationIONumber = config.DestinationIoNumber;
            plc.ActUnitNumber = config.UnitNumber;
            plc.ActTimeOut = config.TimeoutMilliseconds;
        }

        private object GetConnectedPlc()
        {
            if (_plc == null || Status != ConnectionStatus.Connected)
            {
                throw new InvalidOperationException("PLC is not connected.");
            }

            return _plc;
        }

        private void DisconnectPlcCore()
        {
            if (_plc == null)
            {
                return;
            }

            try
            {
                Invoke(_plc, "Close");
            }
            catch (Exception ex)
            {
                _logger.Warn(LogSource, "PLC close error: " + ex.Message);
            }
            finally
            {
                if (Marshal.IsComObject(_plc))
                {
                    Marshal.ReleaseComObject(_plc);
                }

                _plc = null;
            }
        }

        /// <summary>
        /// ProgID 64-bit cua MX Component tren may nay la "ActUtlType64.ActUtlWrap" ("ActUtlType64Lib" chi la ten
        /// thu vien kieu). App 32-bit phai dung ban khong co 64. Thu lan luot, dung cai dau tien co dang ky.
        /// </summary>
        private static string[] UtlProgIds()
        {
            return Environment.Is64BitProcess
                ? new[] { "ActUtlType64.ActUtlWrap", "ActUtlType64.ActUtlType64", "ActUtlType64Lib.ActUtlType64" }
                : new[] { "ActUtlType.ActUtlType", "ActUtlTypeLib.ActUtlType", "ActUtlType64.ActUtlType64" };
        }

        private static string[] ProgProgIds()
        {
            return new[] { "ActProgType64.ActProgWrap", "ActProgType64.ActProgType64", "ActProgType64Lib.ActProgType64" };
        }

        private static Type FindComType(string[] progIds, out string found)
        {
            foreach (string id in progIds)
            {
                Type type = Type.GetTypeFromProgID(id, false);
                if (type != null)
                {
                    found = id;
                    return type;
                }
            }

            found = null;
            return null;
        }

        // ---- Goi COM: ActProgType64 co interop kieu manh; ActUtlType64 goi late-bound (khong can them COMReference) ----

        private static int GetDevice(object plc, string address, out short value)
        {
            var prog = plc as IActProgType64;
            if (prog != null)
            {
                return prog.GetDevice2(address, out value);
            }

            var utl = plc as IActUtlType64;
            if (utl != null)
            {
                return utl.GetDevice2(address, out value);
            }

            object[] args = { address, (short)0 };
            var byRef = new ParameterModifier(2);
            byRef[1] = true; // tham so thu 2 la out short
            object result = plc.GetType().InvokeMember(
                "GetDevice2", BindingFlags.InvokeMethod, null, plc, args, new[] { byRef }, null, null);
            value = Convert.ToInt16(args[1]);
            return Convert.ToInt32(result);
        }

        private static int SetDevice(object plc, string address, short value)
        {
            var prog = plc as IActProgType64;
            if (prog != null)
            {
                return prog.SetDevice2(address, value);
            }

            var utl = plc as IActUtlType64;
            if (utl != null)
            {
                return utl.SetDevice2(address, value);
            }

            object result = plc.GetType().InvokeMember(
                "SetDevice2", BindingFlags.InvokeMethod, null, plc, new object[] { address, value });
            return Convert.ToInt32(result);
        }

        private static int Invoke(object plc, string method)
        {
            var prog = plc as IActProgType64;
            if (prog != null)
            {
                return method == "Open" ? prog.Open() : prog.Close();
            }

            var utl = plc as IActUtlType64;
            if (utl != null)
            {
                return method == "Open" ? utl.Open() : utl.Close();
            }

            object result = plc.GetType().InvokeMember(method, BindingFlags.InvokeMethod, null, plc, null);
            return Convert.ToInt32(result);
        }

        private static void SetProperty(object plc, string name, object value)
        {
            plc.GetType().InvokeMember(name, BindingFlags.SetProperty, null, plc, new[] { value });
        }

        private static void EnsureSuccess(int resultCode, string operation, string address)
        {
            if (resultCode != 0)
            {
                throw new InvalidOperationException(
                    operation + " failed for " + address + ". MX Component error: 0x" + resultCode.ToString("X8"));
            }
        }
    }
}
