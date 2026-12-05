using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using GoruntuSiniflandirici.Modeller;
using Microsoft.ML;
using Microsoft.ML.Data;

namespace GoruntuSiniflandirici.Servisler
{
    public class ModelTahminci : IDisposable
    {
        private readonly object kilit = new object();
        private ITransformer model;
        private PredictionEngine<GoruntuGirdisi, GoruntuTahmini> motor;
        private string[] kategoriler = new string[0];

        public string ModelYolu { get; private set; }
        public ModelBilgisi Bilgi { get; private set; }
        public IReadOnlyList<string> Kategoriler => kategoriler;

        public bool Hazir
        {
            get
            {
                lock (kilit)
                {
                    return motor != null;
                }
            }
        }

        public void Yukle(string modelYolu)
        {
            if (string.IsNullOrWhiteSpace(modelYolu) || !File.Exists(modelYolu))
            {
                throw new FileNotFoundException("Model dosyası bulunamadı.", modelYolu);
            }

            MLContext baglam = new MLContext();
            ITransformer yeniModel;
            DataViewSchema girdiSemasi;
            try
            {
                yeniModel = baglam.Model.Load(modelYolu, out girdiSemasi);
            }
            catch (Exception ex) when (!(ex is IOException || ex is UnauthorizedAccessException))
            {
                throw new InvalidDataException("Seçilen dosya geçerli bir ML.NET modeli değil: " + Path.GetFileName(modelYolu), ex);
            }

            PredictionEngine<GoruntuGirdisi, GoruntuTahmini> yeniMotor;
            string[] adlar;
            try
            {
                if (girdiSemasi.GetColumnOrNull(ModelEgitici.GoruntuSutunu) == null)
                {
                    throw new InvalidOperationException("Modelde görüntü sütunu yok.");
                }
                yeniMotor = baglam.Model.CreatePredictionEngine<GoruntuGirdisi, GoruntuTahmini>(yeniModel);
                adlar = KategorileriOku(yeniMotor);
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException)
            {
                (yeniModel as IDisposable)?.Dispose();
                throw new InvalidDataException("Bu model, bu uygulamayla eğitilmiş bir görüntü sınıflandırma modeli değil.", ex);
            }

            lock (kilit)
            {
                Birak();
                model = yeniModel;
                motor = yeniMotor;
                kategoriler = adlar;
                ModelYolu = modelYolu;
                Bilgi = ModelBilgisi.Oku(modelYolu);
            }
        }

        public TahminSonucu TahminEt(string dosyaYolu)
        {
            return TahminEt(GoruntuDonusturucu.JpegOlarakOku(dosyaYolu));
        }

        public TahminSonucu TahminEt(byte[] jpegVerisi)
        {
            Stopwatch sayac = Stopwatch.StartNew();
            GoruntuTahmini tahmin;
            string[] adlar;
            lock (kilit)
            {
                if (motor == null)
                {
                    throw new InvalidOperationException("Tahmin için önce bir model yüklenmeli.");
                }
                tahmin = motor.Predict(new GoruntuGirdisi { Etiket = string.Empty, Goruntu = jpegVerisi });
                adlar = kategoriler;
            }
            sayac.Stop();

            List<KategoriOlasiligi> olasiliklar = new List<KategoriOlasiligi>();
            for (int i = 0; i < tahmin.Skorlar.Length; i++)
            {
                string ad = i < adlar.Length ? adlar[i] : "Kategori " + (i + 1);
                olasiliklar.Add(new KategoriOlasiligi(ad, tahmin.Skorlar[i]));
            }
            olasiliklar.Sort((a, b) => b.Olasilik.CompareTo(a.Olasilik));

            if (olasiliklar.Count == 0)
            {
                throw new InvalidOperationException("Model hiçbir kategori için skor üretmedi.");
            }
            return new TahminSonucu(olasiliklar, sayac.Elapsed.TotalMilliseconds);
        }

        private static string[] KategorileriOku(PredictionEngine<GoruntuGirdisi, GoruntuTahmini> tahminMotoru)
        {
            VBuffer<ReadOnlyMemory<char>> adlar = default;
            tahminMotoru.OutputSchema["Score"].GetSlotNames(ref adlar);
            return adlar.DenseValues().Select(a => a.ToString()).ToArray();
        }

        private void Birak()
        {
            motor?.Dispose();
            (model as IDisposable)?.Dispose();
            motor = null;
            model = null;
        }

        public void Dispose()
        {
            lock (kilit)
            {
                Birak();
            }
        }
    }
}
