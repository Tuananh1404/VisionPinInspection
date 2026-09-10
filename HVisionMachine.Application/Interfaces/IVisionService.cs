using System.Drawing;
using System.Threading.Tasks;
using HVisionMachine.Domain.Enums;
using HVisionMachine.Domain.Models;

namespace HVisionMachine.Application.Interfaces
{
    public interface IVisionService
    {
        ConnectionStatus GetStatus();
        Task<bool> ConnectAsync();
        void Disconnect();
        Task<bool> GrabAsync();
        Task<Bitmap> GrabImageAsync();
        Task<VisionResult> InspectOnceAsync();
    }
}
