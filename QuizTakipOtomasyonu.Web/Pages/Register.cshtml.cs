using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QuizTakipOtomasyonu.Data.Services;

namespace QuizTakipOtomasyonu.Web.Pages;

public class RegisterModel(UserService users) : PageModel
{
    [BindProperty, Required(ErrorMessage = "Ad soyad yazın."), StringLength(200)] public string FullName { get; set; } = "";
    [BindProperty, Required(ErrorMessage = "Kullanıcı adını yazın."), StringLength(100)] public string Username { get; set; } = "";
    [BindProperty, Required(ErrorMessage = "E-postayı yazın."), EmailAddress(ErrorMessage = "Geçerli bir e-posta yazın."), StringLength(200)] public string Email { get; set; } = "";
    [BindProperty, Required(ErrorMessage = "Şifreyi yazın."), MinLength(6, ErrorMessage = "Şifre en az 6 karakter olmalı.")] public string Password { get; set; } = "";
    [BindProperty, Compare(nameof(Password), ErrorMessage = "Şifreler uyuşmuyor.")] public string Confirm { get; set; } = "";

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();
        var result = await users.RegisterAsync(Username.Trim(), Password, Email.Trim(), FullName.Trim());
        if (!result.Success)
        {
            ModelState.AddModelError("", result.Error!);
            return Page();
        }
        this.Notify("Kayıt başarılı. Giriş yapabilirsiniz.");
        return Redirect("/Login");
    }
}
