(function () {
    var english = /(?:^|;\s*)lang=en(?:;|$)/.test(document.cookie);

    var dict = {
        mk: {
            locale: 'mk-MK',
            title: 'Ординација - Извештај за термини',
            doctor: 'Лекар',
            generated: 'Креирано на',
            dateTime: 'Датум и време',
            patient: 'Пациент',
            specialty: 'Специјалност',
            status: 'Статус',
            none: 'Нема пронајдени термини.',
            noData: 'Нема податоци за извоз.',
            exportError: 'Грешка при извоз.',
            dr: 'Д-р ',
            csvHeader: ['Датум', 'Време', 'Пациент', 'Лекар', 'Специјалност', 'Статус'],
            file: 'Termini_Izvoz_',
            statuses: {
                'Scheduled': 'Закажано',
                'In Progress': 'Во тек',
                'InProgress': 'Во тек',
                'Completed': 'Завршено',
                'Canceled': 'Откажано'
            }
        },
        en: {
            locale: 'en-GB',
            title: 'Ordination - Appointments Report',
            doctor: 'Doctor',
            generated: 'Generated on',
            dateTime: 'Date & Time',
            patient: 'Patient',
            specialty: 'Specialty',
            status: 'Status',
            none: 'No appointments found.',
            noData: 'No data to export.',
            exportError: 'Error exporting file.',
            dr: 'Dr. ',
            csvHeader: ['Date', 'Time', 'Patient', 'Doctor', 'Specialty', 'Status'],
            file: 'Appointments_Export_',
            statuses: {
                'Scheduled': 'Scheduled',
                'In Progress': 'In Progress',
                'InProgress': 'In Progress',
                'Completed': 'Completed',
                'Canceled': 'Canceled'
            }
        }
    };

    function tx() {
        return english ? dict.en : dict.mk;
    }

    function esc(value) {
        return String(value == null ? '' : value)
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;');
    }

    function fmtDate(value) {
        if (!value) { return ''; }
        var p = String(value).substring(0, 10).split('-');
        return p.length === 3 ? p[2] + '.' + p[1] + '.' + p[0] : String(value);
    }

    function fmtTime(value) {
        return value ? String(value).substring(0, 5) : '';
    }

    function statusText(value) {
        return tx().statuses[value] || value || '';
    }

    window.buildPrintArea = function (appointments) {
        var t = tx();
        var html = '';

        html += '<div class="print-header">';
        html += '<h2>' + t.title + '</h2>';
        if (typeof currentDoctorName !== 'undefined' && currentDoctorName) {
            html += '<h4 style="margin-top:5px;color:#333;">' + t.doctor + ': ' + esc(currentDoctorName) + '</h4>';
        }
        html += '<p>' + t.generated + ': ' + new Date().toLocaleString(t.locale) + '</p>';
        html += '</div>';

        if (appointments && appointments.length > 0) {
            var rows = appointments.length;
            var fontSize = 9;
            if (rows > 15) fontSize = 8;
            if (rows > 25) fontSize = 7;
            if (rows > 35) fontSize = 6;
            if (rows > 45) fontSize = 5;

            html += '<table style="font-size:' + fontSize + 'pt;">';
            html += '<thead><tr><th>' + t.dateTime + '</th><th>' + t.patient + '</th><th>' + t.doctor + '</th><th>' + t.specialty + '</th><th>' + t.status + '</th></tr></thead><tbody>';

            appointments.forEach(function (a) {
                html += '<tr>';
                html += '<td>' + fmtDate(a.appointmentDate) + ' ' + fmtTime(a.appointmentTime) + '</td>';
                html += '<td>' + esc(a.patientName) + '</td>';
                html += '<td>' + t.dr + esc(a.doctorName) + '</td>';
                html += '<td>' + esc(a.specialty) + '</td>';
                html += '<td>' + esc(statusText(a.status)) + '</td>';
                html += '</tr>';
            });

            html += '</tbody></table>';
        } else {
            html += '<p>' + t.none + '</p>';
        }

        var area = document.getElementById('printArea');
        if (area) {
            area.setAttribute('translate', 'no');
            area.classList.add('notranslate');
            area.innerHTML = html;
        }
    };

    window.exportToCSV = function () {
        var t = tx();

        $.get('/Appointments/GetAppointmentsForExport', $('#filterForm').serialize(), function (data) {
            if (!data || data.length === 0) {
                if (window.ordToast) { window.ordToast(t.noData, true); }
                return;
            }

            function cell(value) {
                return '"' + String(value == null ? '' : value).replace(/"/g, '""') + '"';
            }

            var lines = ['sep=;', t.csvHeader.map(cell).join(';')];

            data.forEach(function (a) {
                lines.push([
                    cell(fmtDate(a.appointmentDate)),
                    cell(fmtTime(a.appointmentTime)),
                    cell(a.patientName),
                    cell(t.dr + (a.doctorName || '')),
                    cell(a.specialty),
                    cell(statusText(a.status))
                ].join(';'));
            });

            var blob = new Blob(['\uFEFF' + lines.join('\r\n')], { type: 'text/csv;charset=utf-8;' });
            var url = URL.createObjectURL(blob);
            var link = document.createElement('a');
            link.href = url;
            link.download = t.file + new Date().toISOString().substring(0, 10) + '.csv';
            document.body.appendChild(link);
            link.click();
            document.body.removeChild(link);
            URL.revokeObjectURL(url);
        }).fail(function () {
            if (window.ordToast) { window.ordToast(t.exportError, true); }
        });
    };
})();