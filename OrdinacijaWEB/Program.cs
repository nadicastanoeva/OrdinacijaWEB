using System.Globalization;
using Microsoft.AspNetCore.Authentication.Cookies;
using OrdinacijaWEB.Handlers;
using OrdinacijaWEB.Repositories;
using OrdinacijaWEB.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ILocalizer, Localizer>();
builder.Services.AddTransient<UserContextHandler>();

builder.Services.AddHttpClient("OrdinacijaAPI", client =>
{
    client.BaseAddress = new Uri("http://localhost:5110/");
}).AddHttpMessageHandler<UserContextHandler>();

builder.Services.AddHttpClient<IAppointmentRepository, AppointmentRepository>().AddHttpMessageHandler<UserContextHandler>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
    });

builder.Services.AddHttpClient<IMedicalRecordRepository, MedicalRecordRepository>().AddHttpMessageHandler<UserContextHandler>();
builder.Services.AddHttpClient<IDoctorWorkingHoursRepository, DoctorWorkingHoursRepository>().AddHttpMessageHandler<UserContextHandler>();
builder.Services.AddHttpClient<INotificationRepository, NotificationRepository>(client =>
{
    client.BaseAddress = new Uri("http://localhost:5110/");
}).AddHttpMessageHandler<UserContextHandler>();
builder.Services.AddHttpClient<IReviewRepository, ReviewRepository>().AddHttpMessageHandler<UserContextHandler>();

var app = builder.Build();

app.UseExceptionHandler("/Home/Error");
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/Home/Error", "?statusCode={0}");

app.UseHttpsRedirection();
app.UseStaticFiles();

app.Use(async (context, next) =>
{
    var lang = context.Request.Cookies["lang"] == "en" ? "en-US" : "mk-MK";
    CultureInfo.CurrentUICulture = new CultureInfo(lang);
    await next();
});

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();