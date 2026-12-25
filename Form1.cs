using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Runtime.Intrinsics.Arm;
using System.Windows.Forms;

namespace CutePlanner
{
    public partial class Form1 : Form
    {
        private static readonly CultureInfo Tr = new CultureInfo("tr-TR");
        private readonly ToolTip ipucu = new ToolTip { InitialDelay = 400 };

        private Panel? kok;
        private Panel? yanMenu;
        private Panel? bolumAlani;
        private Label? lblBolumBasligi;
        private Label? lblBolumAlt;
        private readonly Dictionary<string, Dugme> menuDugmeleri = new Dictionary<string, Dugme>();
        private string aktifBolum = "ajandalar";
        private bool yanMenuAcik = true;
        private readonly Dictionary<string, Bitmap> onizlemeler = new Dictionary<string, Bitmap>();

        private static int P(int v) => Dpi.P(v);

        public Form1()
        {
            InitializeComponent();
            Dpi.Ol = DeviceDpi / 96f;

            Depo.Yukle();
            Tema.Uygula(Depo.Veri.Ayarlar);

            Text = "CutePlanner";
            MinimumSize = new Size(P(1060), P(700));

            // Eski tasarım denetimleri artık kullanılmıyor; yeni arayüz kodla kuruluyor.
            if (pnlUstBar != null) pnlUstBar.Visible = false;
            if (flpDefterRaf != null) flpDefterRaf.Visible = false;

            aktifBolum = Depo.Veri.Ayarlar.BaslangicSayfasi;
            AnaEkranOlustur();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!EditorKapanisaIzinVer()) e.Cancel = true;
            base.OnFormClosing(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);
            foreach (Bitmap b in onizlemeler.Values) b.Dispose();
            onizlemeler.Clear();
            SayfaCizici.GorselOnbellekTemizle();
            ipucu.Dispose();
        }

        // =====================================================================
        //  YARDIMCILAR
        // =====================================================================
        private Label Etiket(string metin, float pt, bool kalin, Color renk, Color zemin)
        {
            return new Label
            {
                Text = metin,
                AutoSize = true,
                Font = Fontlar.Pt("Segoe UI", pt, kalin ? FontStyle.Bold : FontStyle.Regular),
                ForeColor = renk,
                BackColor = zemin
            };
        }

        private TextBox GirisKutusu(float pt = 11f)
        {
            TemaPaleti t = Tema.Guncel;
            return new TextBox
            {
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = t.Yuzey,
                ForeColor = t.Metin,
                Font = Fontlar.Pt("Segoe UI", pt)
            };
        }

        private void KokleriTemizle()
        {
            if (kok != null)
            {
                Controls.Remove(kok);
                kok.Dispose();
                kok = null;
            }
            EditorKokunuTemizle();
        }

        private Bitmap Onizleme(Ajanda a, int g, int y)
        {
            string anahtar = a.Id + "|" + g;
            if (onizlemeler.TryGetValue(anahtar, out Bitmap? mevcut)) return mevcut;
            Bitmap yeni = SayfaCizici.Onizleme(a.Sayfalar[0], g, y);
            onizlemeler[anahtar] = yeni;
            return yeni;
        }

        private void OnizlemeleriSil(string id)
        {
            foreach (string k in onizlemeler.Keys.Where(x => x.StartsWith(id + "|")).ToList())
            {
                onizlemeler[k].Dispose();
                onizlemeler.Remove(k);
            }
        }

        private int BugunkuHatirlaticiSayisi()
        {
            string anahtar = DateTime.Today.ToString("yyyy-MM-dd");
            return Depo.Veri.Hatirlaticilar.TryGetValue(anahtar, out List<Hatirlatici>? l) ? l.Count(h => !h.Bitti) : 0;
        }

