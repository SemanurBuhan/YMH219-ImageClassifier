using System;

namespace GoruntuSiniflandirici.Modeller
{
    public class EgitimAyarlari
    {
        public ModelMimarisi Mimari { get; }
        public int Epoch { get; }
        public int TestYuzdesi { get; }
        public int KategoriBasinaEnFazla { get; }

        public EgitimAyarlari(ModelMimarisi mimari, int epoch, int testYuzdesi, int kategoriBasinaEnFazla)
        {
            if (epoch < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(epoch), "Epoch sayısı en az 1 olmalı.");
            }
            if (testYuzdesi < 5 || testYuzdesi > 50)
            {
                throw new ArgumentOutOfRangeException(nameof(testYuzdesi), "Test oranı %5 ile %50 arasında olmalı.");
            }

            Mimari = mimari;
            Epoch = epoch;
            TestYuzdesi = testYuzdesi;
            KategoriBasinaEnFazla = Math.Max(0, kategoriBasinaEnFazla);
        }

        public string MimariAdi => Ad(Mimari);

        public static string Ad(ModelMimarisi mimari)
        {
            switch (mimari)
            {
                case ModelMimarisi.ResNetV2_50:
                    return "ResNet V2 50";
                case ModelMimarisi.ResNetV2_101:
                    return "ResNet V2 101";
                case ModelMimarisi.InceptionV3:
                    return "Inception V3";
                default:
                    return "MobileNet V2";
            }
        }
    }
}
