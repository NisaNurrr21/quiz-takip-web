using System.Net.Http.Json;
using System.Text.Json;

namespace QuizTakipOtomasyonu.Data.Services;

public record GeminiOptions(string ApiKey, string Model);

/// <summary>Yapay zekâ isteği başarısız olduğunda kullanıcıya gösterilebilecek mesajı taşır.</summary>
public class AiException(string message, Exception? inner = null) : Exception(message, inner);

public class GeminiClient(HttpClient http, GeminiOptions options)
{
    public bool IsConfigured => options.ApiKey.Length > 0;

    public async Task<string> GenerateAsync(string prompt, bool json = false, CancellationToken ct = default)
    {
        if (!IsConfigured) throw new AiException("Gemini anahtarı tanımlı değil. .env dosyasına GEMINI_API_KEY yazıp uygulamayı yeniden başlatın.");

        using var request = new HttpRequestMessage(HttpMethod.Post,
            $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(options.Model)}:generateContent");
        request.Headers.Add("x-goog-api-key", options.ApiKey);
        request.Content = JsonContent.Create(new
        {
            contents = new[] { new { role = "user", parts = new[] { new { text = prompt } } } },
            generationConfig = new { responseMimeType = json ? "application/json" : "text/plain" }
        });

        try
        {
            using var response = await http.SendAsync(request, ct);
            var body = await response.Content.ReadAsStringAsync(ct);
            if (!response.IsSuccessStatusCode) throw new AiException(ErrorMessage((int)response.StatusCode, body));

            using var doc = JsonDocument.Parse(body);
            var text = string.Concat(doc.RootElement.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts")
                .EnumerateArray()
                .Where(p => p.TryGetProperty("text", out _) && !(p.TryGetProperty("thought", out var t) && t.ValueKind == JsonValueKind.True))
                .Select(p => p.GetProperty("text").GetString()));
            return text.Trim().Length > 0 ? text.Trim() : throw new AiException("Gemini boş yanıt döndürdü. Tekrar deneyin.");
        }
        catch (HttpRequestException ex)
        {
            throw new AiException("Gemini'ye bağlanılamadı. İnternet bağlantınızı kontrol edin.", ex);
        }
        catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
        {
            throw new AiException("Gemini zamanında yanıt vermedi. Tekrar deneyin.", ex);
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or IndexOutOfRangeException or InvalidOperationException)
        {
            throw new AiException("Gemini'den beklenmeyen bir yanıt geldi. Tekrar deneyin.", ex);
        }
    }

    private static string ErrorMessage(int status, string body)
    {
        if (body.Contains("API_KEY_INVALID")) return "Gemini anahtarı geçersiz. .env dosyasındaki GEMINI_API_KEY değerini kontrol edin.";
        return status switch
        {
            403 => "Gemini anahtarının bu işlem için izni yok.",
            404 => "Gemini modeli bulunamadı. .env dosyasındaki GEMINI_MODEL değerini kontrol edin.",
            429 => "Gemini kullanım sınırına ulaşıldı. Biraz sonra tekrar deneyin.",
            _ => $"Gemini isteği başarısız oldu (HTTP {status})."
        };
    }
}
