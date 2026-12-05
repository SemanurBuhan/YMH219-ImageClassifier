using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using GoruntuSiniflandirici.Arayuz;
using GoruntuSiniflandirici.Kontroller;
using GoruntuSiniflandirici.Modeller;
using GoruntuSiniflandirici.Servisler;

namespace GoruntuSiniflandirici
{
    public partial class AnaForm : Form
    {
        private VeriSeti veriSeti;

        public AnaForm()
        {
            InitializeComponent();
            ArayuzuHazirla();

            navTahmin.Click += NavButon_Click;
            navToplu.Click += NavButon_Click;
            navEgitim.Click += NavButon_Click;
            picGorsel.Paint += ResimAlani_Paint;
            picOnizleme.Paint += ResimAlani_Paint;
            btnVeriSec.Click += BtnVeriSec_Click;
            nudEnFazla.ValueChanged += NudEnFazla_ValueChanged;
            dgvKategoriler.CellDoubleClick += DgvKategoriler_CellDoubleClick;
            Shown += AnaForm_Shown;
        }

        private void ArayuzuHazirla()
        {
            try
            {
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch (Exception)
            {
            }

            lblLogo.Font = Tema.IkonFontu(20f);
            cmbMimari.SelectedIndex = 0;
            Tema.TabloyuSusle(dgvToplu);
            Tema.TabloyuSusle(dgvKategoriler);
            Tema.TabloyuSusle(dgvKarisiklik);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            PencereStili.Uygula(Handle, Tema.Arkaplan);
        }

        private void NavButon_Click(object sender, EventArgs e)
        {
            SayfaGoster((NavButon)sender);
        }

        private void SayfaGoster(NavButon secilen)
        {
            navTahmin.Secili = secilen == navTahmin;
            navToplu.Secili = secilen == navToplu;
            navEgitim.Secili = secilen == navEgitim;

            pnlTahmin.Visible = navTahmin.Secili;
            pnlToplu.Visible = navToplu.Secili;
            pnlEgitim.Visible = navEgitim.Secili;
        }

        private void DurumYaz(string metin)
        {
            lblDurum.Text = metin;
        }

        private async void AnaForm_Shown(object sender, EventArgs e)
        {
            string sonKlasor = AyarDeposu.Oku("VeriSeti");
            if (!string.IsNullOrEmpty(sonKlasor) && Directory.Exists(sonKlasor))
            {
                await VeriSetiniYukleAsync(sonKlasor, false);
            }
        }

        private async void BtnVeriSec_Click(object sender, EventArgs e)
        {
            dlgKlasor.Description = "Veri seti klasörünü seçin (her kategori ayrı bir alt klasörde olmalı)";
            if (dlgKlasor.ShowDialog() != DialogResult.OK)
            {
                return;
            }
            await VeriSetiniYukleAsync(dlgKlasor.SelectedPath, true);
        }

        private async Task VeriSetiniYukleAsync(string klasor, bool uyarilariGoster)
        {
            DurumYaz("Veri seti okunuyor...");
            btnVeriSec.Enabled = false;
            Cursor = Cursors.WaitCursor;

            try
            {
                VeriSeti okunan = await Task.Run(() => VeriSetiOkuyucu.Oku(klasor));
                veriSeti = okunan;
                KategorileriGoster();
                AyarDeposu.Kaydet("VeriSeti", klasor);

                List<string> sorunlar = VeriSetiOkuyucu.Sorunlar(okunan);
                List<string> uyarilar = VeriSetiOkuyucu.Uyarilar(okunan);
                btnEgit.Enabled = sorunlar.Count == 0;

                if (sorunlar.Count > 0)
                {
                    DurumYaz("Seçilen veri seti eğitime uygun değil.");
                    MessageBox.Show("Bu klasörle model eğitilemez:\n\n- " + string.Join("\n- ", sorunlar) +
                        "\n\nKlasör yapısı şöyle olmalı:\nVeriSeti\\Kategori1\\resim1.jpg\nVeriSeti\\Kategori2\\resim1.jpg",
                        "Veri Seti Uygun Değil", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                else
                {
                    DurumYaz("Veri seti hazır: " + okunan.KategoriSayisi + " kategori, " + okunan.ToplamGoruntu.ToString("N0") + " görüntü.");
                    if (uyarilariGoster && uyarilar.Count > 0)
                    {
                        MessageBox.Show("Veri seti okundu, yalnız şunlara dikkat:\n\n- " + string.Join("\n- ", uyarilar),
                            "Veri Seti Uyarısı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                veriSeti = null;
                KategorileriGoster();
                btnEgit.Enabled = false;
                DurumYaz("Veri seti okunamadı.");
                MessageBox.Show("Veri seti okunamadı:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
                btnVeriSec.Enabled = true;
            }
        }

        private void KategorileriGoster()
        {
            dgvKategoriler.Rows.Clear();

            if (veriSeti == null)
            {
                lblVeriYolu.Text = "Her kategori için ayrı bir alt klasör olmalı (klasör adı = kategori adı).";
                lblVeriOzet.Text = "Toplam: -";
                return;
            }

            foreach (KategoriBilgisi kategori in veriSeti.Kategoriler)
            {
                int satirNo = dgvKategoriler.Rows.Add(kategori.Ad, kategori.GoruntuSayisi.ToString("N0"));
                DataGridViewRow satir = dgvKategoriler.Rows[satirNo];
                satir.Tag = kategori;
                if (kategori.GoruntuSayisi < VeriSetiOkuyucu.EnAzGoruntu)
                {
                    satir.DefaultCellStyle.ForeColor = Tema.Tehlike;
                }
            }
            dgvKategoriler.ClearSelection();

            lblVeriYolu.Text = veriSeti.Klasor;
            OzetiGuncelle();
        }

        private void OzetiGuncelle()
        {
            if (veriSeti == null)
            {
                return;
            }

            int kullanilacak = veriSeti.KullanilacakGoruntu((int)nudEnFazla.Value);
            lblVeriOzet.Text = veriSeti.KategoriSayisi + " kategori, " + veriSeti.ToplamGoruntu.ToString("N0") +
                " görüntü (eğitimde " + kullanilacak.ToString("N0") + ")";
        }

        private void NudEnFazla_ValueChanged(object sender, EventArgs e)
        {
            OzetiGuncelle();
        }

        private void DgvKategoriler_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0)
            {
                return;
            }

            KategoriBilgisi kategori = (KategoriBilgisi)dgvKategoriler.Rows[e.RowIndex].Tag;
            Process.Start(new ProcessStartInfo { FileName = kategori.Klasor, UseShellExecute = true });
        }

        private void ResimAlani_Paint(object sender, PaintEventArgs e)
        {
            PictureBox alan = (PictureBox)sender;
            if (alan.Image != null)
            {
                return;
            }

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int bosluk = Tema.Olcekle(alan, 8);
            RectangleF cerceve = new RectangleF(bosluk, bosluk, alan.Width - bosluk * 2 - 1, alan.Height - bosluk * 2 - 1);
            using (GraphicsPath yol = Tema.YuvarlakDikdortgen(cerceve, Tema.Olcekle(alan, 8)))
            using (Pen kalem = new Pen(Color.FromArgb(200, 200, 200), 1.5f))
            {
                kalem.DashStyle = DashStyle.Dash;
                g.DrawPath(kalem, yol);
            }

            bool buyuk = alan == picGorsel;
            Rectangle ikonAlani = new Rectangle(0, 0, alan.Width, alan.Height / 2 + Tema.Olcekle(alan, buyuk ? 4 : 10));
            TextRenderer.DrawText(g, "", Tema.IkonFontu(buyuk ? 28f : 20f), ikonAlani, Tema.MetinSoluk,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.Bottom);

            if (buyuk)
            {
                Rectangle yaziAlani = new Rectangle(0, alan.Height / 2 + Tema.Olcekle(alan, 12), alan.Width, Tema.Olcekle(alan, 44));
                TextRenderer.DrawText(g, "Bir görüntü seçin ya da buraya sürükleyip bırakın", Font, yaziAlani, Tema.MetinIkincil,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.WordBreak);
            }
        }
    }
}
