<div align="center">

<img src="https://img.shields.io/badge/Platform-Windows-0078D6?style=for-the-badge&logo=windows&logoColor=white"/>
<img src="https://img.shields.io/badge/.NET-8.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white"/>
<img src="https://img.shields.io/badge/License-Free-22C55E?style=for-the-badge"/>
<img src="https://img.shields.io/badge/Release-v5.0-F59E0B?style=for-the-badge"/>

# 📸 Shotto

**Phần mềm chụp màn hình nhẹ, nhanh, miễn phí — dành cho cá nhân và doanh nghiệp**

*Sống yên trong khay hệ thống, sẵn sàng bất cứ lúc nào bạn cần.*

[⬇️ Tải về ngay](#-tải-về) · [✨ Tính năng](#-tính-năng) · [📖 Hướng dẫn](#-hướng-dẫn-sử-dụng) · [🛠 Build từ source](#-build-từ-source-code)

</div>

---

## ✨ Tính năng

| Tính năng | Mô tả |
|---|---|
| 🖥️ **Chụp toàn màn hình** | Chụp toàn bộ màn hình chỉ bằng một phím tắt |
| ✂️ **Chụp vùng chọn** | Kéo chuột chọn vùng bất kỳ với overlay mờ trực quan |
| ✏️ **Cắt & chỉnh sửa** | Editor tích hợp với 8 điểm resize, crop chính xác |
| 📋 **Sao chép nhanh** | Copy ảnh vào clipboard một chạm |
| 💾 **Lưu tự động** | Tự động lưu vào thư mục & định dạng tùy chọn (PNG / JPEG) |
| ⌨️ **Phím tắt toàn cục** | Hoạt động ở bất kỳ ứng dụng nào, tùy chỉnh được |
| 🔔 **Thông báo** | Balloon tip nhẹ nhàng sau khi lưu ảnh |
| 🗂️ **System Tray** | Chạy ngầm, không chiếm taskbar, không làm phiền |
| ⚙️ **Cài đặt đầy đủ** | Thư mục lưu, định dạng, chất lượng JPEG, phím tắt |

---

## 🖼️ Giao diện

<div align="center">

> *Overlay chọn vùng — desktop "đóng băng" để dễ quan sát vùng cần chụp*

> *Editor với 8 điểm resize và thanh công cụ Copy / Save / Cancel*

> *Cài đặt với bố cục card rõ ràng, recorder phím tắt trực quan*

</div>

---

## ⬇️ Tải về

### Cài đặt nhanh (khuyên dùng)

1. Vào trang [**Releases**](https://github.com/tranvanhoavnn/Shotto/releases)
2. Tải file `Shotto.exe` từ phiên bản mới nhất
3. Chạy thẳng — **không cần cài đặt**, không cần .NET riêng

> **Yêu cầu hệ thống:** Windows 10 / 11 (64-bit)

---

## 📖 Hướng dẫn sử dụng

### Khởi động

Sau khi chạy `Shotto.exe`, ứng dụng **ẩn vào system tray** (góc dưới bên phải màn hình). Không có cửa sổ nào hiện ra — đây là thiết kế cố ý để không làm phiền workflow của bạn.

### Phím tắt mặc định

| Phím tắt | Hành động |
|---|---|
| `Ctrl + Shift + S` | Chụp toàn màn hình |
| `Ctrl + Shift + A` | Chụp vùng chọn |

> Có thể thay đổi phím tắt trong **⚙ Cài đặt**.

### Chụp vùng chọn

1. Nhấn `Ctrl + Shift + A` (hoặc chọn từ tray menu)
2. Màn hình chuyển sang chế độ overlay — desktop được "đóng băng"
3. **Kéo chuột** để vẽ vùng chọn
4. Thả chuột → ảnh mở trong Editor
5. Nhấn `ESC` để hủy

### Trong Editor

| Phím / Nút | Hành động |
|---|---|
| Kéo handle (8 điểm) | Resize vùng crop |
| `Ctrl + C` / **Copy** | Sao chép vào clipboard |
| `Ctrl + S` / **Save** | Lưu ảnh |
| `ESC` / **Cancel** | Đóng Editor |

### Menu Tray

Nhấp chuột phải vào icon Shotto trong system tray:

- **Mở Shotto** — mở cửa sổ chính
- **Chụp màn hình** — chụp toàn bộ ngay lập tức
- **Chụp vùng chọn** — mở overlay chọn vùng
- **⚙ Cài đặt** — mở cửa sổ cài đặt
- **Thoát** — đóng ứng dụng

---

## ⚙️ Cài đặt

Mở **⚙ Cài đặt** từ tray menu để tùy chỉnh:

**Lưu ảnh**
- Thư mục lưu mặc định (mặc định: Pictures)
- Định dạng: PNG hoặc JPEG
- Chất lượng JPEG (kéo thanh trượt)
- Bật/tắt tự động lưu khi chụp

**Phím tắt**
- Click vào ô phím tắt → nhấn combo mới → tự động ghi lại
- Nhấn `ESC` để hủy ghi

**Thông báo**
- Bật/tắt balloon tip sau khi lưu ảnh

---

## 🛠 Build từ Source Code

### Yêu cầu

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Windows 10/11 (hoặc cross-compile từ Linux với `EnableWindowsTargeting`)

### Build

```bash
# Clone repo
git clone https://github.com/tranvanhoavnn/Shotto.git
cd Shotto

# Restore dependencies
dotnet restore

# Build debug
dotnet build

# Publish single-file exe (Windows x64)
dotnet publish -c Release -r win-x64 --self-contained true \
  -p:PublishSingleFile=true \
  -p:EnableCompressionInSingleFile=true \
  -p:DebugType=none \
  -o ./publish
```

File output: `publish/Shotto.exe`

### Cấu trúc dự án

```
Shotto/
├── App.cs                    # ApplicationContext — tray, hotkeys, lifecycle
├── Program.cs                # Entry point
├── Shotto.csproj
│
├── Core/
│   ├── HotkeyManager.cs      # Win32 RegisterHotKey + IMessageFilter
│   ├── ScreenCapture.cs      # Graphics.CopyFromScreen
│   └── ImageEncoder.cs       # PNG/JPEG save, crop
│
├── Forms/
│   ├── MainForm.cs           # Cửa sổ chính (borderless, draggable)
│   ├── OverlayForm.cs        # Fullscreen overlay chọn vùng
│   ├── EditorForm.cs         # Editor crop với 8 handles
│   └── SettingsForm.cs       # Cài đặt dạng card
│
├── Models/
│   └── Settings.cs           # AppSettings — JSON persist (%APPDATA%)
│
└── Resources/
    └── tray-icon.ico
```

### Dependencies

- `Newtonsoft.Json` — lưu/đọc cài đặt JSON

---

## 📦 Phiên bản

| Version | Điểm nổi bật |
|---|---|
| v5.0 | Fix: không hiện cửa sổ khi khởi động; hotkey suspension khi Settings mở; lưu phím tắt chính xác |
| v4.0 | Redesign Settings UI dạng card, bố cục 2 cột, recorder phím tắt |
| v3.0 | Fix Editor tự đóng sau khi lưu; hotkey toàn cục ổn định |
| v2.0 | Fix overlay chụp vùng bị đen; cải thiện UX |
| v1.0 | Phiên bản đầu tiên |

---

## 🤝 Đóng góp

Mọi đóng góp đều được chào đón! Nếu bạn phát hiện lỗi hoặc có ý tưởng cải tiến:

1. Fork repo này
2. Tạo branch mới: `git checkout -b feature/ten-tinh-nang`
3. Commit thay đổi: `git commit -m 'Thêm tính năng XYZ'`
4. Push và mở Pull Request

---

## 📄 Giấy phép

Phần mềm **miễn phí** cho cả cá nhân và doanh nghiệp.

---

<div align="center">

Được xây dựng với ❤️ bằng C# · WinForms · .NET 8

**[⬆ Về đầu trang](#-shotto)**

</div>
