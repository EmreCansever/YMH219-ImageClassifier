# YMH219 - ML.NET ile Görüntü Sınıflandırma

**ML.NET** ile eğitilmiş bir modeli kullanarak, seçilen görüntünün hangi kategoriye ait olduğunu tahmin eden
Windows Forms uygulaması. Model, uygulamanın içinden **kodla** eğitilir (ML.NET `ImageClassificationTrainer`,
önceden eğitilmiş **MobileNetV2** üzerine transfer öğrenmesi), `.zip` olarak kaydedilir ve tahmin için tekrar yüklenir.
Örnek veri seti olarak üç kategorili bir geometrik şekil veri seti (**daire / kare / üçgen**) kullanılmıştır.

> Nesne Tabanlı Programlama (YMH 219) dersi ek uygulama ödevi.

## Kullanılan Teknolojiler / NuGet Paketleri

| Teknoloji | Kullanım amacı |
|---|---|
| C# / .NET 10 (`net10.0-windows`, x64) | Uygulama dili ve çalışma zamanı |
| Windows Forms | Arayüz: PictureBox, ListView, ProgressBar, sürükle-bırak |
| **`Microsoft.ML` 4.0.0** | `MLContext`, veri yükleme, pipeline, model kaydet/yükle, `PredictionEngine` |
| **`Microsoft.ML.ImageAnalytics` 4.0.0** | `LoadRawImageBytes` ile görüntü dosyalarının modele verilmesi |
| **`Microsoft.ML.Vision` 4.0.0** | `ImageClassificationTrainer` (transfer öğrenmesi ile görüntü sınıflandırma) |
| **`SciSharp.TensorFlow.Redist` 2.3.1** | ML.NET Vision'ın kullandığı TensorFlow yerel kütüphanesi (CPU) |
| Python + Pillow (yalnızca `araclar/`) | Sentetik veri setini üretmek için (uygulamanın çalışması için gerekmez) |

## Veri Seti ve Eğitim Ortamı

| | |
|---|---|
| Veri seti | Sentetik geometrik şekiller, `araclar/veri_seti_uret.py` ile üretildi (sabit tohum, tekrar üretilebilir) |
| Kategoriler | 3 — `daire`, `kare`, `ucgen` |
| Görüntüler | 128×128 JPG; eğitim: 60 × 3 = **180**, ayrı test: 10 × 3 = **30** |
| Çeşitlilik | Rastgele arka plan/ön plan rengi, gürültü, boyut, konum, dönme açısı; %30 içi boş, %30 hafif bulanık |
| Doğrulama | Eğitim verisinin %20'si eğitim sırasında doğrulama kümesi olarak ayrılır |
| Mimari | MobileNetV2 (transfer öğrenmesi), 40 epoch, batch 10, öğrenme oranı 0.01 |
| Eğitim ortamı | **CPU** (AMD Ryzen 7 7840HS), GPU kullanılmadı — eğitim süresi ≈ **31 saniye** |
| Sonuç | Ayrı test kümesinde **30/30 doğru (%100)** |

Veri seti klasör yapısı (her alt klasör bir kategoridir; kendi veri setinizi de bu düzende kullanabilirsiniz):

```
veri-seti/
├── egitim/   daire/  kare/  ucgen/
└── test/     daire/  kare/  ucgen/
```

## Proje Yapısı

```
YMH219-ImageClassifier/
├── ImageClassifier.sln
├── ImageClassifier/
│   ├── Program.cs
│   ├── AnaForm.cs                     → Arayüz: model, tek görüntü tahmini, toplu tahmin, sürükle-bırak
│   ├── Model/GoruntuModeli.zip        → Eğitilmiş hazır model (uygulama açılışta otomatik yükler)
│   ├── Models/
│   │   ├── GoruntuGirdisi.cs          → Modele giren satır (ImagePath, Label)
│   │   ├── GoruntuCiktisi.cs          → Modelin çıktısı (PredictedLabel, Score[])
│   │   ├── TahminSonucu.cs            → Tahmin edilen sınıf, güven, tüm sınıf olasılıkları (+ SinifSkoru)
│   │   └── EgitimSonucu.cs            → Eğitim özeti (süre, görüntü sayıları, test doğruluğu)
│   └── Services/
│       ├── VeriSeti.cs                → Klasörden etiketli veri okuma ve doğrulama
│       ├── ModelEgitici.cs            → ML.NET pipeline'ı ile eğitim ve modeli kaydetme
│       ├── GoruntuSiniflandirici.cs   → Modeli yükleme, tek/toplu tahmin, dosya doğrulama
│       └── SonucKaydedici.cs          → Toplu sonuçları CSV'ye yazma
├── veri-seti/                         → Eğitim ve test görüntüleri
└── araclar/veri_seti_uret.py          → Veri seti üretici
```

**ML.NET pipeline'ı:**
`MapValueToKey(Label)` → `LoadRawImageBytes(ImagePath)` → `ImageClassification (MobileNetV2)` → `MapKeyToValue(PredictedLabel)`

## Kurulum ve Çalıştırma

1. Gereksinim: Windows 10/11 **64 bit**, **Visual Studio 2026** (".NET masaüstü geliştirme" iş yükü) veya .NET 10 SDK.
2. Depoyu klonlayın:
   ```bash
   git clone https://github.com/EmreCansever/YMH219-ImageClassifier.git
   ```
