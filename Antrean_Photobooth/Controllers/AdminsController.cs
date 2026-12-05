using Antrean_Photobooth.Function; // Pastikan namespace ini benar
using Antrean_Photobooth.Service;
using Microsoft.AspNetCore.Mvc;
using System.Data;
using System.Data.SqlClient;

namespace Antrean_Photobooth.Controllers
{
    public class AdminsController : Controller
    {
        private readonly DatabaseAccessLayer _db;

        public AdminsController()
        {
            _db = new DatabaseAccessLayer();
        }

        // Halaman Utama Admin
        public IActionResult Index()
        {
            return View();
        }

        // --- API: Get Statistik untuk Dashboard ---
        [HttpGet]
        public IActionResult GetDashboardStats()
        {
            try
            {
                var stats = new { TotalDaftar = 0, SisaAntrian = 0, NomorSekarang = 0 };

                using (SqlConnection conn = new SqlConnection(_db.ConnectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand("sp_GetAdminStats", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                stats = new
                                {
                                    TotalDaftar = Convert.ToInt32(reader["TotalDaftar"]),
                                    SisaAntrian = Convert.ToInt32(reader["SisaAntrian"]),
                                    NomorSekarang = Convert.ToInt32(reader["NomorSekarang"])
                                };
                            }
                        }
                    }
                }
                return Json(new { success = true, data = stats });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
        // --- API: Panggil Antrian Selanjutnya (VERSI UPDATE STORED PROC) ---
        [HttpPost]
        public IActionResult PanggilSelanjutnya()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_db.ConnectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand("sp_CallNext", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read() && reader["Call_Queue"] != DBNull.Value)
                            {
                                // 1. AMBIL DATA UTAMA (YANG DIPANGGIL)
                                int callQueue = Convert.ToInt32(reader["Call_Queue"]);
                                string callName = reader["Call_Name"].ToString();
                                string callTelp = reader["Call_Telp"].ToString();

                                // A. KIRIM WA PANGGILAN
                                Task.Run(async () =>
                                {
                                    string pesanPanggil =
                                        $"Halo *{callName}*! 📸\n\n" +
                                        $"Giliranmu sudah tiba! Nomor Antrian: *{callQueue}*.\n" +
                                        $"Silakan masuk ke area Photo Booth sekarang ya. Tim kami sudah menunggu.\n\n" +
                                        $"Hormat kami,\n" +
                                        $"*Panitia Dokumentasi NHKBP Tj. Piayu*";

                                    await WhatsAppService.KirimPesan(callTelp, pesanPanggil);
                                });

                                string infoWA = $"Panggil: {callName}";

                                // 2. AMBIL DATA REMINDER (JIKA ADA)
                                if (reader["Prep_Queue"] != DBNull.Value)
                                {
                                    int prepQueue = Convert.ToInt32(reader["Prep_Queue"]);
                                    string prepName = reader["Prep_Name"].ToString();
                                    string prepTelp = reader["Prep_Telp"].ToString();

                                    // B. KIRIM WA PERSIAPAN
                                    Task.Run(async () =>
                                    {
                                        string pesanSiap =
                                            $"Hi *{prepName}*! 👋\n\n" +
                                            $"Siap-siap ya! Antrianmu No. *{prepQueue}* adalah giliran berikutnya.\n" +
                                            $"Mohon mendekat ke area Photo Booth agar tidak terlewat.\n\n" +
                                            $"Hormat kami,\n" +
                                            $"*Panitia Dokumentasi NHKBP Tj. Piayu*";

                                        await WhatsAppService.KirimPesan(prepTelp, pesanSiap);
                                    });

                                    infoWA += $" | Siap: {prepName}";
                                }

                                return Json(new { success = true, message = $"Memanggil No. {callQueue}", calledNumber = callQueue, debug_wa = infoWA });
                            }
                            else
                            {
                                return Json(new { success = false, message = "Antrian Habis! Tidak ada yang menunggu." });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error: " + ex.Message });
            }
        }

        // --- API: Batalkan Panggilan Terakhir (Undo) ---
        [HttpPost]
        public IActionResult UndoPanggilan()
        {
            int currentNumber = 0;
            try
            {
                using (SqlConnection conn = new SqlConnection(_db.ConnectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand("sp_UndoCall", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        var result = cmd.ExecuteScalar();
                        if (result != null)
                        {
                            currentNumber = Convert.ToInt32(result);
                        }
                    }
                }
                return Json(new { success = true, message = "Panggilan Dibatalkan. Kembali ke No: " + currentNumber });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }


        // --- API: Ambil Daftar Tabel Antrian ---
        [HttpGet]
        [HttpGet]
        public IActionResult GetAntrianList()
        {
            var listAntrian = new List<object>();
            try
            {
                using (SqlConnection conn = new SqlConnection(_db.ConnectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand("sp_GetQueueList", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                // Cek apakah kolom PaymentType NULL (untuk data lama)
                                string bayar = reader["PaymentType"] != DBNull.Value
                                               ? reader["PaymentType"].ToString()
                                               : "-";

                                listAntrian.Add(new
                                {
                                    id = reader["ID"],
                                    nama = reader["Name"],
                                    noHp = reader["No_Telp"],
                                    nomor = reader["Queue"],
                                    status = Convert.ToInt32(reader["Status"]),
                                    jam = Convert.ToDateTime(reader["Date"]).ToString("HH:mm"),

                                    // TAMBAHKAN INI:
                                    paymentType = bayar
                                });
                            }
                        }
                    }
                }
                return Json(new { success = true, data = listAntrian });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }


    }
}