# Hệ thống Giám sát và Điều khiển USB

Đây là một dự án để giám sát và điều khiển việc sử dụng các thiết bị USB trong một môi trường mạng. Hệ thống bao gồm một API backend, một agent cho máy khách và một dashboard quản trị web để quản lý.

## Tính năng chính

*   **API Backend (`UsbBlockingApi`):** Xây dựng bằng .NET 8, đóng vai trò là trung tâm điều khiển, quản lý các thiết bị, người dùng và chính sách.
*   **Dashboard Quản trị (`usb-admin-dashboard`):** Giao diện người dùng dựa trên React (Vite) để quản trị viên tương tác với hệ thống.
*   **Agent (`UsbBlockingAgent`):** Một ứng dụng khách (chưa hoàn thiện trong cấu trúc) sẽ được cài đặt trên các máy tính người dùng để thực thi chính sách.

## Yêu cầu hệ thống

Trước khi bắt đầu, hãy đảm bảo bạn đã cài đặt các công cụ sau:

*   **MongoDB:** Hệ thống yêu cầu một cơ sở dữ liệu MongoDB đang hoạt động. **Bạn phải tự cài đặt và chạy MongoDB.**
*   **Docker và Docker Compose:** Dành cho phương pháp cài đặt được khuyến nghị.
*   **.NET 8 SDK:** Dành cho cài đặt thủ công.
*   **Node.js (LTS):** Dành cho cài đặt thủ công giao diện người dùng.

---

## Cài đặt

Bạn có thể cài đặt dự án bằng Docker (khuyến nghị) hoặc thủ công.

### Phương pháp 1: Sử dụng Docker (Khuyến nghị)

Đây là cách dễ nhất để khởi chạy cả backend và frontend.

1.  **Tải mã nguồn:**
    ```bash
    git clone https://github.com/buigiaduy2005/Security.git
    cd Security
    ```

2.  **Cập nhật địa chỉ MongoDB:**
    > **QUAN TRỌNG:** Mở tệp `docker-compose.yml` và thay đổi giá trị của biến môi trường `MongoDB__ConnectionString` thành địa chỉ IP của máy chủ MongoDB của bạn.
    > 
    > ```yaml
    > services:
    >   usb-api:
    >     # ...
    >     environment:
    >       - MongoDB__ConnectionString=mongodb://<ĐỊA CHỈ IP CỦA BẠN>:27017/
    >       # ...
    > ```

3.  **Khởi chạy hệ thống:**
    Chạy lệnh sau từ thư mục gốc của dự án:
    ```bash
    docker-compose up -d
    ```

4.  **Truy cập ứng dụng:**
    *   **API Backend:** `http://localhost:5000`
    *   **Admin Dashboard:** `http://localhost:3000`

### Phương pháp 2: Cài đặt thủ công

Nếu bạn muốn chạy các dịch vụ trực tiếp trên máy của mình.

#### 1. Cài đặt Backend (API)

1.  Mở tệp `appsettings.json` trong thư mục gốc.
2.  Thay đổi giá trị `ConnectionString` trong phần `MongoDB` để trỏ đến máy chủ MongoDB của bạn.
    ```json
    "MongoDB": {
      "ConnectionString": "mongodb://<ĐỊA CHỈ IP CỦA BẠN>:27017/",
      "DatabaseName": "UsbBlockingDb"
    },
    ```
3.  Mở terminal trong thư mục gốc và chạy các lệnh sau:
    ```bash
    # Khôi phục các gói phụ thuộc
    dotnet restore UsbBlockingSolution.sln

    # Chạy API
    dotnet run --project UsbBlockingApi/UsbBlockingApi.csproj
    ```
    API sẽ chạy trên `http://localhost:5000` (hoặc một cổng khác được định nghĩa trong `Properties/launchSettings.json`).

#### 2. Cài đặt Frontend (Admin Dashboard)

1.  Điều hướng đến thư mục `usb-admin-dashboard`:
    ```bash
    cd usb-admin-dashboard
    ```
2.  Tạo một tệp có tên `.env` và thêm vào đó nội dung sau để kết nối với API backend:
    ```
    VITE_API_BASE_URL=http://localhost:5000
    ```
3.  Cài đặt các gói phụ thuộc và khởi chạy:
    ```bash
    # Cài đặt các gói
    npm install

    # Khởi chạy máy chủ phát triển
    npm run dev
    ```
    Dashboard sẽ có thể truy cập tại `http://localhost:5173` (Vite sẽ hiển thị URL chính xác).

---

## Khởi tạo Dữ liệu Ban đầu

Sau khi hệ thống đang chạy, bạn có thể cần tạo tài khoản quản trị và dữ liệu mẫu.

1.  **Cài đặt các gói cho script:**
    Từ thư mục **gốc** của dự án, chạy:
    ```bash
    npm install
    ```

2.  **Chạy các script:**
    *   **Tạo tài khoản:** Mở PowerShell và chạy script sau để tạo tài khoản người dùng ban đầu.
        ```powershell
        ./CreateAccounts.ps1
        ```
    *   **Tạo người dùng chat mẫu:**
        ```bash
        node ./SeedChatUsers.js
        ```
