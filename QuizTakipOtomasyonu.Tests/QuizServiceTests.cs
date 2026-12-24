using Microsoft.EntityFrameworkCore;
using QuizTakipOtomasyonu.Data.Models;
using QuizTakipOtomasyonu.Data.Services;
using Xunit;

namespace QuizTakipOtomasyonu.Tests;

public sealed class QuizServiceTests : IDisposable
{
    private readonly TestDb _test = new();

    public void Dispose() => _test.Dispose();

    [Fact]
    public async Task Silinen_sorudan_sonra_yeni_soru_sona_eklenir()
    {
        var quiz = await _test.AddQuizAsync(questions: 3);
        using var db = _test.Open();
        var service = new QuizService(db);

        Assert.True(await service.DeleteQuestionAsync(quiz.Id, (await service.GetQuestionsAsync(quiz.Id))[1].Id));
        Assert.Null(await service.SaveQuestionAsync(TestDb.NewQuestion(quiz.Id, "Yeni")));

        Assert.Equal(new[] { "Soru 1", "Soru 3", "Yeni" }, (await service.GetQuestionsAsync(quiz.Id)).Select(q => q.Text));
    }

    [Fact]
    public async Task Eksik_soru_reddedilir()
    {
        var quiz = await _test.AddQuizAsync(questions: 0);
        using var db = _test.Open();
        var service = new QuizService(db);
        var noOption = TestDb.NewQuestion(quiz.Id); noOption.OptionC = " ";
        var noCorrect = TestDb.NewQuestion(quiz.Id); noCorrect.CorrectOption = "";

        foreach (var bad in new[] { TestDb.NewQuestion(quiz.Id, ""), noOption, noCorrect, TestDb.NewQuestion(999) })
            Assert.NotNull(await service.SaveQuestionAsync(bad));
        Assert.Empty(await service.GetQuestionsAsync(quiz.Id));
    }

    [Fact]
    public async Task Quiz_duzenlenince_sorulari_korunur()
    {
        var quiz = await _test.AddQuizAsync();
        using var db = _test.Open();
        var service = new QuizService(db);

        await service.SaveQuizAsync(new Quiz { Id = quiz.Id, Title = "Yeni ad", Subject = "Fizik", DifficultyLevel = "Zor", Duration = 45, Status = "Pasif" });

        Assert.Equal("Yeni ad", (await service.GetQuizAsync(quiz.Id))!.Title);
        Assert.Equal(4, (await service.GetQuestionsAsync(quiz.Id)).Count);
        Assert.Null(await service.SaveQuizAsync(new Quiz { Id = 999 }));
    }

    [Fact]
    public async Task Cozulmus_quiz_silinince_bagli_kayitlar_da_silinir()
    {
        var user = await _test.AddUserAsync();
        var quiz = await _test.AddQuizAsync();
        using var db = _test.Open();
        var attempts = new AttemptService(db, _test.Clock);
        var attempt = await attempts.StartAsync(user, quiz.Id);
        await attempts.AnswerAsync(user, attempt!.Id, (await new QuizService(db).GetQuestionsAsync(quiz.Id))[0].Id, "B");
        await attempts.FinishAsync(user, attempt.Id);

        Assert.True(await new QuizService(db).DeleteQuizAsync(quiz.Id));

        using var check = _test.Open();
        Assert.Equal(0, await check.Questions.CountAsync() + await check.QuizResults.CountAsync()
            + await check.QuizAttempts.CountAsync() + await check.UserAnswers.CountAsync());
    }
}
