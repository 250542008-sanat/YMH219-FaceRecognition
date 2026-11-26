using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows.Forms;
using OpenCvSharp;

// System.Drawing ve OpenCvSharp isim çakýþmalarýný önlemek için takma adlar
using DrawingPoint = System.Drawing.Point;
using DrawingSize = System.Drawing.Size;
using CvSize = OpenCvSharp.Size;
using CvRect = OpenCvSharp.Rect;

namespace NTP_FaceRecognition
{
    public partial class Form1 : Form
    {
        // Arayüz elemanlarý
        private PictureBox picGoruntu = null!;
        private Button btnResimYukle = null!;
        private Button btnKamera = null!;
        private TextBox txtKisiAdi = null!;
        private Button btnYuzKaydet = null!;
        private ListBox lstKayitliYuzler = null!;
        private Label lblDurum = null!;

        // OpenCV nesneleri
        private CascadeClassifier? yuzAlgilayici;
        private VideoCapture? kamera;
        private System.Windows.Forms.Timer kameraZamanlayici = null!;
        private bool kameraAcik = false;

        // Son yüklenen/yakalanan kare ve tespit edilen ilk yüz
        private Mat? aktifKare;
        private CvRect? sonTespitEdilenYuz;

        // Kayýtlý yüz veritabaný (Ad -> Normalize Histogram)
        private readonly Dictionary<string, Mat> kayitliYuzler = new Dictionary<string, Mat>();
        private readonly string cascadeDosyaYolu = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "haarcascade_frontalface_default.xml");

        public Form1()
        {
            InitializeComponent();
            ArayuzuKur();
            this.Load += async (s, e) => await ModeliHazirlaAsync();
        }

