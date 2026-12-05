using Antrean_Photobooth.Function;
using Antrean_Photobooth.Service;
using Microsoft.AspNetCore.Mvc;
using System.Data;
using System.Text.RegularExpressions;
using System.Data.SqlClient; // Gunakan Microsoft.Data.SqlClient jika Anda pakai .NET Core terbaru

namespace Antrean_Photobooth.Controllers
{
    public class HomeController : Controller
    {
        private readonly DatabaseAccessLayer _db;
        private readonly ILogger<HomeController> _logger;

        public HomeController(ILogger<HomeController> logger)
        {
            _logger = logger;
            _db = new DatabaseAccessLayer(); // Instansiasi sesuai kode Anda
        }

        public IActionResult Index()
        {
            return View();
        }

        // --- 1. GET: MENDAPATKAN STATUS ANTRIAN (REALTIME) ---
        // Dipanggil oleh AJAX setiap 3 detik
        [HttpGet]
        public IActionResult GetQueueStatus()
        {
            int currentServed = 0;
            int sisaMenunggu = 0;

            using (SqlConnection conn = new SqlConnection(_db.ConnectionString))
            {
                conn.Open();

                // 1. Ambil Nomor Terakhir Dipanggil (Status=1)
                // HAPUS filter CAST(Date...
                string queryServed = "SELECT TOP 1 Queue FROM TBL_Queue WHERE Status = 1 ORDER BY ID DESC";
                using (SqlCommand cmd = new SqlCommand(queryServed, conn))
                {
                    var res = cmd.ExecuteScalar();
                    if (res != null) currentServed = Convert.ToInt32(res);
                }

                // 2. Hitung Sisa Antrian (Status=0)
                // HAPUS filter CAST(Date...
                string queryWait = "SELECT COUNT(*) FROM TBL_Queue WHERE Status = 0";
                using (SqlCommand cmd = new SqlCommand(queryWait, conn))
                {
                    var res = cmd.ExecuteScalar();
                    if (res != null) sisaMenunggu = Convert.ToInt32(res);
                }
            }

            var data = new
            {
                currentNumber = currentServed,
                totalWaiting = sisaMenunggu,
                isActive = currentServed > 0
            };

            return Json(data);
        }

        // --- 2. POST: MENDAFTAR ANTRIAN BARU ---
        // Dipanggil saat tombol "Daftar" di modal diklik
        [HttpPost]
        public async Task<IActionResult> DaftarBaru(string nama, string email, string noTelp, string paymentType) // Tambahkan parameter paymentType
        {
            // --- 1. VALIDASI INPUT ---
            if (string.IsNullOrEmpty(noTelp) || !Regex.IsMatch(noTelp, @"^\d+$"))
            {
                return Json(new { success = false, message = "Nomor Telepon tidak valid. Harap masukkan hanya angka." });
            }

            if (noTelp.Length < 8 || noTelp.Length > 20)
            {
                return Json(new { success = false, message = "Nomor Telepon terlalu pendek atau panjang." });
            }

            // Default payment type jika null (misalnya dari request lama)
            string actualPaymentType = string.IsNullOrEmpty(paymentType) ? "Cash" : paymentType;

            int newQueueNumber = 0;
            string waStatus = "";

            try
            {
                // --- 2. SIMPAN KE DATABASE ---
                using (SqlConnection conn = new SqlConnection(_db.ConnectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand("sp_InsertAntrian", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.AddWithValue("@Name", nama);
                        cmd.Parameters.AddWithValue("@Email", email ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@No_Telp", noTelp);
                        cmd.Parameters.AddWithValue("@PaymentType", actualPaymentType); // Tambahkan parameter PaymentType

                        var result = cmd.ExecuteScalar();
                        if (result != null) newQueueNumber = Convert.ToInt32(result);
                    }
                }

                // --- 3. KIRIM WHATSAPP (HUMANIZED STRATEGY) ---
                if (newQueueNumber > 0)
                {
                    // ... (Kode pengiriman WA sama seperti sebelumnya) ...
                    // A. VARIASI SAPAAN (Agar awal pesan tidak selalu sama)
                    string[] sapaanList = { "Halo", "Hai", "Syalom", "Hi", "Selamat Datang" };
                    string sapaan = sapaanList[new Random().Next(sapaanList.Length)];

                    // B. VARIASI EMOJI (Agar visual pesan beda-beda dikit)
                    string[] emojiList = { "👋", "🙏", "✨", "📸", "😊" };
                    string emoji = emojiList[new Random().Next(emojiList.Length)];

                    // C. KODE UNIK (Agar MD5 Hash pesan selalu 100% unik)
                    string refCode = DateTime.Now.ToString("HHmmss-fff");

                    // D. SUSUN PESAN
                    string pesanWA =
                        $"{sapaan} *{nama}*! {emoji}\n\n" +
                        $"Pendaftaran *Photo Booth Natal NHKBP Tj. Piayu* berhasil masuk.\n\n" +
                        $"🎟️ Nomor Antrian:\n" +
                        $"*_{newQueueNumber}_*\n\n" +
                        $"Jenis Pembayaran: *{actualPaymentType}*\n\n" + // Tambahkan info pembayaran di WA
                        $"Mohon menunggu di sekitar area. Kami akan memanggil nomor ini segera.\n\n" +

                        // --- TAMBAHAN LINK MONITORING ---
                        $"📱 Pantau antrian realtime di:\n" +
                        $"https://photobooth.nhkbptjpiayu.web.id\n\n" +
                        // --------------------------------

                        $"--------------------------------\n" +
                        $"*PENTING:*\n" +
                        $"Agar nomor ini tidak hilang, silakan balas pesan ini dengan ketik: *\"OK\"*\n\n" +
                        $"_RefID: {refCode}_\n\n" +
                        $"Hormat kami,\n" +
                        $"*Panitia Dokumentasi NHKBP Tj. Piayu*";

                    // E. SIMULASI DELAY MANUSIA (Jeda 2-5 detik sebelum kirim)
                    Task.Run(async () =>
                    {
                        await Task.Delay(new Random().Next(1000, 3000));
                        await WhatsAppService.KirimPesan(noTelp, pesanWA);
                    });

                    waStatus = "SUKSES";
                }

                // --- 4. RETURN RESPON ---
                if (waStatus == "SUKSES")
                {
                    return Json(new { success = true, message = "Berhasil Mendaftar", yourNumber = newQueueNumber });
                }
                else
                {
                    return Json(new { success = true, message = "Daftar Berhasil (WA Pending)", yourNumber = newQueueNumber });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Terjadi kesalahan server: " + ex.Message });
            }
        }



    }
}