using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using GoruntuSiniflandirici.Arayuz;

namespace GoruntuSiniflandirici.Kontroller
{
    public class EgitimGrafigi : Control
    {
        private readonly List<float> egitimDogrulugu = new List<float>();
        private readonly List<float> dogrulamaDogrulugu = new List<float>();
        private readonly Font kucukYazi = new Font("Segoe UI", 7.5f);
        private int toplamEpoch = 10;

        public EgitimGrafigi()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Tema.Icerik;
        }

        public int NoktaSayisi => egitimDogrulugu.Count;

        public void Temizle(int epochSayisi)
        {
            egitimDogrulugu.Clear();
            dogrulamaDogrulugu.Clear();
            toplamEpoch = Math.Max(2, epochSayisi);
            Invalidate();
        }

        public void NoktaEkle(float egitim, float dogrulama)
        {
            egitimDogrulugu.Add(egitim);
            dogrulamaDogrulugu.Add(dogrulama);
            toplamEpoch = Math.Max(toplamEpoch, egitimDogrulugu.Count);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int sol = Tema.Olcekle(this, 34);
            int ust = Tema.Olcekle(this, 24);
            int alt = Tema.Olcekle(this, 18);
            int sag = Tema.Olcekle(this, 10);
            Rectangle alan = new Rectangle(sol, ust, Math.Max(1, Width - sol - sag), Math.Max(1, Height - ust - alt));

            AciklamaCiz(g, Tema.Olcekle(this, 8), Tema.Olcekle(this, 6));

            using (Pen izgara = new Pen(Color.FromArgb(225, 225, 225)))
            {
                izgara.DashStyle = DashStyle.Dash;
                for (int i = 0; i <= 2; i++)
                {
                    int y = alan.Bottom - alan.Height * i / 2;
                    g.DrawLine(izgara, alan.Left, y, alan.Right, y);
                    Rectangle etiketAlani = new Rectangle(0, y - Tema.Olcekle(this, 8), sol - Tema.Olcekle(this, 4), Tema.Olcekle(this, 16));
                    TextRenderer.DrawText(g, "%" + (i * 50), kucukYazi, etiketAlani, Tema.MetinSoluk,
                        TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
                }
            }

            Rectangle altYazi = new Rectangle(alan.Left, alan.Bottom + 2, alan.Width, alt - 2);
            TextRenderer.DrawText(g, "1", kucukYazi, altYazi, Tema.MetinSoluk, TextFormatFlags.Left | TextFormatFlags.Top);
            TextRenderer.DrawText(g, "epoch", kucukYazi, altYazi, Tema.MetinSoluk, TextFormatFlags.HorizontalCenter | TextFormatFlags.Top);
            TextRenderer.DrawText(g, toplamEpoch.ToString(), kucukYazi, altYazi, Tema.MetinSoluk, TextFormatFlags.Right | TextFormatFlags.Top);

            if (egitimDogrulugu.Count == 0)
            {
                TextRenderer.DrawText(g, "Epoch başarımları eğitim sırasında burada çizilir.", kucukYazi, alan, Tema.MetinSoluk,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
                return;
            }

            CizgiCiz(g, alan, egitimDogrulugu, Tema.Vurgu);
            CizgiCiz(g, alan, dogrulamaDogrulugu, Tema.Basari);
        }

        private void AciklamaCiz(Graphics g, int x, int y)
        {
            int cizgi = Tema.Olcekle(this, 14);
            int orta = y + Tema.Olcekle(this, 7);
            foreach (Tuple<string, Color> seri in new[] { Tuple.Create("Eğitim", Tema.Vurgu), Tuple.Create("Doğrulama", Tema.Basari) })
            {
                using (Pen kalem = new Pen(seri.Item2, 2f))
                {
                    g.DrawLine(kalem, x, orta, x + cizgi, orta);
                }
                x += cizgi + Tema.Olcekle(this, 4);
                Size boyut = TextRenderer.MeasureText(g, seri.Item1, kucukYazi);
                TextRenderer.DrawText(g, seri.Item1, kucukYazi, new Point(x, y), Tema.MetinIkincil);
                x += boyut.Width + Tema.Olcekle(this, 10);
            }
        }

        private void CizgiCiz(Graphics g, Rectangle alan, List<float> degerler, Color renk)
        {
            List<PointF> noktalar = new List<PointF>();
            using (Pen kalem = new Pen(renk, 2f))
            using (SolidBrush firca = new SolidBrush(renk))
            {
                kalem.LineJoin = LineJoin.Round;
                for (int i = 0; i < degerler.Count; i++)
                {
                    if (degerler[i] < 0)
                    {
                        continue;
                    }
                    float x = alan.Left + alan.Width * i / (float)(toplamEpoch - 1);
                    float y = alan.Bottom - alan.Height * Math.Min(1f, degerler[i]);
                    noktalar.Add(new PointF(x, y));
                }

                if (noktalar.Count > 1)
                {
                    g.DrawLines(kalem, noktalar.ToArray());
                }
                if (noktalar.Count > 0)
                {
                    PointF son = noktalar[noktalar.Count - 1];
                    float r = Tema.Olcekle(this, 3);
                    g.FillEllipse(firca, son.X - r, son.Y - r, r * 2, r * 2);
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                kucukYazi.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