        private void ArayuzuKur()
        {
            this.Text = "YMH219 - FaceRecognition (Yüz Tespit & Tanýma)";
            this.ClientSize = new DrawingSize(820, 560);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormClosing += Form1_FormClosing;

            // Sol: Görüntü Alaný
            picGoruntu = new PictureBox()
            {
                Location = new DrawingPoint(15, 15),
                Size = new DrawingSize(540, 490),
                BorderStyle = BorderStyle.FixedSingle,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.FromArgb(30, 30, 35)
            };

            // Sað Panel: Kontroller
            btnResimYukle = new Button() { Text = "Fotoðraf Yükle", Location = new DrawingPoint(570, 15), Size = new DrawingSize(235, 36), Enabled = false };
            btnResimYukle.Click += BtnResimYukle_Click;

            btnKamera = new Button() { Text = "Kamerayý Baþlat", Location = new DrawingPoint(570, 60), Size = new DrawingSize(235, 36), Enabled = false };
            btnKamera.Click += BtnKamera_Click;

            GroupBox grpKayit = new GroupBox() { Text = "Yüz Kayýt (Tanýma Ýçin)", Location = new DrawingPoint(570, 110), Size = new DrawingSize(235, 115) };
            Label lblAd = new Label() { Text = "Kiþi Adý:", Location = new DrawingPoint(12, 24), AutoSize = true };
            txtKisiAdi = new TextBox() { Location = new DrawingPoint(12, 44), Size = new DrawingSize(210, 25), PlaceholderText = "Örn: Mustafa" };
            btnYuzKaydet = new Button() { Text = "Tespit Edilen Yüzü Kaydet", Location = new DrawingPoint(12, 76), Size = new DrawingSize(210, 28), Enabled = false };
            btnYuzKaydet.Click += BtnYuzKaydet_Click;
            grpKayit.Controls.AddRange(new Control[] { lblAd, txtKisiAdi, btnYuzKaydet });

            Label lblListe = new Label() { Text = "Kayýtlý Kiþiler:", Location = new DrawingPoint(570, 238), AutoSize = true, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
            lstKayitliYuzler = new ListBox() { Location = new DrawingPoint(570, 260), Size = new DrawingSize(235, 245) };

            // Alt: Durum Çubuðu
            lblDurum = new Label() { Text = "Durum: Yüz tespit modeli hazýrlanýyor...", Location = new DrawingPoint(15, 520), ForeColor = Color.DarkOrange, AutoSize = true, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };

            kameraZamanlayici = new System.Windows.Forms.Timer() { Interval = 45 };
            kameraZamanlayici.Tick += KameraZamanlayici_Tick;

            this.Controls.AddRange(new Control[]
            {
                picGoruntu, btnResimYukle, btnKamera, grpKayit, lblListe, lstKayitliYuzler, lblDurum
            });
        }

        // Haar Cascade XML dosyasýný yoksa otomatik indirir ve yükler
        private async Task ModeliHazirlaAsync()
        {
            try
            {
                if (!File.Exists(cascadeDosyaYolu))
                {
                    DurumGuncelle("Durum: Haar Cascade modeli indiriliyor...", Color.DarkOrange);
                    using HttpClient http = new HttpClient();
                    string url = "https://raw.githubusercontent.com/opencv/opencv/master/data/haarcascades/haarcascade_frontalface_default.xml";
                    byte[] xmlVerisi = await http.GetByteArrayAsync(url);
                    await File.WriteAllBytesAsync(cascadeDosyaYolu, xmlVerisi);
                }

                yuzAlgilayici = new CascadeClassifier(cascadeDosyaYolu);
                btnResimYukle.Enabled = true;
                btnKamera.Enabled = true;
                btnYuzKaydet.Enabled = true;
                DurumGuncelle("Durum: Hazýr. Fotoðraf yükleyin veya kamerayý baþlatýn.", Color.DarkGreen);
            }
            catch (Exception ex)
            {
                DurumGuncelle("Model hatasý: " + ex.Message, Color.Red);
                MessageBox.Show("Haar Cascade modeli yüklenemedi:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // FOTOÐRAF YÜKLEME (Türkçe karakterli dosya yollarýný sorunsuz okur)
        private void BtnResimYukle_Click(object? sender, EventArgs e)
        {
            if (kameraAcik) KamerayiDurdur();

            using OpenFileDialog ofd = new OpenFileDialog()
            {
                Title = "Yüz Tespiti Ýçin Fotoðraf Seç",
                Filter = "Resim Dosyalarý (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp"
            };

            if (ofd.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    aktifKare?.Dispose();
                    byte[] resimVerisi = File.ReadAllBytes(ofd.FileName);
                    aktifKare = Cv2.ImDecode(resimVerisi, ImreadModes.Color);

                    if (aktifKare.Empty())
                    {
                        MessageBox.Show("Görsel okunamadý.", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }

                    KareyiIsleVeGoster(aktifKare);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Fotoðraf iþleme hatasý:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        // KAMERA BAÞLAT / DURDUR
        private void BtnKamera_Click(object? sender, EventArgs e)
        {
            if (kameraAcik)
            {
                KamerayiDurdur();
                return;
            }

            try
            {
                kamera = new VideoCapture(0);
                if (!kamera.IsOpened())
                {
                    kamera.Dispose();
                    kamera = null;
                    MessageBox.Show("Kamera bulunamadý veya eriþilemedi.\nFotoðraf Yükle butonunu kullanarak test edebilirsiniz.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                kameraAcik = true;
                btnKamera.Text = "Kamerayý Durdur";
                kameraZamanlayici.Start();
                DurumGuncelle("Durum: Kamera aktif, yüz aranýyor...", Color.DarkBlue);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Kamera baþlatýlamadý:\n" + ex.Message, "Uyarý", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void KamerayiDurdur()
        {
            kameraZamanlayici.Stop();
            kameraAcik = false;
            kamera?.Release();
            kamera?.Dispose();
            kamera = null;
            btnKamera.Text = "Kamerayý Baþlat";
            DurumGuncelle("Durum: Kamera durduruldu.", Color.DarkBlue);
        }

        private void KameraZamanlayici_Tick(object? sender, EventArgs e)
        {
            if (kamera == null || !kamera.IsOpened()) return;

            Mat yeniKare = new Mat();
            if (kamera.Read(yeniKare) && !yeniKare.Empty())
            {
                aktifKare?.Dispose();
                aktifKare = yeniKare;
                KareyiIsleVeGoster(aktifKare);
            }
            else
            {
                yeniKare.Dispose();
            }
        }

        // YÜZ TESPÝTÝ VE TANIMA (Geliþtirilmiþ hassasiyet)
        private void KareyiIsleVeGoster(Mat kare)
        {
            if (yuzAlgilayici == null) return;

            using Mat gri = new Mat();
            Cv2.CvtColor(kare, gri, ColorConversionCodes.BGR2GRAY);

            CvRect[] yuzler = yuzAlgilayici.DetectMultiScale(
                image: gri,
                scaleFactor: 1.08,
                minNeighbors: 3,
                flags: HaarDetectionTypes.ScaleImage,
                minSize: new CvSize(50, 50)
            );

            if (yuzler.Length == 0)
            {
                yuzler = yuzAlgilayici.DetectMultiScale(
                    image: gri,
                    scaleFactor: 1.05,
                    minNeighbors: 2,
                    flags: HaarDetectionTypes.ScaleImage,
                    minSize: new CvSize(40, 40)
                );
            }

            sonTespitEdilenYuz = yuzler.Length > 0 ? yuzler[0] : null;

            Bitmap bmp;
            using (MemoryStream ms = new MemoryStream(kare.ToBytes(".bmp")))
            using (Bitmap gecici = new Bitmap(ms))
            {
                bmp = new Bitmap(gecici);
            }

            using (Graphics g = Graphics.FromImage(bmp))
            using (Pen yesilKalem = new Pen(Color.LimeGreen, 3))
            using (Font etiketFont = new Font("Segoe UI", 12, FontStyle.Bold))
            using (SolidBrush etiketArka = new SolidBrush(Color.FromArgb(190, 0, 120, 0)))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;

                foreach (CvRect yuz in yuzler)
                {
                    g.DrawRectangle(yesilKalem, yuz.X, yuz.Y, yuz.Width, yuz.Height);

                    string etiket = YuzTani(gri, yuz);
                    SizeF metinBoyut = g.MeasureString(etiket, etiketFont);
                    float yKonum = Math.Max(0, yuz.Y - metinBoyut.Height - 4);

                    g.FillRectangle(etiketArka, yuz.X, yKonum, metinBoyut.Width + 6, metinBoyut.Height + 2);
                    g.DrawString(etiket, etiketFont, Brushes.White, yuz.X + 3, yKonum + 1);
                }
            }

            Image? eskiResim = picGoruntu.Image;
            picGoruntu.Image = bmp;
            eskiResim?.Dispose();

            DurumGuncelle($"Durum: {yuzler.Length} yüz tespit edildi. (Kayýtlý kiþi: {kayitliYuzler.Count})", yuzler.Length > 0 ? Color.DarkGreen : Color.DarkOrange);
        }

        // YÜZ HÝSTOGRAMI ÇIKARMA
        private Mat YuzHistogramiHesapla(Mat griKare, CvRect yuzAlani)
        {
            using Mat kirpilmis = new Mat(griKare, yuzAlani);
            using Mat boyutlu = new Mat();
            Cv2.Resize(kirpilmis, boyutlu, new CvSize(150, 150));
            Cv2.EqualizeHist(boyutlu, boyutlu);

            Mat hist = new Mat();
            Cv2.CalcHist(
                images: new[] { boyutlu },
                channels: new[] { 0 },
                mask: null,
                hist: hist,
                dims: 1,
                histSize: new[] { 256 },
                ranges: new[] { new Rangef(0, 256) }
            );
            Cv2.Normalize(hist, hist, 0, 1, NormTypes.MinMax);
            return hist;
        }

        // KAYITLI YÜZLERLE KARÞILAÞTIRMA
        private string YuzTani(Mat griKare, CvRect yuzAlani)
        {
            if (kayitliYuzler.Count == 0)
                return "Yüz Tespit Edildi";

            using Mat hedefHist = YuzHistogramiHesapla(griKare, yuzAlani);
            string enIyiAd = "Bilinmeyen";
            double enIyiSkor = 0.0;

            foreach (var kayit in kayitliYuzler)
            {
                double benzerlik = Cv2.CompareHist(hedefHist, kayit.Value, HistCompMethods.Correl);
                if (benzerlik > enIyiSkor)
                {
                    enIyiSkor = benzerlik;
                    enIyiAd = kayit.Key;
                }
            }

            if (enIyiSkor >= 0.55)
                return $"{enIyiAd} (%{Math.Round(enIyiSkor * 100)})";

            return "Bilinmeyen";
        }

        // TESPÝT EDÝLEN YÜZÜ KAYDETME
        private void BtnYuzKaydet_Click(object? sender, EventArgs e)
        {
            string ad = txtKisiAdi.Text.Trim();
            if (string.IsNullOrEmpty(ad))
            {
                MessageBox.Show("Lütfen kaydedilecek kiþi adýný girin.", "Uyarý", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (aktifKare == null || sonTespitEdilenYuz == null)
            {
                MessageBox.Show("Önce yüz içeren bir fotoðraf yükleyin veya kamerada yüz gösterin.", "Uyarý", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using Mat gri = new Mat();
            Cv2.CvtColor(aktifKare, gri, ColorConversionCodes.BGR2GRAY);
            Mat hist = YuzHistogramiHesapla(gri, sonTespitEdilenYuz.Value);

            if (kayitliYuzler.ContainsKey(ad))
                kayitliYuzler[ad].Dispose();

            kayitliYuzler[ad] = hist;

            if (!lstKayitliYuzler.Items.Contains(ad))
                lstKayitliYuzler.Items.Add(ad);

            txtKisiAdi.Clear();
            KareyiIsleVeGoster(aktifKare);
            MessageBox.Show($"'{ad}' baþarýyla kaydedildi ve tanýma listesine eklendi!", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void DurumGuncelle(string mesaj, Color renk)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<string, Color>(DurumGuncelle), mesaj, renk);
                return;
            }
            lblDurum.Text = mesaj;
            lblDurum.ForeColor = renk;
        }

        private void Form1_FormClosing(object? sender, FormClosingEventArgs e)
        {
            KamerayiDurdur();
            aktifKare?.Dispose();
            yuzAlgilayici?.Dispose();
            foreach (var hist in kayitliYuzler.Values)
                hist.Dispose();
        }
    }
}