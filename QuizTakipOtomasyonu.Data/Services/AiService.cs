using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using QuizTakipOtomasyonu.Data.Data;
using QuizTakipOtomasyonu.Data.Models;

namespace QuizTakipOtomasyonu.Data.Services;

/// <summary>Yapay zekâ özellikleri: soru üretme, sonuç analizi ve çalışma planı.</summary>
public class AiService(QuizDbContext db, GeminiClient gemini, QuizService quizzes, AttemptService attempts)
{
    private const string PlanType = "StudyPlan";
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    private sealed record AiQuestion(string? Text, string? OptionA, string? OptionB, string? OptionC, string? OptionD, string? CorrectOption);

    public bool IsConfigured => gemini.IsConfigured;

    /// <summary>Quize en fazla 10 soru ekler, eklenen soru sayısını döndürür.</summary>
    public async Task<int> GenerateQuestionsAsync(Quiz quiz)
    {
        var text = await gemini.GenerateAsync($$"""
            Türkçe, çoktan seçmeli, birbirinden farklı 10 soru üret.
            Konu: {{quiz.Subject}}
            Quiz adı: {{quiz.Title}}
            Zorluk: {{quiz.DifficultyLevel}}
            Her sorunun 4 şıkkı ve tek doğru cevabı olsun. Açıklama ekleme.
            Yalnızca şu biçimde bir JSON dizisi döndür:
            [{"text":"...","optionA":"...","optionB":"...","optionC":"...","optionD":"...","correctOption":"A"}]
            """, json: true);

        List<AiQuestion>? questions;
        try
        {
            questions = JsonSerializer.Deserialize<List<AiQuestion>>(text, Json);
        }
        catch (JsonException ex)
        {
            throw new AiException("Gemini'nin ürettiği sorular okunamadı. Tekrar deneyin.", ex);
        }

        var added = 0;
        foreach (var q in (questions ?? []).Take(10))
        {
            var question = new Question
            {
                QuizId = quiz.Id, Text = q.Text ?? "", OptionA = q.OptionA ?? "", OptionB = q.OptionB ?? "",
                OptionC = q.OptionC ?? "", OptionD = q.OptionD ?? "", CorrectOption = (q.CorrectOption ?? "").Trim().ToUpperInvariant()
            };
            if (await quizzes.SaveQuestionAsync(question) == null) added++;
        }
        return added > 0 ? added : throw new AiException("Gemini kullanılabilir soru üretemedi. Tekrar deneyin.");
    }

    public async Task<string> AnalyzeResultAsync(QuizResult result)
    {
        var sb = new StringBuilder($"Öğrenci {result.Quiz?.Subject} konulu quizden 100 üzerinden {result.Score} aldı. Sorular:\n");
        foreach (var (q, selected) in await attempts.GetAnswersAsync(result))
            sb.AppendLine($"- {q.Text} | Cevabı: {Option(q, selected)} | Doğrusu: {Option(q, q.CorrectOption)}");
        sb.AppendLine("""

            Bu verilere dayanarak sade bir Türkçe ile, biçimlendirme işareti kullanmadan yaz:
            1) Genel performans özeti
            2) Hataların olası nedenleri
            3) Eksik alt konular
            4) Ölçülebilir tekrar hedefleri
            5) 3 günlük çalışma planı
            """);
        return await gemini.GenerateAsync(sb.ToString());
    }

    public async Task<string> CreatePlanAsync(int userId, string subject, string notes)
    {
        var plan = await gemini.GenerateAsync($"""
            Sen bir öğrenci koçusun. "{subject}" konusu için uygulanabilir, maddeler halinde haftalık bir çalışma planı hazırla.
            Türkçe yaz, biçimlendirme işareti kullanma. Öğrencinin notları: {notes}
            """);
        var key = PlanKey(userId, subject);
        var saved = await db.DocumentAnalyses.FirstOrDefaultAsync(d => d.FileType == PlanType && d.FileName == key);
        if (saved == null) db.DocumentAnalyses.Add(saved = new DocumentAnalysis { FileName = key, FileType = PlanType });
        saved.FileContent = notes;
        saved.AIAnalysisResult = plan;
        saved.UploadDate = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return plan;
    }

    public async Task<(string Notes, string Plan)> GetPlanAsync(int userId, string subject)
    {
        var key = PlanKey(userId, subject);
        var saved = await db.DocumentAnalyses.AsNoTracking().FirstOrDefaultAsync(d => d.FileType == PlanType && d.FileName == key);
        return (saved?.FileContent ?? "", saved?.AIAnalysisResult ?? "");
    }

    private static string PlanKey(int userId, string subject) => $"{userId}__{subject.Trim()}";

    private static string Option(Question q, string? key) => key switch
    {
        "A" => q.OptionA, "B" => q.OptionB, "C" => q.OptionC, "D" => q.OptionD, _ => "boş"
    };
}
