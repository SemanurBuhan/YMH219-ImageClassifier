namespace GoruntuSiniflandirici.Modeller
{
    public class TopluTahminSatiri
    {
        public int Sira { get; }
        public int Toplam { get; }
        public string DosyaYolu { get; }
        public string GoreceliYol { get; }
        public string GercekKategori { get; }
        public string Tahmin { get; }
        public float Guven { get; }
        public double SureMs { get; }
        public string Hata { get; }

        public TopluTahminSatiri(int sira, int toplam, string dosyaYolu, string goreceliYol, string gercekKategori,
            string tahmin, float guven, double sureMs, string hata)
        {
            Sira = sira;
            Toplam = toplam;
            DosyaYolu = dosyaYolu;
            GoreceliYol = goreceliYol;
            GercekKategori = gercekKategori;
            Tahmin = tahmin;
            Guven = guven;
            SureMs = sureMs;
            Hata = hata;
        }

        public bool Basarili => Hata == null;
        public bool Etiketli => Basarili && GercekKategori != null;
        public bool DusukGuven => Basarili && Guven < TahminSonucu.DusukGuvenEsigi;

        public bool? DogruMu
        {
            get
            {
                if (!Etiketli)
                {
                    return null;
                }
                return Tahmin == GercekKategori;
            }
        }

        public string SonucMetni
        {
            get
            {
                if (!Basarili)
                {
                    return "Okunamadı";
                }
                if (DogruMu == null)
                {
                    return "-";
                }
                return DogruMu.Value ? "✓ Doğru" : "✗ Yanlış";
            }
        }
    }
}
