# USB Blocking System - Hướng dẫn Cài đặt

## 📁 Cấu trúc thư mục

```
Installer/
├── Install.ps1          # Script cài đặt (chạy với Admin)
├── Uninstall.ps1        # Script gỡ cài đặt
├── README.md            # File này
├── Service/             # Windows Service files
│   ├── UsbBlockingService.exe
│   └── appsettings.json
└── TrayApp/             # System Tray Application
    └── UsbTrayApp.exe
```

---

## 🚀 Cài đặt

### Bước 1: Cấu hình Server

Trước khi cài, mở file `Service\appsettings.json` và sửa:

```json
{
  "AppSettings": {
    "ServerUrl": "http://192.168.1.247:5000",  // <-- IP Server của bạn
    "AgentId": "agent-pc-001",                  // <-- Đặt tên cho máy này
    "AgentPassword": "Agent@123"
  }
}
```

### Bước 2: Chạy Installer

1. **Chuột phải** vào `Install.ps1`
2. Chọn **"Run with PowerShell"**
3. Nếu bị chặn, mở PowerShell **với quyền Admin** và gõ:

```powershell
Set-ExecutionPolicy -ExecutionPolicy Bypass -Scope Process -Force
.\Install.ps1
```

### Bước 3: Xác nhận

Kiểm tra trong **Services** (`services.msc`):
- Tìm **USB Blocking Service - Enterprise Security**
- Trạng thái: **Running**
- Startup Type: **Automatic**

Kiểm tra **System Tray** (góc dưới bên phải):
- Tìm icon hình khiên 🛡️

---

## ✅ Cách hoạt động

### Khi cắm USB:
1. 🔴 USB bị **CHẶN NGAY LẬP TỨC**
2. 💬 Hiện **thông báo balloon** trên màn hình: "USB BỊ CHẶN - Đang chờ Admin phê duyệt"
3. 📡 Gửi yêu cầu lên **Server** cho Admin duyệt

### Khi Admin Approve:
1. 📡 Server gửi lệnh về máy (real-time qua SignalR)
2. ✅ USB được **MỞ KHÓA**
3. 💬 Hiện thông báo: "USB được phép - Admin đã phê duyệt"
4. 💾 Serial Number được lưu vào **SQLite whitelist**
5. 🔄 Lần sau cắm USB này sẽ **KHÔNG bị chặn**

### Khi Admin Revoke (Thu hồi):
1. 📡 Server gửi lệnh REVOKE
2. ❌ Serial bị **XÓA** khỏi whitelist
3. 🔴 Lần sau cắm USB này sẽ **BỊ CHẶN như mới**

---

## 🔧 Quản lý

### Xem trạng thái Service:
```powershell
Get-Service UsbBlockingService
```

### Khởi động lại Service:
```powershell
Restart-Service UsbBlockingService
```

### Xem logs:
```
C:\ProgramData\UsbBlockingService\logs\
```

### Xem whitelist local:
```
C:\ProgramData\UsbBlockingService\whitelist.db
```

---

## 🗑️ Gỡ cài đặt

Chạy `Uninstall.ps1` với quyền Administrator.

---

## ❓ Troubleshooting

### Service không chạy?
- Kiểm tra Event Viewer: `eventvwr.msc` → Windows Logs → Application
- Kiểm tra file `appsettings.json` có đúng cú pháp JSON không

### Không nhận thông báo?
- Kiểm tra TrayApp có đang chạy trong System Tray không
- Restart TrayApp từ `C:\Program Files\UsbBlocking\TrayApp\UsbTrayApp.exe`

### Không kết nối được Server?
- Ping thử: `ping 192.168.1.247`
- Kiểm tra firewall port 5000
- Hệ thống vẫn **chặn USB** kể cả khi mất mạng (dùng whitelist local)

---

## 📞 Liên hệ IT Support

Nếu gặp vấn đề, liên hệ bộ phận IT và cung cấp:
- Tên máy tính
- Nội dung lỗi (chụp màn hình)
- File log từ `C:\ProgramData\UsbBlockingService\logs\`
