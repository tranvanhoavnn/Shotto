# Shotto – Hướng dẫn Build

## Yêu cầu
- Visual Studio 2013 / 2015 / 2017 / 2019 / 2022 (bất kỳ version nào có .NET 4.5)
- Hoặc: .NET Framework 4.5 SDK + MSBuild

## Cài Newtonsoft.Json

Mở **Package Manager Console** trong Visual Studio và chạy:
```
Install-Package Newtonsoft.Json -Version 13.0.3
```

Hoặc nếu dùng NuGet CLI:
```
nuget install Newtonsoft.Json -Version 13.0.3 -OutputDirectory Shotto\packages
```

## Thêm tray icon

App sẽ tự generate icon nếu không có file `tray-icon.ico`. Nếu muốn icon tùy chỉnh:
1. Đặt file `tray-icon.ico` (32x32 hoặc 16x16) vào thư mục `Shotto/Resources/`
2. Trong Visual Studio, set **Build Action = Content** và **Copy to Output Directory = PreserveNewest**

## Build trong Visual Studio

1. Mở `Shotto.sln`
2. Restore NuGet packages (chuột phải Solution → Restore NuGet Packages)
3. Build → Build Solution (Ctrl+Shift+B)
4. Output: `Shotto/bin/Release/Shotto.exe`

## Build bằng MSBuild (command line)

```cmd
nuget restore Shotto.sln
msbuild Shotto.sln /p:Configuration=Release /p:Platform="Any CPU"
```

## Cấu trúc output

```
bin/Release/
├── Shotto.exe
├── Newtonsoft.Json.dll
└── Resources/
    └── tray-icon.ico (nếu có)
```

## Sử dụng

- Chạy `Shotto.exe` → app ẩn vào system tray
- **Left-click** icon tray → toggle cửa sổ chính
- **Right-click** icon tray → menu đầy đủ
- **Ctrl+Shift+S** → chụp toàn màn hình
- **Ctrl+Shift+A** → chụp vùng chọn
- Ảnh chụp mở Editor → crop, copy, hoặc lưu file

## Phím tắt trong Editor

| Phím | Hành động |
|------|-----------|
| Ctrl+C | Copy ảnh đã crop |
| Ctrl+S | Lưu file |
| ESC | Đóng editor |

## Settings

File cài đặt lưu tại:
```
%APPDATA%\Shotto\shotto.settings.json
```

## Tương thích
- Windows 7 / 8 / 8.1 / 10 / 11
- .NET Framework 4.5+
