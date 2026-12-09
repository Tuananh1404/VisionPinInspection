using System;
using System.Threading.Tasks;
using ActProgType64Lib;
using HVisionMachine.Domain.Enums;
using HVisionMachine.Domain.Interfaces;
using HVisionMachine.Domain.Models;

namespace HVisionMachine.Infrastructure.Plc
{
    public sealed class MxComponentPlcClient : IPlcClient
    {
        private readonly object _syncRoot = new object();
        private IActProgType64 _plc;

        public ConnectionStatus Status { get; private set; }

        public bool Connect(PlcConfig plcConfig)
        {
            if (plcConfig == null || string.IsNullOrWhiteSpace(plcConfig.IpAddress))
            {
                Status = ConnectionStatus.Error;
                return false;
            }

            lock (_syncRoot)
            {
                DisconnectCore();
                Status = ConnectionStatus.Connecting;

                try
                {
                    var plc = new ActProgType64Class();
                    ConfigureConnection(plc, plcConfig);

                    int resultCode = plc.Open();
                    if (resultCode != 0)
                    {
                        Status = ConnectionStatus.Error;
                        return false;
                    }

                    _plc = plc;
                    Status = ConnectionStatus.Connected;
                    return true;
                }
                catch
                {
                    Status = ConnectionStatus.Error;
                    return false;
                }
            }
        }

        public Task<bool> ConnectAsync(PlcConfig plcConfig)
        {
            return Task.FromResult(Connect(plcConfig));
        }

        public void Disconnect()
        {
            lock (_syncRoot)
            {
                DisconnectCore();
                Status = ConnectionStatus.Disconnected;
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

        private static void ConfigureConnection(IActProgType64 plc, PlcConfig config)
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

        private void DisconnectPLC()
        {
            if (_plc == null)
            {
                return;
            }

            try
            {
                _plc.Close();
            }
            finally
            {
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
