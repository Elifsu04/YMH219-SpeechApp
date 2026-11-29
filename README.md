# YMH219-SpeechApp

Nesne Tabanlı Programlama (YMH219) dersi için geliştirilmiş, **metinden sese (Text-to-Speech)** ve **sesten metne (Speech-to-Text)** çift yönlü dönüşüm yapan Windows Forms uygulaması.

**Öğrenci:** Elif su KANSU

**Öğrenci No:** 250541004

## Proje Amacı

Windows Forms olayları ve giriş kontrolleriyle, .NET'in konuşma kütüphanesini (`System.Speech`) kullanarak kullanıcı geri bildirimi veren bir uygulama geliştirmek; kaynak yönetimi ve hata kontrolünü uygulamak.

## Kullanılan Teknolojiler

- C# / .NET 10 (`net10.0-windows`)
- Windows Forms
- `System.Speech` NuGet paketi (`SpeechSynthesizer`, `SpeechRecognitionEngine`, `DictationGrammar`)
- Visual Studio 2026

## Kurulum ve Çalıştırma

1. Depoyu klonlayın: `git clone https://github.com/Elifsu04/YMH219-SpeechApp.git`
2. `YMH219-SpeechApp.csproj` dosyasını Visual Studio ile açın. `System.Speech` paketi ilk derlemede otomatik indirilir (internet gerekir).
3. `F5` ile çalıştırın (veya terminalde `dotnet run`).

Gereksinimler: Windows, .NET 10 SDK, hoparlör/kulaklık ve (konuşma tanıma için) bir mikrofon.

## Kullanım

**Metin → Ses (sol taraf)**
1. Metin kutusuna okutmak istediğiniz yazıyı girin.
2. İsterseniz ses, hız ve ses düzeyini ayarlayın.
3. **Oku (Başlat)** ile okutun; okunan kelime metin kutusunda seçili görünür.
4. **Duraklat / Devam Et**, **Durdur** ve **Temizle** butonlarını kullanın.

**Ses → Metin (sağ taraf)**
1. Tanıma dilini seçin ve **Dinlemeyi Başlat**'a basın; mikrofon seviyesi çubuğu hareket eder.
2. Konuşun; tanınan cümleler hem metin alanına hem de zaman damgalı listeye eklenir.
3. **Durdur** ile dinlemeyi bitirin, **Temizle** ile sonuçları silin, **Kaydet (.txt)** ile dosyaya yazın.

Üstteki renkli durum bandı aktif işlemi gösterir: **BEKLEMEDE**, **SESLENDİRİLİYOR**, **DURAKLATILDI**, **DİNLENİYOR**. Okuma ve dinleme aynı anda çalışmaz (hoparlör sesi mikrofona karışmasın diye).

## Temel Özellikler

- Metin okutma, duraklatma/devam, durdurma ve temizleme
- Mikrofondan konuşmayı metne çevirme
- Mikrofon, ses çıkışı, kurulu ses veya tanıma motoru yoksa anlaşılır hata mesajları (uygulama kapanmaz)
- Aktif işlemi gösteren durum bandı ve pencere başlığı

### İsteğe bağlı geliştirmeler

- Ses seçimi, konuşma hızı ve ses düzeyi ayarı
- Tanınan metni zaman damgası ve güven oranıyla listeleme
- Tanınan metni `.txt` dosyasına kaydetme

## Sınıf Yapısı

| Sınıf | Görev |
|---|---|
| `TextToSpeechService` | `SpeechSynthesizer` sarmalayıcısı: okuma, duraklatma, durdurma, ses listesi |
| `SpeechRecognitionService` | `SpeechRecognitionEngine` sarmalayıcısı: dinleme, anlık tahmin, mikrofon seviyesi, hata bildirimi |
| `RecognitionResult` | Tanıma sonucu (zaman, metin, güven oranı) |
| `SpeechServiceException` | Kullanıcıya gösterilecek anlaşılır konuşma hatası |
| `MainForm` | Arayüz, olaylar ve durum yönetimi |

## Ekran Görüntüleri

![Beklemede](screenshots/beklemede.png)
![Okuma sırasında](screenshots/calisirken2.png)
![Dinleme sırasında](screenshots/calisirken1.png)


## Bilinen Sınırlamalar / Geliştirme Notları

- Konuşma tanıma, Windows'ta kurulu tanıma motorlarına bağlıdır. Masaüstü tanıma motoru her dil için bulunmaz (ör. Türkçe motoru bulunmayabilir); bu durumda listede bulunan dilde (genellikle İngilizce) konuşulmalıdır.
- Metin okuma yalnızca bilgisayarda kurulu ses paketleriyle çalışır; Türkçe ses yoksa Türkçe metin başka bir sesle okunur.
- `System.Speech` yalnızca Windows'ta çalışır.
