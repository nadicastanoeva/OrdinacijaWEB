(function() {
    'use strict';

    const $ = (s, r) => (r || document).querySelector(s);
    const $$ = (s, r) => Array.from((r || document).querySelectorAll(s));

    /* ---------- Toasts ---------- */
    function toast(message, ok) {
        const host = $('#sch-toasts');
        if (!host) return;
        const el = document.createElement('div');
        el.className = 'sch-toast ' + (ok ? 'ok' : 'err');
        el.innerHTML = '<i class="bi ' + (ok ? 'bi-check-circle-fill' : 'bi-exclamation-triangle-fill') + '"></i><span></span>';
        el.querySelector('span').textContent = message;
        host.appendChild(el);
        setTimeout(function() {
            el.classList.add('out');
            setTimeout(function() { el.remove(); }, 300);
        }, 3200);
    }

    /* ---------- Live clock ---------- */
    const clock = $('#sch-clock');
    if (clock) {
        const tick = function() {
            const d = new Date();
            clock.textContent = String(d.getHours()).padStart(2, '0') + ':' + String(d.getMinutes()).padStart(2, '0');
        };
        tick();
        setInterval(tick, 15000);
    }

    /* ---------- Progress ring ---------- */
    const bar = $('#sch-ring-bar');
    if (bar) {
        requestAnimationFrame(function() {
            requestAnimationFrame(function() {
                bar.style.strokeDashoffset = bar.dataset.target;
            });
        });
    }

    /* ---------- Count-up numbers ---------- */
    $$('[data-count]').forEach(function(el) {
        const target = parseInt(el.dataset.count, 10) || 0;
        if (target === 0) return;
        const start = performance.now();
        const dur = 600;
        (function step(now) {
            const p = Math.min((now - start) / dur, 1);
            el.textContent = Math.round(target * p);
            if (p < 1) requestAnimationFrame(step);
        })(start);
    });

    /* ---------- Filters ---------- */
    const timeline = $('#sch-timeline');
    const filters = $$('.sch-filter');
    filters.forEach(function(btn) {
        btn.addEventListener('click', function() {
            filters.forEach(function(b) { b.classList.remove('on'); });
            btn.classList.add('on');
            const f = btn.dataset.filter;
            $$('.sch-row', timeline).forEach(function(row) {
                const isFree = row.classList.contains('is-free');
                const show = f === 'all' ? true : (!isFree && row.dataset.status === f);
                row.style.display = show ? '' : 'none';
            });
            if (f !== 'all') {
                $$('.sch-row.is-free', timeline).forEach(function(r) { r.style.display = 'none'; });
            } else {
                applyFreeToggle();
            }
        });
    });

    const freeToggle = $('#sch-free-toggle');
    function applyFreeToggle() {
        if (!timeline || !freeToggle) return;
        timeline.classList.toggle('hide-free', !freeToggle.checked);
    }
    if (freeToggle) freeToggle.addEventListener('change', applyFreeToggle);
    applyFreeToggle();

    /* ---------- Keyboard navigation (← →) ---------- */
    document.addEventListener('keydown', function(e) {
        const t = e.target;
        if (t && (t.tagName === 'INPUT' || t.tagName === 'TEXTAREA' || t.tagName === 'SELECT' || t.isContentEditable)) return;
        if (e.altKey || e.ctrlKey || e.metaKey || e.shiftKey) return;
        const modal = document.querySelector('.modal.show');
        if (modal) return;
        if (e.key === 'ArrowLeft') { const a = $('#sch-prev'); if (a) window.location = a.href; }
        if (e.key === 'ArrowRight') { const a = $('#sch-next'); if (a) window.location = a.href; }
    });

    /* ---------- Start / Complete ---------- */
    async function post(url, data) {
        const body = new URLSearchParams(data);
        const res = await fetch(url, {
            method: 'POST',
            headers: { 'Content-Type': 'application/x-www-form-urlencoded', 'X-Requested-With': 'XMLHttpRequest' },
            body: body,
            credentials: 'same-origin'
        });
        if (!res.ok) throw new Error('Server returned ' + res.status);
        return res.json();
    }

    const modalEl = $('#sch-complete-modal');
    const modal = (modalEl && window.bootstrap) ? new bootstrap.Modal(modalEl) : null;
    const notesBox = $('#sch-modal-notes');
    const countEl = $('#sch-modal-count');
    const patientEl = $('#sch-modal-patient');
    const saveBtn = $('#sch-modal-save');
    let currentId = null;

    if (notesBox && countEl) {
        notesBox.addEventListener('input', function() { countEl.textContent = notesBox.value.length; });
    }

    document.addEventListener('click', async function(e) {
        const btn = e.target.closest('[data-act]');
        if (!btn) return;
        const id = btn.dataset.id;

        if (btn.dataset.act === 'start') {
            btn.disabled = true;
            try {
                const r = await post('/Appointments/StartExam', { id: id });
                if (r.success) {
                    toast('Exam started.', true);
                    setTimeout(function() { location.reload(); }, 600);
                } else {
                    toast(r.message || 'Could not start the exam.', false);
                    btn.disabled = false;
                }
            } catch (err) {
                toast('Could not start the exam. ' + err.message, false);
                btn.disabled = false;
            }
        }

        if (btn.dataset.act === 'complete') {
            currentId = id;
            if (patientEl) patientEl.textContent = btn.dataset.patient || '';
            if (notesBox) {
                notesBox.value = btn.dataset.notes || '';
                if (countEl) countEl.textContent = notesBox.value.length;
            }
            if (modal) modal.show();
        }
    });

    if (saveBtn) {
        saveBtn.addEventListener('click', async function() {
            if (!currentId) return;
            saveBtn.disabled = true;
            try {
                const r = await post('/Appointments/CompleteExam', { id: currentId, notes: notesBox ? notesBox.value : '' });
                if (r.success) {
                    if (modal) modal.hide();
                    toast('Exam completed.', true);
                    setTimeout(function() { location.reload(); }, 600);
                } else {
                    toast(r.message || 'Could not complete the exam.', false);
                }
            } catch (err) {
                toast('Could not complete the exam. ' + err.message, false);
            } finally {
                saveBtn.disabled = false;
            }
        });
    }
})();