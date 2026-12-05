namespace GoruntuSiniflandirici.Modeller
{
    public enum EgitimAsamasi
    {
        Hazirlik,
        OzellikCikarma,
        Egitim,
        Degerlendirme
    }

    public class EgitimIlerlemesi
    {
        public EgitimAsamasi Asama { get; }
        public int Yuzde { get; }
        public string Durum { get; }
        public string Kayit { get; }
        public int Epoch { get; }
        public float EgitimDogrulugu { get; }
        public float DogrulamaDogrulugu { get; }
        public bool Belirsiz { get; }

        public EgitimIlerlemesi(EgitimAsamasi asama, int yuzde, string durum, string kayit = null,
            int epoch = 0, float egitimDogrulugu = -1, float dogrulamaDogrulugu = -1, bool belirsiz = false)
        {
            Asama = asama;
            Yuzde = yuzde;
            Durum = durum;
            Kayit = kayit;
            Epoch = epoch;
            EgitimDogrulugu = egitimDogrulugu;
            DogrulamaDogrulugu = dogrulamaDogrulugu;
            Belirsiz = belirsiz;
        }

        public bool EpochTamamlandi => Epoch > 0;
    }
}
