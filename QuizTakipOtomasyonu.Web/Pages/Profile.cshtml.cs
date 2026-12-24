using System.Net;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using QuizTakipOtomasyonu.Data.Data;
using QuizTakipOtomasyonu.Data.Services;

namespace QuizTakipOtomasyonu.Web.Pages;

public class ProfileModel(QuizDbContext db, UserService users) : PageModel
{
    private const int MaxBytes = 2 * 1024 * 1024;

    public async Task<IActionResult> OnGetPhotoAsync()
    {
        var id = this.UserId();
        var image = await db.Users.Where(u => u.Id == id).Select(u => u.ProfileImage).FirstOrDefaultAsync();
        Response.Headers.CacheControl = "no-store";
        Response.Headers.XContentTypeOptions = "nosniff";
        if (image != null && ContentType(image) is { } type) return File(image, type);

        var initial = WebUtility.HtmlEncode((User.Identity!.Name ?? "?").Trim()[..1].ToUpper());
        return Content($"""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 40 40"><rect width="40" height="40" fill="#dbe7ff"/><text x="20" y="27" text-anchor="middle" font-family="sans-serif" font-size="20" fill="#1d4fbd">{initial}</text></svg>""", "image/svg+xml");
    }

    public async Task<IActionResult> OnPostAsync(IFormFile? photo)
    {
        if (photo == null || photo.Length is 0 or > MaxBytes)
        {
            this.Notify("2 MB'tan küçük bir resim seçin.", error: true);
            return RedirectToPage();
        }

        using var buffer = new MemoryStream();
        await photo.CopyToAsync(buffer);
        var bytes = buffer.ToArray();
        if (ContentType(bytes) == null)
        {
            this.Notify("Yalnızca JPEG ve PNG resimler yüklenebilir.", error: true);
            return RedirectToPage();
        }

        await users.SaveProfileImageAsync(this.UserId(), bytes);
        this.Notify("Profil resminiz kaydedildi.");
        return RedirectToPage();
    }

    // Dosya uzantısına değil, içeriğin ilk baytlarına bakılır.
    private static string? ContentType(byte[] b) =>
        b.AsSpan().StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47]) ? "image/png"
        : b.AsSpan().StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]) ? "image/jpeg" : null;
}