        // =====================================================================
        //  ANA EKRAN (YAN MENÜ + BÖLÜMLER)
        // =====================================================================
        private void AnaEkranOlustur()
        {
            KokleriTemizle();
            TemaPaleti t = Tema.Guncel;
            BackColor = t.Zemin;

            kok = new TamponluPanel { Dock = DockStyle.Fill, BackColor = t.Zemin };
            Panel icerik = new TamponluPanel { Dock = DockStyle.Fill, BackColor = t.Zemin };
            bolumAlani = new TamponluPanel
            {
                Dock = DockStyle.Fill,
                BackColor = t.Zemin,
                Padding = new Padding(P(28), P(4), P(28), P(20))
            };
            Panel ust = new TamponluPanel { Dock = DockStyle.Top, Height = P(88), BackColor = t.Zemin };

            Dugme btnMenu = new Dugme
            {
                Stil = DugmeStili.Hayalet,
                Ikon = "menu",
                Size = new Size(P(48), P(48)),
                Location = new Point(P(24), P(20)),
                Yaricap = 14
            };
            btnMenu.Click += (s, e) =>
            {
                yanMenuAcik = !yanMenuAcik;
                if (yanMenu != null) yanMenu.Visible = yanMenuAcik;
            };
            ipucu.SetToolTip(btnMenu, "Menüyü aç / kapat");

            lblBolumBasligi = Etiket("", 20f, true, t.Metin, t.Zemin);
            lblBolumBasligi.Location = new Point(P(88), P(12));
            lblBolumAlt = Etiket("", 10f, false, t.SolukMetin, t.Zemin);
            lblBolumAlt.Location = new Point(P(90), P(56));
            lblBolumAlt.Click += (s, e) =>
            {
                if (aktifBolum == "ajandalar" && Depo.Veri.Ayarlar.AcilistaHatirlat && BugunkuHatirlaticiSayisi() > 0)
                {
                    secilenGun = DateTime.Today;
                    takvimAy = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
                    aktifBolum = "takvim";
                    BolumuGoster();
                }
            };

            ust.Controls.AddRange(new Control[] { btnMenu, lblBolumBasligi, lblBolumAlt });

            icerik.Controls.Add(bolumAlani);
            icerik.Controls.Add(ust);

            yanMenu = YanMenuOlustur();
            kok.Controls.Add(icerik);
            kok.Controls.Add(yanMenu);
            Controls.Add(kok);
            kok.BringToFront();

            BolumuGoster();
        }

        private Panel YanMenuOlustur()
        {
            TemaPaleti t = Tema.Guncel;
            Panel menu = new TamponluPanel
            {
                Dock = DockStyle.Left,
                Width = P(268),
                BackColor = t.Yuzey,
                Visible = yanMenuAcik
            };
            menu.Paint += (s, e) =>
            {
                using (Pen p = new Pen(t.Kenar, 1.2f))
                {
                    e.Graphics.DrawLine(p, menu.Width - 1, 0, menu.Width - 1, menu.Height);
                }
            };

            Panel logo = new TamponluPanel { Location = new Point(0, 0), Size = new Size(P(268), P(92)), BackColor = t.Yuzey };
            logo.Paint += (s, e) =>
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                RectangleF kare = new RectangleF(P(24), P(26), P(40), P(40));
                using (GraphicsPath yol = SayfaCizici.YuvarlakYol(kare, P(12)))
                using (SolidBrush b = new SolidBrush(t.Vurgu))
                {
                    g.FillPath(b, yol);
                }
                Ikonlar.Ciz(g, "sticker", RectangleF.Inflate(kare, -P(9), -P(9)), Tema.UstundeMetin(t.Vurgu), 2f);
                TextRenderer.DrawText(g, "CutePlanner", Fontlar.Pt("Segoe UI", 15f, FontStyle.Bold),
                    new Rectangle(P(76), P(26), P(180), P(40)), t.Metin,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            };
            menu.Controls.Add(logo);

            (string Anahtar, string Ad, string Ikon)[] ogeler =
            {
                ("ajandalar", "Ajandalarım", "ajanda"),
                ("takvim", "Takvim", "takvim"),
                ("hedefler", "Hedefler", "hedef"),
                ("stickerlar", "Sticker'larım", "stickerPaket"),
                ("tema", "Tema", "tema"),
                ("ayarlar", "Ayarlar", "ayar"),
                ("hakkinda", "Hakkında", "bilgi")
            };

            menuDugmeleri.Clear();
            for (int i = 0; i < ogeler.Length; i++)
            {
                string anahtar = ogeler[i].Anahtar;
                Dugme d = new Dugme
                {
                    Stil = DugmeStili.Menu,
                    Text = ogeler[i].Ad,
                    Ikon = ogeler[i].Ikon,
                    Size = new Size(P(236), P(50)),
                    Location = new Point(P(16), P(104) + i * P(56)),
                    Yaricap = 14,
                    MetinPt = 11f,
                    Secili = anahtar == aktifBolum
                };
                d.Click += (s, e) =>
                {
                    aktifBolum = anahtar;
                    BolumuGoster();
                };
                menuDugmeleri[anahtar] = d;
                menu.Controls.Add(d);
            }

            return menu;
        }

