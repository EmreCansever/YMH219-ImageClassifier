using ImageClassifier.Models;
using ImageClassifier.Services;

namespace ImageClassifier
{
    public class AnaForm : Form
    {
        private readonly GoruntuSiniflandirici siniflandirici = new GoruntuSiniflandirici();
        private readonly ModelEgitici egitici = new ModelEgitici();
        private readonly string varsayilanModelYolu = Path.Combine(AppContext.BaseDirectory, "Model", "GoruntuModeli.zip");
        private List<TahminSonucu> topluSonuclar = new List<TahminSonucu>();

        private readonly PictureBox pbGoruntu = new PictureBox();
        private readonly Label lblDosya = new Label();
        private readonly Label lblDurum = new Label();

        private readonly Label lblModel = new Label();
        private readonly Button btnModelYukle = new Button();
        private readonly Button btnEgit = new Button();
        private readonly TextBox txtGunluk = new TextBox();
        private readonly ProgressBar pbIslem = new ProgressBar();

        private readonly Button btnGoruntuSec = new Button();
        private readonly Label lblTahmin = new Label();
        private readonly ListView lvSkorlar = new ListView();

        private readonly Button btnTopluTahmin = new Button();
        private readonly Button btnCsvKaydet = new Button();
        private readonly Label lblToplu = new Label();
        private readonly ListView lvToplu = new ListView();

        public AnaForm()
        {
            Text = "YMH219 ML.NET Görüntü Sınıflandırıcı";
            Font = new Font("Segoe UI", 10F);
            Size = new Size(1300, 860);
            MinimumSize = new Size(1000, 700);
            StartPosition = FormStartPosition.CenterScreen;

            ArayuzuOlustur();

            AllowDrop = true;
            DragEnter += Form_DragEnter;
            DragDrop += Form_DragDrop;
            pbGoruntu.AllowDrop = true;
            pbGoruntu.DragEnter += Form_DragEnter;
            pbGoruntu.DragDrop += Form_DragDrop;

            Shown += (s, e) => VarsayilanModeliYukle();
        }

        // ---------------- Arayüz ----------------

        private void ArayuzuOlustur()
        {
            pbGoruntu.Dock = DockStyle.Fill;
            pbGoruntu.SizeMode = PictureBoxSizeMode.Zoom;
            pbGoruntu.BackColor = Color.FromArgb(38, 38, 38);

            lblDosya.Dock = DockStyle.Bottom;
            lblDosya.Height = 30;
            lblDosya.TextAlign = ContentAlignment.MiddleCenter;
            lblDosya.BackColor = Color.FromArgb(38, 38, 38);
            lblDosya.ForeColor = Color.Gainsboro;
            lblDosya.Text = "Görüntü seçin veya pencereye sürükleyip bırakın";

            var sol = new Panel { Dock = DockStyle.Fill };
            sol.Controls.Add(pbGoruntu);
            sol.Controls.Add(lblDosya);

            var sag = new TableLayoutPanel
            {
                Dock = DockStyle.Right,
                Width = 560,
                ColumnCount = 1,
                AutoScroll = true,
                Padding = new Padding(12, 4, 12, 4)
            };
            sag.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            // 1. Model
            lblModel.AutoSize = true;
            lblModel.MaximumSize = new Size(520, 0);
            lblModel.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            Buton(btnModelYukle, "Modeli Yükle (.zip)...", (s, e) => ModelDosyasiSec());
            Buton(btnEgit, "⚙ Modeli Eğit", async (s, e) => await ModeliEgitAsync());
            txtGunluk.Multiline = true;
            txtGunluk.ReadOnly = true;
            txtGunluk.ScrollBars = ScrollBars.Vertical;
            txtGunluk.Font = new Font("Consolas", 9F);
            txtGunluk.Size = new Size(520, 120);
            pbIslem.Size = new Size(520, 14);
            pbIslem.Visible = false;

            // 2. Tek görüntü
            Buton(btnGoruntuSec, "🖼 Görüntü Seç...", (s, e) => GoruntuSec());
            lblTahmin.AutoSize = true;
            lblTahmin.MaximumSize = new Size(520, 0);
            lblTahmin.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
            lblTahmin.Text = "Tahmin: —";
            ListeHazirla(lvSkorlar, 150, ("Sınıf", 120), ("Olasılık", 100), ("", 270));

            // 3. Toplu tahmin
            Buton(btnTopluTahmin, "📁 Klasördeki Tümünü Tahmin Et...", async (s, e) => await TopluTahminSecAsync());
            Buton(btnCsvKaydet, "Sonuçları CSV'ye Kaydet...", (s, e) => CsvKaydet());
            btnCsvKaydet.Enabled = false;
            lblToplu.AutoSize = true;
            lblToplu.MaximumSize = new Size(520, 0);
            ListeHazirla(lvToplu, 300, ("Dosya", 150), ("Tahmin", 85), ("Güven", 75), ("Gerçek", 85), ("Sonuç", 90));
            lvToplu.SelectedIndexChanged += LvToplu_SelectedIndexChanged;

            sag.Controls.Add(Baslik("1. Model"));
            sag.Controls.Add(lblModel);
            sag.Controls.Add(ButonSirasi(btnEgit, btnModelYukle));
            sag.Controls.Add(txtGunluk);
            sag.Controls.Add(pbIslem);
            sag.Controls.Add(Baslik("2. Görüntü Tahmini"));
            sag.Controls.Add(ButonSirasi(btnGoruntuSec));
            sag.Controls.Add(lblTahmin);
            sag.Controls.Add(lvSkorlar);
            sag.Controls.Add(Baslik("3. Toplu Tahmin"));
            sag.Controls.Add(ButonSirasi(btnTopluTahmin, btnCsvKaydet));
            sag.Controls.Add(lblToplu);
            sag.Controls.Add(lvToplu);

            lblDurum.Dock = DockStyle.Bottom;
            lblDurum.Height = 26;
            lblDurum.TextAlign = ContentAlignment.MiddleLeft;
            lblDurum.Padding = new Padding(8, 0, 0, 0);
            lblDurum.BackColor = Color.FromArgb(236, 239, 241);

            Controls.Add(sol);
            Controls.Add(sag);
            Controls.Add(lblDurum);
        }

