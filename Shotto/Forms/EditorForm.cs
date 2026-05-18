using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;
using Shotto.Core;
using Shotto.Models;

namespace Shotto.Forms
{
    /// <summary>
    /// Editor: hiển thị ảnh, crop tool với 8 handles, toolbar Copy/Save/Cancel.
    /// </summary>
    public class EditorForm : Form
    {
        private readonly Bitmap _sourceImage;
        private readonly AppSettings _settings;
        private readonly App _app;

        // Canvas
        private Panel _canvas;
        private Rectangle _cropRect;       // trong image coordinates
        private Rectangle _imageRect;      // vị trí ảnh trong canvas

        // Handle drag
        private const int HANDLE_SIZE = 10;
        private int _activeHandle = -1;   // 0-7: tl tc tr ml mr bl bc br
        private Point _dragStart;
        private Rectangle _cropAtDragStart;

        // Toast
        private Form _toast;
        private System.Windows.Forms.Timer _toastTimer;

        public EditorForm(Bitmap image, AppSettings settings, App app)
        {
            _sourceImage = image;
            _settings = settings;
            _app = app;
            _cropRect = new Rectangle(0, 0, image.Width, image.Height);

            BuildUI();
            FitToImage();
        }

        private void BuildUI()
        {
            FormBorderStyle = FormBorderStyle.None;
            BackColor = Color.FromArgb(22, 24, 32);
            ShowInTaskbar = true;
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Shotto – Editor";
            KeyPreview = true;
            DoubleBuffered = true;

            // ── Toolbar ─────────────────────────────────────────────────────
            var toolbar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 46,
                BackColor = Color.FromArgb(18, 20, 28),
                Padding = new Padding(8, 6, 8, 6)
            };

            var btnCopy = MakeToolBtn("📋 Copy", Color.FromArgb(40, 100, 180));
            btnCopy.Click += (s, e) => CopyToClipboard();

            var btnSave = MakeToolBtn("💾 Save", Color.FromArgb(40, 140, 80));
            btnSave.Click += (s, e) => SaveFile();

            var btnCancel = MakeToolBtn("✕ Hủy", Color.FromArgb(100, 40, 40));
            btnCancel.Click += (s, e) => Close();

            var lblTitle = new Label
            {
                Text = "Shotto Editor – kéo handle để crop",
                ForeColor = Color.FromArgb(140, 150, 170),
                Font = new Font("Segoe UI", 8.5f),
                AutoSize = false,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };

            // Size info label
            var lblSize = new Label
            {
                Name = "lblSize",
                Text = $"{_sourceImage.Width} × {_sourceImage.Height}",
                ForeColor = Color.FromArgb(94, 166, 255),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleRight
            };

