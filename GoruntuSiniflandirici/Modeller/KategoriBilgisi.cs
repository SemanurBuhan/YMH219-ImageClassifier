using System.Collections.Generic;

namespace GoruntuSiniflandirici.Modeller
{
    public class KategoriBilgisi
    {
        public string Ad { get; }
        public string Klasor { get; }
        public List<string> Dosyalar { get; }

        public KategoriBilgisi(string ad, string klasor, List<string> dosyalar)
        {
            Ad = ad;
            Klasor = klasor;
            Dosyalar = dosyalar;
        }

        public int GoruntuSayisi => Dosyalar.Count;
    }
}
