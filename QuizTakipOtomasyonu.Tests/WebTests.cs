using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace QuizTakipOtomasyonu.Tests;

public sealed class WebTests : IDisposable
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"quiz-test-{Guid.NewGuid():N}.db");
    private readonly WebApplicationFactory<Program> _factory;

    public WebTests() => _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        b.UseSetting("ConnectionStrings:Default", $"Data Source={_dbPath};Pooling=False"));

    public void Dispose()
    {
        _factory.Dispose();
        File.Delete(_dbPath);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/Quizzes")]
    [InlineData("/Quizzes/Edit")]
    [InlineData("/Solve")]
    [InlineData("/Results")]
    [InlineData("/Analysis")]
    [InlineData("/Plan")]
    [InlineData("/Profile")]
    public async Task Giris_yapmadan_sayfalar_acilmaz(string path)
    {
        var client = _factory.CreateClient(new() { AllowAutoRedirect = false });
        var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("/Login", response.Headers.Location!.PathAndQuery);
    }

    [Theory]
    [InlineData("/Login")]
    [InlineData("/Register")]
    [InlineData("/ResetPassword")]
    public async Task Giris_sayfalari_herkese_acik(string path) =>
        Assert.Equal(HttpStatusCode.OK, (await _factory.CreateClient().GetAsync(path)).StatusCode);

    [Fact]
    public async Task Dogrulama_anahtari_olmayan_form_reddedilir()
    {
        var response = await _factory.CreateClient().PostAsync("/Login",
            new FormUrlEncodedContent(new Dictionary<string, string> { ["Username"] = "a", ["Password"] = "b" }));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
