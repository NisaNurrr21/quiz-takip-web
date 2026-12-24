namespace QuizTakipOtomasyonu.Data.Models;

public class User
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public byte[]? ProfileImage { get; set; }
    public DateTime RegistrationDate { get; set; }

    public ICollection<QuizResult> QuizResults { get; set; } = new List<QuizResult>();
}
