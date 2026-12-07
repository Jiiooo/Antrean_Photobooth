using System.Threading.RateLimiting;
using Antrean_Photobooth.Data;
using Antrean_Photobooth.Options;
using Antrean_Photobooth.Service;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

// Render (dan host container lain) memberi port lewat env PORT; dengarkan di semua antarmuka.
var port = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(port))
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

builder.Services.AddControllersWithViews();
builder.Services.AddHttpClient();
builder.Services.Configure<BoothOptions>(config.GetSection("Booth"));
builder.Services.Configure<AdminOptions>(config.GetSection("Admin"));
builder.Services.Configure<WhatsAppOptions>(config.GetSection("WhatsApp"));
builder.Services.AddSingleton<WhatsAppService>();

// Mode demo (antrean di memori, tanpa SQL Server) hanya aktif bila Demo:Enabled = true diset eksplisit.
var demoEnabled = config.GetValue<bool>("Demo:Enabled");
if (demoEnabled)
{
    builder.Services.AddSingleton<IQueueRepository, DemoQueueRepository>();
    // Demo publik tidak boleh mengirim WhatsApp ke nomor yang diketik pengunjung.
    builder.Services.PostConfigure<WhatsAppOptions>(o => o.ApiUrl = "");
}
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

// Di belakang reverse proxy (Render): percayai X-Forwarded-For/Proto dari hop terakhir saja,
// supaya redirect HTTPS dan rate limit per IP memakai alamat klien yang benar.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.ForwardLimit = 1;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});
builder.Services.AddHealthChecks();

var app = builder.Build();

if (demoEnabled)
    app.Logger.LogWarning(
        "DEMO MODE AKTIF (Demo:Enabled=true): antrean disimpan di memori, data palsu dan hilang saat restart. " +
        "Jangan pakai untuk acara sungguhan. Environment: {Environment}", app.Environment.EnvironmentName);

app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Health check dipanggil platform lewat HTTP internal, jadi dikecualikan dari redirect HTTPS.
app.UseWhen(ctx => !ctx.Request.Path.StartsWithSegments("/healthz"), branch => branch.UseHttpsRedirection());
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/healthz");
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

static RateLimitPartition<string> PerIp(HttpContext context, int perMinute) =>
    RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = perMinute, Window = TimeSpan.FromMinutes(1) });
