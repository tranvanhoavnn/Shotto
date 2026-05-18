using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Shotto.Core;
using Shotto.Models;

namespace Shotto.Forms
{
    /// <summary>
    /// Settings UI với thiết kế card layout: mỗi nhóm nằm trong một khung
    /// có header strip + border, các control canh 2 cột nhất quán.
    /// </summary>
    public class SettingsForm : Form
    {
        private readonly AppSettings _original;
        public AppSettings UpdatedSettings { get; private set; }

        // Controls
        private TextBox     _txtHotkeyScreen;
        private TextBox     _txtHotkeyRegion;
        private TextBox     _txtSaveFolder;
        private RadioButton _rbPng;
        private RadioButton _rbJpg;
        private TrackBar    _trackQuality;
        private Label       _lblQualityVal;
        private Panel       _rowQuality;
        private CheckBox    _chkAutoSave;
        private CheckBox    _chkNotify;

        // Hotkey recording
        private TextBox _activeBox;

        // Layout constants
        private const int FORM_W   = 500;
        private const int MARGIN   = 18;
        private const int CARD_W   = FORM_W - MARGIN * 2;  // 464
        private const int COL1_W   = 148;  // label column
        private const int GAP      = 8;
        private const int ROW_H    = 34;
        private const int CARD_GAP = 10;

        // Colors
        private static readonly Color BgForm     = Color.FromArgb(22, 24, 32);
        private static readonly Color BgCard     = Color.FromArgb(30, 33, 44);
        private static readonly Color BgHeader   = Color.FromArgb(38, 42, 56);
        private static readonly Color BorderClr  = Color.FromArgb(52, 58, 78);
        private static readonly Color AccentBlue = Color.FromArgb(94, 166, 255);
        private static readonly Color LabelClr   = Color.FromArgb(148, 158, 178);
        private static readonly Color InputBg    = Color.FromArgb(40, 44, 58);

        public SettingsForm(AppSettings settings)
        {
            _original = settings;
            UpdatedSettings = CloneSettings(settings);
            BuildUI();
            PopulateUI();
        }

        // ─── Main UI builder ──────────────────────────────────────────────────

        private void BuildUI()
        {
            Text            = "Cài đặt – Shotto";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition   = FormStartPosition.CenterScreen;
            BackColor       = BgForm;
            ForeColor       = Color.White;
            Font            = new Font("Segoe UI", 9.5f);
            KeyPreview      = true;
            ShowInTaskbar   = false;

            // ── Custom title bar ──────────────────────────────────────────────
            var titleBar = new Panel
            {
                Dock      = DockStyle.Top,
                Height    = 44,
                BackColor = Color.FromArgb(18, 20, 28)
            };

            var titleLabel = new Label
            {
                Text      = "  ⚙  Cài đặt Shotto",
                ForeColor = Color.White,
                Font      = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                Dock      = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoSize  = false
            };

            var closeBtn = new Button
            {
                Text      = "✕",
                ForeColor = Color.FromArgb(160, 160, 170),
                BackColor = Color.Transparent,
                FlatStyle = FlatStyle.Flat,
                Size      = new Size(44, 44),
                Dock      = DockStyle.Right,
                Cursor    = Cursors.Hand,
                TabStop   = false
            };
            closeBtn.FlatAppearance.BorderSize = 0;
            closeBtn.FlatAppearance.MouseOverBackColor = Color.FromArgb(180, 50, 50);
            closeBtn.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            titleBar.Controls.Add(titleLabel);
            titleBar.Controls.Add(closeBtn);

            // Drag titlebar
            bool dragging = false; Point dragPt = Point.Empty;
            titleLabel.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) { dragging = true; dragPt = e.Location; } };
            titleLabel.MouseMove += (s, e) => { if (dragging) Location = new Point(Location.X + e.X - dragPt.X, Location.Y + e.Y - dragPt.Y); };
            titleLabel.MouseUp   += (s, e) => dragging = false;

            // Bottom separator line on titlebar
            titleBar.Paint += (s, e) =>
                e.Graphics.DrawLine(new Pen(BorderClr, 1), 0, titleBar.Height - 1, titleBar.Width, titleBar.Height - 1);

            // ── Scrollable body ───────────────────────────────────────────────
            var scroll = new Panel
            {
                Dock        = DockStyle.Fill,
                AutoScroll  = true,
                BackColor   = Color.Transparent,
                Padding     = new Padding(MARGIN, MARGIN, MARGIN, MARGIN)
            };

