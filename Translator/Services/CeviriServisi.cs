using System.Net;
using System.Text;
using System.Text.Json;
using Translator.Models;

namespace Translator.Services;

public sealed class CeviriServisi
{
    public const int EnFazlaBayt = 500;
    // Aynı bağlantı havuzunu tekrar kullanmak için her istekte istemci oluşturmuyoruz.
    private static readonly HttpClient OrtakIstemci = new() { Timeout = TimeSpan.FromSeconds(20) };
    private readonly HttpClient istemci;

    public CeviriServisi(HttpClient? istemci = null)
    {
        this.istemci = istemci ?? OrtakIstemci;
    }

    public async Task<string> CevirAsync(string metin, string kaynak, string hedef,
        CancellationToken iptal = default)
    {
        if (string.IsNullOrWhiteSpace(metin))
            throw new ArgumentException("Çevirmek için bir metin yazın.");
        if (string.IsNullOrWhiteSpace(kaynak) || string.IsNullOrWhiteSpace(hedef))
            throw new ArgumentException("Kaynak ve hedef dili seçin.");
        if (kaynak == hedef)
            throw new ArgumentException("Kaynak ve hedef dil farklı olmalıdır.");
        if (Encoding.UTF8.GetByteCount(metin) > EnFazlaBayt)
            throw new ArgumentException("Metin 500 UTF-8 baytını aşıyor. Lütfen metni kısaltın.");

        string adres = "https://api.mymemory.translated.net/get?q=" +
            Uri.EscapeDataString(metin) + "&langpair=" + Uri.EscapeDataString(kaynak + "|" + hedef);

        using HttpResponseMessage cevap = await istemci.GetAsync(adres, iptal);
        if (cevap.StatusCode == HttpStatusCode.TooManyRequests)
            throw new InvalidOperationException("Servisin kullanım sınırına ulaşıldı. Daha sonra tekrar deneyin.");
        if (!cevap.IsSuccessStatusCode)
            throw new InvalidOperationException($"Çeviri servisi yanıt veremedi (HTTP {(int)cevap.StatusCode}). Daha sonra tekrar deneyin.");

        string json = await cevap.Content.ReadAsStringAsync(iptal);
        ApiYaniti? sonuc = JsonSerializer.Deserialize<ApiYaniti>(json);
        if (sonuc is null)
            throw new InvalidOperationException("Servisten boş yanıt geldi. Tekrar deneyin.");
        if (sonuc.KotaDoldu || sonuc.Durum == 429)
            throw new InvalidOperationException("Günlük çeviri kotası doldu. Daha sonra tekrar deneyin.");
        if (sonuc.Durum != 200)
            throw new InvalidOperationException($"Servis çeviriyi tamamlayamadı (kod {sonuc.Durum}). Dil seçimini kontrol edip tekrar deneyin.");
        if (string.IsNullOrWhiteSpace(sonuc.Veri?.Metin))
            throw new InvalidOperationException("Servis bir çeviri döndürmedi. Başka bir metin deneyin.");

        return WebUtility.HtmlDecode(sonuc.Veri.Metin);
    }
}
