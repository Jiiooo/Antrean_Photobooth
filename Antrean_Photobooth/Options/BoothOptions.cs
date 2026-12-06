namespace Antrean_Photobooth.Options
{
    /// <summary>Teks dan harga acara, dibaca dari bagian "Booth" di konfigurasi.</summary>
    public class BoothOptions
    {
        public string EventName { get; set; } = "Photo Booth";
        public string Organizer { get; set; } = "Panitia Dokumentasi";
        public int Price { get; set; } = 15000;
        public int SessionMinutes { get; set; } = 5;
        public string QrisImage { get; set; } = "";
        public string QrisRecipient { get; set; } = "";
        public string PublicUrl { get; set; } = "";
    }

    public class AdminOptions
    {
        public string Username { get; set; } = "";
        public string Password { get; set; } = "";
    }

    public class WhatsAppOptions
    {
        /// <summary>Endpoint bot Node.js pengirim pesan. Kosong = notifikasi dimatikan.</summary>
        public string ApiUrl { get; set; } = "";
    }
}
