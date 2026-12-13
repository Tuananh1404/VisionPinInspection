using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using ActProgType64Lib;
using HVisionMachine.Application.Abstractions;
using HVisionMachine.Domain.Enums;

namespace HVisionMachine.Infrastructure.Plc
{
    public sealed class MxComponentPlcGateway : IPlcGateway
    {
        private const string LogSource = "PLC";

        private readonly object _syncRoot = new object();
        private readonly MxComponentOptions _options;
        private readonly IAppLogger _logger;
        private IActProgType64 _plc;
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

        public Task<bool> ConnectAsync()
        {
            return Task.FromResult(Connect());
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

        public Task<bool> ReadBitAsync(string address)
        {
            lock (_syncRoot)
            {
                short value;
                int resultCode = GetConnectedPlc().GetDevice2(address, out value);
                EnsureSuccess(resultCode, "Read bit", address);
                return Task.FromResult(value != 0);
            }
        }

        public Task WriteBitAsync(string address, bool value)
        {
            lock (_syncRoot)
            {
                int resultCode = GetConnectedPlc().SetDevice2(address, value ? (short)1 : (short)0);
                EnsureSuccess(resultCode, "Write bit", address);
                return Task.CompletedTask;
            }
        }

        public Task<short> ReadWordAsync(string address)
        {
            lock (_syncRoot)
            {
                short value;
                int resultCode = GetConnectedPlc().GetDevice2(address, out value);
                EnsureSuccess(resultCode, "Read word", address);
                return Task.FromResult(value);
            }
        }

        public Task WriteWordAsync(string address, short value)
        {
            lock (_syncRoot)
            {
                int resultCode = GetConnectedPlc().SetDevice2(address, value);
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

            _logger.Info(LogSource, "Connecting to PLC at " + _options.IpAddress + ":" + _options.Port + " (MX Component)");

            lock (_syncRoot)
            {
                DisconnectPlcCore();
                Status = ConnectionStatus.Connecting;

                IActProgType64 plc = null;
                try
                {
                    Type comType = Type.GetTypeFromProgID("ActProgType64Lib.ActProgType64");
                    if (comType == null)
                    {
                        Status = ConnectionStatus.Error;
                        _logger.Error(LogSource, "MX Component (ActProgType64) is not installed or not registered");
                        return false;
                    }

                    plc = (IActProgType64)Activator.CreateInstance(comType);
                    ConfigureConnection(plc, _options);

                    int resultCode = plc.Open();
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

        private IActProgType64 GetConnectedPlc()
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
                _plc.Close();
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
