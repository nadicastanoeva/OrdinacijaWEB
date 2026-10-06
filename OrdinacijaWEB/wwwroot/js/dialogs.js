(function () {
    'use strict';

    var T = window.ordDialogText || {};
    function t(key, fallback) { return T[key] || fallback; }

    var TYPES = {
        delete: { icon: 'bi-trash3-fill', tone: 'danger', title: 'TitleDelete', ok: 'Delete', okFallback: 'Delete', titleFallback: 'Delete this item?' },
        purge: { icon: 'bi-exclamation-triangle-fill', tone: 'danger', title: 'TitlePurge', ok: 'DeleteForever', okFallback: 'Delete permanently', titleFallback: 'Delete permanently?' },
        restore: { icon: 'bi-arrow-counterclockwise', tone: 'success', title: 'TitleRestore', ok: 'Restore', okFallback: 'Restore', titleFallback: 'Restore this item?' },
        cancel: { icon: 'bi-calendar-x-fill', tone: 'warning', title: 'TitleCancel', ok: 'CancelAppt', okFallback: 'Cancel appointment', titleFallback: 'Cancel appointment?' },
        confirm: { icon: 'bi-question-lg', tone: 'primary', title: 'TitleConfirm', ok: 'Confirm', okFallback: 'Confirm', titleFallback: 'Please confirm' }
    };

    var lastFocus = null;

    /* Views mark everything as "delete", so pick the real kind from the message. */
    function resolveType(type, message) {
        if (type && type !== 'delete' && TYPES[type]) return type;
        var m = (message || '').toLowerCase();
        if (m.indexOf('permanent') > -1) return 'purge';
        if (m.indexOf('restore') > -1) return 'restore';
        if (m.indexOf('cancel') > -1) return 'cancel';
        if (m.indexOf('delete') > -1 || m.indexOf('remove') > -1) return 'delete';
        return TYPES[type] ? type : 'confirm';
    }

    function el(tag, cls, html) {
        var n = document.createElement(tag);
        if (cls) n.className = cls;
        if (html != null) n.innerHTML = html;
        return n;
    }
    function esc(s) {
        var d = document.createElement('div');
        d.textContent = s == null ? '' : String(s);
        return d.innerHTML;
    }

    /* ---------------- Confirm modal ---------------- */
    function ordConfirm(opts) {
        opts = opts || {};
        var cfg = TYPES[resolveType(opts.type, opts.message)] || TYPES.confirm;
        var cancelLabel = cfg.tone === 'warning' ? t('GoBack', 'Go back') : t('Cancel', 'Cancel');

        return new Promise(function (resolve) {
            lastFocus = document.activeElement;

            var overlay = el('div', 'ord-dlg-overlay');
            var box = el('div', 'ord-dlg ord-dlg-' + cfg.tone);
            box.setAttribute('role', 'alertdialog');
            box.setAttribute('aria-modal', 'true');
            box.setAttribute('aria-labelledby', 'ordDlgTitle');
            box.setAttribute('aria-describedby', 'ordDlgMsg');

            box.innerHTML =
                '<div class="ord-dlg-top">' +
                '<div class="ord-dlg-icon"><i class="bi ' + cfg.icon + '"></i></div>' +
                '<h5 class="ord-dlg-title" id="ordDlgTitle" translate="no">' + esc(opts.title || t(cfg.title, cfg.titleFallback)) + '</h5>' +
                '</div>' +
                '<div class="ord-dlg-body"><p class="ord-dlg-msg" id="ordDlgMsg">' + esc(opts.message || '') + '</p></div>' +
                '<div class="ord-dlg-actions" translate="no">' +
                '<button type="button" class="ord-dlg-btn ord-dlg-cancel">' + esc(cancelLabel) + '</button>' +
                '<button type="button" class="ord-dlg-btn ord-dlg-ok">' + esc(opts.okText || t(cfg.ok, cfg.okFallback)) + '</button>' +
                '</div>';

            overlay.appendChild(box);
            document.body.appendChild(overlay);
            document.body.classList.add('ord-dlg-open');
            requestAnimationFrame(function () { overlay.classList.add('show'); });

            var okBtn = box.querySelector('.ord-dlg-ok');
            var cancelBtn = box.querySelector('.ord-dlg-cancel');
            var done = false;

            function close(result) {
                if (done) return;
                done = true;
                document.removeEventListener('keydown', onKey, true);
                overlay.classList.remove('show');
                document.body.classList.remove('ord-dlg-open');
                setTimeout(function () { if (overlay.parentNode) overlay.parentNode.removeChild(overlay); }, 180);
                if (lastFocus && lastFocus.focus) { try { lastFocus.focus(); } catch (e) { } }
                resolve(result);
            }
            function onKey(e) {
                if (e.key === 'Escape') { e.preventDefault(); close(false); }
                else if (e.key === 'Tab') {
                    e.preventDefault();
                    (document.activeElement === okBtn ? cancelBtn : okBtn).focus();
                }
            }

            okBtn.addEventListener('click', function () { close(true); });
            cancelBtn.addEventListener('click', function () { close(false); });
            overlay.addEventListener('mousedown', function (e) { if (e.target === overlay) close(false); });
            document.addEventListener('keydown', onKey, true);

            /* destructive actions focus the safe button */
            (cfg.tone === 'danger' || cfg.tone === 'warning' ? cancelBtn : okBtn).focus();
        });
    }

    /* ---------------- Toasts ---------------- */
    var TOAST_ICONS = {
        success: 'bi-check-circle-fill',
        warning: 'bi-exclamation-triangle-fill',
        danger: 'bi-x-circle-fill',
        info: 'bi-info-circle-fill'
    };

    function ordToast(message, type, duration) {
        type = TOAST_ICONS[type] ? type : 'info';
        duration = duration || (type === 'danger' || type === 'warning' ? 5500 : 4000);

        var wrap = document.getElementById('ordToasts');
        if (!wrap) {
            wrap = el('div', 'ord-toasts');
            wrap.id = 'ordToasts';
            wrap.setAttribute('aria-live', 'polite');
            document.body.appendChild(wrap);
        }

        var toast = el('div', 'ord-toast ord-toast-' + type);
        toast.setAttribute('role', type === 'danger' ? 'alert' : 'status');
        toast.innerHTML =
            '<i class="bi ' + TOAST_ICONS[type] + ' ord-toast-icon"></i>' +
            '<div class="ord-toast-msg">' + esc(message) + '</div>' +
            '<button type="button" class="ord-toast-close" aria-label="Close"><i class="bi bi-x-lg"></i></button>' +
            '<span class="ord-toast-bar" style="animation-duration:' + duration + 'ms"></span>';
        wrap.appendChild(toast);
        requestAnimationFrame(function () { toast.classList.add('show'); });

        var timer = setTimeout(remove, duration);
        function remove() {
            clearTimeout(timer);
            toast.classList.remove('show');
            setTimeout(function () { if (toast.parentNode) toast.parentNode.removeChild(toast); }, 220);
        }
        toast.querySelector('.ord-toast-close').addEventListener('click', remove);
        toast.addEventListener('mouseenter', function () { clearTimeout(timer); toast.classList.add('paused'); });
        toast.addEventListener('mouseleave', function () { toast.classList.remove('paused'); timer = setTimeout(remove, 1500); });
    }

    /* ---------------- Wire-up ---------------- */
    /* forms with data-confirm */
    document.addEventListener('submit', function (e) {
        var form = e.target;
        if (!form || !form.getAttribute || !form.hasAttribute('data-confirm')) return;
        if (form.__ordConfirmed) { form.__ordConfirmed = false; return; }

        e.preventDefault();
        e.stopImmediatePropagation();
        var submitter = e.submitter || null;

        ordConfirm({
            message: form.getAttribute('data-confirm'),
            type: form.getAttribute('data-confirm-type') || 'confirm',
            title: form.getAttribute('data-confirm-title') || null,
            okText: form.getAttribute('data-confirm-ok') || null
        }).then(function (ok) {
            if (!ok) return;
            form.__ordConfirmed = true;
            if (form.requestSubmit) { form.requestSubmit(submitter); }
            else { form.submit(); }
        });
    }, true);

    /* links outside forms: <a data-confirm="..." href="..."> */
    document.addEventListener('click', function (e) {
        var a = e.target.closest && e.target.closest('a[data-confirm]');
        if (!a) return;
        e.preventDefault();
        ordConfirm({
            message: a.getAttribute('data-confirm'),
            type: a.getAttribute('data-confirm-type') || 'confirm'
        }).then(function (ok) { if (ok) window.location.href = a.href; });
    });

    /* safety net: any leftover alert() becomes a toast */
    window.alert = function (msg) { ordToast(msg, 'warning'); };

    window.ordConfirm = ordConfirm;
    window.ordToast = ordToast;
})();