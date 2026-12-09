using System.Net;
using System.Text;
using System.Text.Json;
using Translator;
using Translator.Services;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        if (args.Contains("--offline-window"))
        {
            // Yalnızca bu test istemcisinin ağı kesilir; sistem ayarları değiştirilmez.
            using var client = new HttpClient(new HttpClientHandler
            {
                Proxy = new WebProxy("http://127.0.0.1:1"), UseProxy = true
            }) { Timeout = TimeSpan.FromSeconds(5) };
            ApplicationConfiguration.Initialize();
            using var form = new AnaForm(new CeviriServisi(client));
            form.Text += " - Bağlantı hatası testi";
            Application.Run(form);
            return 0;
        }
        try { KontrolEtAsync(args.Contains("--live")).GetAwaiter().GetResult(); return 0; }
        catch (Exception hata) { Console.Error.WriteLine(hata); return 1; }
    }

    private static async Task KontrolEtAsync(bool canli)
    {
        int sayi = 0;
        async Task HataBekle<T>(string ad, Func<Task> islem) where T : Exception
        {
            try { await islem(); }
            catch (T) { Console.WriteLine("OK: " + ad); sayi++; return; }
            throw new Exception("Beklenen hata oluşmadı: " + ad);
        }
        void Dogrula(bool kosul, string ad)
        {
            if (!kosul) throw new Exception(ad);
            Console.WriteLine("OK: " + ad); sayi++;
        }
        using var client = new HttpClient(new YanitiBelirle(async (istek, iptal) =>
        {
            await Task.Delay(40, iptal);
            Dogrula(istek.RequestUri!.Query.Contains("%26"), "Özel karakter URL kodlaması");
            return new HttpResponseMessage(HttpStatusCode.OK)
            { Content = new StringContent("{\"responseStatus\":\"200\",\"responseData\":{\"translatedText\":\"Hello &amp; world\"}}") };
        }));
        var servis = new CeviriServisi(client);
        await HataBekle<ArgumentException>("Boş metin", () => servis.CevirAsync(" ", "tr", "en"));
        await HataBekle<ArgumentException>("Aynı dil", () => servis.CevirAsync("Merhaba", "tr", "tr"));
        await HataBekle<ArgumentException>("Eksik dil", () => servis.CevirAsync("Merhaba", "", "en"));
        await HataBekle<ArgumentException>("500 baytı aşan Türkçe metin", () => servis.CevirAsync(new string('ş', 251), "tr", "en"));
        Task<string> bekleyen = servis.CevirAsync("Merhaba & dünya", "tr", "en");
        Dogrula(!bekleyen.IsCompleted, "Asenkron istek beklerken çağıran iş parçacığı serbest");
        Dogrula(await bekleyen == "Hello & world", "JSON ve HTML karakter çözümlemesi");

        async Task YanitiDene<T>(string ad, HttpStatusCode kod, string json) where T : Exception
        {
            using var testClient = new HttpClient(new YanitiBelirle((_, _) => Task.FromResult(
                new HttpResponseMessage(kod) { Content = new StringContent(json) })));
            await HataBekle<T>(ad, () => new CeviriServisi(testClient).CevirAsync("Hello", "en", "tr"));
        }
        await YanitiDene<InvalidOperationException>("HTTP kota hatası", HttpStatusCode.TooManyRequests, "");
        await YanitiDene<InvalidOperationException>("HTTP servis hatası", HttpStatusCode.ServiceUnavailable, "");
        await YanitiDene<InvalidOperationException>("API kota hatası", HttpStatusCode.OK, "{\"responseStatus\":200,\"quotaFinished\":true}");
        await YanitiDene<InvalidOperationException>("API hata kodu", HttpStatusCode.OK, "{\"responseStatus\":403}");
        await YanitiDene<InvalidOperationException>("Boş çeviri", HttpStatusCode.OK, "{\"responseStatus\":200,\"responseData\":{\"translatedText\":\"\"}}");
        await YanitiDene<JsonException>("Bozuk JSON", HttpStatusCode.OK, "<html>error</html>");
        using var offline = new HttpClient(new YanitiBelirle((_, _) => throw new HttpRequestException("offline")));
        await HataBekle<HttpRequestException>("Bağlantı hatası", () => new CeviriServisi(offline).CevirAsync("Hello", "en", "tr"));
        using var yavas = new HttpClient(new YanitiBelirle(async (_, ct) =>
        { await Task.Delay(5000, ct); return new HttpResponseMessage(HttpStatusCode.OK); })) { Timeout = TimeSpan.FromMilliseconds(80) };
        await HataBekle<OperationCanceledException>("Zaman aşımı", () => new CeviriServisi(yavas).CevirAsync("Hello", "en", "tr"));
        using var iptal = new CancellationTokenSource(); iptal.Cancel();
        await HataBekle<OperationCanceledException>("İstek iptali", () => servis.CevirAsync("Hello", "en", "tr", iptal.Token));
        if (canli)
        {
            string sonuc = await new CeviriServisi().CevirAsync("Merhaba dünya", "tr", "en");
            Dogrula(!string.IsNullOrWhiteSpace(sonuc), "Canlı MyMemory yanıtı: " + sonuc);
        }
        Console.WriteLine($"Toplam {sayi} kontrol geçti.");
    }
}

internal sealed class YanitiBelirle(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> yanit) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        => yanit(request, cancellationToken);
}
