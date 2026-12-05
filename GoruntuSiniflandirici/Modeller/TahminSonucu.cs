using System.Collections.Generic;

namespace GoruntuSiniflandirici.Modeller
{
    public class TahminSonucu
    {
        public const float DusukGuvenEsigi = 0.6f;

        public IReadOnlyList<KategoriOlasiligi> Olasiliklar { get; }
        public double SureMs { get; }

        public TahminSonucu(IReadOnlyList<KategoriOlasiligi> olasiliklar, double sureMs)
        {
            Olasiliklar = olasiliklar;
            SureMs = sureMs;
        }

        public string Kategori => Olasiliklar[0].Kategori;
        public float Guven => Olasiliklar[0].Olasilik;
        public bool DusukGuven => Guven < DusukGuvenEsigi;
    }
}