        private void BolumuGoster()
        {
            if (bolumAlani == null || lblBolumBasligi == null || lblBolumAlt == null) return;
            TemaPaleti t = Tema.Guncel;

            foreach (KeyValuePair<string, Dugme> kv in menuDugmeleri) kv.Value.Secili = kv.Key == aktifBolum;

            while (bolumAlani.Controls.Count > 0) bolumAlani.Controls[0].Dispose();

            string baslik = "";
            string alt = "";
            switch (aktifBolum)
            {
                case "ajandalar":
                    baslik = "Ajandalarım";
                    int n = BugunkuHatirlaticiSayisi();
                    alt = DateTime.Today.ToString("d MMMM yyyy dddd", Tr);
                    if (Depo.Veri.Ayarlar.AcilistaHatirlat)
                    {
                        alt += n > 0 ? "  ·  Bugün " + n + " hatırlatıcın var" : "  ·  Bugün için hatırlatıcın yok";
                    }
                    break;
                case "takvim": baslik = "Takvim"; alt = "Bir güne tıkla, hatırlatıcılarını ekle"; break;
                case "hedefler": baslik = "Hedefler"; alt = "Küçük adımlar, büyük sonuçlar"; break;
                case "stickerlar": baslik = "Sticker'larım"; alt = "Kendi sticker paketlerini oluştur ve düzenleyicide kullan"; break;
                case "tema": baslik = "Tema"; alt = "Uygulamanın görünümünü sana göre değiştir"; break;
                case "ayarlar": baslik = "Ayarlar"; alt = "Uygulamayı kendine göre ayarla"; break;
                case "hakkinda": baslik = "Hakkında"; alt = ""; break;
            }

            lblBolumBasligi.Text = baslik;
            lblBolumAlt.Text = alt;
            lblBolumAlt.Cursor = aktifBolum == "ajandalar" && BugunkuHatirlaticiSayisi() > 0 ? Cursors.Hand : Cursors.Default;

            switch (aktifBolum)
            {
                case "ajandalar": AjandalarSayfasi(bolumAlani); break;
                case "takvim": TakvimSayfasi(bolumAlani); break;
                case "hedefler": HedeflerSayfasi(bolumAlani); break;
                case "stickerlar": StickerlarSayfasi(bolumAlani); break;
                case "tema": TemaSayfasi(bolumAlani); break;
                case "ayarlar": AyarlarSayfasi(bolumAlani); break;
                case "hakkinda": HakkindaSayfasi(bolumAlani); break;
            }
        }

        private void TemayiUygulaVeYenile()
        {
            Tema.Uygula(Depo.Veri.Ayarlar);
            Depo.Kaydet();
            AnaEkranOlustur();
        }

        // =====================================================================
        //  AJANDALARIM
        // =====================================================================
        private void AjandalarSayfasi(Panel hedef)
        {
            TemaPaleti t = Tema.Guncel;
            FlowLayoutPanel flp = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                WrapContents = true,
                BackColor = t.Zemin,
                Padding = new Padding(P(4))
            };

