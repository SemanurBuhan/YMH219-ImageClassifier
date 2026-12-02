using System.Drawing;
using System.Windows.Forms;

namespace GoruntuSiniflandirici.Kontroller
{
    public class OlasilikGrafigi : Control
    {
        public OlasilikGrafigi()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Color.White;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.Clear(BackColor);

            using (Pen cerceve = new Pen(Color.FromArgb(220, 220, 220)))
            {
                e.Graphics.DrawRectangle(cerceve, 0, 0, Width - 1, Height - 1);
            }

            TextRenderer.DrawText(e.Graphics, "Tahmin yapıldığında her kategorinin olasılığı burada görünecek.",
                Font, ClientRectangle, Color.Gray,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
        }
    }
}