        private static Label Baslik(string metin) => new Label
        {
            Text = metin,
            AutoSize = true,
            Font = new Font("Segoe UI", 11F, FontStyle.Bold),
            ForeColor = Color.FromArgb(21, 101, 192),
            Margin = new Padding(0, 12, 0, 4)
        };

        private static FlowLayoutPanel ButonSirasi(params Control[] butonlar)
        {
            var panel = new FlowLayoutPanel { AutoSize = true, MaximumSize = new Size(530, 0), Margin = new Padding(0) };
            panel.Controls.AddRange(butonlar);
            return panel;
        }

        private static void Buton(Button buton, string metin, EventHandler tiklama)
        {
            buton.Text = metin;
            buton.AutoSize = true;
            buton.Padding = new Padding(4, 2, 4, 2);
            buton.Click += tiklama;
        }

        private static void ListeHazirla(ListView liste, int yukseklik, params (string Baslik, int Genislik)[] sutunlar)
        {
            liste.View = View.Details;
            liste.FullRowSelect = true;
            liste.GridLines = true;
            liste.MultiSelect = false;
            liste.HideSelection = false;
            liste.Size = new Size(520, yukseklik);
            foreach (var (baslik, genislik) in sutunlar)
                liste.Columns.Add(baslik, genislik);
        }

        // ---------------- Model ----------------

        private void VarsayilanModeliYukle()
        {
            if (!File.Exists(varsayilanModelYolu))
            {
                ModelDurumunuGoster("Model bulunamadı — \"Modeli Eğit\" ile eğitin veya bir model yükleyin.", Color.DarkOrange);
                DurumYaz("Hazır. Henüz yüklü model yok.");
                return;
            }
            ModeliYukle(varsayilanModelYolu, sessiz: true);
        }

        private void ModelDosyasiSec()
        {
            using var dialog = new OpenFileDialog
            {
                Title = "ML.NET model dosyası seçin",
                Filter = "ML.NET modeli (*.zip)|*.zip|Tüm dosyalar (*.*)|*.*"
            };
            if (dialog.ShowDialog(this) == DialogResult.OK)
                ModeliYukle(dialog.FileName, sessiz: false);
        }

