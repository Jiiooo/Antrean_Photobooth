// Halaman antrean untuk tamu.
(() => {
    const $ = id => document.getElementById(id);
    const dialog = $('registerDialog');
    const form = $('registerForm');
    const TICKET_KEY = 'antrean-nomor';
    let current = null;

    // Nomor tamu disimpan di perangkat (per hari) supaya tidak perlu screenshot saja.
    const today = () => new Date().toDateString();
    function readTicket() {
        try {
            const t = JSON.parse(localStorage.getItem(TICKET_KEY));
            return t && t.day === today() ? t.number : null;
        } catch { return null; }
    }
    function saveTicket(number) {
        try { localStorage.setItem(TICKET_KEY, JSON.stringify({ number, day: today() })); } catch { /* mode privat */ }
    }

    function renderTicket(number = readTicket()) {
        $('myTicket').hidden = !number;
        if (!number) return;
        $('ticketNumber').textContent = number;
        const ahead = number - (current ?? 0);
        $('ticketHint').textContent =
            current === null ? 'Menunggu data antrean.' :
            ahead > 1 ? `${ahead - 1} nomor lagi sebelum giliranmu.` :
            ahead === 1 ? 'Giliranmu berikutnya. Mendekat ke area foto.' :
            ahead === 0 ? 'Sekarang giliranmu. Silakan masuk.' :
            'Nomormu sudah lewat. Hubungi panitia bila belum foto.';
    }

    async function refresh() {
        try {
            const res = await fetch('/Home/GetQueueStatus', { cache: 'no-store' });
            if (!res.ok) throw new Error();
            const data = await res.json();
            const board = $('currentNumber');
            if (current !== null && data.currentNumber !== current) {
                board.classList.remove('flash');
                void board.offsetWidth;
                board.classList.add('flash');
            }
            current = data.currentNumber;
            board.textContent = current || '–';
            $('totalWaiting').textContent = data.totalWaiting;
            $('boardState').textContent = current ? 'Sesi foto berlangsung' : 'Belum ada nomor yang dipanggil';
        } catch {
            $('boardState').textContent = 'Koneksi terputus, mencoba lagi…';
        }
        renderTicket();
    }

    function showError(message) {
        $('formError').textContent = message;
        $('formError').hidden = !message;
    }

    $('openForm').addEventListener('click', () => { showError(''); dialog.showModal(); });
    $('closeForm').addEventListener('click', () => dialog.close());
    $('forgetTicket').addEventListener('click', () => {
        try { localStorage.removeItem(TICKET_KEY); } catch { /* abaikan */ }
        renderTicket(null);
    });
    form.addEventListener('change', () => {
        const qris = form.paymentType.value === 'QRIS';
        $('qrisPanel').hidden = !qris;
        $('submitForm').textContent = qris ? 'Sudah transfer, ambil nomor' : 'Ambil nomor';
    });

    form.addEventListener('submit', async event => {
        event.preventDefault();
        if (!form.nama.value.trim()) { form.nama.focus(); return showError('Isi nama lengkap.'); }
        if (!/^[0-9]{8,15}$/.test(form.noTelp.value.trim())) { form.noTelp.focus(); return showError('Nomor WhatsApp harus 8 sampai 15 digit angka.'); }
        if (!form.email.validity.valid) { form.email.focus(); return showError('Format email belum benar.'); }

        const button = $('submitForm');
        const label = button.textContent;
        button.disabled = true;
        button.textContent = 'Menyimpan…';
        showError('');
        try {
            const res = await fetch('/Home/DaftarBaru', { method: 'POST', body: new URLSearchParams(new FormData(form)) });
            if (res.status === 429) return showError('Terlalu banyak percobaan. Tunggu satu menit.');
            const data = await res.json();
            if (!data.success) return showError(data.message);
            saveTicket(data.yourNumber);
            form.reset();
            form.dispatchEvent(new Event('change'));
            dialog.close();
            await refresh();
            renderTicket(data.yourNumber);
            $('myTicket').scrollIntoView({ block: 'nearest' });
        } catch {
            showError('Tidak bisa menghubungi server. Periksa koneksi lalu coba lagi.');
        } finally {
            button.disabled = false;
            if (button.textContent === 'Menyimpan…') button.textContent = label;
        }
    });

    refresh();
    setInterval(refresh, 3000);
})();
