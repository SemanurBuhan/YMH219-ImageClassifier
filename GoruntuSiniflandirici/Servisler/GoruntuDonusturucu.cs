using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

namespace GoruntuSiniflandirici.Servisler
{
    public static class GoruntuDonusturucu
    {
        private static readonly string[] DesteklenenUzantilar = { ".jpg", ".jpeg", ".png", ".bmp", ".gif" };

        public static bool UzantiDestekleniyorMu(string dosyaYolu)
        {
            string uzanti = Path.GetExtension(dosyaYolu);
            foreach (string desteklenen in DesteklenenUzantilar)
            {
                if (string.Equals(uzanti, desteklenen, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        public static Image EkranIcinYukle(string dosyaYolu)
        {
            byte[] veri = File.ReadAllBytes(dosyaYolu);
            using (MemoryStream akis = new MemoryStream(veri))
            using (Image resim = Image.FromStream(akis))
            {
                return new Bitmap(resim);
            }
        }

        public static byte[] JpegOlarakOku(string dosyaYolu)
        {
            if (!File.Exists(dosyaYolu))
            {
                throw new FileNotFoundException("Görüntü dosyası bulunamadı.", dosyaYolu);
            }

            byte[] veri = File.ReadAllBytes(dosyaYolu);
            if (veri.Length == 0)
            {
                throw new InvalidDataException("Dosya boş: " + Path.GetFileName(dosyaYolu));
            }

            if (JpegMi(veri))
            {
                if (!JpegTamMi(veri))
                {
                    throw new InvalidDataException("JPEG dosyası yarım ya da bozuk: " + Path.GetFileName(dosyaYolu));
                }
                return veri;
            }

            return JpegeCevir(veri, dosyaYolu);
        }

        public static bool JpegMi(byte[] veri)
        {
            return veri.Length > 3 && veri[0] == 0xFF && veri[1] == 0xD8 && veri[2] == 0xFF;
        }

        public static bool JpegTamMi(byte[] veri)
        {
            int baslangic = Math.Max(2, veri.Length - 2048);
            for (int i = veri.Length - 2; i >= baslangic; i--)
            {
                if (veri[i] == 0xFF && veri[i + 1] == 0xD9)
                {
                    return true;
                }
            }
            return false;
        }

        private static byte[] JpegeCevir(byte[] veri, string dosyaYolu)
        {
            try
            {
                using (MemoryStream girdi = new MemoryStream(veri))
                using (Image resim = Image.FromStream(girdi, false, true))
                using (Bitmap tuval = new Bitmap(resim.Width, resim.Height, PixelFormat.Format24bppRgb))
                {
                    using (Graphics g = Graphics.FromImage(tuval))
                    {
                        g.Clear(Color.White);
                        g.DrawImage(resim, 0, 0, resim.Width, resim.Height);
                    }

                    using (MemoryStream cikti = new MemoryStream())
                    {
                        tuval.Save(cikti, ImageFormat.Jpeg);
                        return cikti.ToArray();
                    }
                }
            }
            catch (ArgumentException)
            {
                throw new InvalidDataException("Dosya bir görüntü değil ya da bozuk: " + Path.GetFileName(dosyaYolu));
            }
            catch (OutOfMemoryException)
            {
                throw new InvalidDataException("Görüntü açılamadı (desteklenmeyen biçim): " + Path.GetFileName(dosyaYolu));
            }
        }
    }
}
