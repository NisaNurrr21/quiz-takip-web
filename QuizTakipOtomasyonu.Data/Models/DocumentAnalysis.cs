namespace QuizTakipOtomasyonu.Data.Models;

public class DocumentAnalysis
{
    public int Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FileType { get; set; } = string.Empty;
    public string FileContent { get; set; } = string.Empty;
    public string AIAnalysisResult { get; set; } = string.Empty;
    public DateTime UploadDate { get; set; }
}
