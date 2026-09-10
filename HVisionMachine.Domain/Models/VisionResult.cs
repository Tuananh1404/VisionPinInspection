using System;
using System.Drawing;

namespace HVisionMachine.Domain.Models
{
    public class VisionResult
    {
        public bool IsOk { get; set; }
        public string Message { get; set; }
        public DateTime InspectedAt { get; set; }
        public Bitmap Image { get; set; }

        public static VisionResult Ok(string message)
        {
            return new VisionResult
            {
                IsOk = true,
                Message = message,
                InspectedAt = DateTime.Now
            };
        }

        public static VisionResult Ng(string message)
        {
            return new VisionResult
            {
                IsOk = false,
                Message = message,
                InspectedAt = DateTime.Now
            };
        }

        public static VisionResult Ok(string message, Bitmap image)
        {
            var result = Ok(message);
            result.Image = image;
            return result;
        }

        public static VisionResult Ng(string message, Bitmap image)
        {
            var result = Ng(message);
            result.Image = image;
            return result;
        }
    }
}