            // ── Xây các card ─────────────────────────────────────────────────
            int y = MARGIN;

            // Card 1: Phím tắt
            var cardHotkey = BuildCard("⌨   Phím tắt");
            int cy = CardContentTop();

            AddRow2Col(cardHotkey, "Chụp màn hình:", cy, out var rowScreen);
            _txtHotkeyScreen = MakeHotkeyBox(); rowScreen.Controls.Add(_txtHotkeyScreen);
            cy += ROW_H + 6;

            AddRow2Col(cardHotkey, "Chụp vùng chọn:", cy, out var rowRegion);
            _txtHotkeyRegion = MakeHotkeyBox(); rowRegion.Controls.Add(_txtHotkeyRegion);
            cy += ROW_H + 6;

            // hint text dưới card
            AddHint(cardHotkey, "Click vào ô  →  nhấn tổ hợp phím  →  ESC để hủy", cy);
            cy += 22;

            SetCardHeight(cardHotkey, cy + 10);
            cardHotkey.Top = y;
            y += cardHotkey.Height + CARD_GAP;

            // Card 2: Thư mục lưu
            cy = CardContentTop();
            var cardFolder = BuildCard("📂   Thư mục lưu");

            var lblFolder = MakeLabel("Thư mục:"); lblFolder.Top = cy + 6;
            var rowFolder = MakeRowPanel(cy);
            _txtSaveFolder = new TextBox
            {
                Width       = CARD_W - COL1_W - GAP - 52 - 6,
                Height      = 28,
                BackColor   = InputBg,
                ForeColor   = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Font        = new Font("Segoe UI", 8.5f)
            };
            var btnBrowse = new Button
            {
                Text      = "…",
                Width     = 48,
                Height    = 28,
                BackColor = Color.FromArgb(55, 60, 80),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor    = Cursors.Hand
            };
            btnBrowse.FlatAppearance.BorderSize = 1;
            btnBrowse.FlatAppearance.BorderColor = BorderClr;
            btnBrowse.Click += BrowseFolder_Click;
            _txtSaveFolder.Left = 0;
            _txtSaveFolder.Top  = 0;
            btnBrowse.Left      = _txtSaveFolder.Width + 6;
            btnBrowse.Top       = 0;
            rowFolder.Controls.Add(_txtSaveFolder);
            rowFolder.Controls.Add(btnBrowse);
            rowFolder.Width  = _txtSaveFolder.Width + 6 + btnBrowse.Width;
            rowFolder.Height = 28;

            cardFolder.Controls.Add(lblFolder);
            cardFolder.Controls.Add(rowFolder);
            lblFolder.Left  = GAP; rowFolder.Left = GAP + COL1_W + GAP;
            cy += ROW_H;

            AddHint(cardFolder, "Để trống → lưu vào thư mục Ảnh (Pictures) mặc định", cy);
            cy += 22;
            SetCardHeight(cardFolder, cy + 10);
            cardFolder.Top = y;
            y += cardFolder.Height + CARD_GAP;

            // Card 3: Định dạng ảnh
            cy = CardContentTop();
            var cardFormat = BuildCard("🖼   Định dạng ảnh");

            AddRow2Col(cardFormat, "Định dạng:", cy, out var rowFmt);
            _rbPng = MakeRadio("PNG  (không mất chất lượng)"); _rbPng.Left = 0; _rbPng.Top = 6;
            _rbJpg = MakeRadio("JPEG");                         _rbJpg.Left = 200; _rbJpg.Top = 6;
            _rbPng.CheckedChanged += (s, e) => { _rowQuality.Visible = _rbJpg.Checked; };
            rowFmt.Controls.Add(_rbPng); rowFmt.Controls.Add(_rbJpg);
            cy += ROW_H + 2;

            // JPG quality row (ẩn khi PNG)
            _rowQuality = MakeRowPanel(cy);
            _rowQuality.Visible = false;
            var lblQKey = MakeLabel("Chất lượng JPEG:"); lblQKey.Left = 0; lblQKey.Top = 8;
            _trackQuality = new TrackBar
            {
                Left = COL1_W + GAP, Top = 2, Width = 160, Height = 30,
                Minimum = 1, Maximum = 100, TickFrequency = 10,
                BackColor = BgCard
            };
            _lblQualityVal = new Label
            {
                Left = COL1_W + GAP + 166, Top = 8,
                Width = 36, Height = 22, AutoSize = false,
                ForeColor = AccentBlue,
                Font      = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft
            };
            _trackQuality.ValueChanged += (s, e) => _lblQualityVal.Text = _trackQuality.Value + "%";
            _rowQuality.Height = 34;
            _rowQuality.Width  = CARD_W - GAP * 2;
            _rowQuality.Controls.Add(lblQKey);
            _rowQuality.Controls.Add(_trackQuality);
            _rowQuality.Controls.Add(_lblQualityVal);
            cardFormat.Controls.Add(_rowQuality);
            cy += 38;

