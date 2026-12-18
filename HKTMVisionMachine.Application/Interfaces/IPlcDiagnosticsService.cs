using System.Threading.Tasks;

namespace HKTMVisionMachine.Application.Interfaces
{
    /// <summary>Doc/ghi bit PLC bang tay cho trang PLC (bao tri), tach khoi luong chay may.</summary>
    public interface IPlcDiagnosticsService
    {
        Task<bool> ReadBitAsync(string address);
        Task<bool> WriteBitAsync(string address, bool value);
    }
}
