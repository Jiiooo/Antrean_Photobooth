using Antrean_Photobooth.Models;

namespace Antrean_Photobooth.Data
{
    /// <summary>
    /// Antrean contoh di memori untuk mencoba aplikasi tanpa SQL Server.
    /// Hanya dipakai bila Demo:Enabled = true. Ukurannya dibatasi agar demo publik
    /// tidak bisa membuat memori terus membengkak.
    /// </summary>
    public class DemoQueueRepository : IQueueRepository
    {
        public const int MaxEntries = 500;

        private readonly object _lock = new();
        private readonly List<QueueEntry> _entries = new();
        private int _nextNumber = 1;

        public DemoQueueRepository()
        {
            string[] names = { "Ruth Simanjuntak", "Daniel Siregar", "Grace Hutapea", "Yosua Nainggolan",
                "Maria Tampubolon", "Samuel Pardede", "Debora Sihombing", "Andreas Manurung", "Lestari Panjaitan" };
            var start = DateTime.Today.AddHours(18);
            for (var i = 0; i < names.Length; i++)
            {
                var state = i < 3 ? QueueState.Done : i == 3 ? QueueState.Active : QueueState.Waiting;
                _entries.Add(new QueueEntry(_nextNumber, _nextNumber++, names[i], $"08000000{i + 1:00}",
                    i % 3 == 0 ? "QRIS" : "Cash", state, start.AddMinutes(i * 4)));
            }
        }

        public Task<QueueStatus> GetStatusAsync() => Locked(() => new QueueStatus(Current(), Waiting()));

        public Task<AdminStats> GetStatsAsync() => Locked(() => new AdminStats(_entries.Count, Waiting(), Current()));

        public Task<IReadOnlyList<QueueEntry>> GetListAsync() => Locked<IReadOnlyList<QueueEntry>>(() => _entries.ToList());

        public Task<int> RegisterAsync(string name, string email, string phone, string paymentType) => Locked(() =>
        {
            if (_entries.Count >= MaxEntries)
            {
                // Buang entri selesai yang paling lama; bila tidak ada, yang menunggu paling lama.
                var drop = _entries.FindIndex(e => e.Status == QueueState.Done);
                if (drop < 0) drop = _entries.FindIndex(e => e.Status == QueueState.Waiting);
                _entries.RemoveAt(drop < 0 ? 0 : drop);
            }

            var number = _nextNumber++;
            _entries.Add(new QueueEntry(number, number, name, phone, paymentType, QueueState.Waiting, DateTime.Now));
            return number;
        });

        public Task<CallResult> CallNextAsync() => Locked(() =>
        {
            var index = _entries.FindIndex(e => e.Status == QueueState.Waiting);
            if (index < 0) return null;

            SetAll(QueueState.Active, QueueState.Done);
            _entries[index] = _entries[index] with { Status = QueueState.Active };
            var next = _entries.FirstOrDefault(e => e.Status == QueueState.Waiting);
            return new CallResult(ToGuest(_entries[index]), next is null ? null : ToGuest(next));
        });

        public Task<int> UndoCallAsync() => Locked(() =>
        {
            SetAll(QueueState.Active, QueueState.Waiting);
            var previous = _entries.FindLastIndex(e => e.Status == QueueState.Done);
            if (previous >= 0) _entries[previous] = _entries[previous] with { Status = QueueState.Active };
            return Current();
        });

        private int Current() => _entries.LastOrDefault(e => e.Status == QueueState.Active)?.Number ?? 0;
        private int Waiting() => _entries.Count(e => e.Status == QueueState.Waiting);
        private static Guest ToGuest(QueueEntry e) => new(e.Number, e.Name, e.Phone);

        private void SetAll(QueueState from, QueueState to)
        {
            for (var i = 0; i < _entries.Count; i++)
                if (_entries[i].Status == from) _entries[i] = _entries[i] with { Status = to };
        }

        private Task<T> Locked<T>(Func<T> action)
        {
            lock (_lock) return Task.FromResult(action());
        }
    }
}
