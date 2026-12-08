// Login demo: dicek di browser saja. Bukan rahasia — kredensialnya tertulis di halaman.
(() => {
    const form = document.getElementById('loginForm');
    const error = document.getElementById('loginError');
    form.addEventListener('submit', event => {
        event.preventDefault();
        if (form.username.value.trim() === 'operator' && form.password.value === 'demo-only') {
            try { localStorage.setItem('antrean-demo-login', '1'); } catch { /* abaikan */ }
            location.href = 'operator.html';
        } else {
            error.textContent = 'Nama pengguna atau kata sandi salah.';
            error.hidden = false;
            form.password.value = '';
            form.password.focus();
        }
    });
})();
