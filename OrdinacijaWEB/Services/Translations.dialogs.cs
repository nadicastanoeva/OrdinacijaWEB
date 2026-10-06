namespace OrdinacijaWEB.Services;

public static partial class Translations
{
    private static void LoadDialogs()
    {
        T("Date.Today", "Денес", "Today");
        T("Date.Month", "Цел месец", "This month");
        T("Date.All", "Сите датуми", "All dates");

        T("Appt.SearchDoctor", "Пребарај лекар или специјалност...", "Search doctor or specialty...");
    }
}