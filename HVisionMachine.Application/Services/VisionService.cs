using System.Drawing;
using System.Threading.Tasks;
using HVisionMachine.Application.Interfaces;
using HVisionMachine.Domain.Enums;
using HVisionMachine.Domain.Interfaces;
using HVisionMachine.Domain.Models;

namespace HVisionMachine.Application.Services
{
    public class VisionService : IVisionService
    {
        private readonly IVisionClient _visionClient;
        private readonly IVisionProcessor _visionProcessor;

        public VisionService(IVisionClient visionClient, IVisionProcessor visionProcessor)
        {
            _visionClient = visionClient;
            _visionProcessor = visionProcessor;
        }

        public ConnectionStatus GetStatus()
        {
            return _visionClient.Status;
        }

        public async Task<bool> ConnectAsync()
        {
            return await _visionClient.ConnectAsync();
        }

        public void Disconnect()
        {
            _visionClient.Disconnect();
        }

        public async Task<bool> GrabAsync()
        {
            return await _visionClient.GrabAsync();
        }

        public async Task<Bitmap> GrabImageAsync()
        {
            return await _visionClient.GrabImageAsync();
        }

        public async Task<VisionResult> InspectOnceAsync()
        {
            if (_visionClient.Status != ConnectionStatus.Connected)
            {
                return VisionResult.Ng("Camera is not connected");
            }

            var image = await _visionClient.GrabImageAsync();
            if (image == null)
            {
                return VisionResult.Ng("Grab image failed");
            }

            return await _visionProcessor.InspectAsync(image);
        }
    }
}
