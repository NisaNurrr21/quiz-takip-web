namespace QuizTakipOtomasyonu.Data.Models;

public class QuizResult
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int QuizId { get; set; }
    public int Score { get; set; }
    public int CorrectCount { get; set; }
    public int WrongCount { get; set; }
    public int BlankCount { get; set; }
    public DateTime DateTaken { get; set; }

    public User? User { get; set; }
    public Quiz? Quiz { get; set; }
}
