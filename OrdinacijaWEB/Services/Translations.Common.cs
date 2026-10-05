namespace OrdinacijaWEB.Services;

public static partial class Translations
{
    private static void LoadCommon()
    {
        T("Brand", "Ординација", "Ordination");
        T("Footer.Text", "© 2026 Ординација, здравствена клиника", "© 2026 Ordination Health Clinic");
        T("Footer.Privacy", "Приватност", "Privacy");

        T("Nav.Home", "Почетна", "Home");
        T("Nav.Statistics", "Статистика", "Statistics");
        T("Nav.Doctors", "Лекари", "Doctors");
        T("Nav.Contact", "Контакт", "Contact");
        T("Nav.Dashboard", "Контролна табла", "Dashboard");
        T("Nav.Patients", "Пациенти", "Patients");
        T("Nav.Appointments", "Термини", "Appointments");
        T("Nav.MyAppointments", "Мои термини", "My Appointments");
        T("Nav.FreeSlots", "Слободни термини", "Available Appointments");
        T("Nav.Reviews", "Оценки", "Reviews");
        T("Nav.Schedule", "Дневен распоред", "Daily Schedule");
        T("Nav.WorkingHours", "Работно време", "Working Hours");
        T("Nav.Deleted", "Избришани", "Deleted");
        T("Nav.DeletedRecords", "Медицински картони", "Medical Records");
        T("Nav.DeletedNotifications", "Известувања", "Notifications");
        T("Nav.AuditLog", "Дневник на промени", "Audit Log");
        T("Nav.Register", "Креирај профил", "Create account");
        T("Nav.Login", "Најава", "Login");
        T("Nav.Logout", "Одјава", "Logout");
        T("Nav.SignedInAs", "Најавен како {0}", "Signed in as {0}");
        T("Nav.Notifications", "Известувања", "Notifications");
        T("Nav.ViewAll", "Види сè", "View All");
        T("Nav.Toggle", "Мени", "Toggle navigation");

        T("Role.Administrator", "Администратор", "Administrator");
        T("Role.Doctor", "Лекар", "Doctor");
        T("Role.Patient", "Пациент", "Patient");

        T("Theme.Toggle", "Промени тема", "Change theme");
        T("Lang.Mk", "Македонски", "Macedonian");
        T("Lang.En", "Англиски", "English");

        T("Common.Loading", "Се вчитува...", "Loading...");
        T("Common.LoadError", "Грешка при вчитување", "Failed to load");
        T("Common.Valid", "Во ред", "Valid");
        T("Common.Back", "Назад", "Back");

        T("Dlg.Cancel", "Откажи", "Cancel");
        T("Dlg.GoBack", "Назад", "Go back");
        T("Dlg.Confirm", "Потврди", "Confirm");
        T("Dlg.Delete", "Избриши", "Delete");
        T("Dlg.DeleteForever", "Избриши засекогаш", "Delete permanently");
        T("Dlg.Restore", "Врати", "Restore");
        T("Dlg.CancelAppt", "Откажи термин", "Cancel appointment");
        T("Dlg.TitleDelete", "Да се избрише?", "Delete this item?");
        T("Dlg.TitlePurge", "Трајно бришење", "Delete permanently?");
        T("Dlg.TitleRestore", "Да се врати?", "Restore this item?");
        T("Dlg.TitleCancel", "Да се откаже терминот?", "Cancel appointment?");
        T("Dlg.TitleConfirm", "Потврда", "Please confirm");

        T("Login.Title", "Најава", "Login");
        T("Login.Heading", "Најава", "Sign in");
        T("Login.Sub", "Користи го твојот профил во клиниката за да продолжиш.", "Use your clinic account to continue.");
        T("Login.Created", "Профилот е креиран. Твоето корисничко име е {0}.", "Account created. Your username is {0}.");
        T("Login.Username", "Корисничко име", "Username");
        T("Login.Password", "Лозинка", "Password");
        T("Login.UsernameRequired", "Корисничкото име е задолжително.", "Username is required.");
        T("Login.PasswordRequired", "Лозинката е задолжителна.", "Password is required.");
        T("Login.Show", "Прикажи лозинка", "Show password");
        T("Login.Hide", "Сокриј лозинка", "Hide password");
        T("Login.SignIn", "Најави се", "Sign in");
        T("Login.SigningIn", "Се најавувам...", "Signing in...");
        T("Login.NewPatient", "Нов пациент?", "New patient?");
        T("Login.CreateAccount", "Креирај профил", "Create an account");
        T("Login.VisualTitle", "Управување со клиника", "Clinic management");
        T("Login.VisualText", "Термини, картони на пациенти и распореди на лекари, со пристап според улогата.", "Appointments, patient records and doctor schedules, with access based on your role.");
        T("Login.Point1", "Закажувај и следи термини", "Book and follow appointments");
        T("Login.Point2", "Сите медицински картони на едно место", "Keep medical records in one place");
        T("Login.Point3", "Одделен пристап за пациенти, лекари и администратори", "Separate access for patients, doctors and administrators");
    }
}