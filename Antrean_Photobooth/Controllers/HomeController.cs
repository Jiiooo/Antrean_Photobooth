using System.Diagnostics;
using System.Net.Mail;
using System.Text.RegularExpressions;
using Antrean_Photobooth.Data;
using Antrean_Photobooth.Models;
using Antrean_Photobooth.Options;
using Antrean_Photobooth.Service;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace Antrean_Photobooth.Controllers
{
    public class HomeController : Controller
    {
        private static readonly Regex PhonePattern = new(@"^[0-9]{8,15}$", RegexOptions.Compiled);

        private readonly IQueueRepository _queue;
        private readonly WhatsAppService _whatsApp;
        private readonly BoothOptions _booth;
        private readonly ILogger<HomeController> _logger;

        public HomeController(IQueueRepository queue, WhatsAppService whatsApp,
            IOptions<BoothOptions> booth, ILogger<HomeController> logger)
        {
            _queue = queue;
            _whatsApp = whatsApp;
            _booth = booth.Value;
            _logger = logger;
        }

        public IActionResult Index() => View(_booth);

        /// <summary>Dipanggil berkala oleh halaman antrean.</summary>
        [HttpGet]
        public async Task<IActionResult> GetQueueStatus()
        {
            try
            {
                var status = await _queue.GetStatusAsync();
                return Json(new { success = true, currentNumber = status.CurrentNumber, totalWaiting = status.TotalWaiting });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Gagal membaca status antrean");
                return StatusCode(500, new { success = false });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("register")]
        public async Task<IActionResult> DaftarBaru(string nama, string email, string noTelp, string paymentType)
        {
            nama = nama?.Trim() ?? "";
            email = string.IsNullOrWhiteSpace(email) ? null : email.Trim();
            noTelp = noTelp?.Trim() ?? "";

            if (nama.Length is 0 or > 100)
                return Fail("Isi nama lengkap (maksimal 100 karakter).");
            if (!PhonePattern.IsMatch(noTelp))
                return Fail("Nomor WhatsApp harus 8 sampai 15 digit angka.");
            if (email != null && (email.Length > 150 || !MailAddress.TryCreate(email, out _)))
                return Fail("Format email belum benar.");

            // Hanya dua metode yang dikenal; nilai lain dianggap tunai.
            var payment = paymentType == "QRIS" ? "QRIS" : "Cash";

            try
            {
                var number = await _queue.RegisterAsync(nama, email, noTelp, payment);
                if (number <= 0) return Fail("Pendaftaran gagal disimpan. Coba lagi.");

                // Jeda acak kecil agar pengiriman tidak terlihat seperti blast.
                _whatsApp.Queue(noTelp, RegistrationMessage(nama, number, payment),
                    TimeSpan.FromMilliseconds(Random.Shared.Next(1000, 3000)));

                return Json(new { success = true, yourNumber = number, whatsApp = _whatsApp.Enabled });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Gagal mendaftarkan antrean");
                return Fail("Server sedang bermasalah. Coba lagi atau hubungi panitia.");
            }
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error() =>
            View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });

        private JsonResult Fail(string message) => Json(new { success = false, message });

        private string RegistrationMessage(string name, int number, string payment)
        {
            string[] greetings = { "Halo", "Hai", "Syalom", "Hi", "Selamat Datang" };
            string[] emojis = { "👋", "🙏", "✨", "📸", "😊" };
            var link = string.IsNullOrWhiteSpace(_booth.PublicUrl)
                ? ""
                : $"📱 Pantau antrian realtime di:\n{_booth.PublicUrl}\n\n";

            return
                $"{greetings[Random.Shared.Next(greetings.Length)]} *{name}*! {emojis[Random.Shared.Next(emojis.Length)]}\n\n" +
                $"Pendaftaran *{_booth.EventName}* berhasil masuk.\n\n" +
                $"🎟️ Nomor Antrian:\n*_{number}_*\n\n" +
                $"Jenis Pembayaran: *{payment}*\n\n" +
                "Mohon menunggu di sekitar area. Kami akan memanggil nomor ini segera.\n\n" +
                link +
                "--------------------------------\n" +
                "*PENTING:*\nAgar nomor ini tidak hilang, silakan balas pesan ini dengan ketik: *\"OK\"*\n\n" +
                $"_RefID: {DateTime.Now:HHmmss-fff}_\n\n" +
                $"Hormat kami,\n*{_booth.Organizer}*";
        }
    }
}