3. `ImageClassifier.sln` dosyasını açın. NuGet paketleri otomatik geri yüklenir
   (TensorFlow paketi büyük olduğu için ilk geri yükleme birkaç dakika sürebilir). **Ctrl+F5** ile çalıştırın.
4. Depodaki hazır model (`Model/GoruntuModeli.zip`) açılışta otomatik yüklenir; doğrudan tahmine geçebilirsiniz:
   - **Görüntü Seç...** ile bir görüntü seçin (örn. `veri-seti/test/kare/kare_003.jpg`) veya görüntüyü pencereye sürükleyin.
   - **Klasördeki Tümünü Tahmin Et...** ile `veri-seti/test` klasörünü seçerek toplu tahmin yapın.
5. Modeli yeniden eğitmek için **Modeli Eğit**'e basın. Uygulama depodaki `veri-seti/egitim` klasörünü otomatik bulur
   (bulamazsa klasör sorar). İlk eğitimde MobileNetV2 modeli internetten indirilir
   (`%LocalAppData%\YMH219-ImageClassifier\calisma`).

Komut satırından: `dotnet run --project ImageClassifier`

Veri setini yeniden üretmek için (isteğe bağlı): `pip install pillow` ve `python araclar/veri_seti_uret.py`

## Temel Özellikler

- **Model eğitimi (kod ile):** klasör yapısından etiketli veri okunur, %80/%20 eğitim/doğrulama ayrılır,
  epoch bazında doğruluk ve kayıp değerleri günlükte canlı gösterilir; eğitim arka planda (`Task.Run`) çalışır, arayüz donmaz.
- **Eğitim sonrası değerlendirme:** ayrı test kümesinde genel ve sınıf bazında doğruluk.
- **Model yükleme:** açılışta hazır model otomatik yüklenir; başka bir `.zip` model de seçilebilir.
- **Tek görüntü tahmini:** seçilen görüntü PictureBox'ta gösterilir, tahmin edilen etiket ve **güven skoru** büyük yazıyla
  (güvene göre yeşil / turuncu / kırmızı) görüntülenir.
- **Tüm sınıfların olasılıkları** (isteğe bağlı geliştirme) çubuklu bir liste halinde gösterilir.
- **Üç kategori** (isteğe bağlı geliştirme).
- **Toplu tahmin** (isteğe bağlı geliştirme): bir klasördeki (alt klasörler dahil) tüm görüntüler tahmin edilir; alt klasör
  adı gerçek etiket kabul edilip doğru/yanlış renklendirilir ve doğruluk oranı hesaplanır. Satıra tıklayınca görüntü ve skorlar gösterilir.
- **Sonuçları CSV'ye kaydetme** (isteğe bağlı geliştirme): dosya, tahmin, güven, gerçek etiket ve tüm sınıf olasılıkları.
- **Sürükle-bırak:** görüntü bırakılırsa tek tahmin, klasör bırakılırsa toplu tahmin.
- **Hata yönetimi:** model dosyası yoksa / geçersizse, görüntü bulunamazsa / bozuksa / desteklenmeyen türdeyse, veri setinde
  iki kategoriden az veya kategori başına 5'ten az görüntü varsa ya da eğitim sırasında bir hata oluşursa uygulama kapanmaz;
  açıklayıcı mesaj ve durum çubuğu bilgisi gösterilir.

## Ekran Görüntüleri

**Modelin eğitilmesi ve test kümesi sonucu**

![Model eğitimi](docs/screenshots/01-model-egitimi.png)

**Tek görüntü tahmini — tahmin edilen etiket, güven skoru ve tüm sınıfların olasılıkları**

![Tek görüntü tahmini](docs/screenshots/02-tek-goruntu-tahmini.png)

**Test klasörünün toplu tahmini (30/30 doğru)**

![Toplu tahmin](docs/screenshots/03-toplu-tahmin.png)

## Bilinen Sınırlamalar / Geliştirme Notları

- Veri seti sentetik ve görece kolaydır; %100 test doğruluğu bu kolaylıktan kaynaklanır. Gerçek fotoğraflarda
  (farklı ışık, arka plan, birden fazla nesne) doğruluk düşecektir.
- Model yalnızca eğitildiği kategorileri bilir; bir yıldız veya fotoğraf verilirse yine de bu üç sınıftan birini seçer
  (düşük güven skoru bunun ipucudur). "Bilinmiyor" sınıfı veya güven eşiği eklenebilir.
- TensorFlow yerel kütüphanesi nedeniyle uygulama yalnızca **64 bit Windows**'ta çalışır; eğitim yalnızca CPU ile yapılmıştır.
- İlk eğitimde MobileNetV2 modelinin indirilmesi için internet bağlantısı gerekir (tahmin için gerekmez).
- Eğitilmiş model dosyası (~22 MB) depoya dahil edilmiştir ki uygulama eğitim yapmadan da denenebilsin.
- Geliştirme fikirleri: Model Builder ile karşılaştırma, karışıklık matrisi (confusion matrix) gösterimi, kameradan canlı tahmin.

## Öğrenci

- **Ad Soyad:** Emre Cansever
- **Öğrenci No:** 250541060
- **Ders:** Nesne Tabanlı Programlama (YMH 219)