        private void ModeliYukle(string yol, bool sessiz)
        {
            try
            {
                Cursor = Cursors.WaitCursor;
                siniflandirici.ModeliYukle(yol);
                ModelDurumunuGoster($"✔ Model yüklü: {Path.GetFileName(yol)} — {siniflandirici.Siniflar.Count} sınıf ({string.Join(", ", siniflandirici.Siniflar.OrderBy(x => x))})",
                    Color.ForestGreen);
                DurumYaz("Model yüklendi: " + yol);
            }
            catch (Exception ex) when (ex is FileNotFoundException || ex is InvalidDataException || ex is IOException || ex is UnauthorizedAccessException)
            {
                ModelDurumunuGoster("✖ Model yüklenemedi.", Color.Firebrick);
                DurumYaz("Model yüklenemedi: " + ex.Message);
                if (!sessiz)
                    MessageBox.Show(this, ex.Message, "Model Yüklenemedi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private async Task ModeliEgitAsync()
        {
            string egitimKlasoru;
            string? testKlasoru = null;

            string? veriSeti = VeriSeti.VarsayilanKlasoruBul();
            if (veriSeti != null)
            {
                egitimKlasoru = Path.Combine(veriSeti, "egitim");
                testKlasoru = Path.Combine(veriSeti, "test");
            }
            else
            {
                using var dialog = new FolderBrowserDialog
                {
                    Description = "Eğitim klasörünü seçin (her alt klasör bir kategori olmalı)",
                    UseDescriptionForTitle = true
                };
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;
                egitimKlasoru = dialog.SelectedPath;
                string kardesTest = Path.Combine(Path.GetDirectoryName(egitimKlasoru) ?? "", "test");
                if (Directory.Exists(kardesTest))
                    testKlasoru = kardesTest;
            }

            DialogResult onay = MessageBox.Show(this,
                $"Model şu klasördeki görüntülerle eğitilecek:\n{egitimKlasoru}\n\n" +
                "Eğitim bilgisayara göre birkaç dakika sürebilir. İlk eğitimde önceden eğitilmiş MobileNetV2 modeli internetten indirilir.\n\nDevam edilsin mi?",
                "Modeli Eğit", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (onay != DialogResult.Yes)
                return;

            txtGunluk.Clear();
            IslemDurumu(true, belirsiz: true);
            DurumYaz("Model eğitiliyor...");
            var ilerleme = new Progress<string>(GunlugeYaz);

            try
            {
                EgitimSonucu sonuc = await Task.Run(() => egitici.Egit(egitimKlasoru, testKlasoru, varsayilanModelYolu, ilerleme));
                ModeliYukle(sonuc.ModelYolu, sessiz: false);

                string ozet = $"Eğitim tamamlandı ({sonuc.Sure.TotalSeconds:0} sn). {sonuc.EgitimGoruntuSayisi} eğitim görüntüsü, {sonuc.Siniflar.Count} sınıf.";
                if (sonuc.TestDogrulugu is double dogruluk)
                {
                    ozet += $"\nAyrı test kümesi ({sonuc.TestGoruntuSayisi} görüntü) doğruluğu: %{dogruluk * 100:0.0}";
                    foreach (var cift in sonuc.SinifDogruluklari)
                        ozet += $"\n   • {cift.Key}: %{cift.Value * 100:0.0}";
                }
                GunlugeYaz(ozet.Replace("\n", Environment.NewLine));
                DurumYaz("Eğitim tamamlandı.");
                MessageBox.Show(this, ozet, "Eğitim Tamamlandı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                // Eğitim; dosya, ağ (model indirme) ve TensorFlow kaynaklı çok çeşitli hatalar verebilir.
                // Uygulamanın kapanmaması için hepsi yakalanıp kullanıcıya gösterilir.
                GunlugeYaz("HATA: " + ex.Message);
                DurumYaz("Eğitim başarısız.");
                MessageBox.Show(this, "Model eğitilemedi:\n\n" + ex.Message, "Eğitim Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                IslemDurumu(false);
            }
        }

        // ---------------- Tek görüntü ----------------

        private void GoruntuSec()
        {
            using var dialog = new OpenFileDialog
            {
                Title = "Sınıflandırılacak görüntüyü seçin",
                Filter = "Görüntüler (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp|Tüm dosyalar (*.*)|*.*"
            };
            string? test = TestKlasoru();
            if (test != null)
                dialog.InitialDirectory = test;
            if (dialog.ShowDialog(this) == DialogResult.OK)
                GoruntuyuTahminEt(dialog.FileName);
        }

        private void GoruntuyuTahminEt(string yol)
        {
            if (!ModelVarMi())
                return;

            try
            {
                GoruntuSiniflandirici.GoruntuyuDogrula(yol);
                GoruntuyuGoster(yol);
                TahminSonucu sonuc = siniflandirici.TahminEt(yol);
                TahminiGoster(sonuc);
                DurumYaz($"{sonuc.DosyaAdi} → {sonuc.TahminEdilen} (%{sonuc.Guven * 100:0.0})");
            }
            catch (Exception ex) when (ex is FileNotFoundException || ex is InvalidDataException || ex is InvalidOperationException || ex is IOException)
            {
                lblTahmin.Text = "Tahmin: —";
                lblTahmin.ForeColor = Color.Firebrick;
                lvSkorlar.Items.Clear();
                DurumYaz("Tahmin yapılamadı: " + ex.Message);
                MessageBox.Show(this, ex.Message, "Görüntü Tahmin Edilemedi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void GoruntuyuGoster(string yol)
        {
            using (var akis = File.OpenRead(yol))
            using (var resim = Image.FromStream(akis))
            {
                Image? eski = pbGoruntu.Image;
                pbGoruntu.Image = new Bitmap(resim);
                eski?.Dispose();
            }
            lblDosya.Text = Path.GetFileName(yol);
        }

        private void TahminiGoster(TahminSonucu sonuc)
        {
            lblTahmin.Text = $"Tahmin: {sonuc.TahminEdilen}  (%{sonuc.Guven * 100:0.0})";
            lblTahmin.ForeColor = sonuc.Guven >= 0.8f ? Color.ForestGreen : sonuc.Guven >= 0.5f ? Color.DarkOrange : Color.Firebrick;

            lvSkorlar.BeginUpdate();
            lvSkorlar.Items.Clear();
            foreach (SinifSkoru skor in sonuc.Skorlar)
            {
                var satir = new ListViewItem(new[]
                {
                    skor.Sinif,
                    $"%{skor.Olasilik * 100:0.00}",
                    new string('█', (int)Math.Round(skor.Olasilik * 18))
                });
                if (skor.Sinif == sonuc.TahminEdilen)
                    satir.Font = new Font(lvSkorlar.Font, FontStyle.Bold);
                lvSkorlar.Items.Add(satir);
            }
            lvSkorlar.EndUpdate();
        }

        // ---------------- Toplu tahmin ----------------

        private async Task TopluTahminSecAsync()
        {
            if (!ModelVarMi())
                return;

            using var dialog = new FolderBrowserDialog
            {
                Description = "Tahmin edilecek görüntülerin bulunduğu klasörü seçin (alt klasör adları gerçek etiket olarak kullanılır)",
                UseDescriptionForTitle = true
            };
            string? test = TestKlasoru();
            if (test != null)
                dialog.InitialDirectory = test;
            if (dialog.ShowDialog(this) == DialogResult.OK)
                await KlasoruTahminEtAsync(dialog.SelectedPath);
        }

        private async Task KlasoruTahminEtAsync(string klasor)
        {
            if (!ModelVarMi())
                return;

            IslemDurumu(true, belirsiz: false);
            DurumYaz("Toplu tahmin yapılıyor: " + klasor);
            var ilerleme = new Progress<int>(yuzde => pbIslem.Value = Math.Clamp(yuzde, 0, 100));
            try
            {
                topluSonuclar = await Task.Run(() => siniflandirici.KlasordekileriTahminEt(klasor, altKlasorlerDahil: true, ilerleme));
                TopluSonuclariGoster(klasor);
            }
            catch (Exception ex) when (ex is DirectoryNotFoundException || ex is IOException || ex is UnauthorizedAccessException || ex is InvalidOperationException)
            {
                DurumYaz("Toplu tahmin yapılamadı: " + ex.Message);
                MessageBox.Show(this, ex.Message, "Toplu Tahmin Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                IslemDurumu(false);
            }
        }

        private void TopluSonuclariGoster(string klasor)
        {
            lvToplu.BeginUpdate();
            lvToplu.Items.Clear();
            foreach (TahminSonucu s in topluSonuclar)
            {
                var satir = new ListViewItem(new[]
                {
                    s.DosyaAdi,
                    s.TahminEdilen,
                    $"%{s.Guven * 100:0.0}",
                    s.GercekEtiket ?? "—",
                    s.DogruMu switch { true => "✔ Doğru", false => "✖ Yanlış", null => "" }
                }) { Tag = s };
                if (s.DogruMu == false)
                    satir.BackColor = Color.MistyRose;
                else if (s.DogruMu == true)
                    satir.BackColor = Color.Honeydew;
                lvToplu.Items.Add(satir);
            }
            lvToplu.EndUpdate();

            int etiketli = topluSonuclar.Count(s => s.DogruMu != null);
            int dogru = topluSonuclar.Count(s => s.DogruMu == true);
            string ozet = $"{topluSonuclar.Count} görüntü tahmin edildi ({Path.GetFileName(klasor)}).";
            if (etiketli > 0)
                ozet += $" Doğru: {dogru}/{etiketli} (%{dogru * 100.0 / etiketli:0.0})";
            lblToplu.Text = ozet;
            btnCsvKaydet.Enabled = topluSonuclar.Count > 0;
            DurumYaz(ozet);

            if (topluSonuclar.Count == 0)
                MessageBox.Show(this, "Klasörde tahmin edilebilecek görüntü bulunamadı.", "Toplu Tahmin", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void LvToplu_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (lvToplu.SelectedItems.Count == 0 || lvToplu.SelectedItems[0].Tag is not TahminSonucu s)
                return;
            try
            {
                GoruntuyuGoster(s.DosyaYolu);
                TahminiGoster(s);
            }
            catch (Exception ex) when (ex is IOException || ex is ArgumentException || ex is UnauthorizedAccessException)
            {
                DurumYaz("Görüntü gösterilemedi: " + ex.Message);
            }
        }

        private void CsvKaydet()
        {
            if (topluSonuclar.Count == 0)
                return;

            using var dialog = new SaveFileDialog
            {
                Filter = "CSV dosyası (*.csv)|*.csv",
                FileName = $"tahmin_sonuclari_{DateTime.Now:yyyyMMdd_HHmm}.csv"
            };
            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            try
            {
                SonucKaydedici.CsvKaydet(dialog.FileName, topluSonuclar, siniflandirici.Siniflar);
                DurumYaz("Sonuçlar kaydedildi: " + dialog.FileName);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                MessageBox.Show(this, ex.Message, "Kayıt Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ---------------- Sürükle-bırak ----------------

        private void Form_DragEnter(object? sender, DragEventArgs e)
        {
            e.Effect = e.Data?.GetDataPresent(DataFormats.FileDrop) == true ? DragDropEffects.Copy : DragDropEffects.None;
        }

        private async void Form_DragDrop(object? sender, DragEventArgs e)
        {
            if (e.Data?.GetData(DataFormats.FileDrop) is not string[] yollar || yollar.Length == 0)
                return;
            if (Directory.Exists(yollar[0]))
                await KlasoruTahminEtAsync(yollar[0]);
            else
                GoruntuyuTahminEt(yollar[0]);
        }

        // ---------------- Yardımcılar ----------------

        private bool ModelVarMi()
        {
            if (siniflandirici.ModelYuklu)
                return true;
            MessageBox.Show(this, "Önce bir model yükleyin veya \"Modeli Eğit\" ile yeni bir model eğitin.", "Model Yok",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        private static string? TestKlasoru()
        {
            string? veriSeti = VeriSeti.VarsayilanKlasoruBul();
            if (veriSeti == null)
                return null;
            string test = Path.Combine(veriSeti, "test");
            return Directory.Exists(test) ? test : null;
        }

        private void IslemDurumu(bool calisiyor, bool belirsiz = false)
        {
            btnEgit.Enabled = btnModelYukle.Enabled = btnGoruntuSec.Enabled = btnTopluTahmin.Enabled = !calisiyor;
            btnCsvKaydet.Enabled = !calisiyor && topluSonuclar.Count > 0;
            AllowDrop = !calisiyor;
            pbIslem.Visible = calisiyor;
            pbIslem.Style = belirsiz ? ProgressBarStyle.Marquee : ProgressBarStyle.Continuous;
            pbIslem.Value = 0;
            Cursor = calisiyor ? Cursors.AppStarting : Cursors.Default;
        }

        private void ModelDurumunuGoster(string metin, Color renk)
        {
            lblModel.Text = metin;
            lblModel.ForeColor = renk;
        }

        private void GunlugeYaz(string metin)
        {
            txtGunluk.AppendText($"[{DateTime.Now:HH:mm:ss}] {metin}{Environment.NewLine}");
        }

        private void DurumYaz(string metin)
        {
            lblDurum.Text = $"{DateTime.Now:HH:mm:ss}  {metin}";
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            pbGoruntu.Image?.Dispose();
            base.OnFormClosed(e);
        }
    }
}
