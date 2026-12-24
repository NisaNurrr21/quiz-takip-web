using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QuizTakipOtomasyonu.Data.Services;

namespace QuizTakipOtomasyonu.Web.Pages;

/// <summary>
/// Kullanıcı adı ve e-posta eşleşmesiyle şifre değiştirir. Yalnızca kişisel bilgisayarda (localhost) kullanım için
/// yeterlidir; uygulama internete açılacaksa yerine e-posta doğrulaması gerekir.
/// </summary>
public class ResetPasswordModel(UserService users) : PageModel
{
    [BindProperty, Required(ErrorMessage = "Kullanıcı adını yazın.")] public string Username { get; set; } = "";
    [BindProperty, Required(ErrorMessage = "E-postayı yazın.")] public string Email { get; set; } = "";
    [BindProperty, Required(ErrorMessage = "Yeni şifreyi yazın."), MinLength(6, ErrorMessage = "Şifre en az 6 karakter olmalı.")] public string Password { get; set; } = "";
    [BindProperty, Compare(nameof(Password), ErrorMessage = "Şifreler uyuşmuyor.")] public string Confirm { get; set; } = "";

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();
        if (!await users.ResetPasswordAsync(Username.Trim(), Email.Trim(), Password))
        {
            ModelState.AddModelError("", "Kullanıcı adı ve e-posta eşleşmiyor.");
            return Page();
        }
        this.Notify("Şifreniz değişti. Yeni şifrenizle giriş yapabilirsiniz.");
        return Redirect("/Login");
    }
}
