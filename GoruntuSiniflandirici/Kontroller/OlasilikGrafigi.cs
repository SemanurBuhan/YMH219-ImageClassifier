using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using GoruntuSiniflandirici.Arayuz;
using GoruntuSiniflandirici.Modeller;

namespace GoruntuSiniflandirici.Kontroller
{
    public class OlasilikGrafigi : Control
    {
        private static readonly Color IkincilCubuk = Color.FromArgb(153, 189, 228);
        private static readonly Color Ray = Color.FromArgb(236, 236, 236);

        private readonly Timer animasyon = new Timer();
        private IReadOnlyList<KategoriOlasiligi> olasiliklar = new List<KategoriOlasiligi>();
        private float ilerleme = 1f;

        public OlasilikGrafigi()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Tema.Kart;
            animasyon.Interval = 15;
            animasyon.Tick += Animasyon_Tick;
        }

        public void Goster(IReadOnlyList<KategoriOlasiligi> yeniOlasiliklar)
        {
            olasiliklar = yeniOlasiliklar ?? new List<KategoriOlasiligi>();
            ilerleme = 0f;
            animasyon.Start();
            Invalidate();
        }

        public void Temizle()
        {
            animasyon.Stop();
            olasiliklar = new List<KategoriOlasiligi>();
            ilerleme = 1f;
            Invalidate();
        }

        private void Animasyon_Tick(object sender, EventArgs e)
        {
            ilerleme = Math.Min(1f, ilerleme + 0.07f);
            if (ilerleme >= 1f)
            {
                animasyon.Stop();
            }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);

            if (olasiliklar.Count == 0)
            {
                TextRenderer.DrawText(g, "Tahmin yapıldığında her kategorinin olasılığı burada görünecek.",
                    Font, ClientRectangle, Tema.MetinSoluk,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
                return;
            }

            g.SmoothingMode = SmoothingMode.AntiAlias;
            int satirYuksekligi = Math.Min(Tema.Olcekle(this, 40), Height / olasiliklar.Count);
            int adGenisligi = Tema.Olcekle(this, 112);
            int yuzdeGenisligi = Tema.Olcekle(this, 58);
            int cubukYuksekligi = Tema.Olcekle(this, 10);
            int cubukX = adGenisligi + Tema.Olcekle(this, 8);
            int cubukGenisligi = Math.Max(1, Width - cubukX - yuzdeGenisligi - Tema.Olcekle(this, 8));
            float kolaylik = 1f - (float)Math.Pow(1f - ilerleme, 3);

            using (Font kalin = new Font(Font, FontStyle.Bold))
            {
                for (int i = 0; i < olasiliklar.Count; i++)
                {
                    KategoriOlasiligi satir = olasiliklar[i];
                    bool ilk = i == 0;
                    int y = i * satirYuksekligi;
                    Font yazi = ilk ? kalin : Font;
                    Color yaziRengi = ilk ? Tema.MetinBirincil : Tema.MetinIkincil;

                    Rectangle adAlani = new Rectangle(0, y, adGenisligi, satirYuksekligi);
                    TextRenderer.DrawText(g, satir.Kategori, yazi, adAlani, yaziRengi,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

                    float cubukY = y + (satirYuksekligi - cubukYuksekligi) / 2f;
                    RectangleF ray = new RectangleF(cubukX, cubukY, cubukGenisligi, cubukYuksekligi);
                    using (GraphicsPath yol = Tema.YuvarlakDikdortgen(ray, cubukYuksekligi / 2f))
                    using (SolidBrush firca = new SolidBrush(Ray))
                    {
                        g.FillPath(firca, yol);
                    }

                    float doluluk = cubukGenisligi * Math.Max(0f, Math.Min(1f, satir.Olasilik)) * kolaylik;
                    if (doluluk >= 1f)
                    {
                        RectangleF dolu = new RectangleF(cubukX, cubukY, Math.Max(cubukYuksekligi, doluluk), cubukYuksekligi);
                        using (GraphicsPath yol = Tema.YuvarlakDikdortgen(dolu, cubukYuksekligi / 2f))
                        using (SolidBrush firca = new SolidBrush(ilk ? Tema.Vurgu : IkincilCubuk))
                        {
                            g.FillPath(firca, yol);
                        }
                    }

                    Rectangle yuzdeAlani = new Rectangle(Width - yuzdeGenisligi, y, yuzdeGenisligi, satirYuksekligi);
                    TextRenderer.DrawText(g, ModelBilgisi.Yuzde(satir.Olasilik), yazi, yuzdeAlani, yaziRengi,
                        TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                animasyon.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
