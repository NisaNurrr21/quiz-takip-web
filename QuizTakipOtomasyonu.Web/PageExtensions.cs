using System.Security.Claims;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace QuizTakipOtomasyonu.Web;

public static class PageExtensions
{
    public static int UserId(this PageModel page) => page.User.Id();

    public static int Id(this ClaimsPrincipal user) => int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);

    /// <summary>Yönlendirme sonrası sayfanın üstünde bir kez gösterilecek mesaj.</summary>
    public static void Notify(this PageModel page, string message, bool error = false)
    {
        page.TempData["Message"] = message;
        page.TempData["IsError"] = error;
    }
}