            SetCardHeight(cardFormat, cy + 10);
            cardFormat.Top = y;
            y += cardFormat.Height + CARD_GAP;

            // Card 4: Tùy chọn
            cy = CardContentTop();
            var cardOpts = BuildCard("⚙   Tùy chọn");
            _chkAutoSave = MakeCheck("Tự động lưu file (không hiện hộp thoại Save)");
            _chkAutoSave.Left = GAP; _chkAutoSave.Top = cy;
            cy += 32;
            _chkNotify = MakeCheck("Hiện thông báo khi copy / lưu thành công");
            _chkNotify.Left = GAP; _chkNotify.Top = cy;
            cy += 32;
            SetCardHeight(cardOpts, cy + 10);
            cardOpts.Controls.Add(_chkAutoSave);
            cardOpts.Controls.Add(_chkNotify);
            cardOpts.Top = y;
            y += cardOpts.Height + CARD_GAP + 4;

            // ── Nút Save / Cancel ─────────────────────────────────────────────
            var btnRow = new Panel
            {
                Left      = MARGIN,
                Top       = y,
                Width     = CARD_W,
                Height    = 38,
                BackColor = Color.Transparent
            };

            var btnOk = new Button
            {
                Text      = "💾  Lưu cài đặt",
                Width     = 140,
                Height    = 36,
                BackColor = Color.FromArgb(36, 112, 200),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor    = Cursors.Hand,
                Font      = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };
            btnOk.FlatAppearance.BorderSize = 0;
            btnOk.FlatAppearance.MouseOverBackColor = Color.FromArgb(50, 130, 220);
            btnOk.Left = 0;
            btnOk.Click += BtnOk_Click;

            var btnCancel = new Button
            {
                Text      = "Hủy",
                Width     = 80,
                Height    = 36,
                BackColor = Color.FromArgb(50, 54, 70),
                ForeColor = Color.FromArgb(180, 190, 200),
                FlatStyle = FlatStyle.Flat,
                Cursor    = Cursors.Hand
            };
            btnCancel.FlatAppearance.BorderSize = 1;
            btnCancel.FlatAppearance.BorderColor = BorderClr;
            btnCancel.Left = 148;
            btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            btnRow.Controls.Add(btnOk);
            btnRow.Controls.Add(btnCancel);

            y += 38 + MARGIN;

            // Thêm tất cả vào scroll
            scroll.Controls.Add(cardHotkey);
            scroll.Controls.Add(cardFolder);
            scroll.Controls.Add(cardFormat);
            scroll.Controls.Add(cardOpts);
            scroll.Controls.Add(btnRow);

            // Wire Enter/Leave hotkey boxes
            foreach (var box in new[] { _txtHotkeyScreen, _txtHotkeyRegion })
            {
                box.Enter += (s, e) => ActivateBox((TextBox)s);
                box.Click  += (s, e) => ActivateBox((TextBox)s);
                box.Leave  += (s, e) => { if (_activeBox == s) DeactivateBox(restoreOld: false); };
            }

            // Form size = titlebar + cards + btn + margins
            int formH = 44 + y + MARGIN;
            Size = new Size(FORM_W, Math.Min(formH, Screen.PrimaryScreen.WorkingArea.Height - 80));

            Controls.Add(scroll);
            Controls.Add(titleBar);

