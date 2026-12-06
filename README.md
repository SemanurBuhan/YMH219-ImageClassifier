# Görüntü Sınıflandırıcı 🌼

Nesne Tabanlı Programlama dersi için yaptığım, **ML.NET** ile çiçek fotoğraflarını sınıflandıran bir Windows Forms uygulaması. Model uygulamanın içinden **kodla** eğitiliyor (transfer learning). Eğitilen model ile tek bir görüntünün ya da bir klasördeki bütün görüntülerin hangi çiçek olduğu tahmin ediliyor.

- **5 kategori:** Ayçiçeği, Gül, Karahindiba, Lale, Papatya
- **Test doğruluğu:** %89,4 (eğitimde hiç görmediği 735 fotoğraf üzerinde)

## Ekran Görüntüleri

**Tahmin:** Seçilen fotoğraf solda görünüyor. Sağda tahmin edilen çiçek, güven skoru ve 5 kategorinin olasılıkları var.

<img src="screenshots/01-tahmin.png" width="700">

**Toplu tahmin:** Bir klasördeki bütün fotoğraflar sınıflandırıldı. Klasör adları kategori adıyla aynı olduğu için her tahminin doğru mu yanlış mı olduğu da gösteriliyor.

<img src="screenshots/02-toplu-tahmin.png" width="700">

**Model eğitimi (ilk deneme):** Önce her kategoriden 150 fotoğrafla hızlıca eğittim. Eğitim sırasında her epoch'un başarısı grafikte çiziliyor, yanda saatli kayıt akıyor. Doğrulama başarısı artmayınca eğitim 24. epoch'ta kendiliğinden durdu. Test doğruluğu %84,0 çıktı.

<img src="screenshots/03-model-egitimi.png" width="700">

**Son model:** Sonra 3.670 fotoğrafın hepsiyle eğittim ve test doğruluğu **%89,4**'e çıktı. Repodaki model bu. Uygulama açılınca son eğitimin sonuçları ve karışıklık matrisi yine görünüyor.

<img src="screenshots/04-son-model.png" width="700">

## Kullanılan Teknolojiler

- C# ve .NET 10
- Windows Forms
- Visual Studio 2026
- NuGet paketleri:
  - **Microsoft.ML** (5.0.0): Microsoft'un makine öğrenmesi kütüphanesi
  - **Microsoft.ML.Vision** (5.0.0): görüntü sınıflandırma modelini eğitmek için (`ImageClassificationTrainer`)
  - **SciSharp.TensorFlow.Redist** (2.16.0): ML.NET'in görüntü işlerken arka planda kullandığı TensorFlow kütüphanesi
- **Önceden eğitilmiş ağ:** MobileNet V2 (ilk eğitimde ML.NET internetten kendisi indiriyor)

## Veri Seti ve Eğitim Ortamı

- **Veri seti:** TensorFlow ekibinin hazırladığı **Flowers** veri seti (`flower_photos`). 3.670 fotoğraf ve 5 kategori var.
  - Klasör adlarını Türkçe yaptım: sunflowers → Ayçiçeği, roses → Gül, dandelion → Karahindiba, tulips → Lale, daisy → Papatya.
  - Fotoğraflar Flickr'dan alınmış ve **CC BY 2.0** lisanslı. Her fotoğrafın sahibi veri setindeki `LICENSE.txt` dosyasında yazıyor.
  - Veri seti büyük olduğu için repoya koymadım. İndirme adresi: https://storage.googleapis.com/download.tensorflow.org/example_images/flower_photos.tgz
- **Eğitim yöntemi:** Kodla, ML.NET'in `ImageClassificationTrainer` sınıfıyla **transfer learning**. MobileNet V2'nin daha önce bir milyondan fazla fotoğraftan (ImageNet) öğrendiği özellikler kullanılıyor, sadece son sınıflandırma katmanı bizim çiçeklerle eğitiliyor. Bu yüzden az veriyle ve ekran kartı olmadan da iyi sonuç veriyor.
- **Ayarlar:**
  - 50 epoch istendi. Doğrulama başarısı artmayınca **erken durdurma** ile 21. epoch'ta durdu.
  - Her kategorinin %20'si test için ayrıldı: 2.935 eğitim, 735 test fotoğrafı.
  - Batch boyutu 10, öğrenme oranı 0,01.
- **Ortam:** Kendi dizüstü bilgisayarım, sadece **işlemci (CPU)**, ekran kartı (GPU) kullanılmadı. Eğitim yaklaşık **1 dakika** sürdü.
- **Sonuç:** doğruluk **%89,4**, makro doğruluk %89,1, log-loss 0,357.

## Nasıl Çalıştırılır?

1. Projeyi klonlayın:
   ```
   git clone https://github.com/SemanurBuhan/YMH219-ImageClassifier.git
   ```
