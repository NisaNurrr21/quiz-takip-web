using System;
using System.Collections.Generic;

namespace QuizTakipOtomasyonu.Data.Models;

public class Quiz
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string DifficultyLevel { get; set; } = string.Empty;
    public int Duration { get; set; }
    public string Status { get; set; } = "Aktif"; // Aktif, Pasif
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    public ICollection<QuizResult> Results { get; set; } = new List<QuizResult>();
    public ICollection<Question> Questions { get; set; } = new List<Question>();
}
