# CutePlanner

Windows için geliştirilmiş sade ve kişiselleştirilebilir bir **dijital ajanda** uygulaması.
Kapağını kendin tasarla, sayfalara yazı / fotoğraf / sticker / çizim ekle, hazır şablonlarla planlarını yap.

> Bu proje bir öğrenci çalışmasıdır (Yönetim Bilişim Sistemleri, 3. sınıf) ve düzenli olarak geliştirilmektedir.

## Özellikler

- **Ajanda tasarımı:** Kapak ve sınırsız sayfa. Her sayfada yazı, fotoğraf, sticker ve serbest çizim.
- **Yazı düzenleme:** Doğrudan sayfanın üzerinde yazma (arka plan ve şablon görünür), yazı tipi / boyut / renk / hizalama.
- **Çizim araçları:** Kalem, fosforlu, silgi, şekiller, renk ve kalınlık ayarı, geri al / yinele.
- **14 hazır şablon:** Haftalık, günlük, aylık takvim, yapılacaklar, hedefler, alışkanlık, yemek planı, bütçe,
  ruh hali, minnet günlüğü, ders programı, öncelik matrisi, alışveriş, Cornell not.
- **Sayfa desenleri:** Boş, çizgili, kareli, noktalı.
- **Takvim:** Hatırlatıcılar, resmî tatiller, bayramlar, kandiller ve özel günler (Diyanet takvimi: 2026–2027).
- **Hedefler:** Basit yapılacaklar listesi ve ilerleme çubuğu.
- **Sticker paketleri:** Kendi sticker paketlerini oluştur ve düzenleyicide kullan.
- **Temalar:** Toz pembe, lavanta, nane, krem, bulut mavisi, gece ve sisteme uyumlu sade tema.
- **Ayarlar:** Otomatik kaydet, yedek alma / geri yükleme, haftanın ilk günü ve daha fazlası.

Tüm veriler yalnızca kendi bilgisayarında (`%AppData%\CutePlanner`) saklanır.

## Kurulum

Gereksinimler: Windows 10/11, Visual Studio 2022+ ve .NET 10 SDK (Windows Forms).

1. Depoyu klonla: `git clone https://github.com/<kullanici-adi>/CutePlanner.git`
2. `CutePlanner.sln` dosyasını Visual Studio ile aç.
3. **Build → Rebuild Solution**, ardından `F5` ile çalıştır.

## Klavye kısayolları

| Kısayol | İşlev |
| --- | --- |
| Ctrl+S | Kaydet |
| Ctrl+Z / Ctrl+Y | Geri al / Yinele |
| PageUp / PageDown | Önceki / sonraki sayfa |
| Ctrl + + / Ctrl + - | Yakınlaştır / uzaklaştır |
| Delete, Ctrl+D | Seçili öğeyi sil / çoğalt |
| Çift tıklama | Yazıyı düzenle |

## Proje yapısı

| Dosya | Görevi |
| --- | --- |
| `Modeller.cs` | Veri modelleri ve JSON ile kaydetme |
| `Tema.cs` | Tema paletleri |
| `ResmiGunler.cs` | Resmî tatil, dini gün ve özel günler |
| `SayfaCizici.cs` | Sayfa, şablon, sticker ve çizim çizimi |
| `SayfaTuvali.cs` | Düzenleme tuvali (seçme, taşıma, yazı, çizim) |
| `OzelKontroller.cs` | Özel butonlar, kaydırıcılar, kartlar |
| `Form1*.cs` | Ana pencere, bölümler, düzenleyici, hakkında |
<img width="2880" height="1920" alt="Ekran Görüntüsü (527)" src="https://github.com/user-attachments/assets/b6b921f9-a760-4d7b-86e2-8d00988a5159" />


## Geri bildirim

İstek, öneri ve hata bildirimleri için: **berfkartal34@gmail.com**

## Lisans

MIT. Ayrıntılar için `LICENSE` dosyasına bak.
