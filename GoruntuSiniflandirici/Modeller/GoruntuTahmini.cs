using Microsoft.ML.Data;

namespace GoruntuSiniflandirici.Modeller
{
    public class GoruntuTahmini
    {
        [ColumnName("TahminEdilenKategori")]
        public string TahminEdilenKategori { get; set; }

        [ColumnName("Score")]
        public float[] Skorlar { get; set; }
    }
}