            // Border around whole form
            Paint += (s, e) =>
                e.Graphics.DrawRectangle(new Pen(BorderClr, 1), 0, 0, Width - 1, Height - 1);
        }

        // ─── Card builder ─────────────────────────────────────────────────────

        /// <summary>Tạo một card panel với header strip và border.</summary>
        private Panel BuildCard(string title)
        {
            var card = new Panel
            {
                Left      = MARGIN,
                Width     = CARD_W,
                BackColor = BgCard
            };

            // Header strip
            var header = new Panel
            {
                Left      = 0,
                Top       = 0,
                Width     = CARD_W,
                Height    = 28,
                BackColor = BgHeader
            };
            var headerLabel = new Label
            {
                Text      = title,
                ForeColor = AccentBlue,
                Font      = new Font("Segoe UI", 9f, FontStyle.Bold),
                Dock      = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding   = new Padding(10, 0, 0, 0),
                AutoSize  = false
            };
            header.Controls.Add(headerLabel);
            card.Controls.Add(header);

            // Border drawing
            card.Paint += (s, e) =>
            {
                var g = e.Graphics;
                using (var pen = new Pen(BorderClr, 1))
                    g.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
                // Header bottom separator
                g.DrawLine(new Pen(BorderClr, 1), 0, 27, card.Width, 27);
            };

            return card;
        }

        private static int CardContentTop() => 28 + 10;  // after header + top padding

        private static void SetCardHeight(Panel card, int contentBottom)
        {
            card.Height = contentBottom;
        }

        // ─── Row helpers ─────────────────────────────────────────────────────

        /// <summary>Thêm row 2 cột (Label | Control) vào card, trả về Panel bên phải.</summary>
        private void AddRow2Col(Panel card, string labelText, int y, out Panel rightPanel)
        {
            var lbl = new Label
            {
                Text      = labelText,
                Left      = GAP,
                Top       = y,
                Width     = COL1_W,
                Height    = ROW_H,
                ForeColor = LabelClr,
                TextAlign = ContentAlignment.MiddleRight,
                AutoSize  = false
            };
            rightPanel = new Panel
            {
                Left      = GAP + COL1_W + GAP,
                Top       = y,
                Width     = CARD_W - GAP - COL1_W - GAP - GAP,
                Height    = ROW_H,
                BackColor = Color.Transparent
            };
            card.Controls.Add(lbl);
            card.Controls.Add(rightPanel);
        }

        private Panel MakeRowPanel(int y)
        {
            return new Panel
            {
                Left      = GAP + COL1_W + GAP,
                Top       = y,
                BackColor = Color.Transparent
            };
        }

        private Label MakeLabel(string text)
        {
            return new Label
            {
                Text      = text,
                Width     = COL1_W,
                Height    = ROW_H,
                ForeColor = LabelClr,
                TextAlign = ContentAlignment.MiddleRight,
                AutoSize  = false
            };
        }

        private void AddHint(Panel card, string text, int y)
        {
            card.Controls.Add(new Label
            {
                Text      = text,
                Left      = GAP + COL1_W + GAP,
                Top       = y,
                Width     = CARD_W - GAP - COL1_W - GAP * 2,
                Height    = 18,
                ForeColor = Color.FromArgb(80, 90, 110),
                Font      = new Font("Segoe UI", 7.5f, FontStyle.Italic),
                AutoSize  = false
            });
        }

        // ─── Control factories ────────────────────────────────────────────────

        private TextBox MakeHotkeyBox()
        {
            return new TextBox
            {
                Width       = 200,
                Height      = 28,
                Top         = (ROW_H - 28) / 2,
                ReadOnly    = true,
                BackColor   = InputBg,
                ForeColor   = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Font        = new Font("Consolas", 10f),
                Cursor      = Cursors.Hand,
                TabStop     = true
            };
        }

        private RadioButton MakeRadio(string text)
        {
            return new RadioButton
            {
                Text      = text,
                ForeColor = Color.White,
                AutoSize  = true,
                Top       = (ROW_H - 20) / 2
            };
        }

        private CheckBox MakeCheck(string text)
        {
            return new CheckBox
            {
                Text      = text,
                ForeColor = Color.White,
                AutoSize  = true,
                Cursor    = Cursors.Hand
            };
        }

        // ─── Populate ─────────────────────────────────────────────────────────

        private void PopulateUI()
        {
            _txtHotkeyScreen.Text = _original.HotkeyScreen;
            _txtHotkeyRegion.Text = _original.HotkeyRegion;
            _txtSaveFolder.Text   = _original.SaveFolder;
            _rbPng.Checked        = _original.Format != "jpg";
            _rbJpg.Checked        = _original.Format == "jpg";
            _trackQuality.Value   = Math.Max(1, Math.Min(100, _original.JpgQuality));
            _lblQualityVal.Text   = _original.JpgQuality + "%";
            _rowQuality.Visible   = _rbJpg.Checked;
            _chkAutoSave.Checked  = _original.AutoSave;
            _chkNotify.Checked    = _original.Notifications;
        }

        // ─── Hotkey recording (KeyPreview at form level) ───────────────────────

        private void ActivateBox(TextBox box)
        {
            _activeBox        = box;
            box.Text          = "Nhấn tổ hợp phím…";
            box.BackColor     = Color.FromArgb(18, 50, 85);
            box.ForeColor     = AccentBlue;
        }

        private void DeactivateBox(bool restoreOld)
        {
            if (_activeBox == null) return;
            if (restoreOld)
                _activeBox.Text = _activeBox == _txtHotkeyScreen
                    ? _original.HotkeyScreen : _original.HotkeyRegion;
            _activeBox.BackColor = InputBg;
            _activeBox.ForeColor = Color.White;
            _activeBox = null;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (_activeBox != null)
            {
                e.SuppressKeyPress = true;
                e.Handled = true;

                if (e.KeyCode == Keys.Escape) { DeactivateBox(restoreOld: true); return; }

                // Wait for a real key (not just modifier)
                if (e.KeyCode == Keys.ControlKey || e.KeyCode == Keys.ShiftKey ||
                    e.KeyCode == Keys.Menu || e.KeyCode == Keys.LWin || e.KeyCode == Keys.RWin)
                    return;

                string combo = BuildCombo(e);
                if (string.IsNullOrEmpty(combo)) return;

                if (HotkeyManager.TryParse(combo, out _, out _))
                {
                    var box = _activeBox;
                    box.Text      = combo;
                    box.BackColor = Color.FromArgb(18, 65, 28);
                    box.ForeColor = Color.FromArgb(80, 220, 120);
                    _activeBox = null;

                    // Fade back to normal after 500ms
                    var t = new System.Windows.Forms.Timer { Interval = 500 };
                    t.Tick += (s, _) => { t.Stop(); box.BackColor = InputBg; box.ForeColor = Color.White; };
                    t.Start();
                }
                else
                {
                    _activeBox.Text      = "⚠  Cần Ctrl / Alt + phím";
                    _activeBox.BackColor = Color.FromArgb(65, 20, 18);
                    _activeBox.ForeColor = Color.FromArgb(220, 100, 80);
                }
                return;
            }

            // Không đang record
            if (e.KeyCode == Keys.Escape && !e.Alt && !e.Shift && !e.Control)
            { DialogResult = DialogResult.Cancel; Close(); e.Handled = true; return; }

            base.OnKeyDown(e);
        }

        private static string BuildCombo(KeyEventArgs e)
        {
            var p = new List<string>();
            if (e.Control) p.Add("Ctrl");
            if (e.Alt)     p.Add("Alt");
            if (e.Shift)   p.Add("Shift");
            Keys k = e.KeyCode;
            if (k == Keys.ControlKey || k == Keys.ShiftKey || k == Keys.Menu) return "";
            p.Add(k.ToString());
            return string.Join("+", p);
        }

        // ─── Events ───────────────────────────────────────────────────────────

        private void BrowseFolder_Click(object sender, EventArgs e)
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = "Chọn thư mục lưu ảnh";
                if (!string.IsNullOrEmpty(_txtSaveFolder.Text))
                    dlg.SelectedPath = _txtSaveFolder.Text;
                if (dlg.ShowDialog() == DialogResult.OK)
                    _txtSaveFolder.Text = dlg.SelectedPath;
            }
        }

        private void BtnOk_Click(object sender, EventArgs e)
        {
            if (_activeBox != null) DeactivateBox(restoreOld: false);

            string screen = _txtHotkeyScreen.Text;
            string region = _txtHotkeyRegion.Text;
            if (!HotkeyManager.TryParse(screen, out _, out _)) screen = _original.HotkeyScreen;
            if (!HotkeyManager.TryParse(region, out _, out _)) region = _original.HotkeyRegion;

            UpdatedSettings.HotkeyScreen  = screen;
            UpdatedSettings.HotkeyRegion  = region;
            UpdatedSettings.SaveFolder    = _txtSaveFolder.Text;
            UpdatedSettings.Format        = _rbJpg.Checked ? "jpg" : "png";
            UpdatedSettings.JpgQuality    = _trackQuality.Value;
            UpdatedSettings.AutoSave      = _chkAutoSave.Checked;
            UpdatedSettings.Notifications = _chkNotify.Checked;
            DialogResult = DialogResult.OK;
            Close();
        }

        // ─── Helpers ──────────────────────────────────────────────────────────

        private static AppSettings CloneSettings(AppSettings s) => new AppSettings
        {
            HotkeyScreen  = s.HotkeyScreen,
            HotkeyRegion  = s.HotkeyRegion,
            SaveFolder    = s.SaveFolder,
            Format        = s.Format,
            JpgQuality    = s.JpgQuality,
            AutoSave      = s.AutoSave,
            Notifications = s.Notifications
        };
    }
}
