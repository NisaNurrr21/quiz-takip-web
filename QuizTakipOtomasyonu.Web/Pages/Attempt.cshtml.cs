using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QuizTakipOtomasyonu.Data.Models;
using QuizTakipOtomasyonu.Data.Services;

namespace QuizTakipOtomasyonu.Web.Pages;

public class AttemptModel(QuizService quizzes, AttemptService attempts) : PageModel
{
    [BindProperty(SupportsGet = true)] public int Id { get; set; }

    public QuizAttempt Attempt { get; private set; } = null!;
    public string Json { get; private set; } = "";

    public async Task<IActionResult> OnGetAsync()
    {
        var attempt = await attempts.GetAsync(this.UserId(), Id);
        if (attempt == null) return NotFound();
        if (attempt.QuizResultId != null || attempts.IsExpired(attempt)) return await OnPostFinishAsync();

        Attempt = attempt;
        var answers = attempt.Answers.ToDictionary(a => a.QuestionId, a => a.SelectedOption);
        // Doğru şık yalnızca cevaplanmış sorular için tarayıcıya gönderilir.
        // JsonSerializer varsayılan olarak < > & karakterlerini kaçırır, bu yüzden script etiketi içinde güvenlidir.
        Json = JsonSerializer.Serialize(new
        {
            secondsLeft = attempts.SecondsLeft(attempt),
            questions = (await quizzes.GetQuestionsAsync(attempt.QuizId)).Select(q => new
            {
                id = q.Id, text = q.Text, options = new[] { q.OptionA, q.OptionB, q.OptionC, q.OptionD },
                selected = answers.GetValueOrDefault(q.Id), correct = answers.ContainsKey(q.Id) ? q.CorrectOption : null
            })
        });
        Response.Headers.CacheControl = "no-store";
        return Page();
    }

    public async Task<IActionResult> OnPostAnswerAsync(int questionId, string option)
    {
        var correct = await attempts.AnswerAsync(this.UserId(), Id, questionId, option);
        return correct == null ? BadRequest() : new JsonResult(new { correct });
    }

    public async Task<IActionResult> OnPostFinishAsync()
    {
        var resultId = await attempts.FinishAsync(this.UserId(), Id);
        return resultId == null ? NotFound() : Redirect($"/Results/{resultId}");
    }
}
