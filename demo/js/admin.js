// Panel operator (demo). Data peserta selalu dimasukkan lewat textContent (bukan innerHTML).
(() => {
    let loggedIn = false;
    try { loggedIn = localStorage.getItem('antrean-demo-login') === '1'; } catch { /* abaikan */ }
    if (!loggedIn) { location.replace('login.html'); return; }

    const $ = id => document.getElementById(id);
    const STATUS = [['waiting', 'Menunggu'], ['active', 'Sedang foto'], ['done', 'Selesai']];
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

    function refresh() {
        const stats = DemoStore.stats();
        const list = DemoStore.list();
        $('statTotal').textContent = stats.total;
        $('statWaiting').textContent = stats.waiting;
        $('activeNumber').textContent = stats.currentNumber || '–';
        $('rows').replaceChildren(...(list.length
            ? list.map(row)
            : [emptyRow('Belum ada pendaftar. Peserta muncul di sini setelah mengambil nomor.')]));
    }

    $('callNext').addEventListener('click', () => notice(DemoStore.callNext().message));
    $('undoCall').addEventListener('click', () => {
        const dialog = $('confirmUndo');
        dialog.returnValue = '';
        dialog.showModal();
        dialog.addEventListener('close', () => {
            if (dialog.returnValue === 'yes') notice(DemoStore.undo().message);
        }, { once: true });
    });
    $('logout').addEventListener('click', () => {
        try { localStorage.removeItem('antrean-demo-login'); } catch { /* abaikan */ }
        location.href = 'login.html';
    });

    DemoStore.subscribe(refresh);
    refresh();
})();
