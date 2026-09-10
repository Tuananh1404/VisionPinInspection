using HVisionMachine.Domain.Enums;
using HVisionMachine.Domain.Interfaces;
using System.Drawing;
using System.Threading.Tasks;

namespace HVisionMachine.Infrastructure.Vision
{
    public class KeyenceVisionClient : IVisionClient
    {
        public ConnectionStatus Status { get; private set; }

        public KeyenceVisionClient()
        {
            Status = ConnectionStatus.Disconnected;
        }

        public Task<bool> ConnectAsync()
        {
            Status = ConnectionStatus.Connected;
            return Task.FromResult(true);
        }

        public void Disconnect()
        {
            Status = ConnectionStatus.Disconnected;
        }

        public Task<bool> GrabAsync()
        {
            bool result = Status == ConnectionStatus.Connected;
            return Task.FromResult(result);
        }

        public Task<Bitmap> GrabImageAsync()
        {
            return Task.FromResult<Bitmap>(null);
        }
    }
}
