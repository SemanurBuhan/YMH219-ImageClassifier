using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using GoruntuSiniflandirici.Modeller;

namespace GoruntuSiniflandirici.Servisler
{
    public static class SonucDisaAktarici
    {
        private const char Ayirici = ';';
        private const int EnFazlaListelenecek = 50;

        public static void CsvKaydet(string dosyaYolu, TopluTahminOzeti ozet)
        {
            StringBuilder csv = new StringBuilder();
            csv.AppendLine(Satir("Sıra", "Dosya", "Tahmin", "Güven (%)", "Gerçek kategori", "Sonuç", "Süre (ms)", "Hata"));
            foreach (TopluTahminSatiri satir in ozet.Satirlar)
            {
                csv.AppendLine(Satir(
                    satir.Sira.ToString(),
                    satir.GoreceliYol,
                    satir.Tahmin ?? "",
                    satir.Basarili ? (satir.Guven * 100).ToString("0.00") : "",
                    satir.GercekKategori ?? "",
                    satir.Basarili ? (satir.DogruMu == null ? "" : satir.DogruMu.Value ? "Doğru" : "Yanlış") : "Okunamadı",
                    satir.Basarili ? satir.SureMs.ToString("0") : "",
                    satir.Hata ?? ""));
            }
            File.WriteAllText(dosyaYolu, csv.ToString(), new UTF8Encoding(true));
        }

        public static void RaporKaydet(string dosyaYolu, TopluTahminOzeti ozet)
        {
            File.WriteAllText(dosyaYolu, RaporOlustur(ozet), new UTF8Encoding(true));
        }

        public static string RaporOlustur(TopluTahminOzeti ozet)
        {
            StringBuilder r = new StringBuilder();
            r.AppendLine("GÖRÜNTÜ SINIFLANDIRICI - TOPLU TAHMİN RAPORU");
            r.AppendLine(new string('=', 60));
            r.AppendLine("Tarih          : " + ozet.Tarih.ToString("dd.MM.yyyy HH:mm"));
            r.AppendLine("Klasör         : " + ozet.Klasor);
            r.AppendLine("Model          : " + ozet.ModelAciklamasi);
            r.AppendLine("İşlenen        : " + ozet.Islenen + " / " + ozet.ToplamDosya + (ozet.IptalEdildi ? " (iptal edildi)" : ""));
            r.AppendLine("Okunamayan     : " + ozet.Hatali);
            r.AppendLine("Süre           : " + ModelBilgisi.SureYazisi(ozet.Sure.TotalSeconds) + " (görüntü başına " + ozet.OrtalamaSureMs.ToString("0") + " ms)");
            r.AppendLine("Ortalama güven : " + ModelBilgisi.Yuzde(ozet.OrtalamaGuven));
            r.AppendLine("Düşük güvenli  : " + ozet.DusukGuvenli + " (güven %" + (int)Math.Round(TahminSonucu.DusukGuvenEsigi * 100) + " altında)");
            r.AppendLine(ozet.Dogruluk.HasValue
                ? "Doğruluk       : " + ModelBilgisi.Yuzde(ozet.Dogruluk.Value) + " (" + ozet.Dogru + " / " + ozet.Etiketli + ", klasör adlarına göre)"
                : "Doğruluk       : hesaplanamadı (klasör adları kategori adlarıyla eşleşmiyor)");
            r.AppendLine();

            r.AppendLine("KATEGORİ BAZINDA");
            r.AppendLine(new string('-', 60));
            r.AppendLine(string.Format("{0,-16}{1,10}{2,10}{3,10}{4,12}", "Kategori", "Tahmin", "Gerçek", "Doğru", "Başarı"));
            foreach (KategoriOzeti kategori in ozet.Kategoriler)
            {
                r.AppendLine(string.Format("{0,-16}{1,10}{2,10}{3,10}{4,12}", kategori.Kategori, kategori.TahminSayisi,
                    kategori.GercekSayisi, kategori.DogruSayisi, kategori.Basari.HasValue ? ModelBilgisi.Yuzde(kategori.Basari.Value) : "-"));
            }
            r.AppendLine();

            Listele(r, "YANLIŞ TAHMİNLER", ozet.Satirlar.Where(s => s.DogruMu == false).ToList(),
                s => s.GoreceliYol + "  ->  " + s.Tahmin + " (" + ModelBilgisi.Yuzde(s.Guven) + ")");
            Listele(r, "DÜŞÜK GÜVENLİ TAHMİNLER", ozet.Satirlar.Where(s => s.DusukGuven).ToList(),
                s => s.GoreceliYol + "  ->  " + s.Tahmin + " (" + ModelBilgisi.Yuzde(s.Guven) + ")");
            Listele(r, "OKUNAMAYAN DOSYALAR", ozet.Satirlar.Where(s => !s.Basarili).ToList(),
                s => s.GoreceliYol + "  ->  " + s.Hata);
            return r.ToString();
        }

        private static void Listele(StringBuilder r, string baslik, List<TopluTahminSatiri> satirlar, Func<TopluTahminSatiri, string> yazi)
        {
            r.AppendLine(baslik + " (" + satirlar.Count + ")");
            r.AppendLine(new string('-', 60));
            if (satirlar.Count == 0)
            {
                r.AppendLine("  Yok");
            }
            foreach (TopluTahminSatiri satir in satirlar.Take(EnFazlaListelenecek))
            {
                r.AppendLine("  " + yazi(satir));
            }
            if (satirlar.Count > EnFazlaListelenecek)
            {
                r.AppendLine("  ... ve " + (satirlar.Count - EnFazlaListelenecek) + " tane daha (hepsi CSV dosyasında)");
            }
            r.AppendLine();
        }

        private static string Satir(params string[] degerler)
        {
            return string.Join(Ayirici.ToString(), degerler.Select(Kacis));
        }

        private static string Kacis(string deger)
        {
            if (deger.IndexOfAny(new[] { Ayirici, '"', '\n', '\r' }) >= 0)
            {
                return "\"" + deger.Replace("\"", "\"\"") + "\"";
            }
            return deger;
        }
    }
}
