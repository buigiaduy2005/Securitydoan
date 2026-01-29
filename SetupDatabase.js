// ═══════════════════════════════════════════════════════════════════════════
// USB BLOCKING SYSTEM - DATABASE SETUP SCRIPT
// ═══════════════════════════════════════════════════════════════════════════
// Hướng dẫn chạy:
// 1. Mở MongoDB Compass
// 2. Kết nối tới: mongodb://192.168.203.139:27017
// 3. Mở tab "Use Mongosh" (biểu tượng >_ ở đáy cửa sổ)
// 4. Copy toàn bộ nội dung script này và Paste vào Web Shell, nhấn Enter.

// Sử dụng database chính
use UsbBlockingDb;

// 1. Tạo collection Users (Quản trị viên)
db.createCollection("users");
db.users.createIndex({ "username": 1 }, { unique: true });
// Tạo user Admin mặc định nếu chưa có
try {
    db.users.insertOne({
        username: "admin",
        password: "Admin@123", // Trong thực tế nên hash password
        role: "Admin",
        created_at: new Date()
    });
    print("✓ Đã tạo User Admin mặc định");
} catch (e) {
    print("ℹ User Admin đã tồn tại");
}

// 2. Tạo collection Agents (Máy trạm)
db.createCollection("agents");
db.agents.createIndex({ "agent_id": 1 }, { unique: true });
// Tạo agent mẫu
try {
    db.agents.insertOne({
        agent_id: "agent-001",
        machine_name: "MAY-KE-TOAN-01",
        ip_address: "192.168.1.100",
        department: "Kế toán",
        status: "Online",
        last_seen: new Date(),
        version: "1.0.0"
    });
    print("✓ Đã tạo Agent mẫu");
} catch (e) {
    print("ℹ Agent mẫu đã tồn tại");
}

// 3. Tạo collection UsbRequests (Yêu cầu duyệt USB)
db.createCollection("usb_requests");
db.usb_requests.createIndex({ "serial_number": 1 });
db.usb_requests.createIndex({ "status": 1 });

// 4. Tạo collection Whitelist (Danh sách USB được phép)
db.createCollection("whitelist");
db.whitelist.createIndex({ "serial_number": 1 }, { unique: true });

// 5. Tạo collection AuditLogs (Nhật ký hệ thống)
db.createCollection("audit_logs");
db.audit_logs.createIndex({ "created_at": -1 }); // Index giảm dần theo thời gian để query log mới nhất nhanh hơn

// 6. Tạo collection DeviceGroups (Nhóm thiết bị - Phòng ban)
db.createCollection("device_groups");

print("════════════════════════════════════════════════════════");
print("✅ KHỞI TẠO DATABASE THÀNH CÔNG!");
print("Các bảng (collections) đã được tạo:");
db.getCollectionNames().forEach(function (c) {
    print(" - " + c);
});
print("════════════════════════════════════════════════════════");
