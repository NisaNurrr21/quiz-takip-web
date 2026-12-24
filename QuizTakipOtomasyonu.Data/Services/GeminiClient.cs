using System.Net.Http.Json;
using System.Text.Json;

namespace QuizTakipOtomasyonu.Data.Services;

/// <param name="FallbackModel">Asıl model yoğunken son çare olarak denenecek model.</param>
/// <param name="RetryDelay">İlk yeniden denemeden önceki bekleme; her denemede iki katına çıkar. Boşsa 1 saniye.</param>
public record GeminiOptions(string ApiKey, string Model, string FallbackModel = "gemini-3.5-flash-lite", TimeSpan? RetryDelay = null);

/// <summary>Yapay zekâ isteği başarısız olduğunda kullanıcıya gösterilebilecek mesajı taşır.</summary>
public class AiException(string message, Exception? inner = null) : Exception(message, inner);

public class GeminiClient(HttpClient http, GeminiOptions options)
{
    private const int MaxTries = 3;

    /// <summary>Google tarafındaki geçici yoğunluk veya sunucu hatası.</summary>
    private sealed class BusyException() : AiException("Gemini şu anda yoğun. Birkaç dakika sonra tekrar deneyin.");

    public bool IsConfigured => options.ApiKey.Length > 0;

    public async Task<string> GenerateAsync(string prompt, bool json = false, CancellationToken ct = default)
    {
        if (!IsConfigured) throw new AiException("Gemini anahtarı tanımlı değil. .env dosyasına GEMINI_API_KEY yazıp uygulamayı yeniden başlatın.");

        var delay = options.RetryDelay ?? TimeSpan.FromSeconds(1);
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await SendAsync(options.Model, prompt, json, ct);
            }
            catch (BusyException) when (attempt < MaxTries)
            {
                await Task.Delay(delay * (1 + Random.Shared.NextDouble() / 2), ct);
                delay *= 2;
            }
            catch (BusyException busy) when (options.FallbackModel != options.Model)
            {
                try
                {
                    return await SendAsync(options.FallbackModel, prompt, json, ct);
                }
                catch (AiException)
                {
                    throw busy; // Yedek modelin hatası kullanıcıyı yanıltır; asıl neden yoğunluk.
                }
            }
        }
    }

    private async Task<string> SendAsync(string model, string prompt, bool json, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post,
            $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(model)}:generateContent");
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
            if ((int)response.StatusCode is 500 or 503) throw new BusyException();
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
