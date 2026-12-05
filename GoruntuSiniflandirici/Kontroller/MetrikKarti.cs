using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using GoruntuSiniflandirici.Arayuz;

namespace GoruntuSiniflandirici.Kontroller
{
    public class MetrikKarti : Control
    {
        private string baslik = "";
        private string deger = "-";
        private Color vurguRengi = Tema.Vurgu;

        public MetrikKarti()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        [DefaultValue("")]
        public string Baslik
        {
            get { return baslik; }
            set
            {
                baslik = value ?? "";
                Invalidate();
            }
        }

        [DefaultValue("-")]
        public string Deger
        {
            get { return deger; }
            set
            {
                deger = value ?? "";
                Invalidate();
            }
        }

        public Color VurguRengi
        {
            get { return vurguRengi; }
            set
            {
                vurguRengi = value;
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : Tema.Kart);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            RectangleF alan = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath yol = Tema.YuvarlakDikdortgen(alan, Tema.Olcekle(this, 6)))
            using (SolidBrush firca = new SolidBrush(Tema.Icerik))
            using (Pen kalem = new Pen(Tema.KartKenar))
            {
                g.FillPath(firca, yol);
                g.DrawPath(kalem, yol);
            }

            RectangleF serit = new RectangleF(Tema.Olcekle(this, 10), Tema.Olcekle(this, 12), Tema.Olcekle(this, 3), Height - Tema.Olcekle(this, 24));
            using (GraphicsPath yol = Tema.YuvarlakDikdortgen(serit, Tema.Olcekle(this, 2)))
            using (SolidBrush firca = new SolidBrush(vurguRengi))
            {
                g.FillPath(firca, yol);
            }

            int solBosluk = Tema.Olcekle(this, 22);
            using (Font baslikFontu = new Font("Segoe UI", 9f))
            using (Font degerFontu = new Font("Segoe UI Semibold", 17f))
            {
                TextRenderer.DrawText(g, baslik, baslikFontu, new Point(solBosluk, Tema.Olcekle(this, 9)), Tema.MetinIkincil);
                TextRenderer.DrawText(g, deger, degerFontu, new Point(solBosluk - 2, Tema.Olcekle(this, 26)), Tema.MetinBirincil);
            }
        }
    }
}
