using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Antrean_Photobooth.Options;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace Antrean_Photobooth.Controllers
{
    /// <summary>Login satu akun operator, kredensialnya dari konfigurasi "Admin".</summary>
    public class AccountController : Controller
    {
        private readonly AdminOptions _admin;
        private readonly BoothOptions _booth;

        public AccountController(IOptions<AdminOptions> admin, IOptions<BoothOptions> booth)
        {
            _admin = admin.Value;
            _booth = booth.Value;
        }

        [HttpGet]
        public IActionResult Login(string returnUrl = null) => LoginView(returnUrl);

        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("login")]
        public async Task<IActionResult> Login(string username, string password, string returnUrl = null)
        {
            if (string.IsNullOrEmpty(_admin.Username) || string.IsNullOrEmpty(_admin.Password))
                return LoginView(returnUrl, "Akun operator belum diatur di konfigurasi server.");

            if (!(Matches(username, _admin.Username) & Matches(password, _admin.Password)))
                return LoginView(returnUrl, "Nama pengguna atau kata sandi salah.");

            var identity = new ClaimsIdentity(
                new[] { new Claim(ClaimTypes.Name, _admin.Username) },
                CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(new ClaimsPrincipal(identity));

            return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl : "/Admins");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync();
            return RedirectToAction(nameof(Login));
        }

        private ViewResult LoginView(string returnUrl, string error = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            ViewData["Error"] = error;
            return View("Login", _booth);
        }

        // Perbandingan waktu-konstan agar tidak bocor lewat timing.
        private static bool Matches(string input, string expected) =>
            CryptographicOperations.FixedTimeEquals(
                SHA256.HashData(Encoding.UTF8.GetBytes(input ?? "")),
                SHA256.HashData(Encoding.UTF8.GetBytes(expected)));
    }
}
