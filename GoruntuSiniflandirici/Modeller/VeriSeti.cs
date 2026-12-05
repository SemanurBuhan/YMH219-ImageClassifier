using System;
using System.Collections.Generic;
using System.Linq;

namespace GoruntuSiniflandirici.Modeller
{
    public class VeriSeti
    {
        public string Klasor { get; }
        public List<KategoriBilgisi> Kategoriler { get; }
        public int AtlananDosyaSayisi { get; }

        public VeriSeti(string klasor, List<KategoriBilgisi> kategoriler, int atlananDosyaSayisi)
        {
            Klasor = klasor;
            Kategoriler = kategoriler;
            AtlananDosyaSayisi = atlananDosyaSayisi;
        }

        public int KategoriSayisi => Kategoriler.Count;

        public int ToplamGoruntu => Kategoriler.Sum(k => k.GoruntuSayisi);

        public int KullanilacakGoruntu(int kategoriBasinaEnFazla)
        {
            if (kategoriBasinaEnFazla <= 0)
            {
                return ToplamGoruntu;
            }
            return Kategoriler.Sum(k => Math.Min(k.GoruntuSayisi, kategoriBasinaEnFazla));
        }
    }
}
