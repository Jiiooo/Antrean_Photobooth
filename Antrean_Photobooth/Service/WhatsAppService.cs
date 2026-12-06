using System.Net.Http.Json;
using Antrean_Photobooth.Options;
using Microsoft.Extensions.Options;

namespace Antrean_Photobooth.Service
{
    /// <summary>Mengirim pesan lewat bot WhatsApp (Node.js) yang URL-nya diatur di konfigurasi.</summary>
    public class WhatsAppService
    {
        private readonly IHttpClientFactory _clients;
        private readonly ILogger<WhatsAppService> _logger;
        private readonly string _apiUrl;

        public WhatsAppService(IHttpClientFactory clients, IOptions<WhatsAppOptions> options, ILogger<WhatsAppService> logger)
        {
            _clients = clients;
            _logger = logger;
            _apiUrl = options.Value.ApiUrl;
        }

        public bool Enabled => !string.IsNullOrWhiteSpace(_apiUrl);

        /// <summary>Kirim di belakang layar supaya respons web tidak menunggu bot.</summary>
        public void Queue(string phone, string message, TimeSpan delay = default)
        {
            if (!Enabled) return;
            _ = Task.Run(() => SendAsync(phone, message, delay));
        }

        private async Task SendAsync(string phone, string message, TimeSpan delay)
        {
            try
            {
                if (delay > TimeSpan.Zero) await Task.Delay(delay);
                using var client = _clients.CreateClient();
                client.Timeout = TimeSpan.FromSeconds(15);
                using var response = await client.PostAsJsonAsync(_apiUrl, new { nomor = phone, pesan = message });
                if (!response.IsSuccessStatusCode)
                    _logger.LogWarning("Bot WhatsApp menolak pesan: {Status}", response.StatusCode);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Bot WhatsApp tidak bisa dihubungi");
            }
        }
    }
}
