// ═══════════════════════════════════════════════════════════════════════════
// USB BLOCKING AGENT - Tự động phát hiện và chặn USB
// Chạy với quyền Administrator
// ═══════════════════════════════════════════════════════════════════════════

using System.Management;
using Microsoft.Win32;

Console.Title = "USB BLOCKING AGENT";

// Banner
Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("╔════════════════════════════════════════════════════════════╗");
Console.WriteLine("║         USB BLOCKING AGENT - Auto Detection                ║");
Console.WriteLine("╚════════════════════════════════════════════════════════════╝");
Console.ResetColor();
Console.WriteLine();

// Kiểm tra quyền Admin
if (!IsRunningAsAdmin())
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine("╔════════════════════════════════════════════════════════════╗");
    Console.WriteLine("║  [LỖI] CẦN CHẠY VỚI QUYỀN ADMINISTRATOR!                  ║");
    Console.WriteLine("║                                                            ║");
    Console.WriteLine("║  Cách chạy:                                                ║");
    Console.WriteLine("║    1. Chuột phải vào file EXE                             ║");
    Console.WriteLine("║    2. Chọn 'Run as administrator'                         ║");
    Console.WriteLine("╚════════════════════════════════════════════════════════════╝");
    Console.ResetColor();
    Console.WriteLine();
    Console.WriteLine("Nhấn phím bất kỳ để thoát...");
    Console.ReadKey();
    return;
}

Console.ForegroundColor = ConsoleColor.Green;
Console.WriteLine("[✓] Đang chạy với quyền Administrator");
Console.ResetColor();
Console.WriteLine();

// Chặn USB ngay từ đầu
Console.ForegroundColor = ConsoleColor.Yellow;
Console.WriteLine("[!] Đang kích hoạt chế độ chặn USB...");
Console.ResetColor();
BlockUsb();

Console.WriteLine();
Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("╔════════════════════════════════════════════════════════════╗");
Console.WriteLine("║              ĐANG THEO DÕI CỔNG USB...                     ║");
Console.WriteLine("║                                                            ║");
Console.WriteLine("║   • Tất cả USB mới cắm vào sẽ bị CHẶN                     ║");
Console.WriteLine("║   • Nhấn ESC để tắt chặn và thoát                         ║");
Console.WriteLine("╚════════════════════════════════════════════════════════════╝");
Console.ResetColor();
Console.WriteLine();

// Theo dõi USB bằng WMI
var cts = new CancellationTokenSource();

try
{
    // Query phát hiện USB cắm vào
    var insertQuery = new WqlEventQuery(
        "SELECT * FROM __InstanceCreationEvent WITHIN 1 " +
        "WHERE TargetInstance ISA 'Win32_USBControllerDevice'");

    using var insertWatcher = new ManagementEventWatcher(insertQuery);
    
    insertWatcher.EventArrived += (sender, e) =>
    {
        // Delay để Windows nhận diện thiết bị
        Thread.Sleep(500);
        
        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine("╔════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║              ⛔ USB DETECTED & BLOCKED!                    ║");
        Console.WriteLine("╠════════════════════════════════════════════════════════════╣");
        Console.ResetColor();
        
        // Lấy thông tin USB
        var usbInfo = GetUsbInfo();
        if (usbInfo.HasValue)
        {
            Console.WriteLine($"║  Thiết bị: {usbInfo.Value.Name,-46}║");
            Console.WriteLine($"║  Serial:   {usbInfo.Value.Serial,-46}║");
            Console.WriteLine($"║  Thời gian: {DateTime.Now:HH:mm:ss dd/MM/yyyy,-44}║");
        }
        
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine("╠════════════════════════════════════════════════════════════╣");
        Console.WriteLine("║  TRẠNG THÁI: USB ĐÃ BỊ CHẶN - KHÔNG THỂ TRUY CẬP!        ║");
        Console.WriteLine("╚════════════════════════════════════════════════════════════╝");
        Console.ResetColor();
        Console.WriteLine();
        
        // Đảm bảo USB vẫn bị chặn
        BlockUsb();
    };

    // Query phát hiện USB rút ra
    var removeQuery = new WqlEventQuery(
        "SELECT * FROM __InstanceDeletionEvent WITHIN 1 " +
        "WHERE TargetInstance ISA 'Win32_USBControllerDevice'");

    using var removeWatcher = new ManagementEventWatcher(removeQuery);
    
    removeWatcher.EventArrived += (sender, e) =>
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] USB đã được rút ra");
        Console.ResetColor();
    };

    // Bắt đầu theo dõi
    insertWatcher.Start();
    removeWatcher.Start();

    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Bắt đầu theo dõi USB...");
    Console.WriteLine();

    // Đợi cho đến khi nhấn ESC
    while (!cts.Token.IsCancellationRequested)
    {
        if (Console.KeyAvailable)
        {
            var key = Console.ReadKey(true);
            if (key.Key == ConsoleKey.Escape)
            {
                break;
            }
        }
        Thread.Sleep(100);
    }

    insertWatcher.Stop();
    removeWatcher.Stop();
}
catch (Exception ex)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine($"[LỖI] {ex.Message}");
    Console.ResetColor();
}

