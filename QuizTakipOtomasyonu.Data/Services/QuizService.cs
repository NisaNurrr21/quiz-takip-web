using Microsoft.EntityFrameworkCore;
using QuizTakipOtomasyonu.Data.Data;
using QuizTakipOtomasyonu.Data.Models;

namespace QuizTakipOtomasyonu.Data.Services;

/// <summary>Quiz ve soru kayıtlarını yönetir.</summary>
public class QuizService(QuizDbContext db)
{
    public Task<List<Quiz>> GetAllQuizzesAsync() =>
        db.Quizzes.AsNoTracking().Include(q => q.Questions).OrderByDescending(q => q.CreatedDate).ToListAsync();

    public Task<Quiz?> GetQuizAsync(int quizId) =>
        db.Quizzes.AsNoTracking().FirstOrDefaultAsync(q => q.Id == quizId);

    public Task<List<Question>> GetQuestionsAsync(int quizId) =>
        db.Questions.AsNoTracking().Where(q => q.QuizId == quizId).OrderBy(q => q.Order).ToListAsync();

    /// <summary>Quizi ekler (Id = 0) veya bilgilerini günceller. Bulunamazsa null döner.</summary>
    public async Task<Quiz?> SaveQuizAsync(Quiz input)
    {
        var quiz = input.Id == 0 ? new Quiz() : await db.Quizzes.FirstOrDefaultAsync(q => q.Id == input.Id);
        if (quiz == null) return null;

        quiz.Title = input.Title.Trim();
        quiz.Subject = input.Subject.Trim();
        quiz.Description = (input.Description ?? "").Trim();
        quiz.DifficultyLevel = input.DifficultyLevel;
        quiz.Duration = input.Duration;
        quiz.Status = input.Status;
        if (quiz.Id == 0) db.Quizzes.Add(quiz);
        await db.SaveChangesAsync();
        return quiz;
    }

    /// <summary>Quizi soruları, çözümleri ve sonuçlarıyla birlikte siler.</summary>
    public async Task<bool> DeleteQuizAsync(int quizId) =>
        await db.Quizzes.Where(q => q.Id == quizId).ExecuteDeleteAsync() > 0;

    /// <summary>Soruyu ekler (Id = 0) veya günceller. Hata varsa gösterilecek metni döndürür.</summary>
    public async Task<string?> SaveQuestionAsync(Question input)
    {
        var error = Validate(input);
        if (error != null) return error;

        Question? question;
        if (input.Id == 0)
        {
            if (!await db.Quizzes.AnyAsync(q => q.Id == input.QuizId)) return "Quiz bulunamadı.";
            var last = await db.Questions.Where(q => q.QuizId == input.QuizId).MaxAsync(q => (int?)q.Order) ?? 0;
            question = new Question { QuizId = input.QuizId, Order = last + 1 };
            db.Questions.Add(question);
        }
        else
        {
            question = await db.Questions.FirstOrDefaultAsync(q => q.Id == input.Id && q.QuizId == input.QuizId);
            if (question == null) return "Soru bulunamadı.";
        }

        question.Text = input.Text.Trim();
        question.OptionA = input.OptionA.Trim();
        question.OptionB = input.OptionB.Trim();
        question.OptionC = input.OptionC.Trim();
        question.OptionD = input.OptionD.Trim();
        question.CorrectOption = input.CorrectOption;
        await db.SaveChangesAsync();
        return null;
    }

    public async Task<bool> DeleteQuestionAsync(int quizId, int questionId) =>
        await db.Questions.Where(q => q.Id == questionId && q.QuizId == quizId).ExecuteDeleteAsync() > 0;

    public static string? Validate(Question q)
    {
        var options = new[] { q.OptionA, q.OptionB, q.OptionC, q.OptionD };
        if (string.IsNullOrWhiteSpace(q.Text)) return "Soru metnini yazın.";
        if (options.Any(string.IsNullOrWhiteSpace)) return "Dört şıkkı da doldurun.";
        if (q.Text.Trim().Length > 2000) return "Soru metni en fazla 2000 karakter olabilir.";
        if (options.Any(o => o.Trim().Length > 500)) return "Şıklar en fazla 500 karakter olabilir.";
        return q.CorrectOption is "A" or "B" or "C" or "D" ? null : "Doğru şıkkı seçin.";
    }
}
