namespace OrdinacijaWEB.Helpers;

public static class EmbgHelper
{
    public static DateTime? BirthDate(string? embg)
    {
        if (string.IsNullOrWhiteSpace(embg) || embg.Length != 13 || !embg.All(char.IsDigit))
        {
            return null;
        }

        int day = int.Parse(embg.Substring(0, 2));
        int month = int.Parse(embg.Substring(2, 2));
        int yyy = int.Parse(embg.Substring(4, 3));
        int year = yyy >= 800 ? 1000 + yyy : 2000 + yyy;

        try
        {
            return new DateTime(year, month, day);
        }
        catch
        {
            return null;
        }
    }

    public static int? Age(string? embg)
    {
        var birth = BirthDate(embg);
        if (birth == null)
        {
            return null;
        }

        var today = DateTime.Today;
        int age = today.Year - birth.Value.Year;
        if (birth.Value.Date > today.AddYears(-age))
        {
            age--;
        }

        return age;
    }

    public static string? Gender(string? embg)
    {
        if (string.IsNullOrWhiteSpace(embg) || embg.Length != 13 || !embg.All(char.IsDigit))
        {
            return null;
        }

        int serial = int.Parse(embg.Substring(9, 3));
        return serial < 500 ? "Male" : "Female";
    }

    public static string Initials(string? fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName))
        {
            return "?";
        }

        var parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return string.Concat(parts.Take(2).Select(p => char.ToUpper(p[0])));
    }
}