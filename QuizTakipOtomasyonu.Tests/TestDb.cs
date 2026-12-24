using System.Net;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using QuizTakipOtomasyonu.Data.Data;
using QuizTakipOtomasyonu.Data.Models;
using QuizTakipOtomasyonu.Data.Services;

namespace QuizTakipOtomasyonu.Tests;

/// <summary>Her test için bellekte ayrı bir gerçek SQLite veritabanı.</summary>
public sealed class TestDb : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    public FakeClock Clock { get; } = new();

    public TestDb()
    {
        _connection.Open();
        using var db = Open();
        db.Database.EnsureCreated();
    }

    public QuizDbContext Open() => new(new DbContextOptionsBuilder<QuizDbContext>().UseSqlite(_connection).Options);

    public async Task<int> AddUserAsync(string name = "ayse")
    {
        using var db = Open();
        return (await new UserService(db).RegisterAsync(name, "Parola123", $"{name}@example.com", name)).User!.Id;
    }

    /// <summary>Doğru şıkkı hep B olan sorularla aktif bir quiz ekler.</summary>
    public async Task<Quiz> AddQuizAsync(int questions = 4)
    {
        using var db = Open();
        var service = new QuizService(db);
        var quiz = await service.SaveQuizAsync(new Quiz { Title = "Deneme", Subject = "Tarih", DifficultyLevel = "Orta", Duration = 10, Status = "Aktif" });
        for (var i = 1; i <= questions; i++) await service.SaveQuestionAsync(NewQuestion(quiz!.Id, $"Soru {i}"));
        return quiz!;
    }

    public static Question NewQuestion(int quizId, string text = "Soru") => new()
    {
        QuizId = quizId, Text = text, OptionA = "1", OptionB = "2", OptionC = "3", OptionD = "4", CorrectOption = "B"
    };

    public void Dispose() => _connection.Dispose();
}

public sealed class FakeClock : TimeProvider
{
    public DateTimeOffset Time { get; set; } = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    public override DateTimeOffset GetUtcNow() => Time;
}

/// <summary>Gemini'ye gerçek istek göndermeden sabit yanıt döndürür.</summary>
public sealed class FakeGemini(string text, HttpStatusCode status = HttpStatusCode.OK, int busyCount = 0) : HttpMessageHandler
{
    public string? LastBody { get; private set; }
    /// <summary>İstek yapılan modeller, sırasıyla. İlk busyCount istek 503 alır.</summary>
    public List<string> Models { get; } = [];

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        LastBody = await request.Content!.ReadAsStringAsync(ct);
        Models.Add(request.RequestUri!.Segments[^1].Split(':')[0]);
        if (Models.Count <= busyCount) return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable) { Content = new StringContent("") };
        var body = status == HttpStatusCode.OK
            ? JsonSerializer.Serialize(new { candidates = new[] { new { content = new { parts = new[] { new { text } } } } } })
            : text;
        return new HttpResponseMessage(status) { Content = new StringContent(body) };
    }
}
