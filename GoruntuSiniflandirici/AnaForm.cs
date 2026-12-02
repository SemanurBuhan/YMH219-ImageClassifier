using System;
using System.Drawing;
using System.Windows.Forms;

namespace GoruntuSiniflandirici
{
    public partial class AnaForm : Form
    {
        public AnaForm()
        {
            InitializeComponent();
            cmbMimari.SelectedIndex = 0;
            picGorsel.Paint += PicGorsel_Paint;
        }

        private void PicGorsel_Paint(object sender, PaintEventArgs e)
        {
            if (picGorsel.Image != null)
            {
                return;
            }

            using (Font yazi = new Font("Segoe UI", 12f))
            {
                TextRenderer.DrawText(e.Graphics, "Bir görüntü seçin\nya da buraya sürükleyip bırakın",
                    yazi, picGorsel.ClientRectangle, Color.Gainsboro,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
            }
        }
    }
}
