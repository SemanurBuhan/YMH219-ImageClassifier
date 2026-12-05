using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GoruntuSiniflandirici.Modeller;
using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Transforms;
using Microsoft.ML.Vision;

namespace GoruntuSiniflandirici.Servisler
{
    public class ModelEgitici
    {
        public const string EtiketSutunu = "Etiket";
        public const string AnahtarSutunu = "EtiketAnahtari";
        public const string GoruntuSutunu = "Goruntu";
        public const string TahminSutunu = "TahminEdilenKategori";
        private const int Tohum = 1;
        private const int GosterilecekHataSayisi = 5;

        private IProgress<EgitimIlerlemesi> ilerleme;
        private CancellationToken iptal;
        private EgitimAyarlari ayarlar;
        private int egitimGoruntuSayisi;
        private int cikarilanOzellik;
        private int tamamlananEpoch;
        private int bekleyenEpoch;
        private float bekleyenEgitimDogrulugu;
        private bool ozellikCikarmaBasladi;
        private bool ozellikCikarmaBitti;

        public ModelBilgisi SonBilgi { get; private set; }

        public static bool OnEgitimliAgIndirilmisMi(ModelMimarisi mimari)
        {
            return File.Exists(Path.Combine(AyarDeposu.UygulamaKlasoru, "MLNET", MetaDosyaAdi(mimari)));
        }

        public Task<ModelBilgisi> EgitAsync(VeriSeti veriSeti, EgitimAyarlari egitimAyarlari,
            IProgress<EgitimIlerlemesi> ilerlemeBildirimi, CancellationToken iptalIsareti)
        {
            if (veriSeti == null)
            {
                throw new ArgumentNullException(nameof(veriSeti));
            }
            if (egitimAyarlari == null)
            {
                throw new ArgumentNullException(nameof(egitimAyarlari));
            }

            ayarlar = egitimAyarlari;
            ilerleme = ilerlemeBildirimi;
            iptal = iptalIsareti;
            return Task.Run(() => Egit(veriSeti));
        }

