using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace CutePlanner
{
    public partial class Form1
    {
        private const string UygulamaSurumu = "1.0.0";
        private const string GelistiriciEposta = "berfkartal34@gmail.com";

        private static string OzelGunMetni(OzelGun x)
        {
            string tur = x.Tur == GunTuru.Resmi ? "Resmî" : (x.Tur == GunTuru.Dini ? "Dini" : "Özel");
            string ek = x.Tatil ? " tatil" : (x.YarimGun ? " (yarım gün)" : " gün");
            return tur + ek + " · " + x.Ad + (x.Tahmini ? " (tahmini)" : "");
        }

        private static string TeknikBilgi()
        {
            return "CutePlanner " + UygulamaSurumu + "  ·  " + RuntimeInformation.FrameworkDescription + "  ·  " + RuntimeInformation.OSDescription;
        }

        private void PanoyaKopyala(string metin, Dugme dugme, string normalMetin)
        {
            try
            {
                Clipboard.SetText(metin);
                dugme.Text = "Kopyalandı ✓";
                System.Windows.Forms.Timer zamanlayici = new System.Windows.Forms.Timer { Interval = 1500 };
                zamanlayici.Tick += (s, e) =>
                {
                    zamanlayici.Stop();
                    zamanlayici.Dispose();
                    if (!dugme.IsDisposed) dugme.Text = normalMetin;
                };
                zamanlayici.Start();
            }
            catch (ExternalException)
            {
                MessageBox.Show(this, "Panoya kopyalanamadı.", "CutePlanner");
            }
        }

        private void EpostaAc(string konu, string govde)
        {
            try
            {
                string adres = "mailto:" + GelistiriciEposta + "?subject=" + Uri.EscapeDataString(konu) + "&body=" + Uri.EscapeDataString(govde);
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName = adres, UseShellExecute = true });
            }
            catch (Exception)
            {
                try { Clipboard.SetText(GelistiriciEposta); } catch (ExternalException) { }
                MessageBox.Show(this,
                    "E-posta uygulaması açılamadı. Adres panoya kopyalandı:\n" + GelistiriciEposta,
                    "CutePlanner");
            }
        }

        private Dugme HakkindaDugme(string metin, string ikon, DugmeStili stil, int genislik, Action tikla)
        {
            Dugme d = new Dugme
            {
                Text = metin,
                Ikon = ikon,
                Stil = stil,
                Size = new Size(P(genislik), P(44)),
                Yaricap = 14,
                Kalin = stil == DugmeStili.Birincil
            };
            d.Click += (s, e) => tikla();
            return d;
        }

        private Control HakkindaKarti(string baslik, string metin, params Dugme[] dugmeler)
        {
            TemaPaleti t = Tema.Guncel;
            int w = P(780);

            TamponluPanel kart = new TamponluPanel { Width = w, BackColor = t.Yuzey, Margin = new Padding(0, 0, 0, P(14)) };
            Label b = Etiket(baslik, 12f, true, t.Metin, t.Yuzey);
            b.Location = new Point(P(22), P(18));
            Label m = Etiket(metin, 10.5f, false, t.SolukMetin, t.Yuzey);
            m.MaximumSize = new Size(w - P(44), 0);
            m.Location = new Point(P(22), P(52));
            kart.Controls.Add(b);
            kart.Controls.Add(m);

            int y = m.Top + m.PreferredHeight + P(14);
            if (dugmeler.Length > 0)
            {
                int x = P(22);
                foreach (Dugme d in dugmeler)
                {
                    d.Location = new Point(x, y);
                    kart.Controls.Add(d);
                    x += d.Width + P(10);
                }
                y += dugmeler[0].Height + P(4);
            }
            kart.Height = y + P(18);

            kart.Paint += (s, e) =>
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(t.Zemin);
                RectangleF r = new RectangleF(0.5f, 0.5f, kart.Width - 2f, kart.Height - 2f);
                using (GraphicsPath yol = SayfaCizici.YuvarlakYol(r, P(16)))
                {
                    using (SolidBrush fb = new SolidBrush(t.Yuzey)) g.FillPath(fb, yol);
                    using (Pen p = new Pen(t.Kenar, 1.2f)) g.DrawPath(p, yol);
                }
            };
            return kart;
        }

        private void HakkindaSayfasi(Panel hedef)
        {
            TemaPaleti t = Tema.Guncel;

            FlowLayoutPanel akis = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = t.Zemin
            };

            // Başlık alanı
            Panel ust = new TamponluPanel { Size = new Size(P(780), P(104)), BackColor = t.Zemin, Margin = new Padding(0, 0, 0, P(8)) };
            ust.Paint += (s, e) =>
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                RectangleF kare = new RectangleF(P(4), P(14), P(72), P(72));
                using (GraphicsPath yol = SayfaCizici.YuvarlakYol(kare, P(20)))
                using (SolidBrush b = new SolidBrush(t.Vurgu))
                {
                    g.FillPath(b, yol);
                }
                Ikonlar.Ciz(g, "sticker", RectangleF.Inflate(kare, -P(18), -P(18)), Tema.UstundeMetin(t.Vurgu), 2.2f);
                TextRenderer.DrawText(g, "CutePlanner", Fontlar.Pt("Segoe UI", 22f, FontStyle.Bold),
                    new Rectangle(P(92), P(12), P(600), P(44)), t.Metin, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, "Sürüm " + UygulamaSurumu + "  ·  Kişiselleştirilebilir dijital ajanda",
                    Fontlar.Pt("Segoe UI", 10.5f), new Rectangle(P(94), P(58), P(640), P(28)), t.SolukMetin,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            };
            akis.Controls.Add(ust);

            akis.Controls.Add(HakkindaKarti(
                "Uygulama hakkında",
                "CutePlanner, Windows için geliştirilmiş sade ve kişiselleştirilebilir bir dijital ajandadır. " +
                "Kapağını kendin tasarlayabilir, sayfalara yazı, fotoğraf, sticker ve çizim ekleyebilir, hazır şablonlarla " +
                "haftalık, günlük ve aylık planlar yapabilirsin. Takvimde resmî tatiller, bayramlar ve özel günler görünür; " +
                "hedeflerini ve hatırlatıcılarını da tek yerden takip edebilirsin."));

            akis.Controls.Add(HakkindaKarti(
                "Geliştirici",
                "Merhaba! Ben Yönetim Bilişim Sistemleri (YBS) bölümü 3. sınıf öğrencisiyim. CutePlanner'ı masaüstü yazılım " +
                "geliştirme, kullanıcı deneyimi ve veri yönetimi konularında kendimi geliştirmek için hazırladım. " +
                "Proje bir öğrenci çalışmasıdır ve düzenli olarak geliştirilmektedir; geri bildirimlerin onu daha iyi hâle getirmeme yardım eder.\r\n\r\n" +
                "İletişim: " + GelistiriciEposta));

            Dugme btnGonder = HakkindaDugme("E-posta gönder", "kalem", DugmeStili.Birincil, 190, () =>
                EpostaAc("CutePlanner geri bildirimi",
                    "Merhaba,\r\n\r\n(İstek, öneri ya da görüşünü buraya yazabilirsin)\r\n\r\n---\r\n" + TeknikBilgi()));
            Dugme btnHata = HakkindaDugme("Hata bildir", "bilgi", DugmeStili.Ikincil, 160, () =>
                EpostaAc("CutePlanner hata bildirimi",
                    "Merhaba,\r\n\r\nNe yapıyordum:\r\n\r\nNe oldu:\r\n\r\nNe olmasını bekliyordum:\r\n\r\n(Mümkünse ekran görüntüsü ekle)\r\n\r\n---\r\n" + TeknikBilgi()));
            Dugme btnAdres = HakkindaDugme("Adresi kopyala", "kopya", DugmeStili.Ikincil, 180, () => { });
            btnAdres.Click += (s, e) => PanoyaKopyala(GelistiriciEposta, btnAdres, "Adresi kopyala");

            akis.Controls.Add(HakkindaKarti(
                "İstek, öneri ve şikayetler",
                "Bir hata mı buldun, yeni bir özellik mi istiyorsun ya da sadece fikrini mi paylaşmak istiyorsun? " +
                "Aşağıdaki düğmelerle bana e-posta gönderebilirsin. Hata bildirirken ne yaptığını kısaca anlatman " +
                "ve varsa ekran görüntüsü eklemen sorunu bulmamı çok kolaylaştırır.",
                btnGonder, btnHata, btnAdres));

            Dugme btnKlasor = HakkindaDugme("Veri klasörünü aç", "klasor", DugmeStili.Ikincil, 200, () =>
            {
                try
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName = Depo.Klasor, UseShellExecute = true });
                }
                catch (Exception) { }
            });
            akis.Controls.Add(HakkindaKarti(
                "Gizlilik ve veriler",
                "Tüm ajandaların, notların, hedeflerin ve görsellerin yalnızca bu bilgisayarda saklanır; hiçbir sunucuya gönderilmez. " +
                "Ayarlar bölümünden yedek alabilir ve istediğin zaman geri yükleyebilirsin.",
                btnKlasor));

            akis.Controls.Add(HakkindaKarti(
                "Takvim verileri",
                "Resmî tatiller ve özel günler ülkemizin resmî takvimine göre eklenmiştir. 2026 ve 2027 yılları için dini günler " +
                "Diyanet takviminden alınmıştır. Diyanet takvimi henüz yayımlanmamış yıllarda dini günler hicri takvimden hesaplanır " +
                "ve ±1 gün farklı olabilir; bu günler “tahmini” olarak işaretlenir."));

            Dugme btnSurum = HakkindaDugme("Sürüm bilgisini kopyala", "kopya", DugmeStili.Ikincil, 230, () => { });
            btnSurum.Click += (s, e) => PanoyaKopyala(TeknikBilgi(), btnSurum, "Sürüm bilgisini kopyala");
            akis.Controls.Add(HakkindaKarti("Teknik bilgi", TeknikBilgi(), btnSurum));

            hedef.Controls.Add(akis);
        }
    }
}
