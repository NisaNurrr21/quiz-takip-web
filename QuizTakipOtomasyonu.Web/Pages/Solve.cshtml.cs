using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QuizTakipOtomasyonu.Data.Models;
using QuizTakipOtomasyonu.Data.Services;

namespace QuizTakipOtomasyonu.Web.Pages;

public class SolveModel(QuizService quizzes, AttemptService attempts) : PageModel
{
    public List<Quiz> Quizzes { get; private set; } = [];

    public async Task OnGetAsync() =>
        Quizzes = (await quizzes.GetAllQuizzesAsync()).Where(q => q.Status == "Aktif" && q.Questions.Count > 0).ToList();

    public async Task<IActionResult> OnPostAsync(int quizId)
    {
        var attempt = await attempts.StartAsync(this.UserId(), quizId);
        if (attempt != null) return Redirect($"/Attempt/{attempt.Id}");
        this.Notify("Bu quiz çözülemiyor. Aktif olduğunu ve sorusu bulunduğunu kontrol edin.", error: true);
        return RedirectToPage();
    }
}
