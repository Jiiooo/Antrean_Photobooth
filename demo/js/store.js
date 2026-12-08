// Penyimpanan antrean di browser (pengganti server untuk demo statis).
// Data contoh sama dengan Data/DemoQueueRepository.cs: nama palsu, nomor 08000000xx.
// Sinkron antar-tab lewat BroadcastChannel dan event `storage`.
const DemoStore = (() => {
    const KEY = 'antrean-demo-data';
    const MAX = 500;
    const WAITING = 0, ACTIVE = 1, DONE = 2;
    const channel = 'BroadcastChannel' in window ? new BroadcastChannel('antrean-demo') : null;
    const listeners = new Set();
    let memory = null; // cadangan bila localStorage diblokir

    const pad = n => String(n).padStart(2, '0');
    const clock = d => `${pad(d.getHours())}.${pad(d.getMinutes())}`;

    function seed() {
        const names = ['Ruth Simanjuntak', 'Daniel Siregar', 'Grace Hutapea', 'Yosua Nainggolan',
            'Maria Tampubolon', 'Samuel Pardede', 'Debora Sihombing', 'Andreas Manurung', 'Lestari Panjaitan'];
        const start = new Date(); start.setHours(18, 0, 0, 0);
        const entries = names.map((nama, i) => ({
            nomor: i + 1, nama, noHp: `08000000${pad(i + 1)}`,
            paymentType: i % 3 === 0 ? 'QRIS' : 'Cash',
            status: i < 3 ? DONE : i === 3 ? ACTIVE : WAITING,
            jam: clock(new Date(start.getTime() + i * 4 * 60000))
        }));
        return { entries, next: names.length + 1 };
    }

    function load() {
        try {
            const raw = localStorage.getItem(KEY);
            if (raw) return JSON.parse(raw);
        } catch { if (memory) return memory; }
        const data = seed();
        save(data, false);
        return data;
    }

    function save(data, notify = true) {
        memory = data;
        try { localStorage.setItem(KEY, JSON.stringify(data)); } catch { /* mode privat */ }
        if (notify) {
            channel?.postMessage('changed');
            listeners.forEach(fn => fn());
        }
    }

    const current = d => [...d.entries].reverse().find(e => e.status === ACTIVE)?.nomor ?? 0;
    const waiting = d => d.entries.filter(e => e.status === WAITING).length;
    const setAll = (d, from, to) => d.entries.forEach(e => { if (e.status === from) e.status = to; });

    channel?.addEventListener('message', () => listeners.forEach(fn => fn()));
    window.addEventListener('storage', e => { if (e.key === KEY || e.key === null) listeners.forEach(fn => fn()); });

    return {
        WAITING, ACTIVE, DONE,
        subscribe: fn => listeners.add(fn),
        status() { const d = load(); return { currentNumber: current(d), totalWaiting: waiting(d) }; },
        stats() { const d = load(); return { total: d.entries.length, waiting: waiting(d), currentNumber: current(d) }; },
        list: () => load().entries,
        register(nama, noHp, email, paymentType) {
            const d = load();
            if (d.entries.length >= MAX) {
                let drop = d.entries.findIndex(e => e.status === DONE);
                if (drop < 0) drop = d.entries.findIndex(e => e.status === WAITING);
                d.entries.splice(drop < 0 ? 0 : drop, 1);
            }
            const nomor = d.next++;
            d.entries.push({ nomor, nama, noHp, paymentType, status: WAITING, jam: clock(new Date()) });
            save(d);
            return nomor;
        },
        callNext() {
            const d = load();
            const entry = d.entries.find(e => e.status === WAITING);
            if (!entry) return { success: false, message: 'Tidak ada yang menunggu.' };
            setAll(d, ACTIVE, DONE);
            entry.status = ACTIVE;
            save(d);
            return { success: true, message: `Memanggil nomor ${entry.nomor}, ${entry.nama}. (Demo: pesan WhatsApp tidak dikirim.)` };
        },
        undo() {
            const d = load();
            setAll(d, ACTIVE, WAITING);
            const prev = [...d.entries].reverse().find(e => e.status === DONE);
            if (prev) prev.status = ACTIVE;
            save(d);
            const now = current(d);
            return { success: true, message: now > 0 ? `Panggilan dibatalkan. Kembali ke nomor ${now}.` : 'Panggilan dibatalkan. Belum ada nomor aktif.' };
        },
        reset() {
            try { localStorage.removeItem('antrean-nomor'); } catch { /* abaikan */ }
            save(seed());
        }
    };
})();

// Tombol "Reset data demo" di banner (ada di setiap halaman).
document.getElementById('resetDemo')?.addEventListener('click', () => {
    if (confirm('Kembalikan antrean ke data contoh? Pendaftaran yang kamu buat akan hilang.')) {
        DemoStore.reset();
        location.reload();
    }
});
