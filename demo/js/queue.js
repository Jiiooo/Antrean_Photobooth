// Halaman antrean untuk tamu (demo). Data dari DemoStore, bukan server.
(() => {
    const $ = id => document.getElementById(id);
    const dialog = $('registerDialog');
    const form = $('registerForm');
    const TICKET_KEY = 'antrean-nomor';
    let current = null;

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

    function refresh() {
        const data = DemoStore.status();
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
        renderTicket();
    }

    // QR palsu: pola acak tetap + tulisan CONTOH, jelas bukan QRIS sungguhan.
    function fakeQr() {
        const n = 25, cell = 8, size = n * cell;
        let seed = 7;
        const rnd = () => (seed = (seed * 16807) % 2147483647) / 2147483647;
        const finder = (x, y) => (x < 7 && y < 7) || (x >= n - 7 && y < 7) || (x < 7 && y >= n - 7);
        let rects = '';
        for (let y = 0; y < n; y++) for (let x = 0; x < n; x++) {
            if (finder(x, y)) continue;
            if (rnd() > .5) rects += `<rect x="${x * cell}" y="${y * cell}" width="${cell}" height="${cell}"/>`;
        }
        const eye = (x, y) => `<rect x="${x * cell + 4}" y="${y * cell + 4}" width="${6 * cell}" height="${6 * cell}" fill="none" stroke="#10211f" stroke-width="8"/><rect x="${(x + 2) * cell}" y="${(y + 2) * cell}" width="${3 * cell}" height="${3 * cell}"/>`;
        return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="-8 -8 ${size + 16} ${size + 16}" role="img" aria-label="Contoh kode QR palsu, bukan QRIS asli">
            <rect x="-8" y="-8" width="${size + 16}" height="${size + 16}" fill="#fff"/>
            <g fill="#10211f" opacity=".35">${rects}${eye(0, 0)}${eye(n - 7, 0)}${eye(0, n - 7)}</g>
            <g transform="rotate(-20 ${size / 2} ${size / 2})">
                <rect x="-10" y="${size / 2 - 26}" width="${size + 20}" height="52" fill="#a8321f"/>
                <text x="${size / 2}" y="${size / 2 - 2}" text-anchor="middle" fill="#fff" font-family="system-ui, sans-serif" font-weight="800" font-size="22">CONTOH</text>
                <text x="${size / 2}" y="${size / 2 + 18}" text-anchor="middle" fill="#fff" font-family="system-ui, sans-serif" font-weight="700" font-size="13">bukan QRIS asli</text>
            </g>
        </svg>`;
    }
    $('fakeQr').innerHTML = fakeQr();

    function showError(message) {
        $('formError').textContent = message;
        $('formError').hidden = !message;
    }

    $('openForm').addEventListener('click', () => { showError(''); dialog.showModal(); });
    $('closeForm').addEventListener('click', () => dialog.close());
    $('forgetTicket').addEventListener('click', () => {
        try { localStorage.removeItem(TICKET_KEY); } catch { /* abaikan */ }
        renderTicket(null);
        $('openForm').focus();
    });
    form.addEventListener('change', () => {
        const qris = form.paymentType.value === 'QRIS';
        $('qrisPanel').hidden = !qris;
        $('submitForm').textContent = qris ? 'Sudah transfer, ambil nomor' : 'Ambil nomor';
    });

    form.addEventListener('submit', event => {
        event.preventDefault();
        if (!form.nama.value.trim()) { form.nama.focus(); return showError('Isi nama lengkap.'); }
        if (!/^[0-9]{8,15}$/.test(form.noTelp.value.trim())) { form.noTelp.focus(); return showError('Nomor WhatsApp harus 8 sampai 15 digit angka.'); }
        if (!form.email.validity.valid) { form.email.focus(); return showError('Format email belum benar.'); }

        showError('');
        const number = DemoStore.register(form.nama.value.trim(), form.noTelp.value.trim(),
            form.email.value.trim(), form.paymentType.value);
        saveTicket(number);
        form.reset();
        form.dispatchEvent(new Event('change'));
        dialog.close();
        refresh();
        $('myTicket').scrollIntoView({ block: 'nearest' });
        $('forgetTicket').focus();
    });

    DemoStore.subscribe(refresh);
    refresh();
})();
