namespace QuizTakipOtomasyonu.Data.Models;

/// <summary>Bir kullanıcının başlattığı quiz çözme oturumu. Bitince QuizResult oluşur.</summary>
public class QuizAttempt
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int QuizId { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime EndsAt { get; set; }
    public int? QuizResultId { get; set; }

    public User? User { get; set; }
    public Quiz? Quiz { get; set; }
    public QuizResult? QuizResult { get; set; }
    public ICollection<UserAnswer> Answers { get; set; } = new List<UserAnswer>();
}

public class UserAnswer
{
    public int Id { get; set; }
    public int QuizAttemptId { get; set; }
    public int QuestionId { get; set; }
    public string SelectedOption { get; set; } = string.Empty; // A, B, C, D

    public QuizAttempt? QuizAttempt { get; set; }
    public Question? Question { get; set; }
}
