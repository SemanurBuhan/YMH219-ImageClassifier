using System;
using System.Collections.Generic;
using System.Linq;

namespace GoruntuSiniflandirici.Modeller
{
    public class TopluTahminOzeti
    {
        public string Klasor { get; }
        public string ModelAciklamasi { get; }
        public IReadOnlyList<TopluTahminSatiri> Satirlar { get; }
        public IReadOnlyList<KategoriOzeti> Kategoriler { get; }
        public int ToplamDosya { get; }
        public TimeSpan Sure { get; }
        public bool IptalEdildi { get; }
        public DateTime Tarih { get; }

        public TopluTahminOzeti(string klasor, string modelAciklamasi, IReadOnlyList<string> modelKategorileri,
            List<TopluTahminSatiri> satirlar, int toplamDosya, TimeSpan sure, bool iptalEdildi)
        {
            Klasor = klasor;
            ModelAciklamasi = modelAciklamasi;
            Satirlar = satirlar;
            ToplamDosya = toplamDosya;
            Sure = sure;
            IptalEdildi = iptalEdildi;
            Tarih = DateTime.Now;
            Kategoriler = KategorileriHesapla(modelKategorileri, satirlar);
        }

        public int Islenen => Satirlar.Count;
        public int Hatali => Satirlar.Count(s => !s.Basarili);
        public int Basarili => Islenen - Hatali;
        public int Etiketli => Satirlar.Count(s => s.Etiketli);
        public int Dogru => Satirlar.Count(s => s.DogruMu == true);
        public int DusukGuvenli => Satirlar.Count(s => s.DusukGuven);
        public double? Dogruluk => Etiketli > 0 ? (double)Dogru / Etiketli : (double?)null;
        public double OrtalamaGuven => Basarili > 0 ? Satirlar.Where(s => s.Basarili).Average(s => (double)s.Guven) : 0;
        public double OrtalamaSureMs => Basarili > 0 ? Satirlar.Where(s => s.Basarili).Average(s => s.SureMs) : 0;

        private static List<KategoriOzeti> KategorileriHesapla(IReadOnlyList<string> modelKategorileri, List<TopluTahminSatiri> satirlar)
        {
            Dictionary<string, KategoriOzeti> sozluk = new Dictionary<string, KategoriOzeti>();
            List<KategoriOzeti> liste = new List<KategoriOzeti>();
            foreach (string kategori in modelKategorileri)
            {
                KategoriOzeti ozet = new KategoriOzeti(kategori);
                sozluk[kategori] = ozet;
                liste.Add(ozet);
            }

            foreach (TopluTahminSatiri satir in satirlar.Where(s => s.Basarili))
            {
                KategoriOzeti tahminOzeti;
                if (sozluk.TryGetValue(satir.Tahmin, out tahminOzeti))
                {
                    tahminOzeti.TahminSayisi++;
                }

                KategoriOzeti gercekOzeti;
                if (satir.GercekKategori != null && sozluk.TryGetValue(satir.GercekKategori, out gercekOzeti))
                {
                    gercekOzeti.GercekSayisi++;
                    if (satir.DogruMu == true)
                    {
                        gercekOzeti.DogruSayisi++;
                    }
                }
            }
            return liste;
        }
    }
}
