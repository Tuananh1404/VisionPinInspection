using System;

namespace HVisionMachine.Application.Models
{
    public enum ImagePixelFormat
    {
        Gray8,
        Bgr24,
        Bgra32,

        /// <summary>Pixels la noi dung file anh nen (BMP/JPG/PNG); UI tu giai ma.</summary>
        Encoded
    }

    /// <summary>Anh tho, khong phu thuoc System.Drawing hay WPF. UI tu chuyen sang BitmapSource.</summary>
    public sealed class ImageFrame
    {
        public ImageFrame(byte[] pixels, int width, int height, int stride, ImagePixelFormat format)
        {
            if (pixels == null)
            {
                throw new ArgumentNullException(nameof(pixels));
            }

            Pixels = pixels;
            Width = width;
            Height = height;
            Stride = stride;
            Format = format;
        }

        /// <summary>Anh tu file (vd. Keyence day qua FTP): giu nguyen byte file, kich thuoc do UI doc khi giai ma.</summary>
        public static ImageFrame FromEncoded(byte[] fileBytes)
        {
            return new ImageFrame(fileBytes, 0, 0, 0, ImagePixelFormat.Encoded);
        }

        public bool IsEncoded
        {
            get { return Format == ImagePixelFormat.Encoded; }
        }

        public byte[] Pixels { get; }
        public int Width { get; }
        public int Height { get; }
        public int Stride { get; }
        public ImagePixelFormat Format { get; }
    }
}