2. `GoruntuSiniflandirici.sln` dosyasını Visual Studio ile açıp **F5** ile çalıştırın. NuGet paketleri ilk derlemede otomatik iner. TensorFlow paketi büyük olduğu için bu birkaç dakika sürebilir.
3. **Eğitilmiş model repoda var** (`Model/model.zip`). Derleme sırasında programın yanına kopyalanıyor ve uygulama açılınca kendiliğinden yükleniyor. Yani hiç eğitim yapmadan **Tahmin** ve **Toplu Tahmin** sayfaları kullanılabilir.
4. Modeli yeniden eğitmek isterseniz:
   - Yukarıdaki adresten veri setini indirip bir klasöre çıkarın. Klasör adlarını Türkçeye çevirmek zorunlu değil, kategori adları klasör adlarından alınıyor.
   - **Model Eğitimi** sayfasında **Veri Seti Klasörü Seç** ile `flower_photos` klasörünü seçip **Modeli Eğit**'e basın.
   - İlk eğitimde önceden eğitilmiş ağ indirildiği için internet bağlantısı gerekiyor.

## Özellikler

**Tahmin**
- **Görüntü Seç** butonuyla ya da fotoğrafı **sürükleyip bırakarak** görüntü seçme (JPG, PNG, BMP, GIF). JPEG olmayan dosyalar otomatik olarak JPEG'e çevriliyor.
- Seçilen fotoğraf PictureBox'ta, adı ve boyutuyla birlikte gösteriliyor.
- Tahmin edilen kategori büyük yazıyla, altında **güven skoru** ve renkli bir çubukla gösteriliyor.
- **Bütün kategorilerin olasılıkları** büyükten küçüğe çubuk grafikte gösteriliyor.
- Güven %60'ın altındaysa sonuç turuncu oluyor ve "model emin değil" uyarısı çıkıyor.
- Tahmin süresi gösteriliyor.
- **Model Yükle** ile başka bir model (.zip) seçilebiliyor. Uygulama açılınca son kullanılan model kendiliğinden yükleniyor.

