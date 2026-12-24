using Microsoft.EntityFrameworkCore;
using QuizTakipOtomasyonu.Data.Data;
using QuizTakipOtomasyonu.Data.Models;

namespace QuizTakipOtomasyonu.Data.Services;

/// <summary>Quiz çözme akışı: başlat, cevapla, bitir. Süre ve puan sunucuda hesaplanır.</summary>
public class AttemptService(QuizDbContext db, TimeProvider clock)
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    /// <summary>Yarım kalan ve süresi dolmamış çözüm varsa onu, yoksa yenisini döndürür. Quiz çözülemiyorsa null döner.</summary>
    public async Task<QuizAttempt?> StartAsync(int userId, int quizId)
    {
        var quiz = await db.Quizzes.FirstOrDefaultAsync(q => q.Id == quizId && q.Status == "Aktif" && q.Questions.Any());
        if (quiz == null) return null;

        var open = await db.QuizAttempts
            .Where(a => a.UserId == userId && a.QuizId == quizId && a.QuizResultId == null).ToListAsync();
        var current = open.FirstOrDefault(a => a.EndsAt > Now);
        if (current != null) return current;
        foreach (var expired in open) await FinishAsync(userId, expired.Id);

        var attempt = new QuizAttempt { UserId = userId, QuizId = quizId, StartedAt = Now, EndsAt = Now.AddMinutes(quiz.Duration) };
        db.QuizAttempts.Add(attempt);
        await db.SaveChangesAsync();
        return attempt;
    }

    public Task<QuizAttempt?> GetAsync(int userId, int attemptId) =>
        db.QuizAttempts.Include(a => a.Quiz).Include(a => a.Answers)
            .FirstOrDefaultAsync(a => a.Id == attemptId && a.UserId == userId);

    public bool IsExpired(QuizAttempt attempt) => Now >= attempt.EndsAt;

    public int SecondsLeft(QuizAttempt attempt) => Math.Max(0, (int)Math.Ceiling((attempt.EndsAt - Now).TotalSeconds));

    /// <summary>Cevabı kaydeder ve doğru şıkkı döndürür. İlk cevap geçerlidir, sonradan değişmez.</summary>
    public async Task<string?> AnswerAsync(int userId, int attemptId, int questionId, string option)
    {
        if (option is not ("A" or "B" or "C" or "D")) return null;
        var attempt = await GetAsync(userId, attemptId);
        if (attempt == null || attempt.QuizResultId != null || IsExpired(attempt)) return null;

        var question = await db.Questions.AsNoTracking().FirstOrDefaultAsync(q => q.Id == questionId && q.QuizId == attempt.QuizId);
        if (question == null) return null;

        if (attempt.Answers.All(a => a.QuestionId != questionId))
        {
            attempt.Answers.Add(new UserAnswer { QuestionId = questionId, SelectedOption = option });
            await db.SaveChangesAsync();
        }
        return question.CorrectOption;
    }

    /// <summary>Sonucu hesaplayıp kaydeder. Tekrar çağrılırsa aynı sonucu döndürür.</summary>
    public async Task<int?> FinishAsync(int userId, int attemptId)
    {
        var attempt = await GetAsync(userId, attemptId);
        if (attempt == null) return null;
        if (attempt.QuizResultId != null) return attempt.QuizResultId;

        var correctOptions = await db.Questions.Where(q => q.QuizId == attempt.QuizId)
            .ToDictionaryAsync(q => q.Id, q => q.CorrectOption);
        var answers = attempt.Answers.Where(a => correctOptions.ContainsKey(a.QuestionId)).ToList();
        var correct = answers.Count(a => a.SelectedOption == correctOptions[a.QuestionId]);

        attempt.QuizResult = new QuizResult
        {
            UserId = userId,
            QuizId = attempt.QuizId,
            CorrectCount = correct,
            WrongCount = answers.Count - correct,
            BlankCount = correctOptions.Count - answers.Count,
            Score = correctOptions.Count == 0 ? 0 : correct * 100 / correctOptions.Count,
            DateTaken = Now < attempt.EndsAt ? Now : attempt.EndsAt
        };
        await db.SaveChangesAsync();
        return attempt.QuizResultId;
    }

    public Task<List<QuizResult>> GetResultsAsync(int userId) =>
        db.QuizResults.AsNoTracking().Include(r => r.Quiz).Where(r => r.UserId == userId)
            .OrderByDescending(r => r.DateTaken).ToListAsync();

    public Task<QuizResult?> GetResultAsync(int userId, int resultId) =>
        db.QuizResults.AsNoTracking().Include(r => r.Quiz).FirstOrDefaultAsync(r => r.Id == resultId && r.UserId == userId);

    /// <summary>Sonucun soruları ve verilen cevaplar (boş bırakılanlarda null).</summary>
    public async Task<List<(Question Question, string? Selected)>> GetAnswersAsync(QuizResult result)
    {
        var selected = await db.UserAnswers.Where(a => a.QuizAttempt!.QuizResultId == result.Id)
            .ToDictionaryAsync(a => a.QuestionId, a => a.SelectedOption);
        var questions = await db.Questions.AsNoTracking().Where(q => q.QuizId == result.QuizId).OrderBy(q => q.Order).ToListAsync();
        return questions.Select(q => (q, selected.GetValueOrDefault(q.Id))).ToList();
    }
}
