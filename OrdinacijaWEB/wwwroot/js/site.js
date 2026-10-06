(function () {
    'use strict';

    var ui = {};
    try { ui = JSON.parse(document.body.getAttribute('data-ui') || '{}'); } catch (e) { ui = {}; }

    function pad(n) { return n < 10 ? '0' + n : '' + n; }
    function fmt(d) { return d.getFullYear() + '-' + pad(d.getMonth() + 1) + '-' + pad(d.getDate()); }

    function setupDatePresets() {
        var from = document.querySelector('input[type=date][name=FromDate], input[type=date][name=From]');
        var to = document.querySelector('input[type=date][name=ToDate], input[type=date][name=To]');
        if (!from || !to || !from.form || from.form !== to.form) return;

        var form = from.form;
        var now = new Date();
        var today = fmt(now);
        var monthStart = fmt(new Date(now.getFullYear(), now.getMonth(), 1));
        var monthEnd = fmt(new Date(now.getFullYear(), now.getMonth() + 1, 0));

        if (document.body.getAttribute('data-default-range') === 'today' && !from.value && !to.value) {
            from.value = today;
            to.value = today;
            from.defaultValue = today;
            to.defaultValue = today;
        }

        var wrap = document.createElement('div');
        wrap.className = 'date-presets';
        wrap.setAttribute('translate', 'no');

        function markActive() {
            wrap.querySelectorAll('.date-chip').forEach(function (c) {
                var on = c.getAttribute('data-from') === from.value && c.getAttribute('data-to') === to.value;
                c.classList.toggle('active', on);
            });
        }

        function addChip(label, f, t) {
            var b = document.createElement('button');
            b.type = 'button';
            b.className = 'date-chip';
            b.textContent = label;
            b.setAttribute('data-from', f);
            b.setAttribute('data-to', t);
            b.addEventListener('click', function () {
                from.value = f;
                to.value = t;
                markActive();
                if (form.requestSubmit) form.requestSubmit(); else form.submit();
            });
            wrap.appendChild(b);
        }

        addChip(ui.today || 'Today', today, today);
        addChip(ui.month || 'This month', monthStart, monthEnd);
        addChip(ui.all || 'All dates', '', '');

        from.addEventListener('change', markActive);
        to.addEventListener('change', markActive);
        form.addEventListener('reset', function () { setTimeout(markActive, 0); });

        var anchor = from.closest('.row') || form;
        anchor.parentNode.insertBefore(wrap, anchor);
        markActive();
    }

    function setupRoleTweaks() {
        if (document.body.getAttribute('data-role') !== 'Patient') return;
        var search = document.querySelector('#filterForm input[name=SearchTerm]');
        if (search && ui.searchDoctor) search.placeholder = ui.searchDoctor;
    }

    setupRoleTweaks();
    setupDatePresets();
})();