**Toplu Tahmin**
- Bir klasör seçilip içindeki bütün fotoğraflar sınıflandırılıyor. Alt klasörleri tarama seçeneği var.
- İlerleme çubuğu var, işlem istenince **iptal** edilebiliyor.
- Sonuçlar tabloda: dosya, tahmin, güven, gerçek kategori (klasör adından) ve sonuç (✓ Doğru / ✗ Yanlış).
- Satıra tıklanınca fotoğrafın önizlemesi görünüyor. Çift tıklanınca fotoğraf Tahmin sayfasında açılıyor.
- Özette ortalama güven, düşük güvenli tahmin sayısı, doğruluk ve süre var.
- Sonuçlar **CSV** (Excel'de açılıyor) ve **TXT rapor** olarak kaydedilebiliyor. Raporda kategori bazında başarı tablosu, yanlış tahminler ve okunamayan dosyalar listeleniyor.

**Model Eğitimi**
- Veri seti klasörü seçiliyor. Her alt klasör bir kategori sayılıyor. Kategoriler ve görüntü sayıları tabloda gösteriliyor, görüntü sayısı az olan kategori kırmızı oluyor.
- Ayarlar: model mimarisi (MobileNet V2, ResNet V2 50, ResNet V2 101, Inception V3), epoch sayısı, test oranı, kategori başına en fazla görüntü.
- Eğitim sırasında ilerleme çubuğu, her epoch'un eğitim ve doğrulama başarısını çizen **canlı grafik** ve saatli bir kayıt listesi var. Eğitim iptal edilebiliyor.
- Eğitim bitince **doğruluk, makro doğruluk ve log-loss** kartları ile **karışıklık matrisi** gösteriliyor. Matriste doğrular yeşil, hatalar kırmızı, her kategorinin başarı yüzdesi de yanında yazıyor.
- Model otomatik kaydediliyor. Uygulama tekrar açıldığında son eğitimin sonuçları yine görünüyor.
- **Modeli Dışa Aktar** ile model (`model.zip`) ve bilgileri (`model.json`) istenen yere kaydediliyor.

**Arayüz**
- Windows 11'e uygun tasarım: sol tarafta simgeli menü, yuvarlak köşeli kartlar, renkli butonlar, açma/kapama anahtarı ve ince ilerleme çubukları.
- Pencerenin köşeleri ve başlık çubuğu Windows 11'deki gibi.
- Sol altta modelin durumu (hazır / yüklenmedi), en altta yapılan işin durumu yazıyor.

**Hata kontrolleri**
- Bulunamayan, bozuk ya da yarım inmiş görüntü dosyası seçilirse uyarı veriliyor. Toplu tahminde bu dosyalar "Okunamadı" olarak işaretlenip işlem devam ediyor.
- Geçersiz bir model dosyası seçilirse (ML.NET modeli değilse ya da bu uygulamanın modeli değilse) uyarı veriliyor ve önceki model korunuyor.
- Model yüklenmeden tahmin yapılmak istenirse ne yapılacağı yazıyor.
- Veri setinde 2'den az kategori ya da 10'dan az görüntüsü olan kategori varsa eğitim başlatılamıyor. Kategoriler arasında büyük fark varsa uyarı veriliyor.
- Önceden eğitilmiş ağ indirilemezse internet bağlantısını kontrol etmesi söyleniyor.
- Eğitim sürerken pencere kapatılmak istenirse onay soruluyor.

## Kodun Yapısı

- **Modeller/**
  - `GoruntuGirdisi`: modele giren veri (etiket ve görüntünün baytları)
  - `GoruntuTahmini`: modelin çıktısı (tahmin ve skorlar)
  - `TahminSonucu`, `KategoriOlasiligi`: bir tahminin sonucu ve her kategorinin olasılığı
  - `EgitimAyarlari`, `EgitimIlerlemesi`, `ModelMimarisi`: eğitim ayarları, ilerleme bilgisi ve mimari seçenekleri (enum)
  - `ModelBilgisi`: modelin test sonuçları, `model.json` olarak kaydediliyor
  - `VeriSeti`, `KategoriBilgisi`: veri seti klasörünün bilgileri
  - `TopluTahminSatiri`, `TopluTahminOzeti`, `KategoriOzeti`: toplu tahmin sonuçları
- **Servisler/**
  - `ModelEgitici`: ML.NET ile modeli eğitiyor, test ediyor ve kaydediyor. İlerlemeyi `IProgress` ile forma bildiriyor.
  - `ModelTahminci`: kaydedilmiş modeli yükleyip `PredictionEngine` ile tahmin yapıyor.
  - `TopluTahminServisi`: klasördeki görüntüleri bulup sırayla tahmin ediyor.
  - `SonucDisaAktarici`: toplu tahmin sonuçlarını CSV ve TXT olarak kaydediyor.
  - `VeriSetiOkuyucu`: veri seti klasörünü okuyup kontrol ediyor.
  - `GoruntuDonusturucu`: görüntüyü okuyup kontrol ediyor, gerekirse JPEG'e çeviriyor.
  - `ModelDeposu`, `AyarDeposu`: modelin nerede durduğunu ve son seçilen klasörleri hatırlıyor.
- **Kontroller/:** Kendi çizdiğim kontroller: `KartPanel`, `ModernButon`, `NavButon`, `ModernIlerlemeCubugu`, `AnahtarDugmesi`, `MetrikKarti`, `OlasilikGrafigi`, `EgitimGrafigi`, `IcerikPaneli`.
- **Arayuz/:** `Tema` (renkler ve yazı tipleri), `PencereStili` (Windows 11 başlık çubuğu ve köşeler).
- **AnaForm:** Sayfalar ve butonların yaptığı işler.

Derste gördüğümüz sınıflar, kapsülleme, kalıtım (kontrolleri `Control`, `Panel` ve `Button` sınıflarından türettim), enum, `IDisposable`, async/await, `CancellationToken` ile iptal ve hata yakalama (try-catch) konularını bu projede kullandım.

## Bilinen Sınırlamalar

- Model sadece bu 5 çiçeği tanıyor. Başka bir şeyin fotoğrafı verilse de bu 5'inden birini söylüyor. Güven düşükse uyarı veriyor ama her zaman yakalayamıyor.
- Gül ile lale, sarı papatya ile ayçiçeği bazen karışıyor. Bu karışıklık matrisinde de görülüyor.
- Toplu tahmindeki doğruluk klasör adlarına göre hesaplanıyor. Eğitimde kullanılan fotoğraflarla denenirse sonuç olduğundan yüksek çıkar. Tüm `flower_photos` klasörüyle %96,7 çıktı ama asıl başarı, test fotoğraflarındaki %89,4.
- Eğitim sadece işlemciyle yapılıyor. ResNet ve Inception daha yavaş eğitiliyor ve model dosyaları çok büyüyor. Bu yüzden repoya MobileNet V2 modelini koydum (yaklaşık 22 MB).
- İlk tahmin ağ hazırlanırken biraz uzun sürüyor (yarım saniye kadar), sonrakiler 10-30 milisaniye.
- Telefon fotoğraflarındaki döndürme bilgisi (EXIF) dikkate alınmıyor.
- Sadece Windows'ta ve 64 bit sistemde çalışıyor.

**Geliştirme fikirleri:** kameradan anlık tahmin, daha fazla çiçek türü, fotoğrafları çevirip kırparak veriyi çoğaltma (data augmentation), ekran kartıyla eğitim.

## Hazırlayan

- **Ad Soyad:** Semanur Buhan
- **Öğrenci No:** 250541007
- **Ders:** YMH219 Nesne Tabanlı Programlama
