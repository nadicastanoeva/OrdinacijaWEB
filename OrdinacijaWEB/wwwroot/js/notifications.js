(function () {
    const POLL_INTERVAL_MS = 20000;

    function updateBadge(count) {
        const badge = document.getElementById('notifBadge');
        if (!badge) return;
        if (count > 0) {
            badge.textContent = count > 99 ? '99+' : count;
            badge.classList.remove('d-none');
        } else {
            badge.classList.add('d-none');
        }
    }

    async function fetchUnreadCount() {
        try {
            const res = await fetch('/Notifications/UnreadCount');
            if (!res.ok) return;
            const data = await res.json();
            updateBadge(data.count);
        } catch { /* тивко игнорирај - не рушиме UI */ }
    }

    async function loadDropdown() {
        const list = document.getElementById('notifDropdownList');
        if (!list) return;
        try {
            const res = await fetch('/Notifications/Recent');
            if (!res.ok) return;
            list.innerHTML = await res.text();
        } catch {
            list.innerHTML = '<div class="text-center text-danger py-3 small">' + document.body.dataset.loadError + '</div>';
        }
    }

    document.addEventListener('DOMContentLoaded', function () {
        const bellToggle = document.getElementById('notificationsBellToggle');
        if (!bellToggle) return;

        fetchUnreadCount();
        setInterval(fetchUnreadCount, POLL_INTERVAL_MS);

        bellToggle.addEventListener('click', loadDropdown);
    });
})();