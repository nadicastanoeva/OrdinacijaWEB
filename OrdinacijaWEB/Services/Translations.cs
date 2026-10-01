using System.Reflection;

namespace OrdinacijaWEB.Services;

public static partial class Translations
{
    public static readonly Dictionary<string, string> Mk = new();
    public static readonly Dictionary<string, string> En = new();

    private static void T(string key, string mk, string en)
    {
        Mk[key] = mk;
        En[key] = en;
    }

    static Translations()
    {
        var loaders = typeof(Translations)
            .GetMethods(BindingFlags.NonPublic | BindingFlags.Static)
            .Where(m => m.Name.StartsWith("Load") && m.GetParameters().Length == 0);

        foreach (var loader in loaders)
        {
            loader.Invoke(null, null);
        }
    }
}