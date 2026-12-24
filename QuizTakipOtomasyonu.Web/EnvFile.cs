namespace QuizTakipOtomasyonu.Web;

public static class EnvFile
{
    /// <summary>.env dosyasını proje klasöründe veya bir üst klasörde arar. Tanımlı ortam değişkenlerini değiştirmez.</summary>
    public static void Load(string contentRoot)
    {
        var path = new[] { contentRoot, Path.Combine(contentRoot, "..") }.Select(d => Path.Combine(d, ".env")).FirstOrDefault(File.Exists);
        if (path == null) return;

        foreach (var line in File.ReadLines(path).Select(l => l.Trim()))
        {
            var separator = line.IndexOf('=');
            if (line.StartsWith('#') || separator <= 0) continue;
            var name = line[..separator].Trim();
            if (Environment.GetEnvironmentVariable(name) == null)
                Environment.SetEnvironmentVariable(name, line[(separator + 1)..].Trim().Trim('"'));
        }
    }
}
