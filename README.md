# Çok Dilli Sözlük ve Çeviri

**Ders:** Nesne Tabanlı Programlama (YMH 219)  
**Öğrenci:** Efecan Önal  
**Öğrenci numarası:** 250541093  
**GitHub:** [efecan10](https://github.com/efecan10)

Bu Windows Forms uygulaması, seçilen kaynak dildeki kelime veya kısa metni hedef dile çevirir. Çeviri için MyMemory API kullanılır. API çağrısı ayrı bir servis sınıfında yapılır ve sonuç formda gösterilir.

## Kullanılan teknolojiler

- C# ve .NET 10 Windows Forms
- HTTP isteği için `HttpClient`
- Arayüzü bekletmeden istek göndermek için `async/await`
- JSON yanıtını okumak için `System.Text.Json`
- Anahtar gerektirmeyen MyMemory API

Harici NuGet paketi kullanılmadı. Gerekli sınıflar .NET içinde bulunuyor.

## Kurulum ve çalıştırma

Windows ve .NET 10 SDK gerekir. Visual Studio ile açılacaksa .NET 10 destekleyen sürüm ve **.NET masaüstü geliştirme** iş yükü kurulu olmalıdır.

1. Depoyu indirin veya `git clone https://github.com/efecan10/YMH219-Translator.git` komutunu çalıştırın.
2. `YMH219-Translator.sln` dosyasını açın.
3. `Translator` projesini başlangıç projesi seçin. `Translator.Checks` kontrol projesidir.
4. F5 ile uygulamayı çalıştırın.
5. Dilleri seçin, metni girin ve **Çevir** düğmesine basın.

Terminalden, depo klasöründe:

```powershell
dotnet build YMH219-Translator.sln -c Release
dotnet run --project Translator -c Release
```

## Temel özellikler

- Türkçe, İngilizce, Almanca, Fransızca, İspanyolca, İtalyanca, Rusça ve Arapça dil seçimi
- Kelime ve kısa metin çevirisi
- Çeviri sırasında durum mesajı ve tekrarlanan istekleri önleyen düğme kontrolü
- Dillerin yerini değiştirme, metinleri temizleme ve sonucu kopyalama
- Son 20 çeviriyi oturum boyunca listeleme
- Boş metin, aynı dil, uzun metin, bağlantı, kota, zaman aşımı ve bozuk yanıt kontrolleri

## Ekran görüntüleri

### Başarılı çeviri

Gerçek API yanıtının formda ve geçmiş listesinde gösterilmesi:

![Başarılı çeviri](docs/images/01-ceviri.png)

### Bağlantı hatası

Bu görüntüde kontrol projesi üzerinden aynı form çalıştırıldı. Yalnızca test HTTP istemcisi, bağlantı kabul etmeyen yerel proxy adresine yönlendirildi. Gerçek HTTP bağlantısı başarısız olunca form hata mesajı gösterdi ve düğmeler tekrar etkinleşti. Bilgisayarın internet bağlantısı kapatılmadı, sistem ağ ayarı değiştirilmedi.

![Bağlantı hatası](docs/images/02-baglanti-hatasi.png)

Bu denemeyi tekrarlamak için:

```powershell
dotnet run --project Translator.Checks -c Release -- --offline-window
```

Açılan test penceresinde bir metin yazıp **Çevir** düğmesine basın. Normal uygulama bu proxy ayarını kullanmaz.

## Kod düzeni

| Dosya | Görevi |
| --- | --- |
| `Program.cs` | Uygulamayı ve ana formu başlatır. |
| `AnaForm.cs` | Kontrolleri oluşturur, kullanıcı işlemlerini ve mesajları yönetir. |
| `Models/Dil.cs` | Dil adı ile API dil kodunu birlikte tutar. |
| `Models/ApiYaniti.cs` | JSON yanıtındaki gerekli alanları C# özelliklerine eşler. |
| `Services/CeviriServisi.cs` | Girdiyi doğrular, asenkron HTTP isteği gönderir, JSON yanıtını çözümler. |
| `Translator.Checks/Program.cs` | Servis kontrollerini ve bağlantı hatası denemesini çalıştırır. |

Form kontrolleri kodla oluşturulduğu için ayrı bir Designer dosyası yoktur. Form, API adresini ve JSON ayrıntılarını bilmez; bu işler `CeviriServisi` içindedir.

## Kontroller

İnternet kullanmadan 16 kontrol:

```powershell
dotnet run --project Translator.Checks -c Release
```

Gerçek API isteği dahil 17 kontrol:

```powershell
dotnet run --project Translator.Checks -c Release -- --live
```

Geliştirme bilgisayarında Release derlemesi ve 17 kontrol başarılı oldu. Canlı denemede `Merhaba dünya` metni için `Hello world` yanıtı alındı. Başarılı çeviri ve bağlantı hatası form üzerinde de kontrol edildi. Farklı bir fiziksel bilgisayarda çalışma ayrıca doğrulanmalıdır.

## Bilinen sınırlamalar ve geliştirme notları

- İnternet bağlantısı gerekir. Yerel çeviri motoru yoktur.
- MyMemory tek sorguda en fazla **500 UTF-8 bayt** kabul eder. Türkçe harfler birden fazla bayt tutabileceği için karakter sayısı yerine bayt sayısı kontrol edilir.
- Anahtarsız hizmette günlük kullanım kotası vardır. Kota ve servis erişilebilirliği uygulamanın kontrolünde değildir.
- Çeviri kalitesi servise bağlıdır. Özellikle tek kelimede tekil/çoğul veya bağlam farkı olabilir; bu uygulama açıklamalı bir sözlük veritabanı içermez.
- Geçmiş yalnızca açık oturumda tutulur; uygulama kapanınca silinir. Dosyaya kaydetme ve seslendirme eklenmedi.
- Çevrilecek metin MyMemory servisine gönderilir. Uygulamada API anahtarı veya kullanıcı parolası bulunmaz.
- Ağ isteği 20 saniyede tamamlanmazsa zaman aşımı mesajı gösterilir.

API başvuruları: [Teknik doküman](https://mymemory.translated.net/doc/spec.php), [kullanım sınırları](https://mymemory.translated.net/doc/usagelimits.php).
