using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Shotto.Core;

namespace Shotto.Forms
{
    /// <summary>
    /// Fullscreen overlay để chọn vùng chụp.
    ///
    /// Kỹ thuật đúng: chụp screenshot NGAY KHI KHỞI TẠO, dùng làm background.
    /// → Người dùng thấy màn hình thực bên dưới lớp dim, không bị đen.
    /// → Khi chọn xong, crop thẳng từ bitmap background (không cần chụp lại).
    /// </summary>
    public class OverlayForm : Form
    {
        public event Action<Bitmap> CaptureCompleted;

        // Screenshot chụp trước khi overlay hiện
        private Bitmap _background;

        // Selection state
        private bool _selecting;
        private Point _startPt;
        private Point _currentPt;
        private Rectangle _selection;

        // Drawing resources — khởi tạo trong OnLoad, dispose trong OnFormClosed
        private Pen   _borderPen;
        private Font  _sizeFont;
        private SolidBrush _dimBrush;
        private SolidBrush _labelBgBrush;

        public OverlayForm()
        {
            // ── Chụp màn hình TRƯỚC khi form show ──────────────────────────
            _background = ScreenCapture.CaptureFullScreen();

            Rectangle allScreens = SystemInformation.VirtualScreen;

            FormBorderStyle = FormBorderStyle.None;
            Bounds          = allScreens;
            TopMost         = true;
            ShowInTaskbar   = false;
            Cursor          = Cursors.Cross;
            DoubleBuffered  = true;

            // BackColor không quan trọng vì ta tự vẽ toàn bộ trong OnPaint
            BackColor = Color.Black;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            _borderPen   = new Pen(Color.FromArgb(94, 166, 255), 2f);
            _sizeFont    = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            _dimBrush    = new SolidBrush(Color.FromArgb(130, 0, 0, 0));
            _labelBgBrush= new SolidBrush(Color.FromArgb(200, 0, 0, 0));
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Focus();
            Invalidate();
        }

        // ─── Vẽ overlay ──────────────────────────────────────────────────────

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.CompositingMode   = CompositingMode.SourceOver;

            // 1. Vẽ screenshot làm background (người dùng thấy màn hình thực)
            if (_background != null)
                g.DrawImage(_background, new Rectangle(0, 0, Width, Height));

            // 2. Lớp dim + hole-punch
            if (_selecting && _selection.Width > 1 && _selection.Height > 1)
            {
                Rectangle sel = _selection;

                // 4 vùng tối xung quanh selection (không dim vùng được chọn)
                g.FillRectangle(_dimBrush, 0,         0,          Width,              sel.Top);
                g.FillRectangle(_dimBrush, 0,         sel.Top,    sel.Left,           sel.Height);
                g.FillRectangle(_dimBrush, sel.Right, sel.Top,    Width - sel.Right,  sel.Height);
                g.FillRectangle(_dimBrush, 0,         sel.Bottom, Width,              Height - sel.Bottom);

                // Viền selection màu xanh
                g.DrawRectangle(_borderPen, sel.X, sel.Y, sel.Width - 1, sel.Height - 1);

                // 4 góc handles
                DrawCornerHandles(g, sel);

                // Label kích thước
                DrawSizeLabel(g, sel);
            }
            else
            {
                // Chưa kéo → dim toàn màn hình
                g.FillRectangle(_dimBrush, 0, 0, Width, Height);
                DrawHint(g);
            }
        }

        private void DrawCornerHandles(Graphics g, Rectangle sel)
        {
            const int S = 8;
            Point[] pts = {
                new Point(sel.Left,        sel.Top),
                new Point(sel.Right - S,   sel.Top),
                new Point(sel.Left,        sel.Bottom - S),
                new Point(sel.Right - S,   sel.Bottom - S),
            };
            foreach (var pt in pts)
            {
                g.FillRectangle(Brushes.White, pt.X, pt.Y, S, S);
                g.DrawRectangle(_borderPen, pt.X, pt.Y, S - 1, S - 1);
            }
        }

        private void DrawSizeLabel(Graphics g, Rectangle sel)
        {
            string text = $"{sel.Width} × {sel.Height} px";
            SizeF  ts   = g.MeasureString(text, _sizeFont);

            float tx = sel.X + 6;
            float ty = sel.Y - ts.Height - 8;
            if (ty < 4) ty = sel.Y + 6;                        // flip xuống nếu sát mép
            if (tx + ts.Width > Width - 4) tx = Width - ts.Width - 8;

            g.FillRectangle(_labelBgBrush, tx - 5, ty - 3, ts.Width + 10, ts.Height + 6);
            g.DrawString(text, _sizeFont, Brushes.White, tx, ty);
        }

        private void DrawHint(Graphics g)
        {
            string text = "Kéo chuột để chọn vùng chụp     ESC để hủy";
            SizeF  ts   = g.MeasureString(text, _sizeFont);
            float  tx   = (Width  - ts.Width)  / 2f;
            float  ty   = (Height - ts.Height) / 2f;

            g.FillRectangle(_labelBgBrush, tx - 14, ty - 10, ts.Width + 28, ts.Height + 20);
            g.DrawRectangle(_borderPen,    tx - 14, ty - 10, ts.Width + 27, ts.Height + 19);
            g.DrawString(text, _sizeFont, Brushes.White, tx, ty);
        }

        // ─── Mouse ───────────────────────────────────────────────────────────

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                _selecting = true;
                _startPt   = e.Location;
                _currentPt = e.Location;
                _selection = Rectangle.Empty;
                Invalidate();
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (_selecting)
            {
                _currentPt = e.Location;
                _selection = NormalizeRect(_startPt, _currentPt);
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && _selecting)
            {
                _selecting = false;
                _selection = NormalizeRect(_startPt, e.Location);

                if (_selection.Width < 4 || _selection.Height < 4)
                {
                    CaptureCompleted?.Invoke(null);
                    Close();
                    return;
                }

                // Crop thẳng từ background bitmap (không cần chụp lại, không bị dính overlay)
                Bitmap cropped = ImageEncoder.CropBitmap(_background, _selection);
                CaptureCompleted?.Invoke(cropped);
                Close();
            }
        }

        // ─── Keyboard ────────────────────────────────────────────────────────

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape)
            {
                _selecting = false;
                CaptureCompleted?.Invoke(null);
                Close();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        // ─── Cleanup ─────────────────────────────────────────────────────────

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _borderPen?.Dispose();
            _sizeFont?.Dispose();
            _dimBrush?.Dispose();
            _labelBgBrush?.Dispose();
            _background?.Dispose();
            base.OnFormClosed(e);
        }

        // ─── Helper ──────────────────────────────────────────────────────────

        private static Rectangle NormalizeRect(Point p1, Point p2) =>
            new Rectangle(
                Math.Min(p1.X, p2.X),
                Math.Min(p1.Y, p2.Y),
                Math.Abs(p2.X - p1.X),
                Math.Abs(p2.Y - p1.Y));
    }
}
