using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QuizTakipOtomasyonu.Data.Models;
using QuizTakipOtomasyonu.Data.Services;

namespace QuizTakipOtomasyonu.Web.Pages.Quizzes;

public class EditModel(QuizService service) : PageModel
{
    public static readonly string[] Difficulties = ["Kolay", "Orta", "Zor"];
    public static readonly string[] Statuses = ["Aktif", "Pasif"];

    [BindProperty(SupportsGet = true)] public int? Id { get; set; }
    [BindProperty, Required(ErrorMessage = "Quiz adını yazın."), StringLength(200)] public string Title { get; set; } = "";
    [BindProperty, Required(ErrorMessage = "Ders veya konu yazın."), StringLength(100)] public string Subject { get; set; } = "";
    [BindProperty, StringLength(1000)] public string? Description { get; set; }
    [BindProperty, Range(1, 300, ErrorMessage = "Süre 1 ile 300 dakika arasında olmalı.")] public int Duration { get; set; } = 30;
    [BindProperty, AllowedValues("Kolay", "Orta", "Zor")] public string Difficulty { get; set; } = "Kolay";
    [BindProperty, AllowedValues("Aktif", "Pasif")] public string Status { get; set; } = "Aktif";

    public async Task<IActionResult> OnGetAsync()
    {
        if (Id == null) return Page();
        var quiz = await service.GetQuizAsync(Id.Value);
        if (quiz == null) return NotFound();
        (Title, Subject, Description, Duration, Difficulty, Status) =
            (quiz.Title, quiz.Subject, quiz.Description, quiz.Duration, quiz.DifficultyLevel, quiz.Status);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();
        var saved = await service.SaveQuizAsync(new Quiz
        {
            Id = Id ?? 0, Title = Title, Subject = Subject, Description = Description ?? "",
            Duration = Duration, DifficultyLevel = Difficulty, Status = Status
        });
        if (saved == null) return NotFound();
        this.Notify(Id == null ? "Quiz kaydedildi. Şimdi soruları ekleyin." : "Quiz güncellendi.");
        return Redirect(Id == null ? $"/Quizzes/Questions/{saved.Id}" : "/Quizzes");
    }
}
