// ═══════════════════════════════════════════════════════════════════════════
// PROGRAM.CS - Entry Point & Dependency Injection Setup
// ═══════════════════════════════════════════════════════════════════════════

using Serilog;
using UsbBlockingService;
using UsbBlockingService.Application.Services;
using UsbBlockingService.Core.Interfaces;
using UsbBlockingService.Infrastructure.Hardware;
using UsbBlockingService.Infrastructure.IPC;
using UsbBlockingService.Infrastructure.Network;
using UsbBlockingService.Infrastructure.Storage;

// ═══════════════════════════════════════════════════════════════════════════
// SERILOG CONFIGURATION - Logging to File & Console
// ═══════════════════════════════════════════════════════════════════════════

var logPath = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
    "UsbBlockingService", "logs", "service-.log");

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console()
    .WriteTo.File(logPath, 
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 30)
    .CreateLogger();

try
{
    Log.Information("═══════════════════════════════════════════════════════════");
    Log.Information("  USB BLOCKING SERVICE - Initializing...");
    Log.Information("═══════════════════════════════════════════════════════════");

    var builder = Host.CreateApplicationBuilder(args);

    // ═══════════════════════════════════════════════════════════════════════
    // CONFIGURATION
    // ═══════════════════════════════════════════════════════════════════════
    
    builder.Services.Configure<AppSettings>(
        builder.Configuration.GetSection("AppSettings"));

    var settings = builder.Configuration.GetSection("AppSettings").Get<AppSettings>() 
        ?? new AppSettings();

    // ═══════════════════════════════════════════════════════════════════════
    // WINDOWS SERVICE SUPPORT
    // ═══════════════════════════════════════════════════════════════════════
    
    builder.Services.AddWindowsService(options =>
    {
        options.ServiceName = "USB Blocking Service";
    });

    builder.Services.AddSerilog();

    // ═══════════════════════════════════════════════════════════════════════
    // DEPENDENCY INJECTION - Phân loại theo Layer
    // ═══════════════════════════════════════════════════════════════════════

    // --- Infrastructure/Hardware ---
    builder.Services.AddSingleton<IUsbDetector, WmiUsbDetector>();
    builder.Services.AddSingleton<IUsbBlocker, RegistryUsbBlocker>();
    builder.Services.AddSingleton<SetupDiUsbBlocker>(); // NEW: Driver-level blocking

    // --- Infrastructure/Storage ---
    builder.Services.AddSingleton<IWhitelistRepository, SqliteWhitelistRepository>();
    builder.Services.AddSingleton<SqliteLogRepository>(); // NEW: Event logging

    // --- Infrastructure/Network ---
    builder.Services.AddSingleton<IApiClient>(sp =>
        new ApiClient(
            sp.GetRequiredService<ILogger<ApiClient>>(),
            settings.ServerUrl));

    builder.Services.AddSingleton<ISignalRClient>(sp =>
        new SignalRClient(
            sp.GetRequiredService<ILogger<SignalRClient>>(),
            settings.ServerUrl,
            Environment.MachineName));

    // --- Infrastructure/IPC ---
    builder.Services.AddSingleton<INotificationSender, NamedPipeServer>();

    // --- Application Services ---
    builder.Services.AddScoped<UsbManagementService>();

    // --- Background Worker ---
    builder.Services.AddHostedService<Worker>();

    // ═══════════════════════════════════════════════════════════════════════
    // BUILD & RUN
    // ═══════════════════════════════════════════════════════════════════════

    var host = builder.Build();
    await host.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Service terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
