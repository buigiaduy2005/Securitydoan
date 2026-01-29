# USB Blocking System - Hướng dẫn Deploy lên Ubuntu Server

## Yêu cầu Server
- Ubuntu Server (20.04 hoặc 22.04)
- Docker & Docker Compose đã cài đặt
- MongoDB đang chạy trong Docker tại `192.168.1.247:27017`

---

## Bước 1: Copy files lên Server

```bash
# Trên Windows, sử dụng SCP hoặc SFTP
scp -r c:\SECURITY\* user@192.168.1.247:/home/user/usb-blocking/
```

Hoặc dùng FileZilla, WinSCP để upload.

---

## Bước 2: SSH vào Server

```bash
ssh user@192.168.1.247
cd /home/user/usb-blocking
```

---

## Bước 3: Kiểm tra MongoDB

```bash
# Kiểm tra MongoDB container đang chạy
docker ps | grep mongo

# Test kết nối
docker exec -it <mongo-container-name> mongosh -u admin -p 123456 --authenticationDatabase admin
```

---

## Bước 4: Build và chạy với Docker Compose

```bash
# Build images
docker-compose build

# Chạy containers
docker-compose up -d

# Xem logs
docker-compose logs -f
```

---

## Bước 5: Kiểm tra

```bash
# API Health check
curl http://localhost:5000/swagger

# Xem containers đang chạy
docker ps
```

Mở trình duyệt:
- **API Swagger**: http://192.168.1.247:5000/swagger
- **Admin Dashboard**: http://192.168.1.247:3000

---

## Cấu hình Agent để kết nối Server

Sửa file `UsbBlockingAgent/appsettings.json`:

```json
{
  "ServerUrl": "http://192.168.1.247:5000",
  "AgentId": "agent-pc-001",
  "AgentPassword": "Agent@123",
  "AutoBlockUnknownUsb": true
}
```

---

## Quản lý Docker

```bash
# Dừng containers
docker-compose down

# Xem logs API
docker logs usb-blocking-api -f

# Xem logs Dashboard
docker logs usb-admin-dashboard -f

# Restart
docker-compose restart
```

---

## Firewall (nếu cần)

```bash
# Mở port 5000 cho API
sudo ufw allow 5000

# Mở port 3000 cho Dashboard
sudo ufw allow 3000
```

---

## Troubleshooting

### Lỗi kết nối MongoDB
```bash
# Kiểm tra network
docker network ls

# Nếu MongoDB ở network khác, thêm vào docker-compose.yml:
# networks:
#   default:
#     external:
#       name: <mongodb-network-name>
```

### Xem logs chi tiết
```bash
docker-compose logs usb-api --tail 100
```
