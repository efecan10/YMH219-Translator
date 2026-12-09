# Kodu anlatırken bilinmesi gerekenler

Bu not, uygulamanın işleyişini tekrar etmek içindir.

## Çevir düğmesine basılınca ne oluyor?

1. `AnaForm` seçilen iki `Dil` nesnesini alır.
2. Düğmeler geçici olarak kapatılır ve “Çevriliyor” mesajı yazılır.
3. Form, `CeviriServisi.CevirAsync` metodunu `await` ile çağırır.
4. Servis metni, dil seçimini ve UTF-8 bayt sınırını kontrol eder.
5. Metin ve dil kodları URL için kodlanır. `HttpClient.GetAsync` ile MyMemory'ye GET isteği gönderilir.
6. HTTP durumu kontrol edilir. JSON, `ApiYaniti` nesnesine dönüştürülür.
7. Servis çeviri metnini döndürür. Form bunu sonuç alanına ve geçmişe ekler.
8. Hata olursa uygun `catch` bloğu kullanıcıya mesaj verir. `finally` bloğu düğmeleri yeniden açar.

## Sorulabilecek kısa sorular

**Neden ayrı servis sınıfı var?**
API çağrısı ve JSON çözümleme formdan ayrılır. Form ekranla ilgilenir. Servis, form açılmadan da test edilebilir. Bu, sorumlulukların ayrılması ve kapsülleme örneğidir.

**async/await ne sağlıyor?**
Ağ cevabı beklenirken UI iş parçacığı bloke olmaz. `await` sonrasında sonuç hazır olunca akış devam eder. `.Result` veya `.Wait()` ile form üzerinde beklemek donmaya neden olabilir. Asenkron işlem her zaman yeni bir iş parçacığı açmak anlamına gelmez.

**Neden aynı HttpClient kullanılıyor?**
Her tıklamada yeni bağlantılar açmak yerine bağlantı havuzu tekrar kullanılır. Kontrol projesi ise kendi istemcisini kurucuya vererek farklı durumları dener.

**JSON nasıl okunuyor?**
`JsonSerializer.Deserialize<ApiYaniti>` kullanılır. `JsonPropertyName` nitelikleri API'deki İngilizce alan adlarını C# özellikleriyle eşler. API'nin durum kodu sayı veya metin gelirse okunabilmesi için `JsonNumberHandling` kullanılır.

**Neden 500 karakter değil, 500 bayt?**
API sınırı bayt cinsindendir. Örneğin `ş` UTF-8'de iki bayttır. `Encoding.UTF8.GetByteCount` gerçek boyutu verir.

**Uri.EscapeDataString neden var?**
Metindeki boşluk, `&`, `?` ve Türkçe karakterlerin URL sorgusunu bozmamasını sağlar.

**HTTP 200 dönmesi her zaman başarı mı?**
Hayır. JSON içindeki `responseStatus` ve kota bilgisi ayrıca kontrol edilir.

**finally neden önemli?**
İşlem başarıyla bitse de hata verse de form yeniden kullanılabilir hale gelir.

**Form kapanırken ne oluyor?**
`CancellationTokenSource` ile devam eden istek iptal edilir. Kapanan formun kontrollerine sonuç yazılmaması için kontroller yapılır.

## Kısa gösterim sırası

1. Türkçe > İngilizce seçip `Merhaba dünya` yaz ve çevir.
2. Boş metinle çeviri dene; uyarıyı göster.
3. İki dili aynı seç; uyarıyı göster.
4. Dilleri değiştir düğmesini ve geçmiş listesini göster.
5. README'deki komutla bağlantı hatası penceresini aç ve hatadan sonra düğmelerin kullanılabildiğini göster.
6. `CeviriServisi.cs` içinden istek, JSON çözümleme ve hata kontrollerini açıkla.
