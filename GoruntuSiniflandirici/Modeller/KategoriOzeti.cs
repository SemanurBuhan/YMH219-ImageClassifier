namespace GoruntuSiniflandirici.Modeller
{
    public class KategoriOzeti
    {
        public string Kategori { get; }
        public int TahminSayisi { get; set; }
        public int GercekSayisi { get; set; }
        public int DogruSayisi { get; set; }

        public KategoriOzeti(string kategori)
        {
            Kategori = kategori;
        }

        public double? Basari => GercekSayisi > 0 ? (double)DogruSayisi / GercekSayisi : (double?)null;
    }
}
