// ═══════════════════════════════════════════════════════════════════════════
// TRAY APPLICATION CONTEXT - Quản lý System Tray Icon
// Forms/TrayApplicationContext.cs
// ═══════════════════════════════════════════════════════════════════════════

using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using UsbTrayApp.Services;

namespace UsbTrayApp;

public class TrayApplicationContext : ApplicationContext
{
    private readonly NotifyIcon _trayIcon;
    private readonly NamedPipeClient _pipeClient;

    public TrayApplicationContext()
    {
        // Tạo System Tray Icon
        _trayIcon = new NotifyIcon
        {
            Icon = SystemIcons.Shield, // Hoặc custom icon
            Text = "USB Blocking Agent - Đang bảo vệ",
            Visible = true,
            ContextMenuStrip = CreateContextMenu()
        };

        // Khởi tạo Named Pipe Client
        _pipeClient = new NamedPipeClient();
        _pipeClient.OnNotificationReceived += ShowNotification;

        // Bắt đầu lắng nghe từ Service
        Task.Run(() => _pipeClient.StartAsync());

        // Hiển thị thông báo khởi động
        _trayIcon.ShowBalloonTip(
            3000,
            "USB Blocking Agent",
            "Ứng dụng đang chạy và bảo vệ cổng USB",
            ToolTipIcon.Info);
    }

    private ContextMenuStrip CreateContextMenu()
    {
        var menu = new ContextMenuStrip();

        menu.Items.Add("📊 Trạng thái", null, (s, e) => ShowStatus());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("❌ Thoát", null, (s, e) => ExitApp());

        return menu;
    }

    private void ShowStatus()
    {
        MessageBox.Show(
            "USB Blocking Agent đang chạy\n" +
            "Tất cả USB không có trong whitelist sẽ bị chặn\n\n" +
            "Liên hệ IT để được cấp quyền sử dụng USB",
            "Trạng thái",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }

    private void ShowNotification(object? sender, NotificationMessage msg)
    {
        // Chuyển sang UI thread
        if (_trayIcon.ContextMenuStrip?.InvokeRequired == true)
        {
            _trayIcon.ContextMenuStrip.Invoke(() => ShowNotification(sender, msg));
            return;
        }

        if (msg.Type == NotificationType.Success || msg.Type == NotificationType.Warning || msg.Type == NotificationType.Error)
        {
             // Bung ra cửa sổ thông báo như yêu cầu
             MessageBox.Show(
                msg.Message,
                msg.Title,
                MessageBoxButtons.OK,
                msg.Type == NotificationType.Success ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }
        else
        {
            // Info thì vẫn hiện balloon tip
            var icon = ToolTipIcon.Info;
            _trayIcon.ShowBalloonTip(msg.DurationMs, msg.Title, msg.Message, icon);
        }
    }

    private void ExitApp()
    {
        _pipeClient.Stop();
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        Application.Exit();
    }
}

// ═══════════════════════════════════════════════════════════════════════════
// DTOs - Giống với Service
// ═══════════════════════════════════════════════════════════════════════════

public class NotificationMessage
{
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public NotificationType Type { get; set; }
    public int DurationMs { get; set; } = 5000;
}

public enum NotificationType
{
    Info,
    Warning,
    Error,
    Success
}
