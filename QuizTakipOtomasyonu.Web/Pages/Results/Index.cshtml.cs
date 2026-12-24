using Microsoft.AspNetCore.Mvc.RazorPages;
using QuizTakipOtomasyonu.Data.Models;
using QuizTakipOtomasyonu.Data.Services;

namespace QuizTakipOtomasyonu.Web.Pages.Results;

public class IndexModel(AttemptService attempts) : PageModel
{
    public List<QuizResult> Results { get; private set; } = [];

    public async Task OnGetAsync() => Results = await attempts.GetResultsAsync(this.UserId());
}