            foreach (Ajanda a in Depo.Veri.Ajandalar.ToList())
            {
                flp.Controls.Add(DefterKarti(a));
            }
            flp.Controls.Add(YeniAjandaKarti());
            hedef.Controls.Add(flp);
        }

        private Control DefterKarti(Ajanda a)
        {
            TemaPaleti t = Tema.Guncel;
            int kw = P(236);
            int kh = (int)Math.Round(kw * SayfaCizici.Y / SayfaCizici.G);

            TamponluPanel kart = new TamponluPanel
            {
                Size = new Size(kw + P(32), kh + P(96)),
                Margin = new Padding(P(10)),
                BackColor = t.Zemin,
                Cursor = Cursors.Hand
            };

            Rectangle kapak = new Rectangle(P(16), P(10), kw, kh);
            Rectangle daha = new Rectangle(kapak.Right - P(44), kapak.Top + P(10), P(34), P(34));
            bool ustunde = false;

            TextBox adKutusu = new TextBox
            {
                Text = a.Ad,
                BorderStyle = BorderStyle.None,
                TextAlign = HorizontalAlignment.Center,
                BackColor = t.Zemin,
                ForeColor = t.Metin,
                Font = Fontlar.Pt("Segoe UI", 12f, FontStyle.Bold),
                Cursor = Cursors.IBeam,
                MaxLength = 40,
                Width = kw - P(20)
            };
            adKutusu.Location = new Point(kapak.X + P(10), kapak.Bottom + P(30));

            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add("Aç", null, (s, e) => EditoruAc(a, false));
            menu.Items.Add("Adı değiştir", null, (s, e) =>
            {
                adKutusu.Focus();
                adKutusu.SelectAll();
            });
            menu.Items.Add("Çoğalt", null, (s, e) => AjandaCogalt(a));
            menu.Items.Add("Sil", null, (s, e) => AjandaSil(a));
            kart.Disposed += (s, e) => menu.Dispose();

            kart.Paint += (s, e) =>
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                float sc = kw / SayfaCizici.G;
                RectangleF kr = new RectangleF(kapak.X, kapak.Y, kapak.Width, kapak.Height);

                for (int i = 6; i >= 1; i--)
                {
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(t.Koyu ? 26 : 11, 80, 40, 60)))
                    using (GraphicsPath yol = SayfaCizici.KoseliYol(
                        new RectangleF(kr.X - i, kr.Y - i + 4, kr.Width + 2 * i, kr.Height + 2 * i), 8 * sc + i, 26 * sc + i))
                    {
                        g.FillPath(b, yol);
                    }
                }

                g.DrawImage(Onizleme(a, kw, kh), kapak);

                if (ustunde)
                {
                    using (Pen p = new Pen(t.Vurgu, Dpi.PF(2.6f)))
                    using (GraphicsPath yol = SayfaCizici.KoseliYol(kr, 8 * sc, 26 * sc))
                    {
                        g.DrawPath(p, yol);
                    }

                    using (SolidBrush b = new SolidBrush(Color.FromArgb(230, 255, 255, 255)))
                    {
                        g.FillEllipse(b, daha);
                    }
                    Ikonlar.Ciz(g, "daha", RectangleF.Inflate(daha, -P(8), -P(8)), Color.FromArgb(90, 70, 80), 2f);
                }

                if (adKutusu.Focused)
                {
                    Rectangle ar = new Rectangle(kapak.X, adKutusu.Top - P(8), kw, adKutusu.Height + P(16));
                    using (GraphicsPath yol = SayfaCizici.YuvarlakYol(ar, P(12)))
                    using (SolidBrush b = new SolidBrush(t.Yuzey))
                    using (Pen p = new Pen(t.Vurgu, 1.4f))
                    {
                        g.FillPath(b, yol);
                        g.DrawPath(p, yol);
                    }
                }
            };

            EventHandler gir = (s, e) =>
            {
                if (!ustunde)
                {
                    ustunde = true;
                    kart.Invalidate();
                }
            };
            EventHandler cik = (s, e) =>
            {
                if (ustunde && !kart.ClientRectangle.Contains(kart.PointToClient(Cursor.Position)))
                {
                    ustunde = false;
                    kart.Invalidate();
                }
            };
            kart.MouseEnter += gir;
            kart.MouseLeave += cik;
            adKutusu.MouseEnter += gir;
            adKutusu.MouseLeave += cik;

            kart.MouseClick += (s, e) =>
            {
                if (e.Button == MouseButtons.Right)
                {
                    menu.Show(kart, e.Location);
                    return;
                }
                if (ustunde && daha.Contains(e.Location))
                {
                    menu.Show(kart, new Point(daha.Left, daha.Bottom));
                    return;
                }
                if (kapak.Contains(e.Location)) EditoruAc(a, false);
            };

            adKutusu.Enter += (s, e) =>
            {
                adKutusu.BackColor = t.Yuzey;
                kart.Invalidate();
            };
            adKutusu.Leave += (s, e) =>
            {
                string yeni = adKutusu.Text.Trim();
                if (yeni.Length == 0) yeni = a.Ad;
                if (yeni != a.Ad)
                {
                    a.Ad = yeni;
                    Depo.Kaydet();
                }
                adKutusu.Text = a.Ad;
                adKutusu.BackColor = t.Zemin;
                kart.Invalidate();
            };
            adKutusu.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    ActiveControl = null;
                }
                else if (e.KeyCode == Keys.Escape)
                {
                    e.SuppressKeyPress = true;
                    adKutusu.Text = a.Ad;
                    ActiveControl = null;
                }
            };

            ipucu.SetToolTip(adKutusu, "Adı değiştirmek için tıkla");
            kart.Controls.Add(adKutusu);
            return kart;
        }

        private Control YeniAjandaKarti()
        {
            TemaPaleti t = Tema.Guncel;
            int kw = P(236);
            int kh = (int)Math.Round(kw * SayfaCizici.Y / SayfaCizici.G);

            TamponluPanel kart = new TamponluPanel
            {
                Size = new Size(kw + P(32), kh + P(96)),
                Margin = new Padding(P(10)),
                BackColor = t.Zemin,
                Cursor = Cursors.Hand
            };
            Rectangle kapak = new Rectangle(P(16), P(10), kw, kh);
            bool ustunde = false;

            kart.Paint += (s, e) =>
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                float sc = kw / SayfaCizici.G;
                RectangleF kr = new RectangleF(kapak.X, kapak.Y, kapak.Width, kapak.Height);

                using (GraphicsPath yol = SayfaCizici.KoseliYol(kr, 8 * sc, 26 * sc))
                {
                    using (SolidBrush b = new SolidBrush(ustunde ? t.VurguYumusak : t.Yuzey)) g.FillPath(b, yol);
                    using (Pen p = new Pen(t.Vurgu, Dpi.PF(2.2f)) { DashStyle = DashStyle.Dash }) g.DrawPath(p, yol);
                }

                float d = P(76);
                RectangleF daire = new RectangleF(kr.X + (kr.Width - d) / 2f, kr.Y + (kr.Height - d) / 2f, d, d);
                using (SolidBrush b = new SolidBrush(t.Vurgu)) g.FillEllipse(b, daire);
                Ikonlar.Ciz(g, "arti", RectangleF.Inflate(daire, -d * 0.28f, -d * 0.28f), Tema.UstundeMetin(t.Vurgu), 3.2f);

                TextRenderer.DrawText(g, "Yeni ajanda", Fontlar.Pt("Segoe UI", 12f, FontStyle.Bold),
                    new Rectangle(kapak.X, kapak.Bottom + P(22), kw, P(40)), t.Metin,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            };

            kart.MouseEnter += (s, e) => { ustunde = true; kart.Invalidate(); };
            kart.MouseLeave += (s, e) => { ustunde = false; kart.Invalidate(); };
            kart.Click += (s, e) => EditoruAc(Varsayilan.YeniAjanda("Yeni Ajanda"), true);
            return kart;
        }

        private void AjandaCogalt(Ajanda a)
        {
            Ajanda k = Depo.Klonla(a);
            k.Id = Guid.NewGuid().ToString("N");
            k.Ad = a.Ad + " (kopya)";
            k.Olusturma = DateTime.Now;
            int idx = Depo.Veri.Ajandalar.IndexOf(a);
            Depo.Veri.Ajandalar.Insert(idx + 1, k);
            Depo.Kaydet();
            BolumuGoster();
        }

        private void AjandaSil(Ajanda a)
        {
            if (Depo.Veri.Ayarlar.SilOnay)
            {
                DialogResult r = MessageBox.Show(this,
                    "\"" + a.Ad + "\" ajandası silinsin mi? Bu işlem geri alınamaz.",
                    "Ajandayı sil", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (r != DialogResult.Yes) return;
            }

            Depo.Veri.Ajandalar.Remove(a);
            OnizlemeleriSil(a.Id);
            Depo.Kaydet();
            BolumuGoster();
        }
    }
}