// Mở khóa USB trước khi thoát
Console.WriteLine();
Console.ForegroundColor = ConsoleColor.Yellow;
Console.WriteLine("[!] Đang tắt chế độ chặn USB...");
Console.ResetColor();
UnblockUsb();

Console.WriteLine();
Console.ForegroundColor = ConsoleColor.Green;
Console.WriteLine("╔════════════════════════════════════════════════════════════╗");
Console.WriteLine("║              CHƯƠNG TRÌNH ĐÃ DỪNG                          ║");
Console.WriteLine("║              USB đã được mở khóa                           ║");
Console.WriteLine("╚════════════════════════════════════════════════════════════╝");
Console.ResetColor();
Console.WriteLine();
Console.WriteLine("Nhấn phím bất kỳ để thoát...");
Console.ReadKey();

// ═══════════════════════════════════════════════════════════════════════════
// FUNCTIONS
// ═══════════════════════════════════════════════════════════════════════════

void BlockUsb()
{
    try
    {
        using var key = Registry.LocalMachine.OpenSubKey(
            @"SYSTEM\CurrentControlSet\Services\USBSTOR", writable: true);
        
        if (key != null)
        {
            key.SetValue("Start", 4, RegistryValueKind.DWord);
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("[⛔] USB Storage đã bị CHẶN (USBSTOR Start=4)");
            Console.ResetColor();
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[LỖI] Không thể chặn USB: {ex.Message}");
    }
}

void UnblockUsb()
{
    try
    {
        using var key = Registry.LocalMachine.OpenSubKey(
            @"SYSTEM\CurrentControlSet\Services\USBSTOR", writable: true);
        
        if (key != null)
        {
            key.SetValue("Start", 3, RegistryValueKind.DWord);
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("[✓] USB Storage đã được MỞ KHÓA (USBSTOR Start=3)");
            Console.ResetColor();
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[LỖI] Không thể mở khóa USB: {ex.Message}");
    }
}

(string Name, string Serial)? GetUsbInfo()
{
    try
    {
        using var searcher = new ManagementObjectSearcher(
            "SELECT * FROM Win32_DiskDrive WHERE InterfaceType='USB'");

        foreach (ManagementObject disk in searcher.Get())
        {
            var model = disk["Model"]?.ToString() ?? "Unknown USB Device";
            var serial = disk["SerialNumber"]?.ToString() ?? "N/A";
            return (model, serial);
        }
    }
    catch { }
    return null;
}

bool IsRunningAsAdmin()
{
    try
    {
        var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
        var principal = new System.Security.Principal.WindowsPrincipal(identity);
        return principal.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
    }
    catch
    {
        return false;
    }
}
