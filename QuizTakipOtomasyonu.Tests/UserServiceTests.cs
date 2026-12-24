using QuizTakipOtomasyonu.Data.Models;
using QuizTakipOtomasyonu.Data.Services;
using Xunit;

namespace QuizTakipOtomasyonu.Tests;

public sealed class UserServiceTests : IDisposable
{
    private readonly TestDb _test = new();

    public void Dispose() => _test.Dispose();

    [Fact]
    public async Task Kayit_parolayi_duz_metin_saklamaz_ve_giris_calisir()
    {
        using var db = _test.Open();
        var service = new UserService(db);

        var result = await service.RegisterAsync("ayse", "Parola123", "ayse@example.com", "Ayşe");

        Assert.True(result.Success);
        Assert.DoesNotContain("Parola123", result.User!.Password);
        Assert.True(result.User.Password.Length <= 256); // Users.Password sütun sınırı
        Assert.NotNull(await service.LoginAsync("ayse", "Parola123"));
        Assert.Null(await service.LoginAsync("ayse", "parola123"));
        Assert.Null(await service.LoginAsync("yok", "Parola123"));
    }

    [Fact]
    public async Task Eski_duz_metin_parola_ilk_giriste_hashlenir()
    {
        using var db = _test.Open();
        db.Users.Add(new User { Username = "eski", Password = "1234", Email = "eski@example.com", FullName = "Eski" });
        await db.SaveChangesAsync();
        var service = new UserService(db);

        Assert.Null(await service.LoginAsync("eski", "yanlis"));
        Assert.Equal("1234", db.Users.Single().Password);

        Assert.NotNull(await service.LoginAsync("eski", "1234"));
        Assert.True(PasswordHasher.IsHashed(db.Users.Single().Password));
        Assert.NotNull(await service.LoginAsync("eski", "1234"));
    }

    [Fact]
    public async Task Kullanici_adi_ve_eposta_buyuk_kucuk_harfe_bakmadan_tektir()
    {
        using var db = _test.Open();
        var service = new UserService(db);
        await service.RegisterAsync("ayse", "Parola123", "ayse@example.com", "Ayşe");

        Assert.False((await service.RegisterAsync("AYSE", "Parola123", "baska@example.com", "B")).Success);
        Assert.False((await service.RegisterAsync("baska", "Parola123", "AYSE@example.com", "B")).Success);
        Assert.NotNull(await service.LoginAsync("Ayse", "Parola123"));
    }

    [Fact]
    public async Task Parola_yalnizca_eslesen_eposta_ile_sifirlanir()
    {
        using var db = _test.Open();
        var service = new UserService(db);
        await service.RegisterAsync("ayse", "eski", "ayse@example.com", "Ayşe");

        Assert.False(await service.ResetPasswordAsync("ayse", "baska@example.com", "yeni"));
        Assert.False(await service.ResetPasswordAsync("yok", "ayse@example.com", "yeni"));
        Assert.NotNull(await service.LoginAsync("ayse", "eski"));

        Assert.True(await service.ResetPasswordAsync("ayse", "ayse@example.com", "yeni"));
        Assert.Null(await service.LoginAsync("ayse", "eski"));
        Assert.NotNull(await service.LoginAsync("ayse", "yeni"));
    }

    [Theory]
    [InlineData("PBKDF2$")]
    [InlineData("PBKDF2$abc$AAAA$AAAA")]
    [InlineData("PBKDF2$1000$gecersiz!$AAAA")]
    public void Bozuk_hash_kaydi_girise_izin_vermez(string stored) =>
        Assert.False(PasswordHasher.Verify("parola", stored));
}
