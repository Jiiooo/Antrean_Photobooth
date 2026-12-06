using Antrean_Photobooth.Models;

namespace Antrean_Photobooth.Data
{
    public interface IQueueRepository
    {
        Task<QueueStatus> GetStatusAsync();
        Task<int> RegisterAsync(string name, string email, string phone, string paymentType);
        Task<AdminStats> GetStatsAsync();
        Task<IReadOnlyList<QueueEntry>> GetListAsync();
        /// <summary>Null bila tidak ada yang menunggu.</summary>
        Task<CallResult> CallNextAsync();
        /// <summary>Mengembalikan nomor aktif setelah pembatalan.</summary>
        Task<int> UndoCallAsync();
    }
}
