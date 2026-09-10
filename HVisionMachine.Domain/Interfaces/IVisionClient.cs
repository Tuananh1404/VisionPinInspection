using System.Drawing;
using System.Threading.Tasks;
using HVisionMachine.Domain.Enums;

namespace HVisionMachine.Domain.Interfaces
{
    public interface IVisionClient
    {
        ConnectionStatus Status { get; }
        Task<bool> ConnectAsync();
        void Disconnect();
        Task<bool> GrabAsync();
        Task<Bitmap> GrabImageAsync();
    }
}
