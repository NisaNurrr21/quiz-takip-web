using QuizTakipOtomasyonu.Data.Services;
using Xunit;

namespace QuizTakipOtomasyonu.Tests;

public sealed class AttemptServiceTests : IDisposable
{
    private readonly TestDb _test = new();

    public void Dispose() => _test.Dispose();

    [Fact]
    public async Task Quiz_cozulur_ve_sonuc_bir_kez_kaydedilir()
    {
        var user = await _test.AddUserAsync();
        var quiz = await _test.AddQuizAsync(questions: 4);
        using var db = _test.Open();
        var service = new AttemptService(db, _test.Clock);
        var questions = await new QuizService(db).GetQuestionsAsync(quiz.Id);

        var attempt = await service.StartAsync(user, quiz.Id);
        Assert.Equal("B", await service.AnswerAsync(user, attempt!.Id, questions[0].Id, "B"));
        Assert.Equal("B", await service.AnswerAsync(user, attempt.Id, questions[1].Id, "B"));
        Assert.Equal("B", await service.AnswerAsync(user, attempt.Id, questions[2].Id, "A"));
        await service.AnswerAsync(user, attempt.Id, questions[2].Id, "B"); // ilk cevap değişmemeli

        var first = await service.FinishAsync(user, attempt.Id);
        var second = await service.FinishAsync(user, attempt.Id);

        Assert.Equal(first, second);
        var result = Assert.Single(await service.GetResultsAsync(user));
        Assert.Equal((2, 1, 1, 50), (result.CorrectCount, result.WrongCount, result.BlankCount, result.Score));
        Assert.Equal(new[] { "B", "B", "A", null }, (await service.GetAnswersAsync(result)).Select(a => a.Selected));
    }

    [Fact]
    public async Task Sure_dolunca_cevap_kabul_edilmez()
    {
        var user = await _test.AddUserAsync();
        var quiz = await _test.AddQuizAsync();
        using var db = _test.Open();
        var service = new AttemptService(db, _test.Clock);
        var question = (await new QuizService(db).GetQuestionsAsync(quiz.Id))[0];
        var attempt = await service.StartAsync(user, quiz.Id);

        _test.Clock.Time += TimeSpan.FromMinutes(quiz.Duration);

        Assert.Null(await service.AnswerAsync(user, attempt!.Id, question.Id, "B"));
        var next = await service.StartAsync(user, quiz.Id); // süresi dolan çözüm kapanır, yenisi açılır
        Assert.NotEqual(attempt.Id, next!.Id);
        Assert.Equal(4, Assert.Single(await service.GetResultsAsync(user)).BlankCount);
    }

    [Fact]
    public async Task Yarim_kalan_quiz_kaldigi_yerden_devam_eder()
    {
        var user = await _test.AddUserAsync();
        var quiz = await _test.AddQuizAsync();
        using var db = _test.Open();
        var service = new AttemptService(db, _test.Clock);
        var first = await service.StartAsync(user, quiz.Id);

        _test.Clock.Time += TimeSpan.FromMinutes(4);

        var again = await service.StartAsync(user, quiz.Id);
        Assert.Equal(first!.Id, again!.Id);
        Assert.Equal(6 * 60, service.SecondsLeft(again));
    }

    [Fact]
    public async Task Baskasinin_cozumune_ve_sonucuna_erisilemez()
    {
        var owner = await _test.AddUserAsync();
        var other = await _test.AddUserAsync("mehmet");
        var quiz = await _test.AddQuizAsync();
        using var db = _test.Open();
        var service = new AttemptService(db, _test.Clock);
        var question = (await new QuizService(db).GetQuestionsAsync(quiz.Id))[0];
        var attempt = await service.StartAsync(owner, quiz.Id);

        Assert.Null(await service.AnswerAsync(other, attempt!.Id, question.Id, "B"));
        Assert.Null(await service.FinishAsync(other, attempt.Id));
        var resultId = await service.FinishAsync(owner, attempt.Id);
        Assert.Null(await service.GetResultAsync(other, resultId!.Value));
    }

    [Fact]
    public async Task Sorusuz_quiz_baslatilamaz()
    {
        var user = await _test.AddUserAsync();
        var quiz = await _test.AddQuizAsync(questions: 0);
        using var db = _test.Open();
        Assert.Null(await new AttemptService(db, _test.Clock).StartAsync(user, quiz.Id));
    }
}
