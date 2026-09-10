using HVisionMachine.Domain.Enums;
using HVisionMachine.Domain.Interfaces;
using HVisionMachine.Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HVisionMachine.Infrastructure.Plc
{
    public class FakePlcClient : IPlcClient
    {
        public ConnectionStatus Status { get; private set; }
        private readonly Dictionary<string, bool> _bits = new Dictionary<string, bool>();
        public bool Connect(PlcConfig plcConfig)
        {
            Status = ConnectionStatus.Connected;
            return true;
        }

        public Task<bool> ConnectAsync(PlcConfig plcConfig)
        {
            return Task.FromResult(Connect(plcConfig));
        }

        public void Disconnect()
        {
            Status = ConnectionStatus.Disconnected;

        }
        public Task<bool>ReadBitAsync(string address)
        {
            if (_bits.ContainsKey(address))
            {
                return Task.FromResult(_bits[address]);
            }
            return Task.FromResult(false);
        }
        public Task  WriteBitAsync(string address, bool value)
        {
            _bits[address] = value;
            return Task.CompletedTask;
        }
    }
}
