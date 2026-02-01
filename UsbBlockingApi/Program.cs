// ═══════════════════════════════════════════════════════════════════════════
// PROGRAM.CS - API Entry Point
// ═══════════════════════════════════════════════════════════════════════════

using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using UsbBlockingApi.Hubs;
using UsbBlockingApi.Services;
using MongoDB.Bson.Serialization.Conventions;

var builder = WebApplication.CreateBuilder(args);

// Explicitly configure Kestrel to listen on all interfaces
builder.WebHost.ConfigureKestrel(serverOptions =>
{
    serverOptions.ListenAnyIP(5000); // HTTP
    serverOptions.ListenAnyIP(5001, listenOptions =>
    {
        listenOptions.UseHttps(); // HTTPS
    });
});

// Register MongoDB Conventions (CamelCase + IgnoreExtraElements)
var pack = new ConventionPack
{
    new CamelCaseElementNameConvention(),
    new IgnoreExtraElementsConvention(true)
};
ConventionRegistry.Register("MyConventions", pack, t => true);

// ═══════════════════════════════════════════════════════════════════════════
// SERVICES
// ═══════════════════════════════════════════════════════════════════════════

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// MongoDB
builder.Services.AddSingleton<MongoDbService>();
builder.Services.AddSingleton<ChatDbContext>();
builder.Services.AddScoped<ChatService>();
builder.Services.AddSingleton<VideoRoomService>(); // Singleton to keep state in memory

// SignalR
builder.Services.AddSignalR();

// JWT Authentication
var jwtKey = builder.Configuration["Jwt:Key"] ?? "SuperSecretKey12345678901234567890";
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "UsbBlockingApi",
            ValidAudience = builder.Configuration["Jwt:Audience"] ?? "UsbBlockingClients",
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };

        // Allow SignalR to use JWT from query string
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            }
        };
    });

// CORS
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.SetIsOriginAllowed(_ => true)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

var app = builder.Build();

// ═══════════════════════════════════════════════════════════════════════════
// MIDDLEWARE
// ═══════════════════════════════════════════════════════════════════════════

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.UseStaticFiles(); // Enable serving files from wwwroot

app.MapControllers();
app.MapHub<UsbHub>("/hubs/usb");
app.MapHub<ChatHub>("/hubs/chat");

// ═══════════════════════════════════════════════════════════════════════════
// START
// ═══════════════════════════════════════════════════════════════════════════

// Initialize Database (Seed default data if empty)
using (var scope = app.Services.CreateScope())
{
    try 
    {
        var db = scope.ServiceProvider.GetRequiredService<MongoDbService>();
        await db.InitDatabaseAsync();
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "Failed to initialize database");
    }
}

app.Logger.LogInformation("═══════════════════════════════════════════════════════════");
app.Logger.LogInformation("  USB BLOCKING API - Starting...");
app.Logger.LogInformation("  Swagger: http://localhost:5000/swagger");
app.Logger.LogInformation("  SignalR Hub (USB): ws://localhost:5000/hubs/usb");
app.Logger.LogInformation("  SignalR Hub (Chat): ws://localhost:5000/hubs/chat");
app.Logger.LogInformation("═══════════════════════════════════════════════════════════");

app.Run();
