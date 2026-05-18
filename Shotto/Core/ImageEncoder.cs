using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;

namespace Shotto.Core
{
    public static class ImageEncoder
    {
        public static void SavePng(Bitmap bitmap, string filePath)
        {
            bitmap.Save(filePath, ImageFormat.Png);
        }

        public static void SaveJpeg(Bitmap bitmap, string filePath, int quality)
        {
            quality = System.Math.Max(1, System.Math.Min(100, quality));

            ImageCodecInfo jpegCodec = ImageCodecInfo.GetImageEncoders()
                .FirstOrDefault(c => c.FormatID == ImageFormat.Jpeg.Guid);

            if (jpegCodec == null)
            {
                bitmap.Save(filePath, ImageFormat.Jpeg);
                return;
            }

            EncoderParameters encoderParams = new EncoderParameters(1);
            encoderParams.Param[0] = new EncoderParameter(Encoder.Quality, (long)quality);
            bitmap.Save(filePath, jpegCodec, encoderParams);
        }

        public static void Save(Bitmap bitmap, string filePath, string format, int jpgQuality = 90)
        {
            if (format?.ToLower() == "jpg" || format?.ToLower() == "jpeg")
                SaveJpeg(bitmap, filePath, jpgQuality);
            else
                SavePng(bitmap, filePath);
        }

        public static Bitmap CropBitmap(Bitmap source, Rectangle cropRect)
        {
            if (cropRect.Width <= 0 || cropRect.Height <= 0)
                return (Bitmap)source.Clone();

            // Clamp to source bounds
            Rectangle src = Rectangle.Intersect(
                new Rectangle(0, 0, source.Width, source.Height),
                cropRect);

            if (src.Width <= 0 || src.Height <= 0)
                return (Bitmap)source.Clone();

            Bitmap result = new Bitmap(src.Width, src.Height, source.PixelFormat);
            using (Graphics g = Graphics.FromImage(result))
            {
                g.DrawImage(source,
                    new Rectangle(0, 0, src.Width, src.Height),
                    src,
                    GraphicsUnit.Pixel);
            }
            return result;
        }
    }
}