        private ModelBilgisi Egit(VeriSeti veriSeti)
        {
            Stopwatch sayac = Stopwatch.StartNew();
            tamamlananEpoch = 0;
            bekleyenEpoch = 0;
            cikarilanOzellik = 0;
            ozellikCikarmaBasladi = false;
            ozellikCikarmaBitti = false;

            Bildir(EgitimAsamasi.Hazirlik, 0, "Görüntüler okunuyor...",
                "Eğitim başladı: " + ayarlar.MimariAdi + ", " + ayarlar.Epoch + " epoch, test %" + ayarlar.TestYuzdesi);

            List<GoruntuGirdisi> egitimListesi = new List<GoruntuGirdisi>();
            List<GoruntuGirdisi> testListesi = new List<GoruntuGirdisi>();
            GoruntuleriOkuVeBol(veriSeti, egitimListesi, testListesi);
            egitimGoruntuSayisi = egitimListesi.Count;

            string calismaKlasoru = CalismaKlasoruHazirla();
            MLContext baglam = new MLContext(Tohum);
            baglam.TempFilePath = AyarDeposu.UygulamaKlasoru;

            IDataView egitimVerisi = baglam.Data.LoadFromEnumerable(egitimListesi);
            IDataView testVerisi = baglam.Data.LoadFromEnumerable(testListesi);

            ImageClassificationTrainer.Options secenekler = new ImageClassificationTrainer.Options
            {
                FeatureColumnName = GoruntuSutunu,
                LabelColumnName = AnahtarSutunu,
                Arch = MlNetMimarisi(ayarlar.Mimari),
                Epoch = ayarlar.Epoch,
                BatchSize = 10,
                LearningRate = 0.01f,
                WorkspacePath = calismaKlasoru,
                MetricsCallback = OlcumGeldi
            };

            IEstimator<ITransformer> hat = baglam.Transforms.Conversion
                .MapValueToKey(AnahtarSutunu, EtiketSutunu, keyOrdinality: ValueToKeyMappingEstimator.KeyOrdinality.ByValue)
                .Append(baglam.MulticlassClassification.Trainers.ImageClassification(secenekler))
                .Append(baglam.Transforms.Conversion.MapKeyToValue(TahminSutunu, "PredictedLabel"));

            bool agIndirilecek = !OnEgitimliAgIndirilmisMi(ayarlar.Mimari);
            if (agIndirilecek)
            {
                Bildir(EgitimAsamasi.Hazirlik, 10, "Önceden eğitilmiş " + ayarlar.MimariAdi + " ağı indiriliyor...",
                    ayarlar.MimariAdi + " ağı indiriliyor (yalnız ilk eğitimde)", true);
            }

            ITransformer model = null;
            ModelBilgisi bilgi;
            try
            {
                try
                {
                    model = hat.Fit(egitimVerisi);
                }
                catch (Exception ex) when (iptal.IsCancellationRequested)
                {
                    throw new OperationCanceledException("Eğitim iptal edildi.", ex, iptal);
                }
                catch (Exception ex) when (agIndirilecek && !OnEgitimliAgIndirilmisMi(ayarlar.Mimari))
                {
                    throw new InvalidOperationException("Önceden eğitilmiş " + ayarlar.MimariAdi +
                        " ağı indirilemedi. İnternet bağlantınızı kontrol edip tekrar deneyin.\n\nAyrıntı: " + ex.Message, ex);
                }

                if (bekleyenEpoch > 0)
                {
                    EpochBildir(bekleyenEpoch, bekleyenEgitimDogrulugu, -1);
                }
                if (tamamlananEpoch > 0 && tamamlananEpoch < ayarlar.Epoch)
                {
                    Bildir(EgitimAsamasi.Egitim, 92, "Eğitim erken durduruldu.",
                        "Erken durdurma: " + tamamlananEpoch + ". epoch'tan sonra gelişme yok");
                }

                Bildir(EgitimAsamasi.Degerlendirme, 93, "Model test görüntüleriyle değerlendiriliyor...",
                    testListesi.Count + " test görüntüsü değerlendiriliyor", true);

                try
                {
                    bilgi = Degerlendir(baglam, model, testVerisi);
                }
                catch (Exception ex) when (iptal.IsCancellationRequested)
                {
                    throw new OperationCanceledException("Eğitim iptal edildi.", ex, iptal);
                }

                bilgi.Mimari = ayarlar.MimariAdi;
                bilgi.VeriSeti = Path.GetFileName(veriSeti.Klasor.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
                bilgi.IstenenEpoch = ayarlar.Epoch;
                bilgi.TamamlananEpoch = tamamlananEpoch;
                bilgi.EgitimGoruntuSayisi = egitimListesi.Count;
                bilgi.TestGoruntuSayisi = testListesi.Count;
                bilgi.EgitimTarihi = DateTime.Now;

                Bildir(EgitimAsamasi.Degerlendirme, 97, "Model kaydediliyor...",
                    "Test: doğruluk " + ModelBilgisi.Yuzde(bilgi.Dogruluk) + ", makro " +
                    ModelBilgisi.Yuzde(bilgi.MakroDogruluk) + ", log-loss " + bilgi.LogLoss.ToString("0.000"), true);

                bilgi.EgitimSuresiSaniye = Math.Round(sayac.Elapsed.TotalSeconds, 1);
                ModeliKaydet(baglam, model, egitimVerisi.Schema, bilgi, ModelDeposu.VarsayilanModelYolu);
            }
            finally
            {
                (model as IDisposable)?.Dispose();
                KlasoruSil(calismaKlasoru);
            }

            SonBilgi = bilgi;
            Bildir(EgitimAsamasi.Degerlendirme, 100, "Eğitim tamamlandı (" + ModelBilgisi.SureYazisi(sayac.Elapsed.TotalSeconds) + ").",
                "Model kaydedildi, toplam süre " + ModelBilgisi.SureYazisi(sayac.Elapsed.TotalSeconds));
            return bilgi;
        }

        private static string CalismaKlasoruHazirla()
        {
            string anaKlasor = Path.Combine(AyarDeposu.UygulamaKlasoru, "Calisma");
            if (Directory.Exists(anaKlasor))
            {
                foreach (string eski in Directory.GetDirectories(anaKlasor))
                {
                    KlasoruSil(eski);
                }
            }

            string klasor = Path.Combine(anaKlasor, DateTime.Now.ToString("yyyyMMdd_HHmmss"));
            Directory.CreateDirectory(klasor);
            return klasor;
        }

        private static void KlasoruSil(string klasor)
        {
            try
            {
                if (Directory.Exists(klasor))
                {
                    Directory.Delete(klasor, true);
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        private void GoruntuleriOkuVeBol(VeriSeti veriSeti, List<GoruntuGirdisi> egitimListesi, List<GoruntuGirdisi> testListesi)
        {
            Random karistirici = new Random(Tohum);
            List<KeyValuePair<string, List<string>>> secilenler = new List<KeyValuePair<string, List<string>>>();
            foreach (KategoriBilgisi kategori in veriSeti.Kategoriler)
            {
                List<string> dosyalar = kategori.Dosyalar.OrderBy(d => karistirici.Next()).ToList();
                if (ayarlar.KategoriBasinaEnFazla > 0 && dosyalar.Count > ayarlar.KategoriBasinaEnFazla)
                {
                    dosyalar = dosyalar.Take(ayarlar.KategoriBasinaEnFazla).ToList();
                }
                secilenler.Add(new KeyValuePair<string, List<string>>(kategori.Ad, dosyalar));
            }

            int toplam = secilenler.Sum(s => s.Value.Count);
            int okunan = 0;
            int atlanan = 0;
            int sonYuzde = -1;

            foreach (KeyValuePair<string, List<string>> secilen in secilenler)
            {
                List<GoruntuGirdisi> gecerliler = new List<GoruntuGirdisi>();
                foreach (string dosya in secilen.Value)
                {
                    iptal.ThrowIfCancellationRequested();
                    try
                    {
                        gecerliler.Add(new GoruntuGirdisi { Etiket = secilen.Key, Goruntu = GoruntuDonusturucu.JpegOlarakOku(dosya) });
                    }
                    catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException)
                    {
                        atlanan++;
                        if (atlanan <= GosterilecekHataSayisi)
                        {
                            Bildir(EgitimAsamasi.Hazirlik, Math.Max(0, sonYuzde), null, "Atlandı: " + ex.Message);
                        }
                    }

                    okunan++;
                    int yuzde = okunan * 10 / toplam;
                    if (yuzde != sonYuzde || okunan % 25 == 0)
                    {
                        sonYuzde = yuzde;
                        Bildir(EgitimAsamasi.Hazirlik, yuzde, "Görüntüler okunuyor (" + okunan + "/" + toplam + ")...");
                    }
                }

                if (gecerliler.Count < 3)
                {
                    throw new InvalidOperationException("\"" + secilen.Key + "\" kategorisinde okunabilen yeterli görüntü yok (en az 3 gerekli).");
                }

                int testSayisi = (int)Math.Round(gecerliler.Count * ayarlar.TestYuzdesi / 100.0);
                testSayisi = Math.Max(1, Math.Min(testSayisi, gecerliler.Count - 2));
                testListesi.AddRange(gecerliler.Take(testSayisi));
                egitimListesi.AddRange(gecerliler.Skip(testSayisi));
            }

            KarisikSirala(egitimListesi, karistirici);

            if (atlanan > GosterilecekHataSayisi)
            {
                Bildir(EgitimAsamasi.Hazirlik, 10, null, "... toplam " + atlanan + " dosya okunamadığı için atlandı");
            }
            Bildir(EgitimAsamasi.Hazirlik, 10, "Görüntüler okundu.",
                (egitimListesi.Count + testListesi.Count) + " görüntü okundu: " + egitimListesi.Count + " eğitim, " + testListesi.Count + " test");
        }

        private static void KarisikSirala(List<GoruntuGirdisi> liste, Random karistirici)
        {
            for (int i = liste.Count - 1; i > 0; i--)
            {
                int j = karistirici.Next(i + 1);
                GoruntuGirdisi gecici = liste[i];
                liste[i] = liste[j];
                liste[j] = gecici;
            }
        }

        private void OlcumGeldi(ImageClassificationTrainer.ImageClassificationMetrics olcum)
        {
            if (iptal.IsCancellationRequested)
            {
                throw new OperationCanceledException(iptal);
            }

            if (olcum.Bottleneck != null)
            {
                if (olcum.Bottleneck.DatasetUsed == ImageClassificationTrainer.ImageClassificationMetrics.Dataset.Train)
                {
                    cikarilanOzellik++;
                    OzellikCikarmaBildir(cikarilanOzellik);
                }
            }
            else if (olcum.Train != null)
            {
                int epoch = olcum.Train.Epoch + 1;
                if (olcum.Train.DatasetUsed == ImageClassificationTrainer.ImageClassificationMetrics.Dataset.Train)
                {
                    if (bekleyenEpoch > 0 && bekleyenEpoch != epoch)
                    {
                        EpochBildir(bekleyenEpoch, bekleyenEgitimDogrulugu, -1);
                    }
                    bekleyenEpoch = epoch;
                    bekleyenEgitimDogrulugu = olcum.Train.Accuracy;
                }
                else
                {
                    float egitimDogrulugu = bekleyenEpoch == epoch ? bekleyenEgitimDogrulugu : -1;
                    bekleyenEpoch = 0;
                    EpochBildir(epoch, egitimDogrulugu, olcum.Train.Accuracy);
                }
            }
        }

        private void OzellikCikarmaBildir(int sira)
        {
            if (!ozellikCikarmaBasladi)
            {
                ozellikCikarmaBasladi = true;
                Bildir(EgitimAsamasi.OzellikCikarma, 10, null, "Görüntü özellikleri " + ayarlar.MimariAdi + " ile çıkarılıyor");
            }

            int toplam = Math.Max(egitimGoruntuSayisi, sira);
            if (sira % 5 == 0 || sira == toplam)
            {
                Bildir(EgitimAsamasi.OzellikCikarma, 10 + 50 * sira / toplam,
                    "Görüntü özellikleri çıkarılıyor (" + sira + "/" + toplam + ")...");
            }

            if (sira >= egitimGoruntuSayisi && !ozellikCikarmaBitti)
            {
                ozellikCikarmaBitti = true;
                Bildir(EgitimAsamasi.Egitim, 60, "Sınıflandırma katmanı eğitiliyor...", "Özellik çıkarma tamamlandı, epoch'lar başlıyor");
            }
        }

        private void EpochBildir(int epoch, float egitimDogrulugu, float dogrulamaDogrulugu)
        {
            tamamlananEpoch = epoch;
            string kayit = "Epoch " + epoch.ToString().PadLeft(3) + ": eğitim " + OranYazisi(egitimDogrulugu);
            if (dogrulamaDogrulugu >= 0)
            {
                kayit += ", doğrulama " + OranYazisi(dogrulamaDogrulugu);
            }

            int yuzde = 60 + 32 * Math.Min(epoch, ayarlar.Epoch) / ayarlar.Epoch;
            Bildir(new EgitimIlerlemesi(EgitimAsamasi.Egitim, yuzde,
                "Sınıflandırma katmanı eğitiliyor (epoch " + epoch + "/" + ayarlar.Epoch + ")...",
                kayit, epoch, egitimDogrulugu, dogrulamaDogrulugu));
        }

        private ModelBilgisi Degerlendir(MLContext baglam, ITransformer model, IDataView testVerisi)
        {
            IDataView tahminler = model.Transform(testVerisi);
            MulticlassClassificationMetrics olcumler = baglam.MulticlassClassification.Evaluate(
                tahminler, AnahtarSutunu, "Score", "PredictedLabel");

            VBuffer<ReadOnlyMemory<char>> anahtarlar = default;
            tahminler.Schema[AnahtarSutunu].GetKeyValues(ref anahtarlar);

            ModelBilgisi bilgi = new ModelBilgisi
            {
                Kategoriler = anahtarlar.DenseValues().Select(a => a.ToString()).ToList(),
                Dogruluk = olcumler.MicroAccuracy,
                MakroDogruluk = olcumler.MacroAccuracy,
                LogLoss = olcumler.LogLoss
            };

            foreach (IReadOnlyList<double> satir in olcumler.ConfusionMatrix.Counts)
            {
                bilgi.KarisiklikMatrisi.Add(satir.Select(d => (int)Math.Round(d)).ToList());
            }
            return bilgi;
        }

        private static void ModeliKaydet(MLContext baglam, ITransformer model, DataViewSchema sema, ModelBilgisi bilgi, string modelYolu)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(modelYolu));
            string geciciYol = modelYolu + ".tmp";
            baglam.Model.Save(model, sema, geciciYol);
            File.Move(geciciYol, modelYolu, true);
            bilgi.Kaydet(modelYolu);
        }

        private void Bildir(EgitimAsamasi asama, int yuzde, string durum, string kayit = null, bool belirsiz = false)
        {
            Bildir(new EgitimIlerlemesi(asama, yuzde, durum, kayit, belirsiz: belirsiz));
        }

        private void Bildir(EgitimIlerlemesi bildirim)
        {
            ilerleme?.Report(bildirim);
        }

        private static string OranYazisi(float oran)
        {
            return oran < 0 ? "-" : ModelBilgisi.Yuzde(oran);
        }

        private static string MetaDosyaAdi(ModelMimarisi mimari)
        {
            switch (mimari)
            {
                case ModelMimarisi.ResNetV2_50:
                    return "resnet_v2_50_299.meta";
                case ModelMimarisi.ResNetV2_101:
                    return "resnet_v2_101_299.meta";
                case ModelMimarisi.InceptionV3:
                    return "inception_v3.meta";
                default:
                    return "mobilenet_v2.meta";
            }
        }

        private static ImageClassificationTrainer.Architecture MlNetMimarisi(ModelMimarisi mimari)
        {
            switch (mimari)
            {
                case ModelMimarisi.ResNetV2_50:
                    return ImageClassificationTrainer.Architecture.ResnetV250;
                case ModelMimarisi.ResNetV2_101:
                    return ImageClassificationTrainer.Architecture.ResnetV2101;
                case ModelMimarisi.InceptionV3:
                    return ImageClassificationTrainer.Architecture.InceptionV3;
                default:
                    return ImageClassificationTrainer.Architecture.MobilenetV2;
            }
        }
    }
}
