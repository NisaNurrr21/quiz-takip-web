using QuizTakipOtomasyonu.Data.Data;
using QuizTakipOtomasyonu.Data.Models;

namespace QuizTakipOtomasyonu.Web;

public static class SampleData
{
    /// <summary>Uygulama ilk açıldığında denenebilsin diye bir örnek quiz ekler.</summary>
    public static void Add(QuizDbContext db)
    {
        (string Text, string A, string B, string C, string D, string Correct)[] questions =
        [
            ("3x + 6 = 21 ise x kaçtır?", "3", "5", "7", "9", "B"),
            ("Bir üçgenin iç açılarının toplamı kaç derecedir?", "90", "180", "270", "360", "B"),
            ("120 sayısının %25'i kaçtır?", "20", "25", "30", "40", "C"),
            ("Aşağıdakilerden hangisi asal sayıdır?", "21", "27", "29", "33", "C"),
            ("2³ + 3² işleminin sonucu kaçtır?", "17", "15", "13", "12", "A")
        ];
        db.Quizzes.Add(new Quiz
        {
            Title = "Örnek Matematik Quizi", Subject = "Matematik", Description = "Uygulamayı denemek için örnek quiz.",
            DifficultyLevel = "Kolay", Duration = 10, Status = "Aktif",
            Questions = questions.Select((q, i) => new Question
            {
                Text = q.Text, OptionA = q.A, OptionB = q.B, OptionC = q.C, OptionD = q.D, CorrectOption = q.Correct, Order = i + 1
            }).ToList()
        });
        db.SaveChanges();
    }
}
