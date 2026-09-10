using HVisionMachine.Domain.Enums;
using HVisionMachine.Domain.Interfaces;
using HVisionMachine.Domain.Models;
using System;
using System.IO;
using System.Net.Sockets;
using System.Threading.Tasks;

namespace HVisionMachine.Infrastructure.Plc
{
    public class MitsubishiMcProtocolClient : IPlcClient
    {
        private readonly object _syncRoot = new object();
        private TcpClient _tcpClient;

        public ConnectionStatus Status { get; private set; }

        public bool Connect(PlcConfig plcConfig)
        {
            try
            {
                Disconnect();

                Status = ConnectionStatus.Connecting;

                _tcpClient = new TcpClient();
                _tcpClient.ReceiveTimeout = 3000;
                _tcpClient.SendTimeout = 3000;
                _tcpClient.Connect(plcConfig.IpAddress, plcConfig.Port);

                Status = ConnectionStatus.Connected;
                return true;
            }
            catch
            {
                Status = ConnectionStatus.Error;
                return false;
            }
        }

        public async Task<bool> ConnectAsync(PlcConfig plcConfig)
        {
            if (plcConfig == null || string.IsNullOrWhiteSpace(plcConfig.IpAddress))
            {
                Status = ConnectionStatus.Error;
                return false;
            }

            TcpClient tcpClient = null;

            try
            {
                Disconnect();

                Status = ConnectionStatus.Connecting;

                tcpClient = new TcpClient();
                tcpClient.ReceiveTimeout = 3000;
                tcpClient.SendTimeout = 3000;

                await tcpClient.ConnectAsync(plcConfig.IpAddress, plcConfig.Port);

                lock (_syncRoot)
                {
                    if (_tcpClient != null)
                    {
                        _tcpClient.Close();
                    }

                    _tcpClient = tcpClient;
                    tcpClient = null;
                }

                Status = ConnectionStatus.Connected;
                return true;
            }
            catch
            {
                Status = ConnectionStatus.Error;
                return false;
            }
            finally
            {
                if (tcpClient != null)
                {
                    tcpClient.Close();
                }
            }
        }

        public void Disconnect()
        {
            lock (_syncRoot)
            {
                if (_tcpClient != null)
                {
                    _tcpClient.Close();
                    _tcpClient = null;
                }
            }

            Status = ConnectionStatus.Disconnected;
        }
        public async Task<bool> ReadBitAsync(string address)
        {
            var device = ParseBitAddress(address);
            var request = BuildReadBitRequest(device.DeviceCode, device.DeviceNumber);
            var response = await SendAndReceiveAsync(request);

            ValidateMcResponse(response);
            if (response.Length < 12)
            {
                throw new IOException("Invalid MC Protocol read response length.");
            }

            return (response[11] & 0x10) == 0x10;
        }

        public async Task WriteBitAsync(string address, bool value)
        {
            var device = ParseBitAddress(address);
            var request = BuildWriteBitRequest(device.DeviceCode, device.DeviceNumber, value);
            var response = await SendAndReceiveAsync(request);

            ValidateMcResponse(response);
        }

        private async Task<byte[]> SendAndReceiveAsync(byte[] request)
        {
            TcpClient tcpClient;

            lock (_syncRoot)
            {
                tcpClient = _tcpClient;
            }

            if (tcpClient == null || !tcpClient.Connected)
            {
                throw new InvalidOperationException("PLC is not connected.");
            }

            var stream = tcpClient.GetStream();
            await stream.WriteAsync(request, 0, request.Length);

            var buffer = new byte[256];
            int length = await stream.ReadAsync(buffer, 0, buffer.Length);

            if (length == 0)
            {
                throw new IOException("PLC closed the connection.");
            }

            var response = new byte[length];
            Array.Copy(buffer, response, length);
            return response;
        }

        private byte[] BuildReadBitRequest(byte deviceCode, int deviceNumber)
        {
            return new byte[]
            {
                0x50, 0x00,             // Subheader: 3E binary request
                0x00,                   // Network number
                0xFF,                   // PLC number
                0xFF, 0x03,             // I/O number
                0x00,                   // Station number
                0x0C, 0x00,             // Request data length
                0x10, 0x00,             // Monitoring timer
                0x01, 0x04,             // Command: batch read
                0x01, 0x00,             // Subcommand: bit units
                (byte)(deviceNumber & 0xFF),
                (byte)((deviceNumber >> 8) & 0xFF),
                (byte)((deviceNumber >> 16) & 0xFF),
                deviceCode,
                0x01, 0x00              // Points: 1
            };
        }

        private void ValidateMcResponse(byte[] response)
        {
            if (response.Length < 11)
            {
                throw new IOException("Invalid MC Protocol response length.");
            }

            int endCode = response[9] | (response[10] << 8);
            if (endCode != 0)
            {
                throw new IOException("PLC returned MC error code: 0x" + endCode.ToString("X4"));
            }
        }

        private BitDeviceAddress ParseBitAddress(string address)
        {
            if (string.IsNullOrWhiteSpace(address))
            {
                throw new ArgumentException("Bit address is empty.", nameof(address));
            }

            address = address.Trim().ToUpperInvariant();

            char device = address[0];
            string numberText = address.Substring(1);

            int deviceNumber;
            if (!int.TryParse(numberText, out deviceNumber))
            {
                throw new ArgumentException("Bit address number is invalid.", nameof(address));
            }

            switch (device)
            {
                case 'M':
                    return new BitDeviceAddress(0x90, deviceNumber);
                case 'X':
                    return new BitDeviceAddress(0x9C, deviceNumber);
                case 'Y':
                    return new BitDeviceAddress(0x9D, deviceNumber);
                case 'B':
                    return new BitDeviceAddress(0x9E, deviceNumber);
                default:
                    throw new NotSupportedException("Unsupported bit device: " + device);
            }
        }

        private class BitDeviceAddress
        {
            public BitDeviceAddress(byte deviceCode, int deviceNumber)
            {
                DeviceCode = deviceCode;
                DeviceNumber = deviceNumber;
            }

            public byte DeviceCode { get; private set; }
            public int DeviceNumber { get; private set; }
        }
        private byte[] BuildWriteBitRequest(byte deviceCode, int deviceNumber, bool value)
        {
            return new byte[]
            {
                0x50, 0x00,
                0x00,
                0xFF,
                0xFF, 0x03,
                0x00,
                0x0D, 0x00,             // Request data length: 13 bytes
                0x10, 0x00,
                0x01, 0x14,             // Command: batch write
                0x01, 0x00,             // Subcommand: bit units
                (byte)(deviceNumber & 0xFF),
                (byte)((deviceNumber >> 8) & 0xFF),
                (byte)((deviceNumber >> 16) & 0xFF),
                deviceCode,
                0x01, 0x00,             // Points: 1
                value ? (byte)0x10 : (byte)0x00
             };
          }
    }
}
