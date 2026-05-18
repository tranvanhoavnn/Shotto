// Utility để tạo tray-icon.ico nếu cần
// Build riêng hoặc chạy một lần: GenerateIcon.Generate(@"Resources\tray-icon.ico")
// (Không nằm trong build pipeline chính — chỉ là helper)

using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

namespace Shotto.Resources
{
    internal static class GenerateIcon
    {
        public static void Generate(string outputPath)
        {
            using (Bitmap bmp = new Bitmap(32, 32))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                // Camera body
                using (var brush = new SolidBrush(Color.FromArgb(94, 166, 255)))
                    g.FillRectangle(brush, 2, 8, 28, 20);
                // Viewfinder bump
                using (var brush = new SolidBrush(Color.FromArgb(60, 120, 210)))
                    g.FillRectangle(brush, 8, 4, 8, 5);
                // Lens outer
                using (var brush = new SolidBrush(Color.White))
                    g.FillEllipse(brush, 8, 11, 16, 14);
                // Lens inner
                using (var brush = new SolidBrush(Color.FromArgb(30, 80, 160)))
                    g.FillEllipse(brush, 12, 15, 8, 7);
                // Highlight
                using (var brush = new SolidBrush(Color.FromArgb(180, 255, 255, 255)))
                    g.FillEllipse(brush, 13, 16, 3, 2);
                // Flash LED
                using (var brush = new SolidBrush(Color.Yellow))
                    g.FillRectangle(brush, 24, 10, 4, 4);

                bmp.Save(outputPath.Replace(".ico", ".png"), ImageFormat.Png);
            }
        }
    }
}
