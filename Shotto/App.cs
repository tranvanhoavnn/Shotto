using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using Shotto.Core;
using Shotto.Forms;
using Shotto.Models;

namespace Shotto
{
    /// <summary>
    /// ApplicationContext chính: quản lý tray icon, hotkeys, lifecycle.
    /// </summary>
    public class App : ApplicationContext
    {
        private NotifyIcon    _trayIcon;
        private MainForm      _mainForm;       // lazy — chỉ tạo khi user mở
        private HotkeyManager _hotkeyManager;
        private AppSettings   _settings;

        private int _hotkeyScreenId = -1;
        private int _hotkeyRegionId = -1;

        public App()
        {
            _settings      = AppSettings.Load();
            _hotkeyManager = new HotkeyManager();

            InitTrayIcon();
            RegisterHotkeys();

            // KHÔNG tạo MainForm ở đây — WinForms sẽ tự hiện form đầu tiên được tạo.
            // Tạo lazy trong ShowMainForm() khi user yêu cầu.
        }

        // ─── Tray Icon ────────────────────────────────────────────────────────

        private void InitTrayIcon()
        {
            _trayIcon = new NotifyIcon
            {
                Text    = "Shotto",
                Visible = true,
                Icon    = GetTrayIcon()
            };

            var menu = new ContextMenuStrip();
            menu.Items.Add("Mở Shotto",       null, (s, e) => ShowMainForm());
            menu.Items.Add("Chụp màn hình",   null, (s, e) => CaptureScreen());
            menu.Items.Add("Chụp vùng chọn",  null, (s, e) => CaptureRegion());
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("⚙ Cài đặt",       null, (s, e) => OpenSettings());
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Thoát",            null, (s, e) => ExitApp());

            _trayIcon.ContextMenuStrip = menu;
            _trayIcon.MouseClick += (s, e) =>
            {
                if (e.Button == MouseButtons.Left)
                    ToggleMainForm();
            };
            _trayIcon.DoubleClick += (s, e) => ShowMainForm();
        }

        private Icon GetTrayIcon()
        {
            try
            {
                string iconPath = System.IO.Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory, "Resources", "tray-icon.ico");
                if (System.IO.File.Exists(iconPath))
                    return new Icon(iconPath);
            }
            catch { }
            return CreateDefaultIcon();
        }

        private Icon CreateDefaultIcon()
        {
            var bmp = new Bitmap(16, 16);
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                using (var b = new SolidBrush(Color.FromArgb(94, 166, 255)))
                    g.FillRectangle(b, 1, 4, 14, 10);
                using (var b = new SolidBrush(Color.White))
                    g.FillEllipse(b, 4, 6, 7, 6);
                using (var b = new SolidBrush(Color.FromArgb(30, 100, 180)))
                    g.FillEllipse(b, 6, 8, 3, 3);
                using (var b = new SolidBrush(Color.FromArgb(94, 166, 255)))
                    g.FillRectangle(b, 4, 2, 4, 3);
            }
            return Icon.FromHandle(bmp.GetHicon());
        }

        // ─── Window management ────────────────────────────────────────────────

        public void ShowMainForm()
        {
            // Lazy init — tránh WinForms tự show form đầu tiên khi khởi động
            if (_mainForm == null || _mainForm.IsDisposed)
                _mainForm = new MainForm(_settings, this);

            _mainForm.Show();
            _mainForm.BringToFront();
            _mainForm.Activate();
        }

        public void HideMainForm()
        {
            _mainForm?.Hide();
        }

        private void ToggleMainForm()
        {
            if (_mainForm == null || _mainForm.IsDisposed || !_mainForm.Visible)
                ShowMainForm();
            else
                HideMainForm();
        }

        // ─── Capture ─────────────────────────────────────────────────────────

        public void CaptureScreen()
        {
            bool wasVisible = _mainForm != null && _mainForm.Visible;
            _mainForm?.Hide();
            Thread.Sleep(150);

            try
            {
                var bmp = ScreenCapture.CaptureFullScreen();
                if (bmp != null) OpenEditor(bmp);
            }
            finally
            {
                if (wasVisible) _mainForm?.Show();
            }
        }

        public void CaptureRegion()
        {
            bool wasVisible = _mainForm != null && _mainForm.Visible;
            _mainForm?.Hide();
            Thread.Sleep(80);

            var overlay = new OverlayForm();
            overlay.CaptureCompleted += bitmap =>
            {
                if (bitmap != null)
                    OpenEditor(bitmap);
                else if (wasVisible)
                    _mainForm?.Show();
            };
            overlay.Show();
        }

        private void OpenEditor(Bitmap bitmap)
        {
            var editor = new EditorForm(bitmap, _settings, this);
            editor.Show();
        }

        // ─── Settings ────────────────────────────────────────────────────────

        public void OpenSettings()
        {
            // ── Suspend hotkeys ─────────────────────────────────────────────
            // Khi Settings mở, tạm dừng xử lý WM_HOTKEY để Ctrl+Shift+S
            // không kích hoạt chụp màn hình trong khi user đang ghi combo mới.
            _hotkeyManager.Suspend();

            try
            {
                using (var form = new SettingsForm(_settings))
                {
                    var result = form.ShowDialog();   // block cho đến khi đóng

                    if (result == DialogResult.OK)
                    {
                        _settings = form.UpdatedSettings;
                        _settings.Save();
                        _mainForm?.UpdateHotkeyDisplay();
                    }
                }
            }
            finally
            {
                // Luôn resume + đăng ký lại hotkeys (dù OK hay Cancel)
                _hotkeyManager.Resume();
                RefreshHotkeys();
            }
        }

        // ─── Hotkeys ─────────────────────────────────────────────────────────

        private void RegisterHotkeys()
        {
            _hotkeyScreenId = _hotkeyManager.Register(_settings.HotkeyScreen, CaptureScreen);
            _hotkeyRegionId = _hotkeyManager.Register(_settings.HotkeyRegion, CaptureRegion);
        }

        public void RefreshHotkeys()
        {
            _hotkeyManager.Unregister(_hotkeyScreenId);
            _hotkeyManager.Unregister(_hotkeyRegionId);
            _hotkeyScreenId = _hotkeyManager.Register(_settings.HotkeyScreen, CaptureScreen);
            _hotkeyRegionId = _hotkeyManager.Register(_settings.HotkeyRegion, CaptureRegion);
        }

        // ─── Notification ────────────────────────────────────────────────────

        public void ShowNotification(string message, int durationMs = 2000)
        {
            if (!_settings.Notifications) return;
            _trayIcon.ShowBalloonTip(durationMs, "Shotto", message, ToolTipIcon.None);
        }

        // ─── Exit ────────────────────────────────────────────────────────────

        public void ExitApp()
        {
            _hotkeyManager?.Dispose();
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
            Application.Exit();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _hotkeyManager?.Dispose();
                _trayIcon?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
