using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using QuizTakipOtomasyonu.Data.Data;
using QuizTakipOtomasyonu.Data.Models;
using QuizTakipOtomasyonu.Data.Services;

namespace QuizTakipOtomasyonu.Web.Pages;

public record SubjectScore(string Name, int Average);

/// <summary>Bir günün ortalama puanları; o gün quiz çözülmediyse null.</summary>
public record DayScore(DateTime Day, int? Mine, int? Everyone)
{
    public static List<DayScore> LastWeek(IEnumerable<QuizResult> mine, IEnumerable<QuizResult>? everyone = null) =>
        Enumerable.Range(0, 7).Select(i => DateTime.Today.AddDays(i - 6))
            .Select(day => new DayScore(day, Average(mine, day), everyone == null ? null : Average(everyone, day))).ToList();

    private static int? Average(IEnumerable<QuizResult> results, DateTime day)
    {
        var scores = results.Where(r => r.DateTaken.ToLocalTime().Date == day).Select(r => r.Score).ToList();
        return scores.Count == 0 ? null : (int)Math.Round(scores.Average());
    }
}

public class IndexModel(QuizDbContext db, AttemptService attempts) : PageModel
{
    public int QuizCount { get; private set; }
    public double Average { get; private set; }
    public int QuestionCount { get; private set; }
    public List<QuizResult> Results { get; private set; } = [];
    public List<DayScore> Week { get; private set; } = [];
    public List<SubjectScore> Subjects { get; private set; } = [];
    public List<SubjectScore> Suggestions { get; private set; } = [];

    public async Task OnGetAsync()
    {
        QuizCount = await db.Quizzes.CountAsync();
        Results = await attempts.GetResultsAsync(this.UserId());
        Average = Results.Count == 0 ? 0 : Results.Average(r => r.Score);
        QuestionCount = Results.Sum(r => r.CorrectCount + r.WrongCount);
        Week = DayScore.LastWeek(Results);
        Subjects = Results.GroupBy(r => r.Quiz!.Subject)
            .Select(g => new SubjectScore(g.Key, (int)Math.Round(g.Average(r => r.Score))))
            .OrderBy(s => s.Average).ToList();
        Suggestions = Subjects.Where(s => s.Average < 70).Take(3).ToList();
    }
}
