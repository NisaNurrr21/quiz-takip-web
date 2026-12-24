using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QuizTakipOtomasyonu.Data.Models;
using QuizTakipOtomasyonu.Data.Services;

namespace QuizTakipOtomasyonu.Web.Pages.Results;

public class DetailModel(AttemptService attempts) : PageModel
{
    public QuizResult Result { get; private set; } = null!;
    public List<(Question Question, string? Selected)> Answers { get; private set; } = [];

    // Dört yanlış bir doğruyu götürür.
    public double Net => Result.CorrectCount - Result.WrongCount * 0.25;

    public string Summary =>
        $"{Result.Quiz!.Title}: %{Result.Score} başarı. Doğru: {Result.CorrectCount}, Yanlış: {Result.WrongCount}, Boş: {Result.BlankCount}, Net: {Net:0.00}";

    public string Option(Question q, string key) => key switch { "A" => q.OptionA, "B" => q.OptionB, "C" => q.OptionC, _ => q.OptionD };

    public async Task<IActionResult> OnGetAsync(int id) => await LoadAsync(id) ? Page() : NotFound();

    public async Task<IActionResult> OnGetReportAsync(int id)
    {
        if (!await LoadAsync(id)) return NotFound();
        var sb = new StringBuilder("QUIZ SONUÇ RAPORU\r\n\r\n");
        sb.Append($"Quiz: {Result.Quiz!.Title}\r\nTarih: {Result.DateTaken.ToLocalTime():dd.MM.yyyy HH:mm}\r\n");
        sb.Append($"Başarı: %{Result.Score}\r\nDoğru: {Result.CorrectCount}\r\nYanlış: {Result.WrongCount}\r\nBoş: {Result.BlankCount}\r\nNet: {Net:0.00}\r\n\r\n");
        for (var i = 0; i < Answers.Count; i++)
            sb.Append($"{i + 1}. {Answers[i].Question.Text}\r\n   Cevap: {Answers[i].Selected ?? "boş"}  Doğru: {Answers[i].Question.CorrectOption}\r\n");
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/plain; charset=utf-8", $"quiz-sonucu-{Result.DateTaken.ToLocalTime():yyyyMMdd-HHmm}.txt");
    }

    private async Task<bool> LoadAsync(int id)
    {
        if (await attempts.GetResultAsync(this.UserId(), id) is not { } result) return false;
        Result = result;
        Answers = await attempts.GetAnswersAsync(result);
        return true;
    }
}
