using System;
using System.Threading.Tasks;
using HKTMVisionMachine.Application.Abstractions;
using HKTMVisionMachine.Application.Interfaces;

namespace HKTMVisionMachine.Application.Services
{
    public class PlcDiagnosticsService : IPlcDiagnosticsService
    {
        private const string LogSource = "PLC";

        private readonly IPlcGateway _plc;
        private readonly IAppLogger _logger;

        public PlcDiagnosticsService(IPlcGateway plc, IAppLogger logger)
        {
            _plc = plc;
            _logger = logger;
        }

        public Task<bool> ReadBitAsync(string address)
        {
            EnsureAddress(address);
            return _plc.ReadBitAsync(address.Trim());
        }

        public async Task<bool> WriteBitAsync(string address, bool value)
        {
            EnsureAddress(address);
            _logger.Info(LogSource, "Manual write " + address.Trim() + " = " + (value ? "ON" : "OFF"));
            await _plc.WriteBitAsync(address.Trim(), value);
            return await _plc.ReadBitAsync(address.Trim());
        }

        private static void EnsureAddress(string address)
        {
            if (string.IsNullOrWhiteSpace(address))
            {
                throw new ArgumentException("PLC address is required.", nameof(address));
            }
        }
    }
}
