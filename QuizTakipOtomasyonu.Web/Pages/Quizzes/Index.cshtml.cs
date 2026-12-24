using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using QuizTakipOtomasyonu.Data.Models;
using QuizTakipOtomasyonu.Data.Services;

namespace QuizTakipOtomasyonu.Web.Pages.Quizzes;

public class IndexModel(QuizService service) : PageModel
{
    private const int PageSize = 8;

    [BindProperty(SupportsGet = true)] public string? Search { get; set; }
    [BindProperty(SupportsGet = true)] public string? Difficulty { get; set; }
    [BindProperty(SupportsGet = true)] public string? Status { get; set; }
    [BindProperty(SupportsGet = true)] public int PageNo { get; set; } = 1;

    public SelectList DifficultyItems => new(EditModel.Difficulties);
    public SelectList StatusItems => new(EditModel.Statuses);
    public List<Quiz> Quizzes { get; private set; } = [];
    public int Total { get; private set; }
    public int First => (PageNo - 1) * PageSize + 1;
    public int Last => Math.Min(PageNo * PageSize, Total);

    public Dictionary<string, string> RouteTo(int page) => new()
    {
        ["PageNo"] = page.ToString(), ["Search"] = Search ?? "", ["Difficulty"] = Difficulty ?? "", ["Status"] = Status ?? ""
    };

    public async Task OnGetAsync()
    {
        var turkish = CultureInfo.GetCultureInfo("tr-TR").CompareInfo;
        bool Matches(string text) => turkish.IndexOf(text, Search!.Trim(), CompareOptions.IgnoreCase) >= 0;

        var all = (await service.GetAllQuizzesAsync())
            .Where(q => string.IsNullOrWhiteSpace(Search) || Matches(q.Title) || Matches(q.Subject))
            .Where(q => string.IsNullOrEmpty(Difficulty) || q.DifficultyLevel == Difficulty)
            .Where(q => string.IsNullOrEmpty(Status) || q.Status == Status).ToList();
        Total = all.Count;
        PageNo = Math.Clamp(PageNo, 1, Math.Max(1, (Total + PageSize - 1) / PageSize));
        Quizzes = all.Skip((PageNo - 1) * PageSize).Take(PageSize).ToList();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var deleted = await service.DeleteQuizAsync(id);
        this.Notify(deleted ? "Quiz silindi." : "Quiz bulunamadı.", error: !deleted);
        return RedirectToPage();
    }
}
