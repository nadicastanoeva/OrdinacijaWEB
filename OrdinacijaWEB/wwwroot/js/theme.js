(function () {
    var key = 'ord-theme';

    function preferred() {
        var saved = null;
        try { saved = localStorage.getItem(key); } catch (e) { }
        if (saved === 'light' || saved === 'dark') return saved;
        return window.matchMedia && window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light';
    }

    function apply(theme) {
        document.documentElement.setAttribute('data-bs-theme', theme);
        document.querySelectorAll('[data-theme-icon]').forEach(function (el) {
            el.textContent = theme === 'dark' ? '☀️' : '🌙';
        });
    }

    apply(preferred());

    document.addEventListener('DOMContentLoaded', function () {
        apply(preferred());
        document.querySelectorAll('[data-theme-toggle]').forEach(function (btn) {
            btn.addEventListener('click', function () {
                var next = document.documentElement.getAttribute('data-bs-theme') === 'dark' ? 'light' : 'dark';
                try { localStorage.setItem(key, next); } catch (e) { }
                apply(next);
            });
        });
    });
})();