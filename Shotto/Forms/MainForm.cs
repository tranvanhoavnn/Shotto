using System;
using System.Drawing;
using System.Windows.Forms;
using Shotto.Models;

namespace Shotto.Forms
{
    /// <summary>
    /// Cửa sổ chính không có titlebar, draggable, chỉ ẩn khi đóng.
    /// </summary>
    public class MainForm : Form
    {
        private readonly AppSettings _settings;
        private readonly App _app;

        // Controls
        private Panel _header;
        private Label _titleLabel;
        private Button _closeBtn;
        private Button _btnScreen;
        private Button _btnRegion;
        private Label _lblHotkeyScreen;
        private Label _lblHotkeyRegion;

        // Drag state
        private bool _dragging;
        private Point _dragStart;

        public MainForm(AppSettings settings, App app)
        {
            _settings = settings;
            _app = app;
            BuildUI();
        }

        private void BuildUI()
        {
            // Form settings
            FormBorderStyle = FormBorderStyle.None;
            BackColor = Color.FromArgb(28, 30, 38);
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(340, 220);
            ShowInTaskbar = false;
            TopMost = false;

            // Rounded corners via region (optional subtle effect)
            // Region = Region.FromHrgn(CreateRoundRectRgn(0, 0, Width, Height, 12, 12));

            // ── Header bar ──────────────────────────────────────────────────
            _header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 40,
                BackColor = Color.FromArgb(20, 22, 30),
                Cursor = Cursors.SizeAll
            };

            _titleLabel = new Label
            {
                Text = "  📷 Shotto",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                AutoSize = false,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };

            _closeBtn = new Button
            {
                Text = "✕",
                ForeColor = Color.FromArgb(180, 180, 180),
                BackColor = Color.Transparent,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(36, 36),
                Dock = DockStyle.Right,
                Font = new Font("Segoe UI", 10f),
                Cursor = Cursors.Hand,
                TabStop = false
            };
            _closeBtn.FlatAppearance.BorderSize = 0;
            _closeBtn.FlatAppearance.MouseOverBackColor = Color.FromArgb(200, 50, 50);
            _closeBtn.Click += (s, e) => Hide();

            _header.Controls.Add(_titleLabel);
            _header.Controls.Add(_closeBtn);

            // Drag logic on header
            _header.MouseDown += Header_MouseDown;
            _header.MouseMove += Header_MouseMove;
            _header.MouseUp += Header_MouseUp;
            _titleLabel.MouseDown += Header_MouseDown;
            _titleLabel.MouseMove += Header_MouseMove;
            _titleLabel.MouseUp += Header_MouseUp;

            // ── Body ────────────────────────────────────────────────────────
            var body = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 3,
                Padding = new Padding(16, 12, 16, 12),
                BackColor = Color.Transparent
            };
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            body.RowStyles.Add(new RowStyle(SizeType.Absolute, 20f));
            body.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            body.RowStyles.Add(new RowStyle(SizeType.Absolute, 22f));

            // Title row (empty spacer)
            body.Controls.Add(new Label
            {
                Text = "Chọn chế độ chụp:",
                ForeColor = Color.FromArgb(150, 160, 180),
                Font = new Font("Segoe UI", 8f),
                AutoSize = false,
                Dock = DockStyle.Fill
            }, 0, 0);
            body.SetColumnSpan(body.GetControlFromPosition(0, 0), 2);

            // Screen button
            _btnScreen = CreateCaptureButton("📷", "Toàn màn hình");
            _btnScreen.Click += (s, e) => { Hide(); _app.CaptureScreen(); };

            // Region button
            _btnRegion = CreateCaptureButton("✂", "Vùng chọn");
            _btnRegion.Click += (s, e) => { Hide(); _app.CaptureRegion(); };

            body.Controls.Add(_btnScreen, 0, 1);
            body.Controls.Add(_btnRegion, 1, 1);

            // Hotkey labels
            _lblHotkeyScreen = new Label
            {
                Text = _settings.HotkeyScreen,
                ForeColor = Color.FromArgb(94, 166, 255),
                Font = new Font("Segoe UI", 7.5f),
                TextAlign = ContentAlignment.MiddleCenter,
                AutoSize = false,
                Dock = DockStyle.Fill
            };
            _lblHotkeyRegion = new Label
            {
                Text = _settings.HotkeyRegion,
                ForeColor = Color.FromArgb(94, 166, 255),
                Font = new Font("Segoe UI", 7.5f),
                TextAlign = ContentAlignment.MiddleCenter,
                AutoSize = false,
                Dock = DockStyle.Fill
            };

            body.Controls.Add(_lblHotkeyScreen, 0, 2);
            body.Controls.Add(_lblHotkeyRegion, 1, 2);

            Controls.Add(body);
            Controls.Add(_header);
        }

        private Button CreateCaptureButton(string emoji, string text)
        {
            var btn = new Button
            {
                Text = $"{emoji}\n{text}",
                ForeColor = Color.White,
                BackColor = Color.FromArgb(40, 44, 58),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 11f),
                Dock = DockStyle.Fill,
                Cursor = Cursors.Hand,
                Margin = new Padding(4),
                TextAlign = ContentAlignment.MiddleCenter,
                UseVisualStyleBackColor = false
            };
            btn.FlatAppearance.BorderColor = Color.FromArgb(60, 66, 82);
            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(55, 100, 160);

            return btn;
        }

        // ─── Drag ────────────────────────────────────────────────────────────

        private void Header_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                _dragging = true;
                _dragStart = e.Location;
            }
        }

        private void Header_MouseMove(object sender, MouseEventArgs e)
        {
            if (_dragging)
            {
                Point current = PointToScreen(e.Location);
                Location = new Point(
                    current.X - _dragStart.X,
                    current.Y - _dragStart.Y);
            }
        }

        private void Header_MouseUp(object sender, MouseEventArgs e)
        {
            _dragging = false;
        }

        // ─── Public API ──────────────────────────────────────────────────────

        public void UpdateHotkeyDisplay()
        {
            if (_lblHotkeyScreen != null) _lblHotkeyScreen.Text = _settings.HotkeyScreen;
            if (_lblHotkeyRegion != null) _lblHotkeyRegion.Text = _settings.HotkeyRegion;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
            }
            else
            {
                base.OnFormClosing(e);
            }
        }

        // Override để form có thể drag từ bất kỳ đâu trên background
        protected override void WndProc(ref Message m)
        {
            const int WM_NCHITTEST = 0x84;
            const int HTCLIENT = 1;
            const int HTCAPTION = 2;

            base.WndProc(ref m);

            if (m.Msg == WM_NCHITTEST && (int)m.Result == HTCLIENT)
            {
                Point pos = PointToClient(new Point(m.LParam.ToInt32()));
                if (_header != null && _header.Bounds.Contains(pos))
                    m.Result = (IntPtr)HTCAPTION;
            }
        }
    }
}