            var flow = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 4, 0, 0)
            };
            flow.Controls.Add(lblSize);
            flow.Controls.Add(new Label { Width = 12, BackColor = Color.Transparent });
            flow.Controls.Add(btnCopy);
            flow.Controls.Add(btnSave);
            flow.Controls.Add(btnCancel);

            toolbar.Controls.Add(lblTitle);
            toolbar.Controls.Add(flow);

            // ── Canvas (custom-drawn) ────────────────────────────────────────
            _canvas = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(14, 16, 22)
            };
            _canvas.Paint += Canvas_Paint;
            _canvas.MouseDown += Canvas_MouseDown;
            _canvas.MouseMove += Canvas_MouseMove;
            _canvas.MouseUp += Canvas_MouseUp;
            _canvas.Resize += (s, e) => { FitToImage(); _canvas.Invalidate(); };

            Controls.Add(_canvas);
            Controls.Add(toolbar);

            // ── Keyboard shortcuts ───────────────────────────────────────────
            KeyDown += (s, e) =>
            {
                if (e.Control && e.KeyCode == Keys.C) { CopyToClipboard(); e.Handled = true; }
                else if (e.Control && e.KeyCode == Keys.S) { SaveFile(); e.Handled = true; }
                else if (e.KeyCode == Keys.Escape) Close();
            };
        }

        private Button MakeToolBtn(string text, Color color)
        {
            var btn = new Button
            {
                Text = text,
                ForeColor = Color.White,
                BackColor = color,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9f),
                Size = new Size(80, 30),
                Cursor = Cursors.Hand,
                Margin = new Padding(3, 0, 3, 0)
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        private void FitToImage()
        {
            if (_canvas == null || _sourceImage == null) return;

            Rectangle screen = Screen.PrimaryScreen.WorkingArea;
            int maxW = (int)(screen.Width * 0.9);
            int maxH = (int)(screen.Height * 0.9) - 50;

            float scaleX = (float)maxW / _sourceImage.Width;
            float scaleY = (float)maxH / _sourceImage.Height;
            float scale = Math.Min(1f, Math.Min(scaleX, scaleY));

            int imgW = (int)(_sourceImage.Width * scale);
            int imgH = (int)(_sourceImage.Height * scale);

            // Center image in canvas
            int cx = (_canvas.Width > imgW) ? (_canvas.Width - imgW) / 2 : 0;
            int cy = (_canvas.Height > imgH) ? (_canvas.Height - imgH) / 2 : 0;
            _imageRect = new Rectangle(cx, cy, imgW, imgH);

            // Adjust form size if needed
            int formW = Math.Max(imgW + 20, 480);
            int formH = Math.Max(imgH + 70, 300);
            if (formW <= maxW + 20 && formH <= maxH + 70)
                Size = new Size(Math.Min(formW, maxW + 20), Math.Min(formH, maxH + 70));

            _canvas.Invalidate();
        }

        // ─── Canvas rendering ─────────────────────────────────────────────────

        private void Canvas_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;

            if (_sourceImage == null || _imageRect.Width == 0) return;

            // Draw image
            g.DrawImage(_sourceImage, _imageRect);

            // Convert crop rect (image coords) → canvas coords
            Rectangle canvasCrop = ImageToCanvas(_cropRect);

            // Dim regions outside crop
            using (SolidBrush dimBrush = new SolidBrush(Color.FromArgb(140, 0, 0, 0)))
            {
                // Top
                if (canvasCrop.Top > _imageRect.Top)
                    g.FillRectangle(dimBrush, _imageRect.Left, _imageRect.Top,
                        _imageRect.Width, canvasCrop.Top - _imageRect.Top);
                // Bottom
                if (canvasCrop.Bottom < _imageRect.Bottom)
                    g.FillRectangle(dimBrush, _imageRect.Left, canvasCrop.Bottom,
                        _imageRect.Width, _imageRect.Bottom - canvasCrop.Bottom);
                // Left
                if (canvasCrop.Left > _imageRect.Left)
                    g.FillRectangle(dimBrush, _imageRect.Left, canvasCrop.Top,
                        canvasCrop.Left - _imageRect.Left, canvasCrop.Height);
                // Right
                if (canvasCrop.Right < _imageRect.Right)
                    g.FillRectangle(dimBrush, canvasCrop.Right, canvasCrop.Top,
                        _imageRect.Right - canvasCrop.Right, canvasCrop.Height);
            }

            // Border
            using (Pen borderPen = new Pen(Color.FromArgb(94, 166, 255), 2f))
            {
                g.DrawRectangle(borderPen, canvasCrop.X, canvasCrop.Y,
                    canvasCrop.Width - 1, canvasCrop.Height - 1);
            }

            // Draw 8 handles
            DrawHandles(g, canvasCrop);

            // Size label inside crop
            string sizeText = $"{_cropRect.Width} × {_cropRect.Height}";
            using (Font f = new Font("Segoe UI", 8.5f, FontStyle.Bold))
            {
                SizeF ts = g.MeasureString(sizeText, f);
                float tx = canvasCrop.X + (canvasCrop.Width - ts.Width) / 2f;
                float ty = canvasCrop.Y + canvasCrop.Height - ts.Height - 6;
                if (ty < canvasCrop.Y) ty = canvasCrop.Y + 2;
                g.FillRectangle(new SolidBrush(Color.FromArgb(160, 0, 0, 0)),
                    tx - 4, ty - 1, ts.Width + 8, ts.Height + 2);
                g.DrawString(sizeText, f, Brushes.White, tx, ty);
            }

            // Update size label in toolbar
            var lbl = FindSizeLabel();
            if (lbl != null) lbl.Text = sizeText;
        }

        private Label FindSizeLabel()
        {
            foreach (Control c in Controls)
                if (c is Panel p)
                    foreach (Control cc in p.Controls)
                        if (cc is FlowLayoutPanel fp)
                            foreach (Control fc in fp.Controls)
                                if (fc is Label l && l.Name == "lblSize")
                                    return l;
            return null;
        }

        private void DrawHandles(Graphics g, Rectangle r)
        {
            Point[] centers = GetHandleCenters(r);
            foreach (Point pt in centers)
            {
                Rectangle hr = new Rectangle(pt.X - HANDLE_SIZE / 2, pt.Y - HANDLE_SIZE / 2,
                    HANDLE_SIZE, HANDLE_SIZE);
                g.FillRectangle(Brushes.White, hr);
                using (Pen p = new Pen(Color.FromArgb(94, 166, 255), 1.5f))
                    g.DrawRectangle(p, hr);
            }
        }

        // Handle order: 0=tl 1=tc 2=tr 3=ml 4=mr 5=bl 6=bc 7=br
        private Point[] GetHandleCenters(Rectangle r)
        {
            int mx = r.Left + r.Width / 2;
            int my = r.Top + r.Height / 2;
            return new Point[]
            {
                new Point(r.Left, r.Top),
                new Point(mx, r.Top),
                new Point(r.Right, r.Top),
                new Point(r.Left, my),
                new Point(r.Right, my),
                new Point(r.Left, r.Bottom),
                new Point(mx, r.Bottom),
                new Point(r.Right, r.Bottom)
            };
        }

        private int HitTest(Point canvasPt)
        {
            Rectangle canvasCrop = ImageToCanvas(_cropRect);
            Point[] centers = GetHandleCenters(canvasCrop);
            int hs = HANDLE_SIZE + 4;
            for (int i = 0; i < centers.Length; i++)
            {
                Rectangle hr = new Rectangle(centers[i].X - hs / 2, centers[i].Y - hs / 2, hs, hs);
                if (hr.Contains(canvasPt)) return i;
            }
            return -1;
        }

        // ─── Handle drag ──────────────────────────────────────────────────────

        private void Canvas_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                _activeHandle = HitTest(e.Location);
                if (_activeHandle >= 0)
                {
                    _dragStart = e.Location;
                    _cropAtDragStart = _cropRect;
                    _canvas.Capture = true;
                }
            }
        }

        private void Canvas_MouseMove(object sender, MouseEventArgs e)
        {
            // Update cursor
            int hit = HitTest(e.Location);
            switch (hit)
            {
                case 0: case 7: _canvas.Cursor = Cursors.SizeNWSE; break;
                case 2: case 5: _canvas.Cursor = Cursors.SizeNESW; break;
                case 1: case 6: _canvas.Cursor = Cursors.SizeNS; break;
                case 3: case 4: _canvas.Cursor = Cursors.SizeWE; break;
                default: _canvas.Cursor = Cursors.Default; break;
            }

            if (_activeHandle < 0 || e.Button != MouseButtons.Left) return;

            // Delta in image coords
            float scaleX = (float)_sourceImage.Width / _imageRect.Width;
            float scaleY = (float)_sourceImage.Height / _imageRect.Height;
            int dx = (int)((e.X - _dragStart.X) * scaleX);
            int dy = (int)((e.Y - _dragStart.Y) * scaleY);

            Rectangle r = _cropAtDragStart;
            int x = r.X, y = r.Y, w = r.Width, h = r.Height;

            switch (_activeHandle)
            {
                case 0: x += dx; y += dy; w -= dx; h -= dy; break; // tl
                case 1: y += dy; h -= dy; break;                    // tc
                case 2: y += dy; w += dx; h -= dy; break;           // tr
                case 3: x += dx; w -= dx; break;                    // ml
                case 4: w += dx; break;                             // mr
                case 5: x += dx; w -= dx; h += dy; break;           // bl
                case 6: h += dy; break;                             // bc
                case 7: w += dx; h += dy; break;                    // br
            }

            // Clamp
            x = Math.Max(0, Math.Min(x, _sourceImage.Width - 4));
            y = Math.Max(0, Math.Min(y, _sourceImage.Height - 4));
            w = Math.Max(4, Math.Min(w, _sourceImage.Width - x));
            h = Math.Max(4, Math.Min(h, _sourceImage.Height - y));

            _cropRect = new Rectangle(x, y, w, h);
            _canvas.Invalidate();
        }

        private void Canvas_MouseUp(object sender, MouseEventArgs e)
        {
            _activeHandle = -1;
            _canvas.Capture = false;
        }

        // ─── Coordinate helpers ───────────────────────────────────────────────

        private Rectangle ImageToCanvas(Rectangle r)
        {
            if (_imageRect.Width == 0 || _sourceImage.Width == 0)
                return Rectangle.Empty;
            float sx = (float)_imageRect.Width / _sourceImage.Width;
            float sy = (float)_imageRect.Height / _sourceImage.Height;
            return new Rectangle(
                _imageRect.X + (int)(r.X * sx),
                _imageRect.Y + (int)(r.Y * sy),
                (int)(r.Width * sx),
                (int)(r.Height * sy));
        }

        // ─── Actions ─────────────────────────────────────────────────────────

        private Bitmap GetCroppedBitmap()
        {
            return ImageEncoder.CropBitmap(_sourceImage, _cropRect);
        }

        private void CopyToClipboard()
        {
            using (Bitmap cropped = GetCroppedBitmap())
            {
                if (ClipboardHelper.CopyImage(cropped))
                {
                    ShowToast("Đã copy ảnh vào clipboard!");
                    _app.ShowNotification("Đã copy ảnh vào clipboard!");
                }
            }
        }

        private void SaveFile()
        {
            if (_settings.AutoSave)
            {
                string folder   = _settings.GetEffectiveSaveFolder();
                string fileName = _settings.GenerateFileName();
                string fullPath = Path.Combine(folder, fileName);
                using (Bitmap cropped = GetCroppedBitmap())
                    ImageEncoder.Save(cropped, fullPath, _settings.Format, _settings.JpgQuality);

                _app.ShowNotification($"Đã lưu: {fullPath}");
                // Đóng editor sau khi lưu xong
                Close();
            }
            else
            {
                using (SaveFileDialog dlg = new SaveFileDialog())
                {
                    dlg.Title            = "Lưu ảnh";
                    dlg.InitialDirectory = _settings.GetEffectiveSaveFolder();
                    dlg.FileName         = _settings.GenerateFileName();
                    dlg.Filter           = _settings.Format == "jpg"
                        ? "JPEG Image (*.jpg)|*.jpg|PNG Image (*.png)|*.png|All Files|*.*"
                        : "PNG Image (*.png)|*.png|JPEG Image (*.jpg)|*.jpg|All Files|*.*";

                    if (dlg.ShowDialog(this) == DialogResult.OK)
                    {
                        string ext = Path.GetExtension(dlg.FileName).TrimStart('.').ToLower();
                        using (Bitmap cropped = GetCroppedBitmap())
                            ImageEncoder.Save(cropped, dlg.FileName, ext, _settings.JpgQuality);

                        _app.ShowNotification($"Đã lưu: {dlg.FileName}");
                        // Đóng editor sau khi lưu xong
                        Close();
                    }
                    // Nếu user bấm Cancel → không làm gì, giữ editor mở
                }
            }
        }

        // ─── Toast notification ───────────────────────────────────────────────

        private void ShowToast(string message)
        {
            _toast?.Close();
            _toastTimer?.Stop();

            _toast = new Form
            {
                FormBorderStyle = FormBorderStyle.None,
                BackColor = Color.FromArgb(30, 35, 50),
                TopMost = true,
                ShowInTaskbar = false,
                StartPosition = FormStartPosition.Manual,
                Opacity = 0.92,
                AutoSize = false
            };

            var lbl = new Label
            {
                Text = message,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10f),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Fill
            };
            _toast.Controls.Add(lbl);
            _toast.Size = new Size(320, 42);

            // Position near bottom-center of this form
            Rectangle myBounds = Bounds;
            _toast.Location = new Point(
                myBounds.X + (myBounds.Width - _toast.Width) / 2,
                myBounds.Bottom - 60);

            _toast.Show(this);

            _toastTimer = new System.Windows.Forms.Timer { Interval = 2500 };
            _toastTimer.Tick += (s, e) =>
            {
                _toastTimer.Stop();
                _toast?.Close();
                _toast = null;
            };
            _toastTimer.Start();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _toast?.Close();
            _toastTimer?.Stop();
            _sourceImage?.Dispose();
            base.OnFormClosed(e);
        }

        // Draggable form (WndProc trick)
        protected override void WndProc(ref Message m)
        {
            const int WM_NCHITTEST = 0x84;
            const int HTCLIENT = 1;
            const int HTCAPTION = 2;
            base.WndProc(ref m);
            if (m.Msg == WM_NCHITTEST && (int)m.Result == HTCLIENT)
            {
                // Allow dragging from canvas top area (when no handle active)
                Point pos = PointToClient(new Point(m.LParam.ToInt32()));
                // Allow drag from top 46px (toolbar)
                if (pos.Y < 46)
                    m.Result = (IntPtr)HTCAPTION;
            }
        }
    }
}
