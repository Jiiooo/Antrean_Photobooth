namespace Antrean_Photobooth.Models
{
    public enum QueueState { Waiting = 0, Active = 1, Done = 2 }

    public record QueueEntry(int Id, int Number, string Name, string Phone, string PaymentType, QueueState Status, DateTime CreatedAt);

    public record Guest(int Number, string Name, string Phone);

    /// <summary>Hasil memanggil antrean: yang dipanggil dan (bila ada) giliran berikutnya.</summary>
    public record CallResult(Guest Called, Guest Next);

    public record QueueStatus(int CurrentNumber, int TotalWaiting);

    public record AdminStats(int Total, int Waiting, int CurrentNumber);
}
