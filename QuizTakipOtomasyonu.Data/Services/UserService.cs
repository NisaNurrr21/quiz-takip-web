using Microsoft.EntityFrameworkCore;
using QuizTakipOtomasyonu.Data.Data;
using QuizTakipOtomasyonu.Data.Models;

namespace QuizTakipOtomasyonu.Data.Services;

public class UserService
{
    private readonly QuizDbContext _db;

    public UserService(QuizDbContext db)
    {
        _db = db;
    }

    public async Task<User?> LoginAsync(string username, string password, CancellationToken ct = default)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Username == username, ct);
        if (user == null || !PasswordHasher.Verify(password, user.Password))
            return null;

        // Eski sürümden kalan düz metin parolayı ilk başarılı girişte hash'e çevir.
        if (!PasswordHasher.IsHashed(user.Password))
        {
            user.Password = PasswordHasher.Hash(password);
            await _db.SaveChangesAsync(ct);
        }

        return user;
    }

    public async Task<(bool Success, string? Error, User? User)> RegisterAsync(string username, string password, string email, string fullName, CancellationToken ct = default)
    {
        if (await _db.Users.AnyAsync(u => u.Username == username, ct))
            return (false, "Kullanıcı adı zaten mevcut", null);

        if (await _db.Users.AnyAsync(u => u.Email == email, ct))
            return (false, "E-posta zaten kayıtlı", null);

        var user = new User
        {
            Username = username,
            Password = PasswordHasher.Hash(password),
            Email = email,
            FullName = fullName,
            RegistrationDate = DateTime.UtcNow
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync(ct);
        return (true, null, user);
    }

    /// <summary>Kullanıcı adı ve kayıtlı e-posta eşleşirse parolayı değiştirir.</summary>
    public async Task<bool> ResetPasswordAsync(string username, string email, string newPassword, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(newPassword)) return false;

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Username == username && u.Email == email, ct);
        if (user == null) return false;

        user.Password = PasswordHasher.Hash(newPassword);
        await _db.SaveChangesAsync(ct);
        return true;
    }

    public async Task SaveProfileImageAsync(int userId, byte[] image, CancellationToken ct = default)
    {
        await _db.Users.Where(u => u.Id == userId).ExecuteUpdateAsync(s => s.SetProperty(u => u.ProfileImage, image), ct);
    }
}
