// ═══════════════════════════════════════════════════════════════════════════
// USB TRAY APP - System Tray Application
// Program.cs
// 
// Hiển thị icon trong System Tray và nhận thông báo từ Service
// qua Named Pipes
// ═══════════════════════════════════════════════════════════════════════════

namespace UsbTrayApp;

static class Program
{
    [STAThread]
    static void Main()
    {
        // Đảm bảo chỉ chạy 1 instance
        using var mutex = new Mutex(true, "UsbTrayApp_SingleInstance", out bool isNew);
        
        if (!isNew)
        {
            MessageBox.Show("USB Tray App đã đang chạy!", "Thông báo", 
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new TrayApplicationContext());
    }
}
