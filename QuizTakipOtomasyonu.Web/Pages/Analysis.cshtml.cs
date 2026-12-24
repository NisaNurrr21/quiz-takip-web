using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using QuizTakipOtomasyonu.Data.Data;
using QuizTakipOtomasyonu.Data.Models;
using QuizTakipOtomasyonu.Data.Services;

namespace QuizTakipOtomasyonu.Web.Pages;

public class AnalysisModel(QuizDbContext db, AttemptService attempts, AiService ai) : PageModel
{
    public bool AiReady => ai.IsConfigured;
    public List<QuizResult> Results { get; private set; } = [];
    public List<DayScore> Week { get; private set; } = [];
    public string? Report { get; private set; }
    public string? ReportTitle { get; private set; }

    public async Task OnGetAsync()
    {
        var mine = await attempts.GetResultsAsync(this.UserId());
        var since = DateTime.UtcNow.AddDays(-8);
        var everyone = await db.QuizResults.AsNoTracking().Where(r => r.DateTaken >= since).ToListAsync();
        Week = DayScore.LastWeek(mine, everyone);
        Results = mine.Take(20).ToList();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        var result = await attempts.GetResultAsync(this.UserId(), id);
        if (result == null) return NotFound();
        try
        {
            Report = await ai.AnalyzeResultAsync(result);
            ReportTitle = $"{result.Quiz!.Title} analizi";
        }
        catch (AiException ex)
        {
            this.Notify(ex.Message, error: true);
            return RedirectToPage();
        }
        await OnGetAsync();
        return Page();
    }
}
