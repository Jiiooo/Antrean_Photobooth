using Antrean_Photobooth.Data;
using Antrean_Photobooth.Options;
using Antrean_Photobooth.Service;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Antrean_Photobooth.Controllers
{
    [Authorize]
    [AutoValidateAntiforgeryToken]
    public class AdminsController : Controller
    {
        private readonly IQueueRepository _queue;
        private readonly WhatsAppService _whatsApp;
        private readonly BoothOptions _booth;
        private readonly ILogger<AdminsController> _logger;

        public AdminsController(IQueueRepository queue, WhatsAppService whatsApp,
            IOptions<BoothOptions> booth, ILogger<AdminsController> logger)
        {
            _queue = queue;
            _whatsApp = whatsApp;
            _booth = booth.Value;
            _logger = logger;
        }

        public IActionResult Index() => View(_booth);

        [HttpGet]
        public Task<IActionResult> GetDashboardStats() => Run(async () =>
        {
            var stats = await _queue.GetStatsAsync();
            return Json(new { success = true, data = stats });
        });

        [HttpGet]
        public Task<IActionResult> GetAntrianList() => Run(async () =>
        {
            var list = await _queue.GetListAsync();
            return Json(new
            {
                success = true,
                data = list.Select(e => new
                {
                    nomor = e.Number,
                    nama = e.Name,
                    noHp = e.Phone,
                    status = (int)e.Status,
                    jam = e.CreatedAt.ToString("HH:mm"),
                    paymentType = e.PaymentType
                })
            });
        });

        [HttpPost]
        public Task<IActionResult> PanggilSelanjutnya() => Run(async () =>
        {
            var result = await _queue.CallNextAsync();
            if (result is null)
                return Json(new { success = false, message = "Tidak ada yang menunggu." });

            var (called, next) = result;
            _whatsApp.Queue(called.Phone,
                $"Halo *{called.Name}*! 📸\n\nGiliranmu sudah tiba! Nomor Antrian: *{called.Number}*.\n" +
                "Silakan masuk ke area Photo Booth sekarang ya. Tim kami sudah menunggu.\n\n" +
                $"Hormat kami,\n*{_booth.Organizer}*");

            if (next != null)
                _whatsApp.Queue(next.Phone,
                    $"Hi *{next.Name}*! 👋\n\nSiap-siap ya! Antrianmu No. *{next.Number}* adalah giliran berikutnya.\n" +
                    "Mohon mendekat ke area Photo Booth agar tidak terlewat.\n\n" +
                    $"Hormat kami,\n*{_booth.Organizer}*");

            return Json(new { success = true, message = $"Memanggil nomor {called.Number}, {called.Name}." });
        });

        [HttpPost]
        public Task<IActionResult> UndoPanggilan() => Run(async () =>
        {
            var current = await _queue.UndoCallAsync();
            var message = current > 0
                ? $"Panggilan dibatalkan. Kembali ke nomor {current}."
                : "Panggilan dibatalkan. Belum ada nomor aktif.";
            return Json(new { success = true, message });
        });

        // Detail error hanya masuk log, tidak dikirim ke browser.
        private async Task<IActionResult> Run(Func<Task<IActionResult>> action)
        {
            try
            {
                return await action();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Operasi antrean gagal");
                return Json(new { success = false, message = "Database tidak bisa diakses. Cek koneksi lalu coba lagi." });
            }
        }
    }
}
