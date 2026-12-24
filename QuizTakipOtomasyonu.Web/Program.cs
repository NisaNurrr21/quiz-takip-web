using System.Globalization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using QuizTakipOtomasyonu.Data.Data;
using QuizTakipOtomasyonu.Data.Services;
using QuizTakipOtomasyonu.Web;

var builder = WebApplication.CreateBuilder(args);
EnvFile.Load(builder.Environment.ContentRootPath);

builder.Services.AddDbContext<QuizDbContext>(o => o.UseSqlite(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton(new GeminiOptions(
    (Environment.GetEnvironmentVariable("GEMINI_API_KEY") ?? "").Trim(),
    Environment.GetEnvironmentVariable("GEMINI_MODEL") is { Length: > 0 } model ? model.Trim() : "gemini-flash-latest"));
builder.Services.AddHttpClient<GeminiClient>(c => c.Timeout = TimeSpan.FromSeconds(90));
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<QuizService>();
builder.Services.AddScoped<AttemptService>();
builder.Services.AddScoped<AiService>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o =>
{
    o.LoginPath = "/Login";
    o.ExpireTimeSpan = TimeSpan.FromDays(30);
    o.Events.OnValidatePrincipal = async context =>
    {
        // Veritabanı silinmiş veya kullanıcı kaldırılmışsa eski oturum geçersiz sayılır.
        var id = context.Principal!.Id();
        var db = context.HttpContext.RequestServices.GetRequiredService<QuizDbContext>();
        if (await db.Users.AnyAsync(u => u.Id == id)) return;
        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync();
    };
});
builder.Services.AddRazorPages(o =>
{
    o.Conventions.AuthorizeFolder("/");
    foreach (var page in new[] { "/Login", "/Register", "/ResetPassword", "/Error" }) o.Conventions.AllowAnonymousToPage(page);
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<QuizDbContext>();
    if (db.Database.EnsureCreated()) SampleData.Add(db);
}

var turkish = CultureInfo.GetCultureInfo("tr-TR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new(turkish), SupportedCultures = [turkish], SupportedUICultures = [turkish], RequestCultureProviders = []
});
if (!app.Environment.IsDevelopment()) app.UseExceptionHandler("/Error");
app.UseStatusCodePagesWithReExecute("/Error", "?code={0}");
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapRazorPages();

app.Run();

public partial class Program;
