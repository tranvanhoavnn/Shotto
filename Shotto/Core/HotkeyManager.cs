using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Shotto.Core
{
    /// <summary>
    /// Quản lý global hotkeys.
    ///
    /// Dùng RegisterHotKey(IntPtr.Zero, ...) → WM_HOTKEY đi vào message queue
    /// của thread hiện tại → Application.AddMessageFilter bắt trước khi
    /// đến bất kỳ cửa sổ nào. Đây là cách đáng tin cậy nhất trên .NET 8.
    /// </summary>
    public class HotkeyManager : IDisposable, IMessageFilter
    {
        #region Win32

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private const int    WM_HOTKEY   = 0x0312;
        private const uint   MOD_ALT     = 0x0001;
        private const uint   MOD_CONTROL = 0x0002;
        private const uint   MOD_SHIFT   = 0x0004;
        private const uint   MOD_WIN     = 0x0008;

        #endregion

        private readonly Dictionary<int, Action> _callbacks = new Dictionary<int, Action>();
        private int  _nextId    = 0xC000;   // ID cao để tránh xung đột
        private bool _disposed;
        private bool _suspended;            // khi true: bỏ qua WM_HOTKEY

        public HotkeyManager()
        {
            Application.AddMessageFilter(this);
        }

        // ─── Suspend / Resume ─────────────────────────────────────────────────

        /// <summary>
        /// Tạm dừng xử lý hotkey (dùng khi Settings đang mở để
        /// tránh Ctrl+Shift+S kích hoạt chụp màn hình thay vì ghi combo mới).
        /// </summary>
        public void Suspend()  => _suspended = true;
        public void Resume()   => _suspended = false;

        // ─── IMessageFilter ───────────────────────────────────────────────────

        public bool PreFilterMessage(ref Message m)
        {
            if (_suspended) return false;   // ← không xử lý khi bị tạm dừng

            if (m.Msg == WM_HOTKEY)
            {
                int id = m.WParam.ToInt32();
                if (_callbacks.TryGetValue(id, out Action cb))
                {
                    cb?.Invoke();
                    return true;
                }
            }
            return false;
        }

        // ─── Public API ───────────────────────────────────────────────────────

        /// <summary>
        /// Đăng ký hotkey. Trả về id dùng để Unregister, hoặc -1 nếu thất bại.
        /// hotkeyStr ví dụ: "Ctrl+Shift+S", "Ctrl+Shift+A"
        /// </summary>
        public int Register(string hotkeyStr, Action callback)
        {
            if (!TryParse(hotkeyStr, out uint modifiers, out uint vk))
                return -1;

            int id = _nextId++;

            // hWnd = IntPtr.Zero → đăng ký cho thread hiện tại (không cần cửa sổ riêng)
            if (!RegisterHotKey(IntPtr.Zero, id, modifiers, vk))
                return -1;

            _callbacks[id] = callback;
            return id;
        }

        public void Unregister(int id)
        {
            if (id <= 0) return;
            UnregisterHotKey(IntPtr.Zero, id);
            _callbacks.Remove(id);
        }

        public void UnregisterAll()
        {
            foreach (int id in _callbacks.Keys)
                UnregisterHotKey(IntPtr.Zero, id);
            _callbacks.Clear();
        }

        // ─── Parse "Ctrl+Shift+S" → (modifiers, vk) ─────────────────────────

        public static bool TryParse(string hotkeyStr, out uint modifiers, out uint vk)
        {
            modifiers = 0;
            vk = 0;
            if (string.IsNullOrWhiteSpace(hotkeyStr)) return false;

            string[] parts = hotkeyStr.Split('+');
            Keys keyCode = Keys.None;

            foreach (string part in parts)
            {
                string p = part.Trim().ToUpperInvariant();
                switch (p)
                {
                    case "CTRL":
                    case "CONTROL": modifiers |= MOD_CONTROL; break;
                    case "SHIFT":   modifiers |= MOD_SHIFT;   break;
                    case "ALT":     modifiers |= MOD_ALT;     break;
                    case "WIN":
                    case "WINDOWS": modifiers |= MOD_WIN;     break;
                    default:
                        // Thử parse tên phím, ví dụ "S" → Keys.S
                        if (Enum.TryParse(p, ignoreCase: true, out Keys k))
                            keyCode = k;
                        else
                            return false;
                        break;
                }
            }

            if (keyCode == Keys.None) return false;
            vk = (uint)keyCode;
            return true;
        }

        // ─── Dispose ─────────────────────────────────────────────────────────

        public void Dispose()
        {
            if (!_disposed)
            {
                Application.RemoveMessageFilter(this);
                UnregisterAll();
                _disposed = true;
            }
        }
    }
}
