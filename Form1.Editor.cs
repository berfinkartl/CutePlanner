using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace CutePlanner
{
    public partial class Form1
    {
        // =====================================================================
        //  DURUM
        // =====================================================================
        private Ajanda? calisan;
        private bool kirli;
        private int aktifSayfa;
        private string aktifArac = "yazi";
        private double edZoom = 1.0;
        private bool sagPanelAcik = true;
        private string stickerSekmesi = "hazir";
        private readonly Oge yeniMetin = new Oge { Tur = "metin", Boyut = 18f };

        private Panel? editorKok;
        private Panel? edUstBar;
        private Panel? edSol;
        private Panel? edSag;
        private Panel? edCalisma;
        private Panel? edAlt;
        private Panel? sekmeAlani;
        private FlowLayoutPanel? sagAkis;
        private Label? sagBaslikEtiketi;
        private Label? lblSayfaBilgi;
        private Label? lblDurum;
        private Label? lblZoom;
        private TextBox? txtAjandaAdi;
        private SayfaTuvali? tuval;
        private Dugme? btnGeri;
        private Dugme? btnKaydet;
        private Dugme? btnOnceki;
        private Dugme? btnSonraki;
        private Dugme? btnPanelAc;
        private Dugme? btnGeriAl;
        private Dugme? btnYinele;
        private Dugme? btnKalemAd;
        private readonly Dictionary<string, Dugme> aracDugmeleri = new Dictionary<string, Dugme>();
        private System.Windows.Forms.Timer? otoZamanlayici;
        private System.Windows.Forms.Timer? kaydetBildirimi;

        private static readonly Color[] PaletRenkleri =
        {
            Color.FromArgb(145, 58, 92),   Color.FromArgb(219, 86, 142),  Color.FromArgb(245, 174, 204),
            Color.FromArgb(247, 212, 104), Color.FromArgb(118, 196, 162), Color.FromArgb(118, 166, 224),
            Color.FromArgb(182, 140, 228), Color.FromArgb(244, 154, 122), Color.FromArgb(132, 206, 212),
            Color.FromArgb(172, 214, 128), Color.FromArgb(238, 126, 152), Color.FromArgb(92, 82, 90),
            Color.FromArgb(196, 64, 104),  Color.FromArgb(250, 196, 218), Color.FromArgb(248, 226, 148),
            Color.FromArgb(146, 214, 186), Color.FromArgb(152, 192, 238), Color.FromArgb(204, 172, 238),
            Color.FromArgb(246, 180, 156), Color.FromArgb(164, 222, 226), Color.FromArgb(198, 228, 164),
            Color.FromArgb(242, 156, 176), Color.FromArgb(134, 124, 134), Color.FromArgb(40, 34, 38)
        };

        private static readonly (string Etiket, string Aile)[] YaziAileleri =
        {
            ("Yuvarlak", "Segoe UI"),
            ("El yazısı", "Segoe Script"),
            ("Klasik", "Georgia"),
            ("İnce", "Segoe UI Light"),
            ("Daktilo", "Consolas"),
            ("Kaligrafi", "Monotype Corsiva")
        };

        // =====================================================================
        //  AÇILIŞ / KAPANIŞ
        // =====================================================================
        private void EditoruAc(Ajanda kaynak, bool yeni)
        {
            KokleriTemizle();
            calisan = yeni ? kaynak : Depo.Klonla(kaynak);
            kirli = false;
            aktifSayfa = 0;
            aktifArac = "yazi";
            edZoom = 1.0;
            sagPanelAcik = true;
            stickerSekmesi = "hazir";

            yeniMetin.Aile = Depo.Veri.Ayarlar.VarsayilanYazi;
            yeniMetin.Boyut = 18f;
            yeniMetin.Kalin = false;
            yeniMetin.Italik = false;
            yeniMetin.AltCizgi = false;
            yeniMetin.Hiza = 0;
            yeniMetin.Opaklik = 100;
            yeniMetin.Renk = Color.FromArgb(75, 65, 70).ToArgb();

            EditorKur();
        }

        private void EditorKokunuTemizle()
        {
            if (otoZamanlayici != null)
            {
                otoZamanlayici.Stop();
                otoZamanlayici.Dispose();
                otoZamanlayici = null;
            }
            if (kaydetBildirimi != null)
            {
                kaydetBildirimi.Stop();
                kaydetBildirimi.Dispose();
                kaydetBildirimi = null;
            }
            if (editorKok != null)
            {
                Controls.Remove(editorKok);
                editorKok.Dispose();
                editorKok = null;
            }
            tuval = null;
            sagAkis = null;
            aracDugmeleri.Clear();
        }

        private bool EditorKapanisaIzinVer()
        {
            if (editorKok == null || calisan == null) return true;
            tuval?.DuzenlemeyiBitir();
            if (!kirli) return true;

            if (Depo.Veri.Ayarlar.OtoKaydet) return KaydetAjanda(true);

            DialogResult r = MessageBox.Show(this, "Kaydedilmemiş değişiklikler var. Kaydedilsin mi?", "CutePlanner",
                MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (r == DialogResult.Cancel) return false;
            if (r == DialogResult.Yes) return KaydetAjanda(true);
            return true;
        }

        private void GeriDon()
        {
            if (!EditorKapanisaIzinVer()) return;
            aktifBolum = "ajandalar";
            AnaEkranOlustur();
        }

        private bool KaydetAjanda(bool sessiz)
        {
            if (calisan == null) return false;
            tuval?.DuzenlemeyiBitir();

            Ajanda kopya = Depo.Klonla(calisan);
            int idx = Depo.Veri.Ajandalar.FindIndex(a => a.Id == kopya.Id);
            if (idx >= 0) Depo.Veri.Ajandalar[idx] = kopya;
            else Depo.Veri.Ajandalar.Add(kopya);

            OnizlemeleriSil(kopya.Id);
            if (!Depo.Kaydet()) return false;

            kirli = false;
            DurumGuncelle();
            if (!sessiz) KaydetGeriBildirimi();
            return true;
        }

        private void KaydetGeriBildirimi()
        {
            if (btnKaydet == null) return;
            btnKaydet.Text = "✓ Kaydedildi";

            if (kaydetBildirimi == null)
            {
                kaydetBildirimi = new System.Windows.Forms.Timer { Interval = 1600 };
                kaydetBildirimi.Tick += (s, e) =>
                {
                    kaydetBildirimi?.Stop();
                    if (btnKaydet != null && !btnKaydet.IsDisposed) btnKaydet.Text = "Kaydet";
                };
            }
            kaydetBildirimi.Stop();
            kaydetBildirimi.Start();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (editorKok != null && tuval != null)
            {
                bool yaziyor = ActiveControl is TextBoxBase || ActiveControl is ComboBox;
                switch (keyData)
                {
                    case Keys.Control | Keys.S:
                        KaydetAjanda(false);
                        return true;
                    case Keys.Control | Keys.Oemplus:
                    case Keys.Control | Keys.Add:
                        ZoomAyarla(edZoom + 0.1);
                        return true;
                    case Keys.Control | Keys.OemMinus:
                    case Keys.Control | Keys.Subtract:
                        ZoomAyarla(edZoom - 0.1);
                        return true;
                    case Keys.Control | Keys.Z:
                        if (!yaziyor)
                        {
                            tuval.GeriAl();
                            return true;
                        }
                        break;
                    case Keys.Control | Keys.Y:
                        if (!yaziyor)
                        {
                            tuval.Yinele();
                            return true;
                        }
                        break;
                    case Keys.PageUp:
                        if (!yaziyor)
                        {
                            SayfaGit(aktifSayfa - 1);
                            return true;
                        }
                        break;
                    case Keys.PageDown:
                        if (!yaziyor)
                        {
                            SayfaGit(aktifSayfa + 1);
                            return true;
                        }
                        break;
                }
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        // =====================================================================
        //  ARAYÜZ KURULUMU
        // =====================================================================
        private void EditorKur()
        {
            if (calisan == null) return;
            TemaPaleti t = Tema.Guncel;
            BackColor = t.Zemin;

            editorKok = new TamponluPanel { Dock = DockStyle.Fill, BackColor = t.Zemin };

            tuval = new SayfaTuvali { YeniMetin = yeniMetin, Arac = aktifArac };
            tuval.Degisti += (s, e) =>
            {
                kirli = true;
                DurumGuncelle();
            };
            tuval.SecimDegisti += (s, e) => SecimDegistiGuncelle();
            tuval.GecmisDegisti += (s, e) => GecmisDugmeleriniGuncelle();
            tuval.SizeChanged += (s, e) => TuvaliOrtala();

            Panel ust = UstBarKur();
            Panel sol = SolRayKur();
            Panel sag = SagPanelKur();
            Panel orta = OrtaAlanKur();

            btnPanelAc = new Dugme
            {
                Text = "Ayarlar",
                Ikon = "geri",
                Size = new Size(P(130), P(44)),
                Yaricap = 22,
                Kalin = true,
                Visible = false
            };
            btnPanelAc.Click += (s, e) =>
            {
                sagPanelAcik = true;
                SagPanelDurumunuUygula();
            };
            ipucu.SetToolTip(btnPanelAc, "Araç ayarlarını göster");

            editorKok.Controls.Add(orta);
            editorKok.Controls.Add(sol);
            editorKok.Controls.Add(sag);
            editorKok.Controls.Add(ust);
            editorKok.Controls.Add(btnPanelAc);
            editorKok.Resize += (s, e) => PanelAcKonumla();

            Controls.Add(editorKok);
            editorKok.BringToFront();

            tuval.Aktif = calisan.Sayfalar[0];
            SekmeleriYenile();
            SagPaneliKur();
            DurumGuncelle();
            GecmisDugmeleriniGuncelle();
            UstBarYerlestir();
            PanelAcKonumla();

            otoZamanlayici = new System.Windows.Forms.Timer { Interval = 30000 };
            otoZamanlayici.Tick += (s, e) =>
            {
                if (Depo.Veri.Ayarlar.OtoKaydet && kirli) KaydetAjanda(true);
            };
            otoZamanlayici.Start();

            BeginInvoke(new Action(EkranaSigdir));
        }

        private Panel UstBarKur()
        {
            TemaPaleti t = Tema.Guncel;
            edUstBar = new TamponluPanel { Dock = DockStyle.Top, Height = P(78), BackColor = t.Yuzey };
            edUstBar.Paint += (s, e) =>
            {
                using (Pen p = new Pen(t.Kenar, 1.2f))
                {
                    e.Graphics.DrawLine(p, 0, edUstBar!.Height - 1, edUstBar.Width, edUstBar.Height - 1);
                }
            };
            edUstBar.Resize += (s, e) => UstBarYerlestir();

            btnGeri = new Dugme
            {
                Text = "Ajandalarım",
                Ikon = "geri",
                Size = new Size(P(170), P(46)),
                Yaricap = 23,
                Kalin = true
            };
            btnGeri.Click += (s, e) => GeriDon();
            ipucu.SetToolTip(btnGeri, "Ajandalarıma dön");

            txtAjandaAdi = new TextBox
            {
                Text = calisan?.Ad ?? "",
                BorderStyle = BorderStyle.None,
                BackColor = t.Yuzey,
                ForeColor = t.Metin,
                Font = Fontlar.Pt("Segoe UI", 14f, FontStyle.Bold),
                MaxLength = 40,
                Cursor = Cursors.IBeam
            };
            txtAjandaAdi.TextChanged += (s, e) => AdKutusunuBoyutlandir();
            txtAjandaAdi.Leave += (s, e) => AjandaAdiniKaydet();
            txtAjandaAdi.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    tuval?.Focus();
                }
            };
            ipucu.SetToolTip(txtAjandaAdi, "Ajandanın adını değiştirmek için tıkla");

            btnKalemAd = new Dugme
            {
                Stil = DugmeStili.Hayalet,
                Ikon = "kalem",
                Size = new Size(P(38), P(38)),
                Yaricap = 12
            };
            btnKalemAd.Click += (s, e) =>
            {
                txtAjandaAdi?.Focus();
                txtAjandaAdi?.SelectAll();
            };
            ipucu.SetToolTip(btnKalemAd, "Adı değiştir");

            sekmeAlani = new TamponluPanel { BackColor = t.Yuzey, Height = P(46) };

            btnOnceki = new Dugme { Ikon = "geri", Size = new Size(P(46), P(46)), Yaricap = 23 };
            btnOnceki.Click += (s, e) => SayfaGit(aktifSayfa - 1);
            ipucu.SetToolTip(btnOnceki, "Önceki sayfa (PageUp)");

            btnSonraki = new Dugme { Ikon = "ileri", Size = new Size(P(46), P(46)), Yaricap = 23 };
            btnSonraki.Click += (s, e) => SayfaGit(aktifSayfa + 1);
            ipucu.SetToolTip(btnSonraki, "Sonraki sayfa (PageDown)");

            btnKaydet = new Dugme
            {
                Text = "Kaydet",
                Stil = DugmeStili.Birincil,
                Kalin = true,
                Size = new Size(P(138), P(46)),
                Yaricap = 23
            };
            btnKaydet.Click += (s, e) => KaydetAjanda(false);
            ipucu.SetToolTip(btnKaydet, "Kaydet (Ctrl+S)");

            edUstBar.Controls.AddRange(new Control[] { btnGeri, txtAjandaAdi, btnKalemAd, sekmeAlani, btnOnceki, btnSonraki, btnKaydet });
            AdKutusunuBoyutlandir();
            return edUstBar;
        }

        private void AdKutusunuBoyutlandir()
        {
            if (txtAjandaAdi == null) return;
            Size olcu = TextRenderer.MeasureText(txtAjandaAdi.Text.Length == 0 ? "Ajanda" : txtAjandaAdi.Text, txtAjandaAdi.Font);
            txtAjandaAdi.Width = Math.Clamp(olcu.Width + P(14), P(110), P(300));
            UstBarYerlestir();
        }

        private void AjandaAdiniKaydet()
        {
            if (txtAjandaAdi == null || calisan == null) return;
            string ad = txtAjandaAdi.Text.Trim();
            if (ad.Length == 0) ad = calisan.Ad;
            if (ad != calisan.Ad)
            {
                calisan.Ad = ad;
                kirli = true;
                DurumGuncelle();
            }
            txtAjandaAdi.Text = calisan.Ad;
        }

        private void UstBarYerlestir()
        {
            if (edUstBar == null || btnGeri == null || txtAjandaAdi == null || btnKalemAd == null ||
                sekmeAlani == null || btnOnceki == null || btnSonraki == null || btnKaydet == null) return;

            int h = edUstBar.ClientSize.Height;
            int w = edUstBar.ClientSize.Width;

            btnGeri.Location = new Point(P(20), (h - btnGeri.Height) / 2);
            txtAjandaAdi.Location = new Point(btnGeri.Right + P(18), (h - txtAjandaAdi.Height) / 2);
            btnKalemAd.Location = new Point(txtAjandaAdi.Right + P(4), (h - btnKalemAd.Height) / 2);

            btnKaydet.Location = new Point(Math.Max(P(300), w - btnKaydet.Width - P(20)), (h - btnKaydet.Height) / 2);
            btnSonraki.Location = new Point(btnKaydet.Left - P(12) - btnSonraki.Width, (h - btnSonraki.Height) / 2);
            btnOnceki.Location = new Point(btnSonraki.Left - P(8) - btnOnceki.Width, (h - btnOnceki.Height) / 2);

            int solSinir = btnKalemAd.Right + P(16);
            int sagSinir = btnOnceki.Left - P(16);
            int alan = Math.Max(P(100), sagSinir - solSinir);
            int x = solSinir + Math.Max(0, (alan - sekmeAlani.Width) / 2);
            sekmeAlani.Location = new Point(x, (h - sekmeAlani.Height) / 2);
        }

        private Panel SolRayKur()
        {
            TemaPaleti t = Tema.Guncel;
            edSol = new TamponluPanel { Dock = DockStyle.Left, Width = P(104), BackColor = t.Yuzey };
            edSol.Paint += (s, e) =>
            {
                using (Pen p = new Pen(t.Kenar, 1.2f))
                {
                    e.Graphics.DrawLine(p, edSol!.Width - 1, 0, edSol.Width - 1, edSol.Height);
                }
            };

            (string Anahtar, string Ad, string Ikon, string Ipucu)[] araclar =
            {
                ("sec", "Seç", "sec", "Öğeleri seç ve taşı"),
                ("yazi", "Yazı", "yazi", "Yazı ekle ve düzenle"),
                ("foto", "Fotoğraf", "foto", "Fotoğraf ekle"),
                ("sticker", "Sticker", "sticker", "Sticker ekle"),
                ("sablon", "Şablon", "sablon", "Sayfa şablonu ve arka plan deseni"),
                ("cizim", "Çizim", "cizim", "Kalem, fosforlu, silgi ve şekiller"),
                ("arkaplan", "Arka plan", "arkaplan", "Kağıt ve kapak renkleri")
            };

            aracDugmeleri.Clear();
            for (int i = 0; i < araclar.Length; i++)
            {
                string anahtar = araclar[i].Anahtar;
                Dugme d = new Dugme
                {
                    Stil = DugmeStili.Arac,
                    Text = araclar[i].Ad,
                    Ikon = araclar[i].Ikon,
                    Size = new Size(P(84), P(74)),
                    Location = new Point(P(10), P(12) + i * P(80)),
                    Yaricap = 16,
                    MetinPt = 8.5f,
                    Secili = anahtar == aktifArac
                };
                d.Click += (s, e) => AracSec(anahtar);
                ipucu.SetToolTip(d, araclar[i].Ipucu);
                aracDugmeleri[anahtar] = d;
                edSol.Controls.Add(d);
            }

            btnGeriAl = new Dugme { Stil = DugmeStili.Hayalet, Ikon = "geriAl", Size = new Size(P(42), P(42)), Yaricap = 14 };
            btnGeriAl.Click += (s, e) => tuval?.GeriAl();
            ipucu.SetToolTip(btnGeriAl, "Geri al (Ctrl+Z)");
            btnYinele = new Dugme { Stil = DugmeStili.Hayalet, Ikon = "yinele", Size = new Size(P(42), P(42)), Yaricap = 14 };
            btnYinele.Click += (s, e) => tuval?.Yinele();
            ipucu.SetToolTip(btnYinele, "Yinele (Ctrl+Y)");
            edSol.Controls.Add(btnGeriAl);
            edSol.Controls.Add(btnYinele);

            void AltYerles()
            {
                int y = edSol.Height - P(56);
                btnGeriAl.Location = new Point(P(8), y);
                btnYinele.Location = new Point(P(54), y);
            }
            edSol.Resize += (s, e) => AltYerles();
            AltYerles();
            return edSol;
        }

        private Panel SagPanelKur()
        {
            TemaPaleti t = Tema.Guncel;
            edSag = new TamponluPanel { Dock = DockStyle.Right, Width = P(344), BackColor = t.Yuzey };
            edSag.Paint += (s, e) =>
            {
                using (Pen p = new Pen(t.Kenar, 1.2f)) e.Graphics.DrawLine(p, 0, 0, 0, edSag!.Height);
            };

            Panel baslik = new TamponluPanel { Dock = DockStyle.Top, Height = P(64), BackColor = t.Yuzey };
            sagBaslikEtiketi = Etiket("", 14f, true, t.Metin, t.Yuzey);
            sagBaslikEtiketi.Location = new Point(P(20), P(18));

            Dugme btnKapat = new Dugme
            {
                Stil = DugmeStili.Hayalet,
                Ikon = "ileri",
                Size = new Size(P(40), P(40)),
                Yaricap = 12
            };
            btnKapat.Click += (s, e) =>
            {
                sagPanelAcik = false;
                SagPanelDurumunuUygula();
            };
            ipucu.SetToolTip(btnKapat, "Paneli gizle");
            baslik.Controls.AddRange(new Control[] { sagBaslikEtiketi, btnKapat });
            baslik.Resize += (s, e) => btnKapat.Location = new Point(baslik.ClientSize.Width - btnKapat.Width - P(14), P(12));
            btnKapat.Location = new Point(P(290), P(12));

            sagAkis = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = t.Yuzey,
                Padding = new Padding(P(20), P(2), P(8), P(20))
            };

            edSag.Controls.Add(sagAkis);
            edSag.Controls.Add(baslik);
            return edSag;
        }

        private Panel OrtaAlanKur()
        {
            TemaPaleti t = Tema.Guncel;
            Panel kapsayici = new TamponluPanel { Dock = DockStyle.Fill, BackColor = t.Calisma };

            edCalisma = new TamponluPanel { Dock = DockStyle.Fill, BackColor = t.Calisma, AutoScroll = true };
            edCalisma.Resize += (s, e) => TuvaliOrtala();
            edCalisma.Controls.Add(tuval);

            edAlt = new TamponluPanel { Dock = DockStyle.Bottom, Height = P(54), BackColor = t.Yuzey };
            edAlt.Paint += (s, e) =>
            {
                using (Pen p = new Pen(t.Kenar, 1.2f)) e.Graphics.DrawLine(p, 0, 0, edAlt!.Width, 0);
            };

            lblSayfaBilgi = Etiket("", 10.5f, true, t.Metin, t.Yuzey);
            lblSayfaBilgi.Location = new Point(P(20), P(15));
            lblDurum = Etiket("", 10f, false, t.SolukMetin, t.Yuzey);
            lblDurum.Location = new Point(P(190), P(16));

            Dugme zEksi = new Dugme { Ikon = "eksi", Size = new Size(P(38), P(38)), Yaricap = 12 };
            zEksi.Click += (s, e) => ZoomAyarla(edZoom - 0.1);
            ipucu.SetToolTip(zEksi, "Uzaklaştır (Ctrl + -)");
            lblZoom = Etiket("%100", 10f, true, t.Metin, t.Yuzey);
            lblZoom.AutoSize = false;
            lblZoom.Size = new Size(P(64), P(26));
            lblZoom.TextAlign = ContentAlignment.MiddleCenter;
            Dugme zArti = new Dugme { Ikon = "arti", Size = new Size(P(38), P(38)), Yaricap = 12 };
            zArti.Click += (s, e) => ZoomAyarla(edZoom + 0.1);
            ipucu.SetToolTip(zArti, "Yakınlaştır (Ctrl + +)");
            Dugme zSigdir = new Dugme { Ikon = "sigdir", Text = "Sığdır", Size = new Size(P(104), P(38)), Yaricap = 12 };
            zSigdir.Click += (s, e) => EkranaSigdir();
            ipucu.SetToolTip(zSigdir, "Sayfayı ekrana sığdır");

            edAlt.Controls.AddRange(new Control[] { lblSayfaBilgi, lblDurum, zEksi, lblZoom, zArti, zSigdir });

            void AltYerles()
            {
                int sag = edAlt.ClientSize.Width - P(16);
                zSigdir.Location = new Point(sag - zSigdir.Width, P(8));
                zArti.Location = new Point(zSigdir.Left - P(8) - zArti.Width, P(8));
                lblZoom.Location = new Point(zArti.Left - P(8) - lblZoom.Width, P(14));
                zEksi.Location = new Point(lblZoom.Left - P(8) - zEksi.Width, P(8));
            }
            edAlt.Resize += (s, e) => AltYerles();
            AltYerles();

            kapsayici.Controls.Add(edCalisma);
            kapsayici.Controls.Add(edAlt);
            return kapsayici;
        }

        // =====================================================================
        //  YERLEŞİM, ZOOM, SAYFA GEZİNME
        // =====================================================================
        private void TuvaliOrtala()
        {
            if (edCalisma == null || tuval == null) return;
            edCalisma.AutoScrollMinSize = tuval.Size;
            int x = Math.Max(0, (edCalisma.ClientSize.Width - tuval.Width) / 2);
            int y = Math.Max(0, (edCalisma.ClientSize.Height - tuval.Height) / 2);
            tuval.Location = new Point(x + edCalisma.AutoScrollPosition.X, y + edCalisma.AutoScrollPosition.Y);
        }

        private void ZoomAyarla(double z)
        {
            edZoom = Math.Clamp(Math.Round(z, 2), 0.4, 2.5);
            if (tuval != null) tuval.Zoom = edZoom;
            if (lblZoom != null && edAlt != null)
            {
                lblZoom.Text = "%" + (int)Math.Round(edZoom * 100);
                edAlt.PerformLayout();
                edAlt.Invalidate();
            }
            TuvaliOrtala();
        }

        private void EkranaSigdir()
        {
            if (edCalisma == null || tuval == null) return;
            double kenar = 2.0 * P(26);
            double zw = (edCalisma.ClientSize.Width - kenar - P(16)) / (SayfaCizici.G * Dpi.Ol);
            double zh = (edCalisma.ClientSize.Height - kenar - P(8)) / (SayfaCizici.Y * Dpi.Ol);
            ZoomAyarla(Math.Clamp(Math.Min(zw, zh), 0.5, 1.4));
        }

        private void PanelAcKonumla()
        {
            if (editorKok == null || btnPanelAc == null || edUstBar == null) return;
            btnPanelAc.Location = new Point(editorKok.ClientSize.Width - btnPanelAc.Width - P(16), edUstBar.Height + P(16));
            btnPanelAc.BringToFront();
        }

        private void SagPanelDurumunuUygula()
        {
            if (edSag == null || btnPanelAc == null) return;
            edSag.Visible = sagPanelAcik;
            btnPanelAc.Visible = !sagPanelAcik;
            PanelAcKonumla();
            TuvaliOrtala();
        }

        private void SayfaGit(int i)
        {
            if (calisan == null || tuval == null) return;
            i = Math.Clamp(i, 0, calisan.Sayfalar.Count - 1);
            tuval.DuzenlemeyiBitir();
            aktifSayfa = i;
            tuval.Aktif = calisan.Sayfalar[i];
            SekmeleriYenile();
            SagPaneliKur();
            DurumGuncelle();
            TuvaliOrtala();
        }

        private void YeniSayfaEkle()
        {
            if (calisan == null) return;
            Sayfa s = Varsayilan.YeniSayfa();
            int idx = Math.Min(aktifSayfa + 1, calisan.Sayfalar.Count);
            calisan.Sayfalar.Insert(idx, s);
            kirli = true;
            SayfaGit(idx);
        }

        private void SayfaSil(int i)
        {
            if (calisan == null || i <= 0 || i >= calisan.Sayfalar.Count) return;
            if (Depo.Veri.Ayarlar.SilOnay)
            {
                DialogResult r = MessageBox.Show(this, "Sayfa " + i + " silinsin mi?", "Sayfayı sil", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (r != DialogResult.Yes) return;
            }
            calisan.Sayfalar.RemoveAt(i);
            kirli = true;
            SayfaGit(Math.Min(aktifSayfa >= i ? aktifSayfa - 1 : aktifSayfa, calisan.Sayfalar.Count - 1));
        }

        private void SayfaCogalt(int i)
        {
            if (calisan == null || i <= 0 || i >= calisan.Sayfalar.Count) return;
            Sayfa k = calisan.Sayfalar[i].Klonla();
            calisan.Sayfalar.Insert(i + 1, k);
            kirli = true;
            SayfaGit(i + 1);
        }

        private void SekmeleriYenile()
        {
            if (sekmeAlani == null || calisan == null) return;
            while (sekmeAlani.Controls.Count > 0) sekmeAlani.Controls[0].Dispose();

            int n = calisan.Sayfalar.Count;
            const int pencere = 5;
            int bas = Math.Clamp(aktifSayfa - pencere / 2, 0, Math.Max(0, n - pencere));
            int son = Math.Min(n, bas + pencere);
            int x = 0;
            int h = P(40);
            int y = (sekmeAlani.Height - h) / 2;

            Dugme Ekle(string metin, int genislik, bool secili, int hedefIndex, bool menulu)
            {
                Dugme d = new Dugme
                {
                    Text = metin,
                    Size = new Size(P(genislik), h),
                    Location = new Point(x, y),
                    Secili = secili,
                    Yaricap = 14
                };
                d.Click += (s, e) => BeginInvoke(new Action(() => SayfaGit(hedefIndex)));
                if (menulu)
                {
                    d.MouseUp += (s, e) =>
                    {
                        if (e.Button == MouseButtons.Right) SekmeMenusu(hedefIndex, d);
                    };
                }
                sekmeAlani.Controls.Add(d);
                x += d.Width + P(6);
                return d;
            }

            if (bas > 0) Ekle("…", 40, false, bas - 1, false);
            for (int i = bas; i < son; i++)
            {
                Ekle(i == 0 ? "Kapak" : "Sayfa " + i, i == 0 ? 84 : 92, i == aktifSayfa, i, true);
            }
            if (son < n) Ekle("…", 40, false, son, false);

            Dugme arti = new Dugme
            {
                Ikon = "arti",
                Size = new Size(h, h),
                Location = new Point(x, y),
                Yaricap = 14
            };
            arti.Click += (s, e) => BeginInvoke(new Action(YeniSayfaEkle));
            ipucu.SetToolTip(arti, "Yeni sayfa ekle");
            sekmeAlani.Controls.Add(arti);
            x += arti.Width;

            sekmeAlani.Width = x;
            UstBarYerlestir();
        }

        private void SekmeMenusu(int i, Control yer)
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add("Sonrasına yeni sayfa ekle", null, (s, e) =>
            {
                aktifSayfa = i;
                BeginInvoke(new Action(YeniSayfaEkle));
            });
            if (i > 0)
            {
                menu.Items.Add("Sayfayı çoğalt", null, (s, e) => BeginInvoke(new Action(() => SayfaCogalt(i))));
                menu.Items.Add("Sayfayı sil", null, (s, e) => BeginInvoke(new Action(() => SayfaSil(i))));
            }
            menu.Closed += (s, e) => BeginInvoke(new Action(() => menu.Dispose()));
            menu.Show(yer, new Point(0, yer.Height));
        }

        private void DurumGuncelle()
        {
            if (calisan == null) return;
            TemaPaleti t = Tema.Guncel;
            if (lblSayfaBilgi != null)
            {
                lblSayfaBilgi.Text = aktifSayfa == 0 ? "Kapak" : "Sayfa " + aktifSayfa + " / " + (calisan.Sayfalar.Count - 1);
            }
            if (lblDurum != null)
            {
                lblDurum.Text = kirli ? "● Kaydedilmedi" : "✓ Kaydedildi";
                lblDurum.ForeColor = kirli ? t.Vurgu : t.SolukMetin;
            }
            if (btnOnceki != null) btnOnceki.Enabled = aktifSayfa > 0;
            if (btnSonraki != null) btnSonraki.Enabled = aktifSayfa < calisan.Sayfalar.Count - 1;
        }

        private void GecmisDugmeleriniGuncelle()
        {
            if (tuval == null) return;
            if (btnGeriAl != null) btnGeriAl.Enabled = tuval.GeriAlinabilir;
            if (btnYinele != null) btnYinele.Enabled = tuval.Yinelenebilir;
        }

        private void AracSec(string anahtar)
        {
            aktifArac = anahtar;
            if (tuval != null)
            {
                tuval.DuzenlemeyiBitir();
                tuval.Arac = anahtar;
                tuval.Invalidate();
            }
            foreach (KeyValuePair<string, Dugme> kv in aracDugmeleri) kv.Value.Secili = kv.Key == anahtar;
            sagPanelAcik = true;
            SagPanelDurumunuUygula();
            SagPaneliKur();
        }

        private void SecimDegistiGuncelle()
        {
            if (aktifArac == "sec" || aktifArac == "yazi" || aktifArac == "foto" || aktifArac == "sticker")
            {
                BeginInvoke(new Action(SagPaneliKur));
            }
        }

        // =====================================================================
        //  SAĞ PANEL YARDIMCILARI
        // =====================================================================
        private int PW => P(344) - P(28) - SystemInformation.VerticalScrollBarWidth - P(6);

        private T SagEkle<T>(T c, int ust = 0, int alt = 8) where T : Control
        {
            c.Margin = new Padding(0, P(ust), 0, P(alt));
            sagAkis!.Controls.Add(c);
            return c;
        }

        private Label SagBaslik(string metin)
        {
            TemaPaleti t = Tema.Guncel;
            return SagEkle(Etiket(metin, 9.5f, true, t.SolukMetin, t.Yuzey), 12, 6);
        }

        private Label SagNot(string metin)
        {
            TemaPaleti t = Tema.Guncel;
            Label l = Etiket(metin, 9.5f, false, t.SolukMetin, t.Yuzey);
            l.MaximumSize = new Size(PW, 0);
            return SagEkle(l, 0, 8);
        }

        private FlowLayoutPanel SagSatir()
        {
            return SagEkle(new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = true,
                FlowDirection = FlowDirection.LeftToRight,
                MaximumSize = new Size(PW, 0),
                BackColor = Tema.Guncel.Yuzey,
                Padding = new Padding(0)
            }, 0, 2);
        }

        private Dugme SagDugme(FlowLayoutPanel? satir, string metin, string ikon, DugmeStili stil, int g, int y, Action tikla)
        {
            Dugme d = new Dugme
            {
                Text = metin,
                Ikon = ikon,
                Stil = stil,
                Size = new Size(P(g), P(y)),
                Yaricap = 14,
                Kalin = stil == DugmeStili.Birincil
            };
            d.Click += (s, e) => tikla();
            if (satir != null)
            {
                d.Margin = new Padding(0, 0, P(6), P(6));
                satir.Controls.Add(d);
            }
            else
            {
                SagEkle(d, 0, 8);
            }
            return d;
        }

        private void SagKaydirici(string etiket, int min, int max, int deger, Action<int> degisti, string birim = "")
        {
            TemaPaleti t = Tema.Guncel;
            Panel satir = SagEkle(new TamponluPanel { Size = new Size(PW, P(58)), BackColor = t.Yuzey }, 4, 2);

            Label l = Etiket(etiket, 9.5f, true, t.SolukMetin, t.Yuzey);
            l.Location = new Point(0, P(2));
            Label v = Etiket(deger + birim, 9.5f, true, t.Metin, t.Yuzey);
            v.Location = new Point(PW - v.PreferredWidth, P(2));

            Kaydirici k = new Kaydirici
            {
                Minimum = min,
                Maksimum = max,
                Deger = deger,
                Size = new Size(PW, P(30)),
                Location = new Point(0, P(24))
            };
            k.DegerDegisti += (s, e) =>
            {
                v.Text = k.Deger + birim;
                v.Location = new Point(PW - v.PreferredWidth, P(2));
                degisti(k.Deger);
            };
            satir.Controls.AddRange(new Control[] { l, v, k });
        }

        private void SagPalet(Color[] renkler, Color secili, Action<Color> sec, bool ozelRenk = true)
        {
            FlowLayoutPanel satir = SagSatir();
            List<Dugme> liste = new List<Dugme>();
            foreach (Color c in renkler)
            {
                Color renk = c;
                Dugme d = new Dugme
                {
                    OzelRenk = renk,
                    Size = new Size(P(36), P(36)),
                    Margin = new Padding(0, 0, P(4), P(4)),
                    Secili = renk.ToArgb() == secili.ToArgb()
                };
                d.Click += (s, e) =>
                {
                    foreach (Dugme x in liste) x.Secili = false;
                    d.Secili = true;
                    sec(renk);
                };
                liste.Add(d);
                satir.Controls.Add(d);
            }

            if (ozelRenk)
            {
                SagDugme(null, "Özel renk…", "", DugmeStili.Ikincil, 140, 38, () =>
                {
                    using (ColorDialog cd = new ColorDialog { Color = secili, FullOpen = true })
                    {
                        if (cd.ShowDialog(this) != DialogResult.OK) return;
                        foreach (Dugme x in liste) x.Secili = false;
                        sec(cd.Color);
                    }
                });
            }
        }

        private void SagAnahtar(string etiket, bool deger, Action<bool> degisti)
        {
            TemaPaleti t = Tema.Guncel;
            Panel satir = SagEkle(new TamponluPanel { Size = new Size(PW, P(40)), BackColor = t.Yuzey }, 4, 4);
            Label l = Etiket(etiket, 10f, true, t.Metin, t.Yuzey);
            l.Location = new Point(0, P(8));
            Anahtar a = new Anahtar { Acik = deger, Location = new Point(PW - P(50), P(6)) };
            a.DegerDegisti += (s, e) => degisti(a.Acik);
            satir.Controls.AddRange(new Control[] { l, a });
        }

        private void SeciliIslemSatiri()
        {
            if (tuval == null || tuval.Secili == null) return;
            SagBaslik("Seçili öğe");
            FlowLayoutPanel satir = SagSatir();
            int bw = (PW - 3 * P(6)) / 4;
            SagDugme(satir, "Öne", "", DugmeStili.Ikincil, bw * 100 / Dpi.P(100), 38, () => tuval.OneGetir());
            SagDugme(satir, "Arkaya", "", DugmeStili.Ikincil, bw * 100 / Dpi.P(100), 38, () => tuval.ArkayaGonder());
            SagDugme(satir, "Çoğalt", "", DugmeStili.Ikincil, bw * 100 / Dpi.P(100), 38, () => tuval.SeciliCogalt());
            Dugme sil = SagDugme(satir, "Sil", "", DugmeStili.Ikincil, bw * 100 / Dpi.P(100), 38, () => tuval.SeciliSil());
            sil.Tehlikeli = true;
            foreach (Control c in satir.Controls) ((Dugme)c).MetinPt = 9f;
        }

        private void MetinStiliUygula(Action<Oge> islem, string anahtar)
        {
            islem(yeniMetin);
            if (tuval != null && tuval.Secili != null && tuval.Secili.Tur == "metin")
            {
                tuval.SeciliyiDegistir(islem, anahtar);
            }
        }

        private void SagPaneliKur()
        {
            if (sagAkis == null || tuval == null || calisan == null) return;

            sagAkis.SuspendLayout();
            while (sagAkis.Controls.Count > 0) sagAkis.Controls[0].Dispose();

            string baslik = "Seç";
            switch (aktifArac)
            {
                case "sec": baslik = "Seçim"; SecPaneli(); break;
                case "yazi": baslik = "Yazı"; YaziPaneli(); break;
                case "foto": baslik = "Fotoğraf"; FotoPaneli(); break;
                case "sticker": baslik = "Sticker"; StickerPaneli(); break;
                case "sablon": baslik = "Şablon ve arka plan"; SablonPaneli(); break;
                case "cizim": baslik = "Çizim"; CizimPaneli(); break;
                case "arkaplan": baslik = "Arka plan"; ArkaPlanPaneli(); break;
            }
            if (sagBaslikEtiketi != null) sagBaslikEtiketi.Text = baslik;

            sagAkis.ResumeLayout(true);
        }

        // =====================================================================
        //  PANELLER
        // =====================================================================
        private void SecPaneli()
        {
            if (tuval == null) return;
            if (tuval.Secili == null)
            {
                SagNot("Sayfadaki bir yazıyı, stickerı ya da fotoğrafı seç. Sürükleyerek taşıyabilir, köşedeki noktadan boyutlandırabilirsin.");
                SagNot("Sağ tık menüsü ve klavye kısayolları da çalışır: Delete siler, Ctrl+D çoğaltır, ok tuşları oynatır.");
                return;
            }

            string tur = tuval.Secili.Tur == "metin" ? "Yazı" : (tuval.Secili.Tur == "foto" ? "Fotoğraf" : "Sticker");
            SagNot(tur + " seçili.");
            SeciliIslemSatiri();
            if (tuval.Secili.Tur != "metin")
            {
                SagKaydirici("Opaklık", 10, 100, tuval.Secili.Opaklik, v => tuval.SeciliyiDegistir(o => o.Opaklik = v, "opaklik"), "%");
            }
        }

        private void YaziPaneli()
        {
            if (tuval == null) return;
            Oge kaynak = tuval.Secili != null && tuval.Secili.Tur == "metin" ? tuval.Secili : yeniMetin;

            SagNot("Sayfada boş bir yere tıklayarak yazı ekle. Yazıya tıklayıp seçtikten sonra tekrar tıklayınca ya da çift tıklayınca düzenleyebilirsin.");
            SagDugme(null, "Yazı ekle", "yazi", DugmeStili.Birincil, 280, 46, () => tuval.MetinEkle());

            SagBaslik("Yazı stili");
            FlowLayoutPanel stiller = SagSatir();
            List<Dugme> stilDugmeleri = new List<Dugme>();
            int bw = (PW - 2 * P(6)) / 3;
            foreach ((string Etiket, string Aile) y in YaziAileleri)
            {
                string aile = y.Aile;
                Dugme d = new Dugme
                {
                    Text = y.Etiket,
                    YaziAilesi = aile,
                    MetinPt = 9.5f,
                    Size = new Size(bw, P(42)),
                    Margin = new Padding(0, 0, P(6), P(6)),
                    Yaricap = 12,
                    Secili = kaynak.Aile == aile
                };
                d.Click += (s, e) =>
                {
                    foreach (Dugme x in stilDugmeleri) x.Secili = false;
                    d.Secili = true;
                    MetinStiliUygula(o => o.Aile = aile, "aile");
                };
                stilDugmeleri.Add(d);
                stiller.Controls.Add(d);
            }

            SagKaydirici("Boyut", 8, 72, (int)Math.Round(kaynak.Boyut), v => MetinStiliUygula(o => o.Boyut = v, "boyut"), " pt");

            FlowLayoutPanel bicim = SagSatir();
            Dugme bB = new Dugme { Text = "B", Kalin = true, Size = new Size(P(48), P(40)), Margin = new Padding(0, 0, P(6), P(6)), Yaricap = 12, Secili = kaynak.Kalin };
            Dugme bI = new Dugme { Text = "I", Size = new Size(P(48), P(40)), Margin = new Padding(0, 0, P(6), P(6)), Yaricap = 12, Secili = kaynak.Italik };
            Dugme bU = new Dugme { Text = "U", Size = new Size(P(48), P(40)), Margin = new Padding(0, 0, P(14), P(6)), Yaricap = 12, Secili = kaynak.AltCizgi };
            bB.Click += (s, e) => { bool v = !bB.Secili; bB.Secili = v; MetinStiliUygula(o => o.Kalin = v, "kalin"); };
            bI.Click += (s, e) => { bool v = !bI.Secili; bI.Secili = v; MetinStiliUygula(o => o.Italik = v, "italik"); };
            bU.Click += (s, e) => { bool v = !bU.Secili; bU.Secili = v; MetinStiliUygula(o => o.AltCizgi = v, "altcizgi"); };
            bicim.Controls.AddRange(new Control[] { bB, bI, bU });

            List<Dugme> hizalar = new List<Dugme>();
            string[] hizaAdlari = { "Sol", "Orta", "Sağ" };
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                Dugme d = new Dugme
                {
                    Text = hizaAdlari[i],
                    Size = new Size(P(54), P(40)),
                    Margin = new Padding(0, 0, P(4), P(6)),
                    Yaricap = 12,
                    MetinPt = 9f,
                    Secili = kaynak.Hiza == i
                };
                d.Click += (s, e) =>
                {
                    foreach (Dugme x in hizalar) x.Secili = false;
                    d.Secili = true;
                    MetinStiliUygula(o => o.Hiza = idx, "hiza");
                };
                hizalar.Add(d);
                bicim.Controls.Add(d);
            }

            SagBaslik("Renk");
            SagPalet(PaletRenkleri, Color.FromArgb(kaynak.Renk), c => MetinStiliUygula(o => o.Renk = c.ToArgb(), "renk"));
            SagKaydirici("Opaklık", 10, 100, kaynak.Opaklik, v => MetinStiliUygula(o => o.Opaklik = v, "opaklik"), "%");

            if (tuval.Secili != null) SeciliIslemSatiri();
        }

        private void FotoPaneli()
        {
            if (tuval == null) return;
            SagNot("Bilgisayarındaki bir fotoğrafı bu sayfaya ekle. Sürükleyerek taşı, köşedeki noktadan boyutunu değiştir. Kapakta da iç sayfalarda da kullanabilirsin.");
            SagDugme(null, "Fotoğraf ekle…", "foto", DugmeStili.Birincil, 280, 46, FotoSecVeEkle);

            if (tuval.Secili != null && tuval.Secili.Tur == "foto")
            {
                SagKaydirici("Opaklık", 10, 100, tuval.Secili.Opaklik, v => tuval.SeciliyiDegistir(o => o.Opaklik = v, "opaklik"), "%");
                SeciliIslemSatiri();
            }
        }

        private void FotoSecVeEkle()
        {
            if (tuval == null) return;
            using (OpenFileDialog ofd = new OpenFileDialog
            {
                Title = "Fotoğraf seç",
                Filter = "Resimler|*.jpg;*.jpeg;*.png;*.bmp;*.gif",
                Multiselect = true
            })
            {
                if (ofd.ShowDialog(this) != DialogResult.OK) return;
                foreach (string dosya in ofd.FileNames)
                {
                    try
                    {
                        tuval.FotoEkle(Depo.GorselKaydet(dosya));
                    }
                    catch (Exception)
                    {
                        MessageBox.Show(this, "Bu dosya bir resim olarak açılamadı:\n" + dosya, "CutePlanner");
                    }
                }
            }
        }

        private void StickerPaneli()
        {
            if (tuval == null) return;
            TemaPaleti t = Tema.Guncel;

            SagNot("Bir stickera tıklayarak sayfaya ekle. Kendi paketlerini ana menüdeki Sticker'larım bölümünde oluşturabilirsin.");

            FlowLayoutPanel sekmeler = SagSatir();
            List<(string Id, string Ad)> paketler = new List<(string Id, string Ad)> { ("hazir", "Hazır"), ("semboller", "Semboller") };
            foreach (StickerPaketi p in Depo.Veri.StickerPaketleri) paketler.Add((p.Id, p.Ad));
            if (!paketler.Any(x => x.Id == stickerSekmesi)) stickerSekmesi = "hazir";

            foreach ((string Id, string Ad) p in paketler)
            {
                string id = p.Id;
                Dugme d = new Dugme
                {
                    Text = p.Ad,
                    Size = new Size(Math.Max(P(70), TextRenderer.MeasureText(p.Ad, Fontlar.Pt("Segoe UI", 10f)).Width + P(28)), P(38)),
                    Margin = new Padding(0, 0, P(6), P(6)),
                    Yaricap = 19,
                    Secili = id == stickerSekmesi
                };
                d.Click += (s, e) =>
                {
                    stickerSekmesi = id;
                    BeginInvoke(new Action(SagPaneliKur));
                };
                sekmeler.Controls.Add(d);
            }

            IEnumerable<string> ogeler;
            if (stickerSekmesi == "hazir") ogeler = SayfaCizici.HazirStickerler;
            else if (stickerSekmesi == "semboller") ogeler = SayfaCizici.Semboller;
            else ogeler = Depo.Veri.StickerPaketleri.FirstOrDefault(x => x.Id == stickerSekmesi)?.Ogeler ?? new List<string>();

            FlowLayoutPanel izgara = SagSatir();
            int sayi = 0;
            foreach (string kaynak in ogeler)
            {
                string k = kaynak;
                StickerKutusu kutu = new StickerKutusu { Kaynak = k, Size = new Size(P(66), P(66)), Margin = new Padding(0, 0, P(6), P(6)) };
                kutu.Click += (s, e) => tuval.StickerEkle(k);
                izgara.Controls.Add(kutu);
                sayi++;
            }
            if (sayi == 0)
            {
                izgara.Controls.Add(Etiket("Bu paket boş. Sticker'larım bölümünden resim ekleyebilirsin.", 9.5f, false, t.SolukMetin, t.Yuzey));
            }

            if (tuval.Secili != null && tuval.Secili.Tur == "sticker")
            {
                SagKaydirici("Opaklık", 10, 100, tuval.Secili.Opaklik, v => tuval.SeciliyiDegistir(o => o.Opaklik = v, "opaklik"), "%");
                if (tuval.Secili.Kaynak.StartsWith("s:"))
                {
                    SagBaslik("Sembol rengi");
                    SagPalet(PaletRenkleri, Color.FromArgb(tuval.Secili.Renk), c => tuval.SeciliyiDegistir(o => o.Renk = c.ToArgb(), "renk"));
                }
                SeciliIslemSatiri();
            }
        }

        private static DateTime AyOku(string veri)
        {
            DateTime d;
            return DateTime.TryParseExact(veri, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out d) ? d : DateTime.Today;
        }

        private void SablonPaneli()
        {
            if (tuval == null || tuval.Aktif == null) return;
            Sayfa sayfa = tuval.Aktif;

            if (sayfa.Kapak)
            {
                SagNot("Şablonlar ve çizgili / kareli / noktalı desenler iç sayfalarda kullanılır. Kapağın rengini Arka plan aracından değiştirebilirsin.");
                return;
            }

            SagNot("Şablon sayfanın arka katmanına çizilir; üstüne yazı, sticker, fotoğraf ve çizim ekleyebilirsin.");

            SagBaslik("Sayfa deseni");
            FlowLayoutPanel desenler = SagSatir();
            List<Dugme> desenDugmeleri = new List<Dugme>();
            (string Anahtar, string Ad)[] liste = { ("bos", "Boş"), ("cizgili", "Çizgili"), ("kareli", "Kareli"), ("noktali", "Noktalı") };
            int dw = (PW - P(6)) / 2;
            foreach ((string Anahtar, string Ad) d0 in liste)
            {
                string key = d0.Anahtar;
                Dugme d = new Dugme
                {
                    Text = d0.Ad,
                    Size = new Size(dw, P(40)),
                    Margin = new Padding(0, 0, P(6), P(6)),
                    Yaricap = 12,
                    Secili = sayfa.ArkaPlan == key
                };
                d.Click += (s, e) =>
                {
                    foreach (Dugme x in desenDugmeleri) x.Secili = false;
                    d.Secili = true;
                    tuval.SayfaDegistir(sy => sy.ArkaPlan = key);
                };
                desenDugmeleri.Add(d);
                desenler.Controls.Add(d);
            }

            SagBaslik("Hazır şablonlar");
            if (sayfa.Sablon == "aylik")
            {
                FlowLayoutPanel ay = SagSatir();
                TemaPaleti t = Tema.Guncel;
                DateTime d = AyOku(sayfa.SablonVeri);
                Dugme on = new Dugme { Ikon = "geri", Size = new Size(P(40), P(38)), Margin = new Padding(0, 0, P(6), P(6)), Yaricap = 12 };
                Label l = Etiket(Tr.TextInfo.ToTitleCase(d.ToString("MMMM yyyy", Tr)), 10.5f, true, t.Metin, t.Yuzey);
                l.Margin = new Padding(P(4), P(8), P(10), 0);
                Dugme sn = new Dugme { Ikon = "ileri", Size = new Size(P(40), P(38)), Margin = new Padding(0, 0, P(6), P(6)), Yaricap = 12 };
                on.Click += (s, e) =>
                {
                    tuval.SayfaDegistir(sy => sy.SablonVeri = AyOku(sy.SablonVeri).AddMonths(-1).ToString("yyyy-MM"));
                    BeginInvoke(new Action(SagPaneliKur));
                };
                sn.Click += (s, e) =>
                {
                    tuval.SayfaDegistir(sy => sy.SablonVeri = AyOku(sy.SablonVeri).AddMonths(1).ToString("yyyy-MM"));
                    BeginInvoke(new Action(SagPaneliKur));
                };
                ay.Controls.AddRange(new Control[] { on, l, sn });
            }

            FlowLayoutPanel kartlar = SagSatir();
            List<SablonKarti> kartListesi = new List<SablonKarti>();
            int kw = (PW - P(8)) / 2;

            void KartEkle(string anahtar, string ad)
            {
                SablonKarti k = new SablonKarti
                {
                    Anahtari = anahtar,
                    Ad = ad,
                    Size = new Size(kw, P(214)),
                    Margin = new Padding(0, 0, P(8), P(8)),
                    Secili = sayfa.Sablon == anahtar
                };
                k.Click += (s, e) =>
                {
                    foreach (SablonKarti x in kartListesi) x.Secili = false;
                    k.Secili = true;
                    tuval.SayfaDegistir(sy =>
                    {
                        sy.Sablon = anahtar;
                        sy.SablonVeri = anahtar == "aylik" ? DateTime.Today.ToString("yyyy-MM") : "";
                    });
                    BeginInvoke(new Action(SagPaneliKur));
                };
                kartListesi.Add(k);
                kartlar.Controls.Add(k);
            }

            KartEkle("", "Şablonsuz");
            foreach ((string Anahtar, string Ad) sb in SayfaCizici.Sablonlar) KartEkle(sb.Anahtar, sb.Ad);
        }

        private void CizimPaneli()
        {
            if (tuval == null) return;

            SagNot("Sayfaya serbestçe çiz. Silgi çizgileri parça parça siler. Ctrl+Z son çizgiyi geri alır.");

            List<Dugme> araclar = new List<Dugme>();
            int fw = (PW - 2 * P(6)) / 3;

            void AracEkle(FlowLayoutPanel satir, string anahtar, string ad, string ikon, int genislik)
            {
                Dugme d = new Dugme
                {
                    Text = ad,
                    Ikon = ikon,
                    Tag = anahtar,
                    Size = new Size(genislik, P(44)),
                    Margin = new Padding(0, 0, P(6), P(6)),
                    Yaricap = 12,
                    MetinPt = 9f,
                    Secili = tuval.CizimAraci == anahtar
                };
                d.Click += (s, e) =>
                {
                    string onceki = tuval.CizimAraci;
                    tuval.CizimAraci = anahtar;
                    if (anahtar == "fosforlu")
                    {
                        tuval.CizimKalinligi = 18f;
                        tuval.CizimOpaklik = 40;
                    }
                    else if (anahtar == "silgi")
                    {
                        tuval.CizimKalinligi = Math.Max(tuval.CizimKalinligi, 14f);
                    }
                    else if (onceki == "fosforlu" || onceki == "silgi")
                    {
                        tuval.CizimKalinligi = 4f;
                        tuval.CizimOpaklik = 100;
                    }
                    BeginInvoke(new Action(SagPaneliKur));
                };
                araclar.Add(d);
                satir.Controls.Add(d);
            }

            SagBaslik("Fırça");
            FlowLayoutPanel s1 = SagSatir();
            AracEkle(s1, "kalem", "Kalem", "cizim", fw);
            AracEkle(s1, "fosforlu", "Fosforlu", "fosforlu", fw);
            AracEkle(s1, "silgi", "Silgi", "silgi", fw);

            SagBaslik("Şekiller");
            FlowLayoutPanel s2 = SagSatir();
            int sw = (PW - 4 * P(6)) / 5;
            AracEkle(s2, "cizgi", "", "cizgi", sw);
            AracEkle(s2, "ok", "", "ok", sw);
            AracEkle(s2, "dikdortgen", "", "dikdortgen", sw);
            AracEkle(s2, "elips", "", "elips", sw);
            AracEkle(s2, "ucgen", "", "ucgen", sw);

            if (tuval.CizimAraci != "silgi")
            {
                SagBaslik("Renk");
                SagPalet(PaletRenkleri, tuval.CizimRengi, c => tuval.CizimRengi = c);
            }

            SagKaydirici(tuval.CizimAraci == "silgi" ? "Silgi boyutu" : "Kalınlık", 1, 60, (int)Math.Round(tuval.CizimKalinligi), v => tuval.CizimKalinligi = v, " px");
            if (tuval.CizimAraci != "silgi")
            {
                SagKaydirici("Opaklık", 10, 100, tuval.CizimOpaklik, v => tuval.CizimOpaklik = v, "%");
                bool sekil = tuval.CizimAraci == "dikdortgen" || tuval.CizimAraci == "elips" || tuval.CizimAraci == "ucgen";
                if (sekil) SagAnahtar("Şekli doldur", tuval.CizimDolgu, v => tuval.CizimDolgu = v);
            }

            SagBaslik("İşlemler");
            FlowLayoutPanel s3 = SagSatir();
            int iw = (PW - 2 * P(6)) / 3;
            Dugme geriAl = new Dugme { Text = "Geri al", Ikon = "geriAl", Size = new Size(iw, P(42)), Margin = new Padding(0, 0, P(6), P(6)), Yaricap = 12, MetinPt = 9f };
            geriAl.Click += (s, e) => tuval.GeriAl();
            Dugme yinele = new Dugme { Text = "Yinele", Ikon = "yinele", Size = new Size(iw, P(42)), Margin = new Padding(0, 0, P(6), P(6)), Yaricap = 12, MetinPt = 9f };
            yinele.Click += (s, e) => tuval.Yinele();
            Dugme temizle = new Dugme { Text = "Temizle", Ikon = "sil", Tehlikeli = true, Size = new Size(iw, P(42)), Margin = new Padding(0, 0, P(6), P(6)), Yaricap = 12, MetinPt = 9f };
            temizle.Click += (s, e) => tuval.SayfaDegistir(sy => sy.Cizimler.Clear());
            s3.Controls.AddRange(new Control[] { geriAl, yinele, temizle });
        }

        private void ArkaPlanPaneli()
        {
            if (tuval == null || tuval.Aktif == null) return;
            Sayfa sayfa = tuval.Aktif;

            if (sayfa.Kapak)
            {
                SagNot("Kapağın ve ciltin rengini seç.");
                SagBaslik("Kapak rengi");
                SagPalet(SayfaCizici.KagitRenkleri, Color.FromArgb(sayfa.KagitRengi), c => tuval.SayfaDegistir(sy => sy.KagitRengi = c.ToArgb(), "kagit"));
                SagBaslik("Cilt rengi");
                SagPalet(SayfaCizici.SeritRenkleri, Color.FromArgb(sayfa.SeritRengi), c => tuval.SayfaDegistir(sy => sy.SeritRengi = c.ToArgb(), "serit"));
            }
            else
            {
                SagNot("Bu sayfanın kağıt rengini seç. Çizgili, kareli ve noktalı desenler için Şablon aracını kullan.");
                SagBaslik("Kağıt rengi");
                SagPalet(SayfaCizici.KagitRenkleri, Color.FromArgb(sayfa.KagitRengi), c => tuval.SayfaDegistir(sy => sy.KagitRengi = c.ToArgb(), "kagit"));
            }
        }
    }
}
