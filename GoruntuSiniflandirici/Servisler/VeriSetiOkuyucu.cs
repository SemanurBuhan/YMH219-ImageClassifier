using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GoruntuSiniflandirici.Modeller;

namespace GoruntuSiniflandirici.Servisler
{
    public static class VeriSetiOkuyucu
    {
        public const int EnAzKategori = 2;
        public const int EnAzGoruntu = 10;

        private static readonly string[] DesteklenenUzantilar = { ".jpg", ".jpeg", ".png" };

        public static bool DesteklenenGorselMi(string dosyaYolu)
        {
            string uzanti = Path.GetExtension(dosyaYolu).ToLowerInvariant();
            return DesteklenenUzantilar.Contains(uzanti);
        }

        public static VeriSeti Oku(string klasor)
        {
            if (!Directory.Exists(klasor))
            {
                throw new DirectoryNotFoundException("Veri seti klasörü bulunamadı: " + klasor);
            }

            List<KategoriBilgisi> kategoriler = new List<KategoriBilgisi>();
            int atlanan = 0;

            foreach (string altKlasor in Directory.GetDirectories(klasor).OrderBy(k => k, StringComparer.CurrentCulture))
            {
                List<string> dosyalar = new List<string>();
                foreach (string dosya in Directory.GetFiles(altKlasor, "*.*", SearchOption.AllDirectories))
                {
                    if (DesteklenenGorselMi(dosya))
                    {
                        dosyalar.Add(dosya);
                    }
                    else
                    {
                        atlanan++;
                    }
                }

                if (dosyalar.Count > 0)
                {
                    kategoriler.Add(new KategoriBilgisi(Path.GetFileName(altKlasor), altKlasor, dosyalar));
                }
            }

            return new VeriSeti(klasor, kategoriler, atlanan);
        }

        public static List<string> Sorunlar(VeriSeti veriSeti)
        {
            List<string> sorunlar = new List<string>();

            if (veriSeti.KategoriSayisi < EnAzKategori)
            {
                sorunlar.Add("En az " + EnAzKategori + " kategori (alt klasör) gerekli, bulunan: " + veriSeti.KategoriSayisi + ".");
            }

            foreach (KategoriBilgisi kategori in veriSeti.Kategoriler)
            {
                if (kategori.GoruntuSayisi < EnAzGoruntu)
                {
                    sorunlar.Add("\"" + kategori.Ad + "\" kategorisinde " + kategori.GoruntuSayisi + " görüntü var, en az " + EnAzGoruntu + " olmalı.");
                }
            }

            return sorunlar;
        }

        public static List<string> Uyarilar(VeriSeti veriSeti)
        {
            List<string> uyarilar = new List<string>();

            if (veriSeti.AtlananDosyaSayisi > 0)
            {
                uyarilar.Add(veriSeti.AtlananDosyaSayisi + " dosya görüntü olmadığı için atlandı (sadece .jpg, .jpeg ve .png kullanılıyor).");
            }

            if (veriSeti.KategoriSayisi >= EnAzKategori)
            {
                int enAz = veriSeti.Kategoriler.Min(k => k.GoruntuSayisi);
                int enCok = veriSeti.Kategoriler.Max(k => k.GoruntuSayisi);
                if (enAz > 0 && enCok > enAz * 3)
                {
                    uyarilar.Add("Kategoriler dengesiz: en kalabalık kategoride " + enCok + ", en azında " + enAz + " görüntü var. " +
                        "\"Kategori başına en fazla\" ayarıyla dengeleyebilirsiniz.");
                }
            }

            return uyarilar;
        }
    }
}
