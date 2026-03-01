using CommuneX.Config;
using CommuneX.Data;
using CommuneX.Hubs;
// THÊM DÒNG USING CHO SERVICE DỊCH THUẬT CỦA BẠN
using CommuneX.Services;
using CommuneX.Services.Payments;
using CommuneX.Services.Presence;
using CommuneX.Services.ServerBilling;
using CommuneX.Services.Uploads;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
// Giả sử TranslationService nằm trực tiếp trong CommuneX.Services

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<PayOsSettings>(
    builder.Configuration.GetSection("PayOs"));
builder.Services.AddScoped<CommuneX.Services.Notifications.INotificationService,
                          CommuneX.Services.Notifications.NotificationService>();

// Cấu hình dịch vụ SignalR
builder.Services.AddSignalR();
builder.Services.AddScoped<IServerBillingService, ServerBillingService>();
builder.Services.AddScoped<IPayOsService, PayOsService>();
builder.Services.AddSingleton<IPresenceTracker, PresenceTracker>();
builder.Services.AddSingleton<IRoomParticipantTracker, RoomParticipantTracker>();
builder.Services.Configure<UploadOptions>(builder.Configuration.GetSection("Uploads"));
builder.Services.AddSingleton<IFileStorage, LocalFileStorage>();

// >>> ĐĂNG KÝ DỊCH VỤ DỊCH THUẬT AI <<<
builder.Services.AddHttpClient<ITranslationService, TranslationService>();
// ------------------------------------

// Lấy chuỗi kết nối
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

// Thêm dịch vụ DbContext
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

// ... (các cấu hình khác)

// Cấu hình Identity 
builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;
    options.User.AllowedUserNameCharacters =
        "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789._-";

    options.User.RequireUniqueEmail = true;
})
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

builder.Services.AddControllersWithViews()
    // Cấu hình Localization cho Controllers và Views
    .AddViewLocalization()
    .AddDataAnnotationsLocalization();

builder.Services.AddSingleton<IUserIdProvider, CustomUserIdProvider>();

var app = builder.Build();

// ... (Phần HTTP request pipeline giữ nguyên)

app.UseHttpsRedirection();
app.UseStaticFiles();

// >>> THÊM MIDDLEWARE LOCALIZATION <<<
app.UseRequestLocalization();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();
app.MapHub<VoiceHub>("/voiceHub");
app.MapHub<DirectHub>("/directHub");
app.MapHub<CommuneX.Hubs.FriendsHub>("/friendsHub");
app.MapControllers();

// >>> BỔ SUNG CẤU HÌNH ENDPOINT CHO SIGNALR HUB
app.UseEndpoints(endpoints =>
{
    // Map API dùng attribute routing: /api/v1/ai/translate, v.v.
    endpoints.MapControllers();

    // SignalR ChatHub
    endpoints.MapHub<CommuneX.Hubs.ChatHub>("/chatHub");
    endpoints.MapHub<CommuneX.Hubs.NotificationHub>("/notifyHub");

    // MVC default route
    endpoints.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}");

    // Identity Razor Pages
    endpoints.MapRazorPages();
});


app.Run();