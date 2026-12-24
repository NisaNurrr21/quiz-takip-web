using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using QuizTakipOtomasyonu.Data.Models;

namespace QuizTakipOtomasyonu.Data.Data;

public class QuizDbContext : DbContext
{
    public QuizDbContext(DbContextOptions<QuizDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Quiz> Quizzes => Set<Quiz>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<QuizResult> QuizResults => Set<QuizResult>();
    public DbSet<QuizAttempt> QuizAttempts => Set<QuizAttempt>();
    public DbSet<UserAnswer> UserAnswers => Set<UserAnswer>();
    public DbSet<DocumentAnalysis> DocumentAnalyses => Set<DocumentAnalysis>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Username).IsRequired().HasMaxLength(100).UseCollation("NOCASE");
            entity.Property(e => e.Password).IsRequired().HasMaxLength(256);
            entity.Property(e => e.Email).IsRequired().HasMaxLength(200).UseCollation("NOCASE");
            entity.Property(e => e.FullName).IsRequired().HasMaxLength(200);
            entity.HasIndex(e => e.Username).IsUnique();
            entity.HasIndex(e => e.Email).IsUnique();
        });

        modelBuilder.Entity<Quiz>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Subject).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.DifficultyLevel).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Duration).IsRequired();
            entity.Property(e => e.Status).IsRequired().HasMaxLength(20);
        });

        modelBuilder.Entity<Question>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Text).IsRequired().HasMaxLength(2000);
            entity.Property(e => e.OptionA).IsRequired().HasMaxLength(500);
            entity.Property(e => e.OptionB).IsRequired().HasMaxLength(500);
            entity.Property(e => e.OptionC).IsRequired().HasMaxLength(500);
            entity.Property(e => e.OptionD).IsRequired().HasMaxLength(500);
            entity.Property(e => e.CorrectOption).IsRequired().HasMaxLength(1);
            entity.Property(e => e.Order).IsRequired();
            
            entity.HasOne(e => e.Quiz)
                  .WithMany(q => q.Questions)
                  .HasForeignKey(e => e.QuizId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => new { e.QuizId, e.Order }).IsUnique();
        });

        modelBuilder.Entity<QuizResult>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Score).IsRequired();
            entity.Property(e => e.CorrectCount).IsRequired();
            entity.Property(e => e.WrongCount).IsRequired();
            entity.Property(e => e.BlankCount).IsRequired();
            entity.HasIndex(e => new { e.UserId, e.DateTaken });

            entity.HasOne(e => e.User)
                .WithMany(u => u.QuizResults)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Quiz)
                .WithMany(q => q.Results)
                .HasForeignKey(e => e.QuizId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<QuizAttempt>(entity =>
        {
            entity.HasOne(e => e.User).WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.Quiz).WithMany().HasForeignKey(e => e.QuizId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.QuizResult).WithOne().HasForeignKey<QuizAttempt>(e => e.QuizResultId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<UserAnswer>(entity =>
        {
            entity.Property(e => e.SelectedOption).IsRequired().HasMaxLength(1);
            entity.HasIndex(e => new { e.QuizAttemptId, e.QuestionId }).IsUnique();
            entity.HasOne(e => e.QuizAttempt).WithMany(a => a.Answers).HasForeignKey(e => e.QuizAttemptId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.Question).WithMany().HasForeignKey(e => e.QuestionId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<DocumentAnalysis>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.FileName).IsRequired().HasMaxLength(255);
            entity.Property(e => e.FileType).IsRequired().HasMaxLength(50);
            entity.Property(e => e.FileContent).IsRequired();
            entity.Property(e => e.AIAnalysisResult);
        });
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder builder) =>
        builder.Properties<DateTime>().HaveConversion<UtcConverter>();

    // SQLite saat dilimi bilgisini saklamaz; tüm tarihler UTC yazılır ve UTC olarak okunur.
    private sealed class UtcConverter() : ValueConverter<DateTime, DateTime>(
        v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
}
