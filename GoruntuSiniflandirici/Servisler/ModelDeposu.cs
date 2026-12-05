using System;
using System.IO;
using GoruntuSiniflandirici.Modeller;

namespace GoruntuSiniflandirici.Servisler
{
    public static class ModelDeposu
    {
        public static readonly string VarsayilanModelYolu = Path.Combine(AyarDeposu.UygulamaKlasoru, "model.zip");

        public static readonly string UygulamaIleGelenModelYolu = Path.Combine(AppContext.BaseDirectory, "Model", "model.zip");

        private const string EtkinModelAnahtari = "ModelYolu";

        public static bool KayitliModelVar => File.Exists(VarsayilanModelYolu);

        public static string BaslangicModeliYolu()
        {
            string secilen = AyarDeposu.Oku(EtkinModelAnahtari);
            if (!string.IsNullOrEmpty(secilen) && File.Exists(secilen))
            {
                return secilen;
            }
            if (File.Exists(VarsayilanModelYolu))
            {
                return VarsayilanModelYolu;
            }
            if (File.Exists(UygulamaIleGelenModelYolu))
            {
                return UygulamaIleGelenModelYolu;
            }
            return null;
        }

        public static void EtkinModeliHatirla(string modelYolu)
        {
            AyarDeposu.Kaydet(EtkinModelAnahtari, modelYolu);
        }

        public static void DisaAktar(string kaynakModelYolu, string hedefModelYolu)
        {
            if (!File.Exists(kaynakModelYolu))
            {
                throw new FileNotFoundException("Dışa aktarılacak model dosyası bulunamadı.", kaynakModelYolu);
            }

            if (string.Equals(Path.GetFullPath(kaynakModelYolu), Path.GetFullPath(hedefModelYolu), StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            File.Copy(kaynakModelYolu, hedefModelYolu, true);

            string kaynakBilgi = ModelBilgisi.BilgiDosyasiYolu(kaynakModelYolu);
            if (File.Exists(kaynakBilgi))
            {
                File.Copy(kaynakBilgi, ModelBilgisi.BilgiDosyasiYolu(hedefModelYolu), true);
            }
        }
    }
}
