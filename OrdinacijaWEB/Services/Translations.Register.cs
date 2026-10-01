namespace OrdinacijaWEB.Services;

public static partial class Translations
{
    private static void LoadRegister()
    {
        T("Register.Title", "Креирај профил", "Create account");
        T("Register.Heading", "Креирај пациентски профил", "Create your patient account");
        T("Register.Sub", "Корисничкото име се креира автоматски по регистрацијата.", "Your username will be generated automatically after registration.");
        T("Register.FirstName", "Име", "First name");
        T("Register.LastName", "Презиме", "Last name");
        T("Register.Embg", "ЕМБГ", "EMBG");
        T("Register.Phone", "Телефонски број", "Phone number");
        T("Register.Email", "Е-пошта", "Email address");
        T("Register.Password", "Лозинка", "Password");
        T("Register.Confirm", "Потврди лозинка", "Confirm password");
        T("Register.Submit", "Креирај профил", "Create account");
        T("Register.HaveAccount", "Веќе имаш профил?", "Already have an account?");
        T("Register.SignIn", "Најави се", "Sign in");
        T("Register.VisualTitle", "Добредојде", "Welcome");
        T("Register.VisualText", "Креирај профил за да закажуваш термини и да ги следиш твоите прегледи.", "Create an account to book appointments and follow your visits.");
        T("Register.Point1", "Брзо закажување термини", "Quick appointment booking");
        T("Register.Point2", "Твојот медицински картон на едно место", "Your medical record in one place");
        T("Register.Point3", "Известувања за твоите прегледи", "Notifications about your visits");
    }
}