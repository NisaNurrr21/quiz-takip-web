using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QuizTakipOtomasyonu.Data.Services;

namespace QuizTakipOtomasyonu.Web.Pages;

public class PlanModel(AiService ai) : PageModel
{
    [BindProperty(SupportsGet = true)] public string? Subject { get; set; }
    [BindProperty] public string? Notes { get; set; }

    public bool AiReady => ai.IsConfigured;
    public string Plan { get; private set; } = "";
    public string? Error { get; private set; }

    public async Task OnGetAsync()
    {
        if (!string.IsNullOrWhiteSpace(Subject)) (Notes, Plan) = await ai.GetPlanAsync(this.UserId(), Subject);
    }

    public async Task OnPostAsync()
    {
        if (string.IsNullOrWhiteSpace(Subject) || string.IsNullOrWhiteSpace(Notes) || Subject.Length > 100 || Notes.Length > 2000)
        {
            Error = "Konu (en fazla 100 karakter) ve notları (en fazla 2000 karakter) yazın.";
            return;
        }
        try
        {
            Plan = await ai.CreatePlanAsync(this.UserId(), Subject, Notes);
        }
        catch (AiException ex)
        {
            Error = ex.Message;
        }
    }
}
