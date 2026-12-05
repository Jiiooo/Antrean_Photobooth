using System;
using System.Net.Http;
using System.Text;
using System.Text.Json; // Pastikan pakai ini untuk JSON
using System.Threading.Tasks;

namespace Antrean_Photobooth.Service
{
    public class WhatsAppService
    {
        // URL API Bot Node.js Lokal (VPS)
        // Karena ASP.NET dan Node.js ada di mesin yang sama, kita pakai localhost:3000
        private const string API_URL = "http://localhost:3000/kirim-pesan";

        public static async Task<string> KirimPesan(string noHp, string pesan)
        {
            try
            {
                using (var client = new HttpClient())
                {
                    // 1. Siapkan Data (Payload) sesuai format yang diminta index.js
                    var payload = new
                    {
                        nomor = noHp,
                        pesan = pesan
                    };

                    // 2. Ubah ke JSON String
                    string jsonString = JsonSerializer.Serialize(payload);

                    // 3. Buat Content untuk dikirim
                    var content = new StringContent(jsonString, Encoding.UTF8, "application/json");

                    // 4. Kirim ke Node.js (POST)
                    var response = await client.PostAsync(API_URL, content);

                    // 5. Baca Hasilnya
                    string responseString = await response.Content.ReadAsStringAsync();

                    if (response.IsSuccessStatusCode)
                    {
                        // Sukses (Node.js membalas 200 OK)
                        return "SUKSES";
                    }
                    else
                    {
                        // Gagal (Misal Node.js mati atau error)
                        return "GAGAL: " + response.StatusCode + " - " + responseString;
                    }
                }
            }
            catch (Exception ex)
            {
                // Error Koneksi (Misal lupa menyalakan 'node index.js')
                return "ERROR KONEKSI: Pastikan bot Node.js sudah jalan! Detail: " + ex.Message;
            }
        }
    }
}