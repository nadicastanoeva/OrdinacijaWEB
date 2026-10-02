namespace OrdinacijaWEB.Services;

public static partial class Translations
{
    private static void LoadAppointmentsExport()
    {
        T("Export.Title", "Ординација - Извештај за термини", "Healthcare Clinic - Appointments Report");
        T("Export.Doctor", "Лекар", "Doctor");
        T("Export.Generated", "Генерирано на", "Generated on");
        T("Export.DateTime", "Датум и време", "Date & Time");
        T("Export.Date", "Датум", "Date");
        T("Export.Time", "Време", "Time");
        T("Export.Patient", "Пациент", "Patient");
        T("Export.DoctorCol", "Лекар", "Doctor");
        T("Export.Specialty", "Специјалност", "Specialty");
        T("Export.Status", "Статус", "Status");
        T("Export.DrPrefix", "Д-р", "Dr.");
        T("Export.None", "-", "-");
        T("Export.NoData", "Нема пронајдени термини.", "No appointments found.");
        T("Export.PrintError", "Не може да се вчитаат термините за печатење.", "Unable to load appointments for printing.");
        T("Export.CsvError", "Грешка при извоз на CSV.", "Error exporting CSV.");

        T("Status.Scheduled", "Закажан", "Scheduled");
        T("Status.InProgress", "Во тек", "In Progress");
        T("Status.Completed", "Завршен", "Completed");
        T("Status.Canceled", "Откажан", "Canceled");

        T("Spec.GeneralPractice", "Општа пракса", "General Practice");
        T("Spec.Cardiology", "Кардиологија", "Cardiology");
        T("Spec.Dermatology", "Дерматологија", "Dermatology");
        T("Spec.Neurology", "Неврологија", "Neurology");
        T("Spec.Orthopedics", "Ортопедија", "Orthopedics");
        T("Spec.Pediatrics", "Педијатрија", "Pediatrics");
        T("Spec.Psychiatry", "Психијатрија", "Psychiatry");
        T("Spec.Ophthalmology", "Офталмологија", "Ophthalmology");
        T("Spec.Gynecology", "Гинекологија", "Gynecology");
        T("Spec.Urology", "Урологија", "Urology");
        T("Spec.Dentistry", "Стоматологија", "Dentistry");
        T("Spec.Endocrinology", "Ендокринологија", "Endocrinology");
        T("Spec.Oncology", "Онкологија", "Oncology");
        T("Spec.Radiology", "Радиологија", "Radiology");
        T("Spec.ENT", "Оториноларингологија", "ENT");
    }
}