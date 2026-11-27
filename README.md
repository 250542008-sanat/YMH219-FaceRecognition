# YMH219-FaceRecognition

Kısa Açıklama: C# Windows Forms ve OpenCV (`OpenCvSharp4`) kütüphanesi kullanılarak geliştirilmiş; fotoğraf ve kamera üzerinden Haar Cascade algoritması ile yüz tespiti yapan, tespit edilen yüzleri kaydedip histogram korelasyonu ile tanıyan masaüstü uygulaması.

## Kullanılan Teknolojiler

- C# / .NET 9.0 Windows Forms (`x64`)
- OpenCvSharp4 & OpenCvSharp4.runtime.win (NuGet Paketleri)
- Haar Cascade (`haarcascade_frontalface_default.xml`) & Histogram Karşılaştırma (`Cv2.CompareHist`)

## Kurulum ve Çalıştırma Adımları

1. Bu depoyu yerel bilgisayarınıza klonlayın:
   `git clone https://github.com/250542008-sanat/YMh219-FaceRecognition.git`
2. Proje klasöründeki `NTP_FaceRecognition.csproj` dosyasını Visual Studio ile açın.
3. Üst araç çubuğundan çözüm platformunun **x64** olarak seçili olduğundan ve NuGet paketlerinin (`OpenCvSharp4`, `OpenCvSharp4.runtime.win`) yüklendiğinden emin olun.
4. Uygulamayı başlatın (`F5`); ilk çalıştırmada yüz tespit modeli (`haarcascade_frontalface_default.xml`) otomatik olarak indirilecektir.
5. **Fotoğraf Yükle** butonunu kullanarak bir görsel seçin; sağ paneldeki **Kişi Adı** alanına isim yazıp **Tespit Edilen Yüzü Kaydet** butonu ile tanıma listesine kişi ekleyin.

## Uygulamanın Temel Özellikleri

- **Otomatik Model Yapılandırması:** Haar Cascade yüz algılama modelini ilk açılışta otomatik indirip belleğe yükleme.
- **Fotoğraftan Yüz Tespiti:** `Cv2.ImDecode` ile Türkçe karakter içeren dosya yollarında dahi sorunsuz görsel okuma ve çok aşamalı ölçekleme (`DetectMultiScale`) ile yüz tespiti.
- **Yüz Kayıt ve Tanıma:** Tespit edilen yüz bölgesinin gri tonlamalı ve histogram eşitlenmiş (`EqualizeHist`) özellik dağılımını çıkararak `Cv2.CompareHist` yöntemiyle kayıtlı kişilerle eşleştirme ve benzerlik yüzdesi (`%`) gösterimi.
- **Canlı Kamera Desteği:** Sistemde erişilebilir bir kamera bulunduğunda `VideoCapture` ve `Timer` ile gerçek zamanlı görüntü işleme.

## Ekran Görüntüleri

<img width="1271" height="748" alt="Ekran Resmi 2026-11-25 16 43 03" src="https://github.com/user-attachments/assets/6a49463f-550a-48ef-a59e-90679be204c9" />
<img width="1461" height="901" alt="Ekran Resmi 2026-11-25 16 40 47" src="https://github.com/user-attachments/assets/77d65e27-da89-41ef-a7a9-61587ddc89ec" />


## Bilinen Sınırlamalar / Geliştirme Notları

- `OpenCvSharp4.runtime.win` yerel bağımlılıkları nedeniyle projenin **x64** platform yapılandırmasında derlenmesi gerekmektedir.
- Kamera donanımının paylaşılmadığı sanal makine ortamlarında canlı kamera yerine **Fotoğraf Yükle** modu üzerinden test edilmektedir.
- Histogram tabanlı yüz tanıma yöntemi aydınlatma ve açı değişimlerine duyarlıdır.

## Geliştirici

Ad-Soyad: Mustafa Şahingöz  
Öğrenci Numarası: 250542008
