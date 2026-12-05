using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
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
            cmbMimari.SelectedIndex = 0;
            btnEgit.Enabled = false;

            picGorsel.Paint += PicGorsel_Paint;
            btnVeriSec.Click += BtnVeriSec_Click;
            nudEnFazla.ValueChanged += NudEnFazla_ValueChanged;
            lvKategoriler.DoubleClick += LvKategoriler_DoubleClick;
            Shown += AnaForm_Shown;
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
            lblDurum.Text = "Veri seti okunuyor...";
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
                    lblDurum.Text = "Seçilen veri seti eğitime uygun değil.";
                    MessageBox.Show("Bu klasörle model eğitilemez:\n\n- " + string.Join("\n- ", sorunlar) +
                        "\n\nKlasör yapısı şöyle olmalı:\nVeriSeti\\Kategori1\\resim1.jpg\nVeriSeti\\Kategori2\\resim1.jpg",
                        "Veri Seti Uygun Değil", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                else
                {
                    lblDurum.Text = "Veri seti hazır: " + okunan.KategoriSayisi + " kategori, " + okunan.ToplamGoruntu.ToString("N0") + " görüntü.";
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
                lblDurum.Text = "Veri seti okunamadı.";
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
            lvKategoriler.BeginUpdate();
            lvKategoriler.Items.Clear();

            if (veriSeti == null)
            {
                lvKategoriler.EndUpdate();
                lblVeriYolu.Text = "Her kategori için ayrı bir alt klasör olmalı (klasör adı = kategori adı).";
                lblVeriOzet.Text = "Toplam: -";
                return;
            }

            foreach (KategoriBilgisi kategori in veriSeti.Kategoriler)
            {
                ListViewItem satir = new ListViewItem(kategori.Ad);
                satir.SubItems.Add(kategori.GoruntuSayisi.ToString("N0"));
                satir.Tag = kategori;
                if (kategori.GoruntuSayisi < VeriSetiOkuyucu.EnAzGoruntu)
                {
                    satir.ForeColor = Color.Firebrick;
                }
                lvKategoriler.Items.Add(satir);
            }
            lvKategoriler.EndUpdate();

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

        private void LvKategoriler_DoubleClick(object sender, EventArgs e)
        {
            if (lvKategoriler.SelectedItems.Count == 0)
            {
                return;
            }

            KategoriBilgisi kategori = (KategoriBilgisi)lvKategoriler.SelectedItems[0].Tag;
            Process.Start(new ProcessStartInfo { FileName = kategori.Klasor, UseShellExecute = true });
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
