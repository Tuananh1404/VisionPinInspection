using System.Threading.Tasks;
using System.Drawing;
using HVisionMachine.Domain.Models;

namespace HVisionMachine.Domain.Interfaces
{
    public interface IVisionProcessor
    {
        Task<VisionResult> InspectAsync(Bitmap image);
    }
}
