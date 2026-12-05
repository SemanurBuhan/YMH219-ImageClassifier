namespace GoruntuSiniflandirici.Modeller
{
    public class KategoriOlasiligi
    {
        public string Kategori { get; }
        public float Olasilik { get; }

        public KategoriOlasiligi(string kategori, float olasilik)
        {
            Kategori = kategori;
            Olasilik = olasilik;
        }
    }
}
