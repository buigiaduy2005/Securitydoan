# USB Blocking Agent - Hướng dẫn Cài đặt cho User

## 📦 Gói cài đặt bao gồm:
- `UsbBlockingAgent.exe` - Chương trình chính (không cần cài .NET)
- `appsettings.json` - File cấu hình
- `Install-Service.ps1` - Script cài đặt Windows Service
- `Uninstall-Service.ps1` - Script gỡ cài đặt

---

## 🚀 Hướng dẫn Cài đặt

### Bước 1: Cấu hình kết nối Server

Mở file `appsettings.json` bằng Notepad và sửa:

```json
{
  "ServerUrl": "http://192.168.1.247:5000",
  "AgentId": "agent-pc-001",
  "AgentPassword": "Agent@123",
  "AutoBlockUnknownUsb": true
}
```

**Chỉnh sửa:**
- `ServerUrl`: Địa chỉ server (thay `192.168.1.247` bằng IP server thật)
- `AgentId`: Tên máy tính (ví dụ: `agent-pc-HR-01`, `agent-pc-IT-02`)
- `AgentPassword`: Mật khẩu (giữ nguyên `Agent@123` hoặc hỏi admin)

### Bước 2: Cài đặt Windows Service

1. **Chuột phải** vào file `Install-Service.ps1`
2. Chọn **"Run with PowerShell"**
3. Nếu bị chặn, chạy PowerShell **với quyền Administrator** và gõ:
   ```powershell
   Set-ExecutionPolicy -ExecutionPolicy Bypass -Scope Process -Force
   .\Install-Service.ps1
   ```

### Bước 3: Kiểm tra

Mở **Services** (gõ `services.msc` trong Start Menu):
- Tìm service tên: **USB Blocking Agent - Enterprise Security**
- Trạng thái phải là: **Running**

---

## ✅ Cách hoạt động

1. **Khi cắm USB:**
   - Agent sẽ **CHẶN NGAY LẬP TỨC**
   - Hiện thông báo: *"USB KHÔNG ĐƯỢC PHÉP! Đang chờ Admin phê duyệt..."*
   - Gửi yêu cầu lên server

2. **Admin phê duyệt trên Web:**
   - Admin nhận thông báo real-time
   - Click **Approve** hoặc **Reject**

3. **Sau khi phê duyệt:**
   - Nếu **Approve**: USB được mở khóa, hiện thông báo *"USB được phép"*
   - Nếu **Reject**: USB bị eject, hiện thông báo *"USB bị từ chối"*
   - USB được thêm vào **Whitelist** (lần sau cắm không bị chặn)

---

## 🔧 Quản lý Service

### Xem trạng thái:
```powershell
Get-Service UsbBlockingAgent
```

### Dừng service:
```powershell
Stop-Service UsbBlockingAgent
```

### Khởi động lại:
```powershell
Restart-Service UsbBlockingAgent
```

### Gỡ cài đặt:
Chạy file `Uninstall-Service.ps1` với quyền Administrator

---

## ❓ Troubleshooting

### Service không chạy?
1. Kiểm tra file `appsettings.json` có đúng cú pháp JSON không
2. Kiểm tra kết nối mạng đến server
3. Xem Event Viewer: `eventvwr.msc` → Windows Logs → Application

### USB vẫn hoạt động bình thường?
- Service chưa chạy hoặc chưa cài đặt
- Kiểm tra `AutoBlockUnknownUsb` trong `appsettings.json` phải là `true`

### Không kết nối được server?
- Ping thử: `ping 192.168.1.247`
- Kiểm tra firewall
- Kiểm tra server có đang chạy không

---

## 📞 Liên hệ IT Support

Nếu gặp vấn đề, liên hệ bộ phận IT và cung cấp:
- Tên máy tính
- Nội dung lỗi (chụp màn hình)
- File log (nếu có)
