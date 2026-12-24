using System.Net;
using QuizTakipOtomasyonu.Data.Services;
using Xunit;

namespace QuizTakipOtomasyonu.Tests;

public sealed class AiServiceTests : IDisposable
{
    private readonly TestDb _test = new();

    public void Dispose() => _test.Dispose();

    private AiService Create(FakeGemini fake, string key = "test")
    {
        var db = _test.Open();
        return new AiService(db, new GeminiClient(new HttpClient(fake), new GeminiOptions(key, "model", "yedek", TimeSpan.Zero)), new QuizService(db), new AttemptService(db, _test.Clock));
    }

    [Fact]
    public async Task Uretilen_gecerli_sorular_eklenir_bozuk_olanlar_atlanir()
    {
        var quiz = await _test.AddQuizAsync(questions: 0);
        var ai = Create(new FakeGemini("""
            [{"text":"Q1","optionA":"1","optionB":"2","optionC":"3","optionD":"4","correctOption":"c"},
             {"text":"Eksik","optionA":"1","correctOption":"A"}]
            """));

        Assert.Equal(1, await ai.GenerateQuestionsAsync(quiz));

        using var db = _test.Open();
        var question = Assert.Single(await new QuizService(db).GetQuestionsAsync(quiz.Id));
        Assert.Equal(("Q1", "C"), (question.Text, question.CorrectOption));
    }

    [Fact]
    public async Task Analiz_istegi_verilen_cevaplari_icerir()
    {
        var user = await _test.AddUserAsync();
        var quiz = await _test.AddQuizAsync(questions: 1);
        var fake = new FakeGemini("Yorum");
        using var db = _test.Open();
        var attempts = new AttemptService(db, _test.Clock);
        var attempt = await attempts.StartAsync(user, quiz.Id);
        await attempts.AnswerAsync(user, attempt!.Id, (await new QuizService(db).GetQuestionsAsync(quiz.Id))[0].Id, "D");
        var result = await attempts.GetResultAsync(user, (await attempts.FinishAsync(user, attempt.Id))!.Value);

        Assert.Equal("Yorum", await Create(fake).AnalyzeResultAsync(result!));

        Assert.Contains("Soru 1", fake.LastBody);
    }

    [Fact]
    public async Task Plan_kaydedilir_ve_yalnizca_sahibine_gelir()
    {
        var ai = Create(new FakeGemini("Pazartesi: tekrar"));

        await ai.CreatePlanAsync(1, "Tarih", "notlar");

        Assert.Equal(("notlar", "Pazartesi: tekrar"), await ai.GetPlanAsync(1, "Tarih"));
        Assert.Equal(("", ""), await ai.GetPlanAsync(2, "Tarih"));
    }

    [Theory]
    [InlineData("{\"error\":{\"details\":[{\"reason\":\"API_KEY_INVALID\"}]}}", HttpStatusCode.BadRequest, "geçersiz")]
    [InlineData("", HttpStatusCode.TooManyRequests, "sınır")]
    [InlineData("soru yok", HttpStatusCode.OK, "okunamadı")]
    public async Task Gemini_hatasi_anlasilir_mesaja_cevrilir(string body, HttpStatusCode status, string expected)
    {
        var quiz = await _test.AddQuizAsync(questions: 0);
        var error = await Assert.ThrowsAsync<AiException>(() => Create(new FakeGemini(body, status)).GenerateQuestionsAsync(quiz));
        Assert.Contains(expected, error.Message);
    }

    [Theory]
    [InlineData(2, new[] { "model", "model", "model" })]
    [InlineData(3, new[] { "model", "model", "model", "yedek" })]
    public async Task Gemini_yogunsa_yeniden_denenir_sonra_yedek_modele_gecilir(int busyCount, string[] expectedModels)
    {
        var fake = new FakeGemini("Plan", busyCount: busyCount);

        Assert.Equal("Plan", await Create(fake).CreatePlanAsync(1, "Tarih", "not"));

        Assert.Equal(expectedModels, fake.Models);
    }

    [Fact]
    public async Task Yogunluk_surerse_anlasilir_mesaj_verilir()
    {
        var fake = new FakeGemini("Plan", busyCount: 100);

        var error = await Assert.ThrowsAnyAsync<AiException>(() => Create(fake).CreatePlanAsync(1, "Tarih", "not"));

        Assert.Contains("yoğun", error.Message);
        Assert.Equal(4, fake.Models.Count);
    }

    [Fact]
    public async Task Kullanim_siniri_hatasi_yeniden_denenmez()
    {
        var fake = new FakeGemini("", HttpStatusCode.TooManyRequests);
        await Assert.ThrowsAsync<AiException>(() => Create(fake).CreatePlanAsync(1, "Tarih", "not"));
        Assert.Single(fake.Models);
    }

    [Fact]
    public async Task Anahtar_yoksa_istek_gonderilmez()
    {
        var fake = new FakeGemini("x");
        await Assert.ThrowsAsync<AiException>(() => Create(fake, key: "").CreatePlanAsync(1, "Tarih", "not"));
        Assert.Null(fake.LastBody);
    }
}
