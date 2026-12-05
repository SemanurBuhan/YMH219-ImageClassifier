using System.Drawing;
using System.Windows.Forms;
using GoruntuSiniflandirici.Arayuz;

namespace GoruntuSiniflandirici.Kontroller
{
    public class OlasilikGrafigi : Control
    {
        public OlasilikGrafigi()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Tema.Kart;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            TextRenderer.DrawText(e.Graphics, "Tahmin yapıldığında her kategorinin olasılığı burada görünecek.",
                Font, ClientRectangle, Tema.MetinSoluk,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
        }
    }
}
