using System.Drawing;
using System.Windows.Forms;

namespace Shotto.Core
{
    public static class ScreenCapture
    {
        /// <summary>Chụp toàn bộ primary screen.</summary>
        public static Bitmap CaptureFullScreen()
        {
            Rectangle bounds = Screen.PrimaryScreen.Bounds;
            Bitmap bmp = new Bitmap(bounds.Width, bounds.Height,
                System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size,
                    CopyPixelOperation.SourceCopy);
            }
            return bmp;
        }

        /// <summary>Chụp một vùng chỉ định (screen coordinates).</summary>
        public static Bitmap CaptureRegion(Rectangle region)
        {
            if (region.Width <= 0 || region.Height <= 0)
                return null;

            Bitmap bmp = new Bitmap(region.Width, region.Height,
                System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.CopyFromScreen(region.Location, Point.Empty, region.Size,
                    CopyPixelOperation.SourceCopy);
            }
            return bmp;
        }
    }
}
