using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GoruntuSiniflandirici.Modeller;

namespace GoruntuSiniflandirici.Servisler
{
    public class TopluTahminServisi
    {
        private readonly ModelTahminci tahminci;

        public TopluTahminServisi(ModelTahminci tahminci)
        {
            this.tahminci = tahminci ?? throw new ArgumentNullException(nameof(tahminci));
        }

        public static List<string> GoruntuleriBul(string klasor, bool altKlasorler)
        {
            if (!Directory.Exists(klasor))
            {
                throw new DirectoryNotFoundException("Klasör bulunamadı: " + klasor);
            }

            EnumerationOptions secenekler = new EnumerationOptions
            {
                RecurseSubdirectories = altKlasorler,
                IgnoreInaccessible = true
            };

            List<string> dosyalar = Directory.EnumerateFiles(klasor, "*", secenekler)
                .Where(GoruntuDonusturucu.UzantiDestekleniyorMu)
                .ToList();
            dosyalar.Sort(StringComparer.CurrentCultureIgnoreCase);
            return dosyalar;
        }

        public Task<TopluTahminOzeti> CalistirAsync(string kokKlasor, IReadOnlyList<string> dosyalar,
            IProgress<TopluTahminSatiri> ilerleme, CancellationToken iptal)
        {
            if (!tahminci.Hazir)
            {
                throw new InvalidOperationException("Toplu tahmin için önce bir model yüklenmeli.");
            }

            List<string> kopyalar = new List<string>(dosyalar);
            IReadOnlyList<string> kategoriler = tahminci.Kategoriler;
            string modelAciklamasi = ModelAciklamasi();
            return Task.Run(() => Calistir(kokKlasor, kopyalar, kategoriler, modelAciklamasi, ilerleme, iptal));
        }

        private TopluTahminOzeti Calistir(string kokKlasor, List<string> dosyalar, IReadOnlyList<string> kategoriler,
            string modelAciklamasi, IProgress<TopluTahminSatiri> ilerleme, CancellationToken iptal)
        {
            Stopwatch sayac = Stopwatch.StartNew();
            List<TopluTahminSatiri> satirlar = new List<TopluTahminSatiri>();
            bool iptalEdildi = false;

            for (int i = 0; i < dosyalar.Count; i++)
            {
                if (iptal.IsCancellationRequested)
                {
                    iptalEdildi = true;
                    break;
                }

                string dosya = dosyalar[i];
                string goreceliYol = Path.GetRelativePath(kokKlasor, dosya);
                string gercekKategori = GercekKategoriyiBul(dosya, kategoriler);
                TopluTahminSatiri satir;
                try
                {
                    TahminSonucu sonuc = tahminci.TahminEt(dosya);
                    satir = new TopluTahminSatiri(i + 1, dosyalar.Count, dosya, goreceliYol, gercekKategori,
                        sonuc.Kategori, sonuc.Guven, sonuc.SureMs, null);
                }
                catch (Exception ex) when (tahminci.Hazir)
                {
                    satir = new TopluTahminSatiri(i + 1, dosyalar.Count, dosya, goreceliYol, gercekKategori,
                        null, 0, 0, ex.Message);
                }

                satirlar.Add(satir);
                ilerleme?.Report(satir);
            }

            sayac.Stop();
            return new TopluTahminOzeti(kokKlasor, modelAciklamasi, kategoriler, satirlar, dosyalar.Count, sayac.Elapsed, iptalEdildi);
        }

        private static string GercekKategoriyiBul(string dosya, IReadOnlyList<string> kategoriler)
        {
            string klasorAdi = Path.GetFileName(Path.GetDirectoryName(dosya));
            foreach (string kategori in kategoriler)
            {
                if (string.Equals(kategori, klasorAdi, StringComparison.CurrentCultureIgnoreCase))
                {
                    return kategori;
                }
            }
            return null;
        }

        private string ModelAciklamasi()
        {
            string aciklama = Path.GetFileName(tahminci.ModelYolu);
            ModelBilgisi bilgi = tahminci.Bilgi;
            if (bilgi != null)
            {
                aciklama += " (" + bilgi.Mimari + ", test doğruluğu " + ModelBilgisi.Yuzde(bilgi.Dogruluk) + ")";
            }
            return aciklama;
        }
    }
}
