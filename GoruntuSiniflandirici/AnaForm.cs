using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Threading;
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
        private readonly ModelEgitici egitici = new ModelEgitici();
        private readonly ModelTahminci tahminci = new ModelTahminci();
        private string sonGorselYolu;
        private bool tahminSuruyor;
        private string topluKlasor;
        private List<string> topluDosyalar = new List<string>();
        private TopluTahminOzeti sonTopluOzet;
        private CancellationTokenSource topluIptal;
        private VeriSeti veriSeti;
        private bool veriSetiUygun;
        private CancellationTokenSource egitimIptali;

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
            btnEgit.Click += BtnEgit_Click;
            btnEgitimIptal.Click += BtnEgitimIptal_Click;
            btnModelDisaAktar.Click += BtnModelDisaAktar_Click;
            btnGorselSec.Click += BtnGorselSec_Click;
            btnTahminTemizle.Click += BtnTahminTemizle_Click;
            btnModelYukle.Click += BtnModelYukle_Click;
            picGorsel.DragEnter += Gorsel_DragEnter;
            picGorsel.DragDrop += Gorsel_DragDrop;
            kartGorsel.DragEnter += Gorsel_DragEnter;
            kartGorsel.DragDrop += Gorsel_DragDrop;
            btnKlasorSec.Click += BtnKlasorSec_Click;
            chkAltKlasor.CheckedChanged += ChkAltKlasor_CheckedChanged;
            btnTopluBaslat.Click += BtnTopluBaslat_Click;
            btnTopluIptal.Click += BtnTopluIptal_Click;
            btnCsvKaydet.Click += BtnCsvKaydet_Click;
            btnRaporKaydet.Click += BtnRaporKaydet_Click;
            dgvToplu.SelectionChanged += DgvToplu_SelectionChanged;
            dgvToplu.CellDoubleClick += DgvToplu_CellDoubleClick;
            Shown += AnaForm_Shown;
            FormClosing += AnaForm_FormClosing;
            FormClosed += AnaForm_FormClosed;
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
            dgvKarisiklik.ColumnHeadersHeight = Tema.Olcekle(dgvKarisiklik, 24);
            dgvKarisiklik.RowTemplate.Height = Tema.Olcekle(dgvKarisiklik, 21);
            dgvKarisiklik.SelectionMode = DataGridViewSelectionMode.CellSelect;
            picGorsel.AllowDrop = true;
            kartGorsel.AllowDrop = true;
            btnTahminTemizle.Enabled = false;
            colGuven.DefaultCellStyle.Format = "P1";
            colGuven.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            colSonuc.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            btnTopluBaslat.Enabled = false;
            ModelDurumunuGoster();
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
            KayitliModeliGoster();

            string modelYolu = ModelDeposu.BaslangicModeliYolu();
            if (modelYolu != null)
            {
                await ModeliYukleAsync(modelYolu, false);
                if (!ModelDeposu.KayitliModelVar && tahminci.Bilgi != null)
                {
                    TestSonuclariniGoster(tahminci.Bilgi);
                    lblEgitimDurum.Text = "Hazır model yüklendi, sonuçlar bu modelin eğitimine ait.";
                }
            }

            string sonTopluKlasor = AyarDeposu.Oku("TopluKlasor");
            if (!string.IsNullOrEmpty(sonTopluKlasor) && Directory.Exists(sonTopluKlasor))
            {
                TopluKlasoruAyarla(sonTopluKlasor);
            }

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
                veriSetiUygun = sorunlar.Count == 0;
                btnEgit.Enabled = veriSetiUygun;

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
                veriSetiUygun = false;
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

        private async void BtnEgit_Click(object sender, EventArgs e)
        {
            if (veriSeti == null || !veriSetiUygun || egitimIptali != null)
            {
                return;
            }

            EgitimAyarlari ayarlar;
            try
            {
                ayarlar = new EgitimAyarlari((ModelMimarisi)cmbMimari.SelectedIndex, (int)nudEpoch.Value,
                    (int)nudTestOrani.Value, (int)nudEnFazla.Value);
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show(ex.Message, "Geçersiz Ayar", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            egitimIptali = new CancellationTokenSource();
            EgitimArayuzunuAyarla(true);
            lstEgitimKaydi.Items.Clear();
            grafikEgitim.Temizle(ayarlar.Epoch);
            TestSonuclariniTemizle();
            prgEgitim.Value = 0;

            Progress<EgitimIlerlemesi> ilerleme = new Progress<EgitimIlerlemesi>(EgitimIlerlemesiGeldi);
            try
            {
                ModelBilgisi bilgi = await egitici.EgitAsync(veriSeti, ayarlar, ilerleme, egitimIptali.Token);
                TestSonuclariniGoster(bilgi);
                if (await ModeliYukleAsync(ModelDeposu.VarsayilanModelYolu, true))
                {
                    ModelDeposu.EtkinModeliHatirla(ModelDeposu.VarsayilanModelYolu);
                }
                DurumYaz("Model eğitildi, test doğruluğu " + ModelBilgisi.Yuzde(bilgi.Dogruluk) + ".");
            }
            catch (OperationCanceledException)
            {
                KayitliModeliGoster();
                KayitEkle("Eğitim kullanıcı tarafından iptal edildi");
                lblEgitimDurum.Text = ModelDeposu.KayitliModelVar ? "Eğitim iptal edildi, önceki model korunuyor." : "Eğitim iptal edildi.";
                prgEgitim.Value = 0;
                DurumYaz("Eğitim iptal edildi.");
            }
            catch (Exception ex)
            {
                KayitliModeliGoster();
                KayitEkle("Hata: " + ex.Message);
                lblEgitimDurum.Text = "Eğitim başarısız oldu.";
                prgEgitim.Value = 0;
                DurumYaz("Eğitim başarısız oldu.");
                MessageBox.Show("Model eğitilirken bir hata oluştu:\n\n" + ex.Message, "Eğitim Hatası",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                prgEgitim.Belirsiz = false;
                egitimIptali.Dispose();
                egitimIptali = null;
                EgitimArayuzunuAyarla(false);
            }
        }

        private void BtnEgitimIptal_Click(object sender, EventArgs e)
        {
            if (egitimIptali == null)
            {
                return;
            }

            btnEgitimIptal.Enabled = false;
            lblEgitimDurum.Text = "İptal ediliyor...";
            egitimIptali.Cancel();
        }

        private void EgitimArayuzunuAyarla(bool egitimSuruyor)
        {
            btnEgit.Enabled = !egitimSuruyor && veriSetiUygun;
            btnEgitimIptal.Enabled = egitimSuruyor;
            btnVeriSec.Enabled = !egitimSuruyor;
            cmbMimari.Enabled = !egitimSuruyor;
            nudEpoch.Enabled = !egitimSuruyor;
            nudTestOrani.Enabled = !egitimSuruyor;
            nudEnFazla.Enabled = !egitimSuruyor;
            btnModelDisaAktar.Enabled = !egitimSuruyor && ModelDeposu.KayitliModelVar;
        }

        private void EgitimIlerlemesiGeldi(EgitimIlerlemesi bildirim)
        {
            if (!string.IsNullOrEmpty(bildirim.Durum))
            {
                lblEgitimDurum.Text = bildirim.Durum;
                DurumYaz(bildirim.Durum);
                prgEgitim.Belirsiz = bildirim.Belirsiz;
            }
            if (bildirim.Yuzde >= 0)
            {
                prgEgitim.Value = bildirim.Yuzde;
            }
            if (bildirim.Kayit != null)
            {
                KayitEkle(bildirim.Kayit);
            }
            if (bildirim.EpochTamamlandi)
            {
                grafikEgitim.NoktaEkle(bildirim.EgitimDogrulugu, bildirim.DogrulamaDogrulugu);
            }
        }

        private void KayitEkle(string metin)
        {
            lstEgitimKaydi.Items.Add(DateTime.Now.ToString("HH:mm:ss") + "  " + metin);
            lstEgitimKaydi.TopIndex = lstEgitimKaydi.Items.Count - 1;
        }

        private void KayitliModeliGoster()
        {
            ModelBilgisi bilgi = ModelDeposu.KayitliModelVar ? ModelBilgisi.Oku(ModelDeposu.VarsayilanModelYolu) : null;
            if (bilgi == null)
            {
                TestSonuclariniTemizle();
                return;
            }

            TestSonuclariniGoster(bilgi);
            lblEgitimDurum.Text = "Son eğitim: " + bilgi.EgitimTarihi.ToString("dd.MM.yyyy HH:mm") + " (" + bilgi.VeriSeti + " veri seti)";
        }

        private async Task<bool> ModeliYukleAsync(string modelYolu, bool hataGoster)
        {
            lblModelDurumu.Text = "● Model yükleniyor...";
            lblModelDurumu.ForeColor = Tema.Uyari;
            lblModelOzeti.Text = Path.GetFileName(modelYolu);
            DurumYaz("Model yükleniyor...");
            btnModelYukle.Enabled = false;

            try
            {
                await Task.Run(() => tahminci.Yukle(modelYolu));
                DurumYaz("Model yüklendi: " + Path.GetFileName(modelYolu));
                return true;
            }
            catch (Exception ex)
            {
                DurumYaz("Model yüklenemedi.");
                if (hataGoster)
                {
                    MessageBox.Show("Model yüklenemedi:\n\n" + ex.Message, "Model Yüklenemedi",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                return false;
            }
            finally
            {
                ModelDurumunuGoster();
                btnModelYukle.Enabled = !tahminSuruyor && topluIptal == null;
            }
        }

        private void ModelDurumunuGoster()
        {
            if (!tahminci.Hazir)
            {
                lblModelDurumu.Text = "● Model yüklenmedi";
                lblModelDurumu.ForeColor = Tema.Tehlike;
                lblModelOzeti.Text = "Önce modeli eğitin ya da yükleyin.";
                lblModelBilgi.Text = "Model yüklenmedi. Model Eğitimi sayfasından bir model eğitin ya da hazır bir model (.zip) yükleyin.";
                return;
            }

            ModelBilgisi bilgi = tahminci.Bilgi;
            string kategoriSayisi = tahminci.Kategoriler.Count + " kategori";
            string dosyaAdi = Path.GetFileName(tahminci.ModelYolu);
            lblModelDurumu.Text = "● Model hazır";
            lblModelDurumu.ForeColor = Tema.Basari;

            if (bilgi != null)
            {
                lblModelOzeti.Text = bilgi.Mimari + " · " + kategoriSayisi + "\nTest doğruluğu " + ModelBilgisi.Yuzde(bilgi.Dogruluk);
                lblModelBilgi.Text = "Model: " + dosyaAdi + " · " + bilgi.Mimari + "\nTest doğruluğu " + ModelBilgisi.Yuzde(bilgi.Dogruluk) +
                    " · " + bilgi.EgitimTarihi.ToString("dd.MM.yyyy") + "\n" + string.Join(", ", tahminci.Kategoriler);
            }
            else
            {
                lblModelOzeti.Text = kategoriSayisi + "\n" + dosyaAdi;
                lblModelBilgi.Text = "Model: " + dosyaAdi + "\n" + string.Join(", ", tahminci.Kategoriler);
            }
        }

        private async void BtnModelYukle_Click(object sender, EventArgs e)
        {
            if (dlgModelAc.ShowDialog() != DialogResult.OK)
            {
                return;
            }

            if (await ModeliYukleAsync(dlgModelAc.FileName, true))
            {
                ModelDeposu.EtkinModeliHatirla(dlgModelAc.FileName);
                if (sonGorselYolu != null && File.Exists(sonGorselYolu))
                {
                    await GorseliTahminEtAsync(sonGorselYolu);
                }
            }
        }

        private async void BtnGorselSec_Click(object sender, EventArgs e)
        {
            string sonKlasor = AyarDeposu.Oku("GorselKlasoru");
            if (!string.IsNullOrEmpty(sonKlasor) && Directory.Exists(sonKlasor))
            {
                dlgGorselAc.InitialDirectory = sonKlasor;
            }

            if (dlgGorselAc.ShowDialog() != DialogResult.OK)
            {
                return;
            }

            AyarDeposu.Kaydet("GorselKlasoru", Path.GetDirectoryName(dlgGorselAc.FileName));
            await GorseliTahminEtAsync(dlgGorselAc.FileName);
        }

        private void BtnTahminTemizle_Click(object sender, EventArgs e)
        {
            ResmiDegistir(picGorsel, null);
            sonGorselYolu = null;
            lblDosyaAdi.Text = "Henüz görüntü seçilmedi";
            SonucuTemizle();
            btnTahminTemizle.Enabled = false;
            DurumYaz("Hazır.");
        }

        private void Gorsel_DragEnter(object sender, DragEventArgs e)
        {
            string dosya = SuruklenenDosya(e);
            e.Effect = dosya != null && !tahminSuruyor && GoruntuDonusturucu.UzantiDestekleniyorMu(dosya)
                ? DragDropEffects.Copy
                : DragDropEffects.None;
        }

        private async void Gorsel_DragDrop(object sender, DragEventArgs e)
        {
            string dosya = SuruklenenDosya(e);
            if (dosya != null)
            {
                await GorseliTahminEtAsync(dosya);
            }
        }

        private static string SuruklenenDosya(DragEventArgs e)
        {
            if (e.Data == null || !e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                return null;
            }

            string[] dosyalar = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (dosyalar == null || dosyalar.Length == 0 || !File.Exists(dosyalar[0]))
            {
                return null;
            }
            return dosyalar[0];
        }

        private async Task GorseliTahminEtAsync(string dosyaYolu)
        {
            if (tahminSuruyor)
            {
                return;
            }

            Image resim;
            try
            {
                resim = GoruntuDonusturucu.EkranIcinYukle(dosyaYolu);
            }
            catch (Exception ex) when (ex is IOException || ex is ArgumentException || ex is OutOfMemoryException || ex is UnauthorizedAccessException)
            {
                MessageBox.Show("Görüntü açılamadı. Dosya bozuk ya da desteklenmeyen bir biçimde olabilir.\n\n" + Path.GetFileName(dosyaYolu),
                    "Geçersiz Görüntü", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            ResmiDegistir(picGorsel, resim);
            sonGorselYolu = dosyaYolu;
            lblDosyaAdi.Text = Path.GetFileName(dosyaYolu) + "  ·  " + resim.Width + " × " + resim.Height + " piksel";
            btnTahminTemizle.Enabled = true;
            SonucuTemizle();

            if (!tahminci.Hazir)
            {
                lblTahmin.Text = "Model yok";
                lblGuven.Text = "Tahmin için önce bir model eğitin ya da yükleyin.";
                return;
            }

            tahminSuruyor = true;
            btnGorselSec.Enabled = false;
            btnModelYukle.Enabled = false;
            btnTopluBaslat.Enabled = false;
            lblTahmin.Text = "Tahmin ediliyor...";
            lblTahmin.ForeColor = Tema.MetinIkincil;
            prgGuven.Belirsiz = true;
            DurumYaz("Tahmin ediliyor...");

            try
            {
                TahminSonucu sonuc = await Task.Run(() => tahminci.TahminEt(dosyaYolu));
                prgGuven.Belirsiz = false;
                SonucuGoster(sonuc);
                DurumYaz("Tahmin: " + sonuc.Kategori + " (" + ModelBilgisi.Yuzde(sonuc.Guven) + ")");
            }
            catch (Exception ex)
            {
                prgGuven.Belirsiz = false;
                SonucuTemizle();
                lblTahmin.Text = "Tahmin yapılamadı";
                DurumYaz("Tahmin yapılamadı.");
                MessageBox.Show("Görüntü sınıflandırılamadı:\n\n" + ex.Message, "Tahmin Hatası",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                tahminSuruyor = false;
                btnGorselSec.Enabled = true;
                btnModelYukle.Enabled = topluIptal == null;
                btnTopluBaslat.Enabled = topluIptal == null && topluDosyalar.Count > 0;
            }
        }

        private void SonucuGoster(TahminSonucu sonuc)
        {
            lblTahmin.Text = sonuc.Kategori;
            lblTahmin.ForeColor = sonuc.DusukGuven ? Tema.Uyari : Tema.MetinBirincil;
            lblGuven.Text = "Güven skoru: " + ModelBilgisi.Yuzde(sonuc.Guven) + (sonuc.DusukGuven ? "  ·  model emin değil" : "");
            prgGuven.Renk = sonuc.Guven >= 0.8f ? Tema.Basari : sonuc.DusukGuven ? Tema.Uyari : Tema.Vurgu;
            prgGuven.Value = (int)Math.Round(sonuc.Guven * 100);
            grafikOlasilik.Goster(sonuc.Olasiliklar);
            lblTahminSuresi.Text = "Tahmin süresi: " + sonuc.SureMs.ToString("0") + " ms" +
                (sonuc.DusukGuven ? "  ·  Görüntü bu kategorilerden biri olmayabilir." : "");
        }

        private void SonucuTemizle()
        {
            lblTahmin.Text = "-";
            lblTahmin.ForeColor = Tema.MetinBirincil;
            lblGuven.Text = "Güven skoru: -";
            prgGuven.Value = 0;
            grafikOlasilik.Temizle();
            lblTahminSuresi.Text = "Tahmin süresi: -";
        }

        private static void ResmiDegistir(PictureBox alan, Image yeniResim)
        {
            Image eski = alan.Image;
            alan.Image = yeniResim;
            eski?.Dispose();
            alan.Invalidate();
        }

        private void AnaForm_FormClosed(object sender, FormClosedEventArgs e)
        {
            tahminci.Dispose();
        }

        private void BtnKlasorSec_Click(object sender, EventArgs e)
        {
            dlgKlasor.Description = "Tahmin edilecek görüntülerin bulunduğu klasörü seçin";
            if (!string.IsNullOrEmpty(topluKlasor) && Directory.Exists(topluKlasor))
            {
                dlgKlasor.SelectedPath = topluKlasor;
            }

            if (dlgKlasor.ShowDialog() != DialogResult.OK)
            {
                return;
            }

            AyarDeposu.Kaydet("TopluKlasor", dlgKlasor.SelectedPath);
            TopluKlasoruAyarla(dlgKlasor.SelectedPath);
        }

        private void ChkAltKlasor_CheckedChanged(object sender, EventArgs e)
        {
            if (!string.IsNullOrEmpty(topluKlasor) && topluIptal == null)
            {
                TopluKlasoruAyarla(topluKlasor);
            }
        }

        private void TopluKlasoruAyarla(string klasor)
        {
            topluKlasor = klasor;
            lblKlasor.Text = klasor;
            try
            {
                topluDosyalar = TopluTahminServisi.GoruntuleriBul(klasor, chkAltKlasor.Checked);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                topluDosyalar = new List<string>();
                MessageBox.Show("Klasör okunamadı:\n\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            lblTopluDurum.Text = topluDosyalar.Count == 0
                ? "Bu klasörde desteklenen görüntü bulunamadı (jpg, jpeg, png, bmp, gif)."
                : topluDosyalar.Count.ToString("N0") + " görüntü bulundu. Başlat'a basarak hepsini sınıflandırabilirsiniz.";
            prgToplu.Value = 0;
            btnTopluBaslat.Enabled = topluDosyalar.Count > 0 && !tahminSuruyor;
        }

        private async void BtnTopluBaslat_Click(object sender, EventArgs e)
        {
            if (topluDosyalar.Count == 0 || topluIptal != null)
            {
                return;
            }
            if (!tahminci.Hazir)
            {
                MessageBox.Show("Toplu tahmin için önce bir model eğitin ya da yükleyin.", "Model Yok",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            topluIptal = new CancellationTokenSource();
            sonTopluOzet = null;
            TopluArayuzunuAyarla(true);
            dgvToplu.Rows.Clear();
            ResmiDegistir(picOnizleme, null);
            lblOzet.Text = "Tahmin sürüyor...";
            prgToplu.Maximum = topluDosyalar.Count;
            prgToplu.Value = 0;

            TopluTahminServisi servis = new TopluTahminServisi(tahminci);
            Progress<TopluTahminSatiri> ilerleme = new Progress<TopluTahminSatiri>(TopluSatirGeldi);
            try
            {
                TopluTahminOzeti ozet = await servis.CalistirAsync(topluKlasor, topluDosyalar, ilerleme, topluIptal.Token);
                sonTopluOzet = ozet;
                lblOzet.Text = KisaOzet(ozet);
                string durum = (ozet.IptalEdildi ? "İptal edildi: " : "Tamamlandı: ") + ozet.Islenen + "/" + ozet.ToplamDosya +
                    " görüntü, " + ModelBilgisi.SureYazisi(ozet.Sure.TotalSeconds) +
                    (ozet.Dogruluk.HasValue ? ", doğruluk " + ModelBilgisi.Yuzde(ozet.Dogruluk.Value) : "") + ".";
                lblTopluDurum.Text = durum;
                DurumYaz(durum);
            }
            catch (Exception ex)
            {
                lblTopluDurum.Text = "Toplu tahmin yapılamadı.";
                lblOzet.Text = "Toplu tahmin yapılamadı.";
                MessageBox.Show("Toplu tahmin sırasında hata oluştu:\n\n" + ex.Message, "Hata",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                topluIptal.Dispose();
                topluIptal = null;
                TopluArayuzunuAyarla(false);
            }
        }

        private void BtnTopluIptal_Click(object sender, EventArgs e)
        {
            if (topluIptal != null)
            {
                btnTopluIptal.Enabled = false;
                lblTopluDurum.Text = "İptal ediliyor...";
                topluIptal.Cancel();
            }
        }

        private void TopluArayuzunuAyarla(bool suruyor)
        {
            btnKlasorSec.Enabled = !suruyor;
            chkAltKlasor.Enabled = !suruyor;
            btnTopluBaslat.Enabled = !suruyor && topluDosyalar.Count > 0;
            btnTopluIptal.Enabled = suruyor;
            bool sonucVar = !suruyor && sonTopluOzet != null && sonTopluOzet.Islenen > 0;
            btnCsvKaydet.Enabled = sonucVar;
            btnRaporKaydet.Enabled = sonucVar;
            btnModelYukle.Enabled = !suruyor && !tahminSuruyor;
            btnGorselSec.Enabled = !suruyor;
        }

        private void TopluSatirGeldi(TopluTahminSatiri satir)
        {
            int satirNo = dgvToplu.Rows.Add(
                satir.GoreceliYol,
                satir.Basarili ? satir.Tahmin : "—",
                satir.Basarili ? (object)(double)satir.Guven : null,
                satir.GercekKategori ?? "-",
                satir.SonucMetni);

            DataGridViewRow tabloSatiri = dgvToplu.Rows[satirNo];
            tabloSatiri.Tag = satir;

            DataGridViewCell sonucHucresi = tabloSatiri.Cells[colSonuc.Index];
            if (!satir.Basarili)
            {
                sonucHucresi.Style.ForeColor = Tema.Uyari;
                sonucHucresi.ToolTipText = satir.Hata;
            }
            else if (satir.DogruMu == true)
            {
                sonucHucresi.Style.ForeColor = Tema.Basari;
            }
            else if (satir.DogruMu == false)
            {
                sonucHucresi.Style.ForeColor = Tema.Tehlike;
            }
            else
            {
                sonucHucresi.Style.ForeColor = Tema.MetinSoluk;
            }

            if (satir.DusukGuven)
            {
                tabloSatiri.Cells[colGuven.Index].Style.ForeColor = Tema.Uyari;
                tabloSatiri.Cells[colGuven.Index].ToolTipText = "Düşük güven: model bu tahminden emin değil.";
            }

            if (dgvToplu.Visible && dgvToplu.DisplayedRowCount(false) > 0)
            {
                dgvToplu.FirstDisplayedScrollingRowIndex = satirNo;
            }
            prgToplu.Value = satir.Sira;
            lblTopluDurum.Text = satir.Sira + "/" + satir.Toplam + "  ·  " + satir.GoreceliYol + "  →  " +
                (satir.Basarili ? satir.Tahmin + " (" + ModelBilgisi.Yuzde(satir.Guven) + ")" : "okunamadı");
        }

        private static string KisaOzet(TopluTahminOzeti ozet)
        {
            return "İşlenen     : " + ozet.Islenen + " / " + ozet.ToplamDosya + "\n" +
                "Okunamayan  : " + ozet.Hatali + "\n" +
                "Ort. güven  : " + ModelBilgisi.Yuzde(ozet.OrtalamaGuven) + "\n" +
                "Düşük güven : " + ozet.DusukGuvenli + "\n" +
                "Doğruluk    : " + (ozet.Dogruluk.HasValue
                    ? ModelBilgisi.Yuzde(ozet.Dogruluk.Value) + " (" + ozet.Dogru + "/" + ozet.Etiketli + ")"
                    : "- (etiket yok)") + "\n" +
                "Süre        : " + ModelBilgisi.SureYazisi(ozet.Sure.TotalSeconds) + "\n" +
                "Görüntü başı: " + ozet.OrtalamaSureMs.ToString("0") + " ms";
        }

        private void DgvToplu_SelectionChanged(object sender, EventArgs e)
        {
            TopluTahminSatiri satir = dgvToplu.CurrentRow?.Tag as TopluTahminSatiri;
            if (satir == null)
            {
                return;
            }

            try
            {
                ResmiDegistir(picOnizleme, GoruntuDonusturucu.EkranIcinYukle(satir.DosyaYolu));
            }
            catch (Exception ex) when (ex is IOException || ex is ArgumentException || ex is OutOfMemoryException || ex is UnauthorizedAccessException)
            {
                ResmiDegistir(picOnizleme, null);
            }
        }

        private async void DgvToplu_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || topluIptal != null)
            {
                return;
            }

            TopluTahminSatiri satir = dgvToplu.Rows[e.RowIndex].Tag as TopluTahminSatiri;
            if (satir != null && File.Exists(satir.DosyaYolu))
            {
                SayfaGoster(navTahmin);
                await GorseliTahminEtAsync(satir.DosyaYolu);
            }
        }

        private void BtnCsvKaydet_Click(object sender, EventArgs e)
        {
            SonucuDosyayaKaydet("CSV dosyası (Excel)|*.csv", "toplu_tahmin_sonuclari.csv",
                yol => SonucDisaAktarici.CsvKaydet(yol, sonTopluOzet));
        }

        private void BtnRaporKaydet_Click(object sender, EventArgs e)
        {
            SonucuDosyayaKaydet("Metin dosyası|*.txt", "toplu_tahmin_raporu.txt",
                yol => SonucDisaAktarici.RaporKaydet(yol, sonTopluOzet));
        }

        private void SonucuDosyayaKaydet(string filtre, string varsayilanAd, Action<string> kaydet)
        {
            if (sonTopluOzet == null)
            {
                return;
            }

            dlgKaydet.Title = "Sonuçları kaydet";
            dlgKaydet.Filter = filtre;
            dlgKaydet.FileName = varsayilanAd;
            dlgKaydet.OverwritePrompt = true;
            string sonKlasor = AyarDeposu.Oku("SonucKlasoru");
            dlgKaydet.InitialDirectory = !string.IsNullOrEmpty(sonKlasor) && Directory.Exists(sonKlasor) ? sonKlasor : "";

            if (dlgKaydet.ShowDialog() != DialogResult.OK)
            {
                return;
            }

            try
            {
                kaydet(dlgKaydet.FileName);
                AyarDeposu.Kaydet("SonucKlasoru", Path.GetDirectoryName(dlgKaydet.FileName));
                DurumYaz("Kaydedildi: " + Path.GetFileName(dlgKaydet.FileName));
                DialogResult cevap = MessageBox.Show("Dosya kaydedildi:\n" + dlgKaydet.FileName + "\n\nŞimdi açılsın mı?",
                    "Kaydedildi", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
                if (cevap == DialogResult.Yes)
                {
                    Process.Start(new ProcessStartInfo(dlgKaydet.FileName) { UseShellExecute = true });
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is System.ComponentModel.Win32Exception)
            {
                MessageBox.Show("Dosya kaydedilemedi ya da açılamadı:\n\n" + ex.Message, "Hata",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void TestSonuclariniTemizle()
        {
            metrikDogruluk.Deger = "-";
            metrikMakro.Deger = "-";
            metrikLogLoss.Deger = "-";
            dgvKarisiklik.Rows.Clear();
            dgvKarisiklik.Columns.Clear();
            lblModelKayit.Text = "Model henüz eğitilmedi.";
            btnModelDisaAktar.Enabled = false;
        }

        private void TestSonuclariniGoster(ModelBilgisi bilgi)
        {
            metrikDogruluk.Deger = ModelBilgisi.Yuzde(bilgi.Dogruluk);
            metrikMakro.Deger = ModelBilgisi.Yuzde(bilgi.MakroDogruluk);
            metrikLogLoss.Deger = bilgi.LogLoss.ToString("0.000");
            KarisiklikMatrisiniGoster(bilgi);

            lblModelKayit.Text = bilgi.TestGoruntuSayisi + " test, " + bilgi.EgitimGoruntuSayisi + " eğitim görüntüsü · " +
                bilgi.TamamlananEpoch + "/" + bilgi.IstenenEpoch + " epoch · " + ModelBilgisi.SureYazisi(bilgi.EgitimSuresiSaniye) + " · " +
                bilgi.EgitimTarihi.ToString("dd.MM.yyyy HH:mm");
            btnModelDisaAktar.Enabled = ModelDeposu.KayitliModelVar && egitimIptali == null;
        }

        private void KarisiklikMatrisiniGoster(ModelBilgisi bilgi)
        {
            dgvKarisiklik.Rows.Clear();
            dgvKarisiklik.Columns.Clear();

            int kategoriSayisi = bilgi.Kategoriler.Count;
            if (bilgi.KarisiklikMatrisi.Count != kategoriSayisi)
            {
                return;
            }

            foreach (string kategori in bilgi.Kategoriler)
            {
                SutunEkle(kategori);
            }
            SutunEkle("Başarı");
            SatirBasligiGenisliginiAyarla(bilgi.Kategoriler);

            Color dogruArka = Color.FromArgb(223, 246, 221);
            Color yanlisArka = Color.FromArgb(253, 231, 233);
            for (int i = 0; i < kategoriSayisi; i++)
            {
                List<int> satirDegerleri = bilgi.KarisiklikMatrisi[i];
                int satirToplami = 0;
                foreach (int deger in satirDegerleri)
                {
                    satirToplami += deger;
                }

                int satirNo = dgvKarisiklik.Rows.Add();
                DataGridViewRow satir = dgvKarisiklik.Rows[satirNo];
                satir.HeaderCell.Value = bilgi.Kategoriler[i];

                for (int j = 0; j < kategoriSayisi && j < satirDegerleri.Count; j++)
                {
                    DataGridViewCell hucre = satir.Cells[j];
                    hucre.Value = satirDegerleri[j];
                    if (i == j)
                    {
                        HucreRenklendir(hucre, dogruArka, Tema.Basari);
                    }
                    else if (satirDegerleri[j] > 0)
                    {
                        HucreRenklendir(hucre, yanlisArka, Tema.Tehlike);
                    }
                    else
                    {
                        HucreRenklendir(hucre, Tema.Kart, Tema.MetinSoluk);
                    }
                }

                double basari = satirToplami > 0 ? (double)satirDegerleri[i] / satirToplami : 0;
                DataGridViewCell basariHucresi = satir.Cells[kategoriSayisi];
                basariHucresi.Value = ModelBilgisi.Yuzde(basari);
                HucreRenklendir(basariHucresi, Tema.Kart, Tema.MetinBirincil);
            }

            dgvKarisiklik.ClearSelection();
            dgvKarisiklik.CurrentCell = null;
        }

        private void SatirBasligiGenisliginiAyarla(List<string> kategoriler)
        {
            Font yazi = dgvKarisiklik.RowHeadersDefaultCellStyle.Font ?? dgvKarisiklik.Font;
            int enGenis = 0;
            foreach (string kategori in kategoriler)
            {
                enGenis = Math.Max(enGenis, TextRenderer.MeasureText(kategori, yazi).Width);
            }
            dgvKarisiklik.RowHeadersWidth = Math.Min(dgvKarisiklik.Width / 3, enGenis + Tema.Olcekle(dgvKarisiklik, 40));
        }

        private void SutunEkle(string baslik)
        {
            DataGridViewTextBoxColumn sutun = new DataGridViewTextBoxColumn();
            sutun.HeaderText = baslik;
            sutun.SortMode = DataGridViewColumnSortMode.NotSortable;
            sutun.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            sutun.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgvKarisiklik.Columns.Add(sutun);
        }

        private static void HucreRenklendir(DataGridViewCell hucre, Color arka, Color yazi)
        {
            hucre.Style.BackColor = arka;
            hucre.Style.ForeColor = yazi;
            hucre.Style.SelectionBackColor = arka;
            hucre.Style.SelectionForeColor = yazi;
        }

        private void BtnModelDisaAktar_Click(object sender, EventArgs e)
        {
            if (!ModelDeposu.KayitliModelVar)
            {
                MessageBox.Show("Dışa aktarılacak bir model yok. Önce modeli eğitin.", "Model Yok",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            dlgKaydet.Title = "Modeli dışa aktar";
            dlgKaydet.Filter = "ML.NET modeli|*.zip";
            dlgKaydet.FileName = "model.zip";
            dlgKaydet.OverwritePrompt = true;
            string sonKlasor = AyarDeposu.Oku("DisaAktarmaKlasoru");
            if (!string.IsNullOrEmpty(sonKlasor) && Directory.Exists(sonKlasor))
            {
                dlgKaydet.InitialDirectory = sonKlasor;
            }

            if (dlgKaydet.ShowDialog() != DialogResult.OK)
            {
                return;
            }

            try
            {
                ModelDeposu.DisaAktar(ModelDeposu.VarsayilanModelYolu, dlgKaydet.FileName);
                AyarDeposu.Kaydet("DisaAktarmaKlasoru", Path.GetDirectoryName(dlgKaydet.FileName));
                KayitEkle("Model dışa aktarıldı: " + dlgKaydet.FileName);
                DurumYaz("Model dışa aktarıldı.");
                MessageBox.Show("Model kaydedildi:\n" + dlgKaydet.FileName + "\n\nModel bilgileri de yanına kaydedildi:\n" +
                    ModelBilgisi.BilgiDosyasiYolu(dlgKaydet.FileName), "Model Dışa Aktarıldı",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                MessageBox.Show("Model kaydedilemedi:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void AnaForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            topluIptal?.Cancel();
            if (egitimIptali == null)
            {
                return;
            }

            DialogResult cevap = MessageBox.Show("Model eğitimi sürüyor. Eğitim iptal edilip uygulama kapatılsın mı?",
                "Eğitim Sürüyor", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (cevap != DialogResult.Yes)
            {
                e.Cancel = true;
                return;
            }
            egitimIptali.Cancel();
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
