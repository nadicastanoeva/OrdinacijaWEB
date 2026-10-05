using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using OrdinacijaWEB.Models;

namespace OrdinacijaWEB.Controllers
{
    public class AccountController : Controller
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<AccountController> _logger;

        public AccountController(IHttpClientFactory httpClientFactory, ILogger<AccountController> logger)
        {
            _httpClient = httpClientFactory.CreateClient("OrdinacijaAPI");
            _logger = logger;
        }

        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            HttpResponseMessage response;
            try
            {
                response = await _httpClient.PostAsJsonAsync("api/auth/login", new
                {
                    model.Username,
                    model.Password
                });
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                _logger.LogError(ex, "Login failed: API is unreachable.");
                ModelState.AddModelError(string.Empty, "The clinic server is not reachable right now. Please try again in a moment.");
                return View(model);
            }

            if (response.StatusCode >= System.Net.HttpStatusCode.InternalServerError)
            {
                _logger.LogError("Login failed: API returned {Status}", (int)response.StatusCode);
                ModelState.AddModelError(string.Empty, "The server had a problem while signing you in. Please try again shortly.");
                return View(model);
            }

            if (response.IsSuccessStatusCode)
            {
                var user = await response.Content.ReadFromJsonAsync<UserApiResponse>();

                if (user != null)
                {
                    var claims = new List<Claim>
                    {
                        new Claim(ClaimTypes.Name, user.Username),
                        new Claim(ClaimTypes.Role, user.Role),
                        new Claim("UserId", user.Id.ToString())
                    };

                    if (user.PatientId.HasValue)
                        claims.Add(new Claim("PatientId", user.PatientId.Value.ToString()));

                    if (user.DoctorId.HasValue)
                        claims.Add(new Claim("DoctorId", user.DoctorId.Value.ToString()));

                    var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                    await HttpContext.SignInAsync(
                        CookieAuthenticationDefaults.AuthenticationScheme,
                        new ClaimsPrincipal(claimsIdentity));

                    return RedirectToAction("Index", "Home");
                }
            }

            ModelState.AddModelError(string.Empty, "Invalid username or password.");
            return View(model);
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(PatientRegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            HttpResponseMessage response;
            try
            {
                response = await _httpClient.PostAsJsonAsync("api/auth/register/patient", new
                {
                    model.FirstName,
                    model.LastName,
                    model.Embg,
                    model.Phone,
                    model.Email,
                    model.Password
                });
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                _logger.LogError(ex, "Registration failed: API is unreachable.");
                ModelState.AddModelError(string.Empty, "The clinic server is not reachable right now. Please try again in a moment.");
                return View(model);
            }

            if (response.StatusCode >= System.Net.HttpStatusCode.InternalServerError)
            {
                var body = await response.Content.ReadAsStringAsync();
                _logger.LogError("Registration failed: API returned {Status}: {Body}", (int)response.StatusCode, body);

                // PRIVREMENO za dijagnostika: ja prikazuva vistinskata greska od API-to.
                // Otkako ke se resi problemot, vrati ja generalnata poraka.
                ModelState.AddModelError(string.Empty, "API " + (int)response.StatusCode + ": " + body);
                return View(model);
            }

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<UserApiResponse>();
                TempData["RegisteredUsername"] = result?.Username;
                return RedirectToAction("Login");
            }

            string serverMessage;
            try
            {
                var errorObj = await response.Content.ReadFromJsonAsync<Dictionary<string, string>>();
                serverMessage = errorObj != null && errorObj.TryGetValue("message", out var message)
                    ? message
                    : "Registration failed. Please check your details and try again.";
            }
            catch
            {
                serverMessage = "Registration failed. Please check your details and try again.";
            }

            ModelState.AddModelError(string.Empty, serverMessage);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login", "Account");
        }
    }
}