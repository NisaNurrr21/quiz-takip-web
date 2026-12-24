# Quiz Takip Otomasyonu

Quiz oluşturma, süreli çözme ve sonuç takibi için tarayıcıda çalışan bir uygulama. macOS, Windows ve Linux'ta çalışır, ayrı bir veritabanı sunucusu gerektirmez.

## Özellikler

- Hesap oluşturma, giriş, "Beni Hatırla" ve şifre sıfırlama
- Quiz oluşturma, düzenleme, silme, arama ve filtreleme
- Soruları elle veya Gemini ile ekleme
- Süreli quiz çözme; sayfa kapanırsa kaldığı yerden devam eder
- Sonuç ayrıntısı, metin belgesi olarak indirme ve panoya kopyalama
- Gösterge paneli, konu başarıları ve haftalık grafik
- Gemini ile sonuç analizi ve çalışma planı (isteğe bağlı)
- Dosyadan veya kamerayla profil resmi

## Kurulum

1. [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)'yı kurun.
2. Repoyu klonlayıp klasörüne girin.
3. Uygulamayı başlatın:

   ```bash
   dotnet run --project QuizTakipOtomasyonu.Web
   ```

4. Tarayıcı açılmazsa <http://localhost:5080> adresine gidin ve "Kayıt Olun" ile hesap oluşturun. İlk açılışta örnek bir quiz hazır gelir.

Durdurmak için terminalde `Ctrl+C` tuşlarına basın.

### Gemini (isteğe bağlı)

`.env.example` dosyasını repo klasöründe `.env` adıyla kopyalayın, [Google AI Studio](https://aistudio.google.com/apikey) üzerinden aldığınız anahtarı `GEMINI_API_KEY` satırına yazın ve uygulamayı yeniden başlatın.

## Veriler

Kayıtlar `QuizTakipOtomasyonu.Web/quiz.db` dosyasında tutulur. Yedeklemek için uygulamayı durdurup bu dosyayı kopyalayın. Dosyayı silerseniz uygulama boş başlar.

## Testler

```bash
dotnet test QuizTakipOtomasyonu.Tests
```

## Sınırlar

Uygulama kendi bilgisayarınızda kullanmak içindir. Şifre sıfırlama yalnızca kullanıcı adı ve e-posta eşleşmesine bakar ve tüm kullanıcılar quizleri düzenleyebilir. İnternete açmadan önce e-posta doğrulaması, yetkilendirme ve HTTPS ekleyin.

## Kaynak

Bu proje, [Erdem Eren](https://github.com/ErdemEren44)'in [QuizTakipOtomasyonu](https://github.com/ErdemEren44/QuizTakipOtomasyonu) Windows uygulamasından uyarlanmıştır. Orijinal kodun hakları sahibine aittir.
