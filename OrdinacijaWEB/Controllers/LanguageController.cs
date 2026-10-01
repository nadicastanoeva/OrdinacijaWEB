using Microsoft.AspNetCore.Mvc;

namespace OrdinacijaWEB.Controllers;

public class LanguageController : Controller
{
    [HttpGet]
    public IActionResult Set(string lang, string? returnUrl)
    {
        lang = lang == "en" ? "en" : "mk";

        Response.Cookies.Append("lang", lang, new CookieOptions
        {
            Expires = DateTimeOffset.UtcNow.AddYears(1),
            IsEssential = true,
            SameSite = SameSiteMode.Lax
        });

        if (lang == "mk")
        {
            Response.Cookies.Append("googtrans", "/en/mk", new CookieOptions
            {
                Path = "/",
                IsEssential = true,
                HttpOnly = false
            });
        }
        else
        {
            Response.Cookies.Delete("googtrans", new CookieOptions { Path = "/" });
        }

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return RedirectToAction("Index", "Home");
    }
}