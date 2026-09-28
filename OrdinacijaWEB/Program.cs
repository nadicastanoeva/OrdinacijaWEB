using Microsoft.AspNetCore.Authentication.Cookies;
using OrdinacijaWEB.Repositories;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllersWithViews();

// 1. Register HttpClient for OrdinacijaAPI (used in AccountController)
builder.Services.AddHttpClient("OrdinacijaAPI", client =>
{
    client.BaseAddress = new Uri("http://localhost:5110/"); 
});

// 2. Register typed HttpClient for Repositories
builder.Services.AddHttpClient<IAppointmentRepository, AppointmentRepository>();

// 3. Register Cookie Authentication
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
    });

builder.Services.AddHttpClient<IMedicalRecordRepository, MedicalRecordRepository>();
builder.Services.AddHttpClient<IDoctorWorkingHoursRepository, DoctorWorkingHoursRepository>();
builder.Services.AddHttpClient<INotificationRepository, NotificationRepository>(client =>
{
    client.BaseAddress = new Uri("http://localhost:5110/");
});

var app = builder.Build();

// Configure the HTTP request pipeline
app.UseExceptionHandler("/Home/Error");
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/Home/Error", "?statusCode={0}");

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// Order is crucial: Authentication MUST be before Authorization
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();