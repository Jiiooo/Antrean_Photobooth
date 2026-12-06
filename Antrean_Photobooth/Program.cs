using System.Threading.RateLimiting;
using Antrean_Photobooth.Data;
using Antrean_Photobooth.Options;
using Antrean_Photobooth.Service;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

builder.Services.AddControllersWithViews();
builder.Services.AddHttpClient();
builder.Services.Configure<BoothOptions>(config.GetSection("Booth"));
builder.Services.Configure<AdminOptions>(config.GetSection("Admin"));
builder.Services.Configure<WhatsAppOptions>(config.GetSection("WhatsApp"));
builder.Services.AddSingleton<WhatsAppService>();

// Mode demo (tanpa SQL Server) sengaja hanya bisa aktif di Development.
if (builder.Environment.IsDevelopment() && config.GetValue<bool>("Demo:Enabled"))
    builder.Services.AddSingleton<IQueueRepository, DemoQueueRepository>();
else
    builder.Services.AddSingleton<IQueueRepository, SqlQueueRepository>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.ExpireTimeSpan = TimeSpan.FromHours(12);
    });

// Batas longgar untuk pendaftaran: di lokasi acara banyak tamu berbagi satu IP Wi-Fi.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("register", ctx => PerIp(ctx, 30));
    options.AddPolicy("login", ctx => PerIp(ctx, 8));
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

static RateLimitPartition<string> PerIp(HttpContext context, int perMinute) =>
    RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = perMinute, Window = TimeSpan.FromMinutes(1) });
