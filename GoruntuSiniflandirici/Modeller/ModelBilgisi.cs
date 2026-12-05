using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GoruntuSiniflandirici.Modeller
{
    public class ModelBilgisi
    {
        private static readonly JsonSerializerOptions JsonAyarlari = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        public string Mimari { get; set; }
        public string VeriSeti { get; set; }
        public List<string> Kategoriler { get; set; } = new List<string>();
        public int IstenenEpoch { get; set; }
        public int TamamlananEpoch { get; set; }
        public int EgitimGoruntuSayisi { get; set; }
        public int TestGoruntuSayisi { get; set; }
        public double Dogruluk { get; set; }
        public double MakroDogruluk { get; set; }
        public double LogLoss { get; set; }
        public List<List<int>> KarisiklikMatrisi { get; set; } = new List<List<int>>();
        public double EgitimSuresiSaniye { get; set; }
        public DateTime EgitimTarihi { get; set; }

        [JsonIgnore]
        public string KisaOzet => Mimari + " · " + Kategoriler.Count + " kategori · " + Yuzde(Dogruluk);

        public static string Yuzde(double oran)
        {
            return "%" + (oran * 100).ToString("0.0");
        }

        public static string SureYazisi(double saniye)
        {
            TimeSpan sure = TimeSpan.FromSeconds(saniye);
            if (sure.TotalMinutes >= 1)
            {
                return (int)sure.TotalMinutes + " dk " + sure.Seconds + " sn";
            }
            return Math.Max(1, (int)Math.Round(sure.TotalSeconds)) + " sn";
        }

        public static string BilgiDosyasiYolu(string modelYolu)
        {
            return Path.ChangeExtension(modelYolu, ".json");
        }

        public void Kaydet(string modelYolu)
        {
            File.WriteAllText(BilgiDosyasiYolu(modelYolu), JsonSerializer.Serialize(this, JsonAyarlari));
        }

        public static ModelBilgisi Oku(string modelYolu)
        {
            string yol = BilgiDosyasiYolu(modelYolu);
            if (!File.Exists(yol))
            {
                return null;
            }

            try
            {
                return JsonSerializer.Deserialize<ModelBilgisi>(File.ReadAllText(yol));
            }
            catch (JsonException)
            {
                return null;
            }
        }
    }
}
