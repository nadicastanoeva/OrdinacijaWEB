namespace OrdinacijaWEB.Services;

public interface ILocalizer
{
    string this[string key] { get; }
    string this[string key, params object[] args] { get; }
    string Lang { get; }
    bool IsEnglish { get; }
}

public class Localizer : ILocalizer
{
    private readonly IHttpContextAccessor _http;

    public Localizer(IHttpContextAccessor http)
    {
        _http = http;
    }

    public string Lang
    {
        get
        {
            var cookie = _http.HttpContext?.Request.Cookies["lang"];
            return cookie == "en" ? "en" : "mk";
        }
    }

    public bool IsEnglish => Lang == "en";

    public string this[string key]
    {
        get
        {
            var dict = IsEnglish ? Translations.En : Translations.Mk;
            return dict.TryGetValue(key, out var value) ? value : key;
        }
    }

    public string this[string key, params object[] args] => string.Format(this[key], args);
}