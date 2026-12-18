using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using HKTMVisionMachine.Domain.Models;

namespace HKTMVisionMachine.UI.Helpers
{
    internal static class ImageConversion
    {
        public static BitmapSource ToBitmapSource(ImageFrame frame)
        {
            if (frame == null)
            {
                return null;
            }

            if (frame.IsEncoded)
            {
                return DecodeFile(frame.Pixels);
            }

            var source = BitmapSource.Create(
                frame.Width,
                frame.Height,
                96,
                96,
                ToPixelFormat(frame.Format),
                null,
                frame.Pixels,
                frame.Stride);
            source.Freeze();
            return source;
        }

        /// <summary>Giai ma BMP/JPG/PNG; tra ve null neu file hong hoac chua ghi xong.</summary>
        private static BitmapSource DecodeFile(byte[] data)
        {
            try
            {
                using (var stream = new MemoryStream(data))
                {
                    var image = new BitmapImage();
                    image.BeginInit();
                    image.CacheOption = BitmapCacheOption.OnLoad;
                    image.StreamSource = stream;
                    image.EndInit();
                    image.Freeze();
                    return image;
                }
            }
            catch (System.Exception)
            {
                return null;
            }
        }

        private static PixelFormat ToPixelFormat(ImagePixelFormat format)
        {
            switch (format)
            {
                case ImagePixelFormat.Gray8:
                    return PixelFormats.Gray8;
                case ImagePixelFormat.Bgra32:
                    return PixelFormats.Bgra32;
                default:
                    return PixelFormats.Bgr24;
            }
        }
    }
}
