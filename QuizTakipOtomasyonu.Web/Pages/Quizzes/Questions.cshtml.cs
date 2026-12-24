using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QuizTakipOtomasyonu.Data.Models;
using QuizTakipOtomasyonu.Data.Services;

namespace QuizTakipOtomasyonu.Web.Pages.Quizzes;

public class QuestionInput
{
    public int Id { get; set; }
    public string? Text { get; set; }
    public string? OptionA { get; set; }
    public string? OptionB { get; set; }
    public string? OptionC { get; set; }
    public string? OptionD { get; set; }
    public string? CorrectOption { get; set; }
}

public class QuestionsModel(QuizService service, AiService ai) : PageModel
{
    [BindProperty(SupportsGet = true)] public int Id { get; set; }
    [BindProperty] public QuestionInput Input { get; set; } = new();

    public Quiz Quiz { get; private set; } = new();
    public List<Question> Questions { get; private set; } = [];
    public string? Error { get; private set; }
    public bool AiReady => ai.IsConfigured;

    public async Task<IActionResult> OnGetAsync(int? edit)
    {
        if (!await LoadAsync()) return NotFound();
        if (Questions.FirstOrDefault(q => q.Id == edit) is { } q)
            Input = new QuestionInput { Id = q.Id, Text = q.Text, OptionA = q.OptionA, OptionB = q.OptionB, OptionC = q.OptionC, OptionD = q.OptionD, CorrectOption = q.CorrectOption };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        Error = await service.SaveQuestionAsync(new Question
        {
            Id = Input.Id, QuizId = Id, Text = Input.Text ?? "", OptionA = Input.OptionA ?? "", OptionB = Input.OptionB ?? "",
            OptionC = Input.OptionC ?? "", OptionD = Input.OptionD ?? "", CorrectOption = Input.CorrectOption ?? ""
        });
        if (Error != null) return await LoadAsync() ? Page() : NotFound();
        this.Notify("Soru kaydedildi.");
        return RedirectToPage(new { Id });
    }

    public async Task<IActionResult> OnPostDeleteAsync(int questionId)
    {
        var deleted = await service.DeleteQuestionAsync(Id, questionId);
        this.Notify(deleted ? "Soru silindi." : "Soru bulunamadı.", error: !deleted);
        return RedirectToPage(new { Id });
    }

    public async Task<IActionResult> OnPostGenerateAsync()
    {
        if (!await LoadAsync()) return NotFound();
        try
        {
            this.Notify($"{await ai.GenerateQuestionsAsync(Quiz)} soru eklendi. Çözmeden önce doğruluğunu kontrol edin.");
        }
        catch (AiException ex)
        {
            this.Notify(ex.Message, error: true);
        }
        return RedirectToPage(new { Id });
    }

    private async Task<bool> LoadAsync()
    {
        if (await service.GetQuizAsync(Id) is not { } quiz) return false;
        Quiz = quiz;
        Questions = await service.GetQuestionsAsync(Id);
        return true;
    }
}
