// Panel operator. Data peserta selalu dimasukkan lewat textContent (bukan innerHTML).
(() => {
    const $ = id => document.getElementById(id);
    const token = document.querySelector('input[name="__RequestVerificationToken"]').value;
    const STATUS = [['waiting', 'Menunggu'], ['active', 'Sedang foto'], ['done', 'Selesai']];

    async function getJson(url, options) {
        const res = await fetch(url, { cache: 'no-store', ...options });
        // Sesi habis: server mengalihkan ke halaman login.
        if (res.redirected) { location.reload(); throw new Error('login'); }
        if (!res.ok) throw new Error(res.status);
        return res.json();
    }

    const notice = message => { $('notice').textContent = message; };

    function row(item) {
        const tr = document.createElement('tr');
        const [key, label] = STATUS[item.status];
        tr.className = key;
        const cells = [
            ['No.', item.nomor], ['Nama', item.nama], ['WhatsApp', item.noHp],
            ['Jam', item.jam], ['Bayar', item.paymentType === 'Cash' ? 'Tunai' : item.paymentType], ['Status', label]
        ];
        for (const [name, value] of cells) {
            const td = document.createElement('td');
            td.dataset.label = name;
            td.textContent = value;
            tr.append(td);
        }
        return tr;
    }

    function emptyRow(message) {
        const tr = document.createElement('tr');
        const td = document.createElement('td');
        td.colSpan = 6;
        td.className = 'empty';
        td.textContent = message;
        tr.append(td);
        return tr;
    }

    async function refresh() {
        try {
            const [stats, list] = await Promise.all([
                getJson('/Admins/GetDashboardStats'),
                getJson('/Admins/GetAntrianList')
            ]);
            if (!stats.success || !list.success) throw new Error(stats.message || list.message);
            $('statTotal').textContent = stats.data.total;
            $('statWaiting').textContent = stats.data.waiting;
            $('activeNumber').textContent = stats.data.currentNumber || '–';
            $('rows').replaceChildren(...(list.data.length
                ? list.data.map(row)
                : [emptyRow('Belum ada pendaftar. Peserta muncul di sini setelah mengambil nomor.')]));
        } catch (error) {
            $('rows').replaceChildren(emptyRow(error.message?.startsWith('Database')
                ? error.message : 'Data tidak bisa dimuat. Mencoba lagi…'));
        }
    }

    async function act(url, button) {
        button.disabled = true;
        try {
            const data = await getJson(url, { method: 'POST', headers: { RequestVerificationToken: token } });
            notice(data.message);
            await refresh();
        } catch {
            notice('Gagal menghubungi server. Muat ulang halaman lalu coba lagi.');
        } finally {
            button.disabled = false;
        }
    }

    $('callNext').addEventListener('click', e => act('/Admins/PanggilSelanjutnya', e.currentTarget));
    $('undoCall').addEventListener('click', () => {
        const dialog = $('confirmUndo');
        dialog.returnValue = '';
        dialog.showModal();
        dialog.addEventListener('close', () => {
            if (dialog.returnValue === 'yes') act('/Admins/UndoPanggilan', $('undoCall'));
        }, { once: true });
    });

    refresh();
    setInterval(refresh, 5000);
})();
