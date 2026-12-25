using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace CutePlanner
{
    public partial class Form1
    {
        // =====================================================================
        //  ORTAK: LİSTE SATIRI (hatırlatıcı ve hedefler için)
        // =====================================================================
        private Panel ListeSatiri(FlowLayoutPanel akis, string metin, bool bitti, string yan, Action<bool> bittiDegisti, Action sil)
        {
            TemaPaleti t = Tema.Guncel;
            Color zemin = akis.BackColor;

            TamponluPanel satir = new TamponluPanel
            {
                Height = P(50),
                Width = Math.Max(P(200), akis.ClientSize.Width - P(8)),
                BackColor = zemin,
                Margin = new Padding(0, 0, 0, P(4))
            };

            Dugme kutu = new Dugme
            {
                Stil = DugmeStili.Kutucuk,
                Secili = bitti,
                Size = new Size(P(36), P(36)),
                Location = new Point(P(4), P(7))
            };

            Label lbl = new Label
            {
                Text = metin,
                AutoEllipsis = true,
                Font = Fontlar.Pt("Segoe UI", 11f, bitti ? FontStyle.Strikeout : FontStyle.Regular),
                ForeColor = bitti ? t.SolukMetin : t.Metin,
                BackColor = zemin,
                TextAlign = ContentAlignment.MiddleLeft
            };

            Label lblYan = new Label
            {
                Text = yan,
                AutoSize = false,
                Size = new Size(P(60), P(50)),
                Font = Fontlar.Pt("Segoe UI", 10f),
                ForeColor = t.SolukMetin,
                BackColor = zemin,
                TextAlign = ContentAlignment.MiddleRight,
                Visible = yan.Length > 0
            };

            Dugme btnSil = new Dugme
            {
                Stil = DugmeStili.Hayalet,
                Ikon = "sil",
                Tehlikeli = true,
                Size = new Size(P(36), P(36)),
                Yaricap = 12
            };

            void Yerles()
            {
                btnSil.Location = new Point(satir.Width - P(42), P(7));
                int sag = btnSil.Left - P(6);
                if (lblYan.Visible)
                {
                    lblYan.Location = new Point(sag - lblYan.Width, 0);
                    sag = lblYan.Left - P(4);
                }
                lbl.Location = new Point(P(48), 0);
                lbl.Size = new Size(Math.Max(P(40), sag - P(48)), P(50));
            }

            satir.Resize += (s, e) => Yerles();
            Yerles();

            kutu.Click += (s, e) =>
            {
                bool yeni = !kutu.Secili;
                kutu.Secili = yeni;
                BeginInvoke(new Action(() => bittiDegisti(yeni)));
            };
            btnSil.Click += (s, e) => BeginInvoke(new Action(sil));

            satir.Controls.AddRange(new Control[] { kutu, lbl, lblYan, btnSil });
            return satir;
        }

        private static void AkisGenislikleriniAyarla(FlowLayoutPanel akis)
        {
            foreach (Control c in akis.Controls)
            {
                if (c is TamponluPanel) c.Width = Math.Max(P(200), akis.ClientSize.Width - P(8));
            }
        }

        // =====================================================================
        //  TAKVİM
        // =====================================================================
        private DateTime takvimAy = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        private DateTime secilenGun = DateTime.Today;
        private readonly GunHucresi[] gunHucreleri = new GunHucresi[42];
        private Label? lblTakvimAy;
        private Label? lblSecilenGun;
        private FlowLayoutPanel? hatirlaticiAkisi;

        private void TakvimSayfasi(Panel hedef)
        {
            TemaPaleti t = Tema.Guncel;

            Panel sol = new TamponluPanel { Dock = DockStyle.Fill, BackColor = t.Zemin, Padding = new Padding(0, 0, P(20), 0) };
            Panel sag = new TamponluPanel
            {
                Dock = DockStyle.Right,
                Width = P(400),
                BackColor = t.Yuzey,
                Padding = new Padding(P(22), P(10), P(22), P(18))
            };
            sag.Paint += (s, e) =>
            {
                using (Pen p = new Pen(t.Kenar, 1.2f)) e.Graphics.DrawLine(p, 0, 0, 0, sag.Height);
            };

            // ---- sol: ay başlığı + ızgara
            Panel ust = new TamponluPanel { Dock = DockStyle.Top, Height = P(64), BackColor = t.Zemin };
            lblTakvimAy = Etiket("", 16f, true, t.Metin, t.Zemin);
            lblTakvimAy.Location = new Point(P(4), P(16));

            Dugme bOnceki = new Dugme { Ikon = "geri", Size = new Size(P(44), P(44)), Yaricap = 22 };
            Dugme bBugun = new Dugme { Text = "Bugün", Size = new Size(P(90), P(44)), Yaricap = 22 };
            Dugme bSonraki = new Dugme { Ikon = "ileri", Size = new Size(P(44), P(44)), Yaricap = 22 };
            ust.Controls.AddRange(new Control[] { lblTakvimAy, bOnceki, bBugun, bSonraki });

            void UstYerles()
            {
                int sagKenar = ust.ClientSize.Width - P(20);
                bSonraki.Location = new Point(sagKenar - bSonraki.Width, P(10));
                bBugun.Location = new Point(bSonraki.Left - P(8) - bBugun.Width, P(10));
                bOnceki.Location = new Point(bBugun.Left - P(8) - bOnceki.Width, P(10));
            }
            ust.Resize += (s, e) => UstYerles();
            UstYerles();

            bOnceki.Click += (s, e) => { takvimAy = takvimAy.AddMonths(-1); TakvimiDoldur(); };
            bSonraki.Click += (s, e) => { takvimAy = takvimAy.AddMonths(1); TakvimiDoldur(); };
            bBugun.Click += (s, e) => GunSec(DateTime.Today);

            TableLayoutPanel tablo = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 7,
                RowCount = 7,
                BackColor = t.Zemin
            };
            for (int c = 0; c < 7; c++) tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 7f));
            tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, P(30)));
            for (int r = 0; r < 6; r++) tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / 6f));

            int bas = Depo.Veri.Ayarlar.HaftaBaslangic;
            for (int c = 0; c < 7; c++)
            {
                Label gun = new Label
                {
                    Text = Tr.DateTimeFormat.AbbreviatedDayNames[(bas + c) % 7],
                    Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleCenter,
                    ForeColor = t.SolukMetin,
                    BackColor = t.Zemin,
                    Font = Fontlar.Pt("Segoe UI", 10f, FontStyle.Bold)
                };
                tablo.Controls.Add(gun, c, 0);
            }

            for (int i = 0; i < 42; i++)
            {
                GunHucresi h = new GunHucresi { Dock = DockStyle.Fill, Margin = new Padding(P(3)) };
                h.Click += (s, e) => GunSec(((GunHucresi)s!).Tarih);
                gunHucreleri[i] = h;
                tablo.Controls.Add(h, i % 7, 1 + i / 7);
            }

            sol.Controls.Add(tablo);
            sol.Controls.Add(ust);

            // ---- sağ: seçilen günün hatırlatıcıları
            Panel basl = new TamponluPanel { Dock = DockStyle.Top, Height = P(76), BackColor = t.Yuzey };
            lblSecilenGun = Etiket("", 15f, true, t.Metin, t.Yuzey);
            lblSecilenGun.Location = new Point(0, P(12));
            Label alt = Etiket("Hatırlatıcılar", 10f, false, t.SolukMetin, t.Yuzey);
            alt.Location = new Point(0, P(46));
            basl.Controls.AddRange(new Control[] { lblSecilenGun, alt });

            hatirlaticiAkisi = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = t.Yuzey
            };
            FlowLayoutPanel akisRef = hatirlaticiAkisi;
            akisRef.Resize += (s, e) => AkisGenislikleriniAyarla(akisRef);

            TableLayoutPanel ekle = new TableLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = P(118),
                ColumnCount = 2,
                RowCount = 2,
                BackColor = t.Yuzey
            };
            ekle.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            ekle.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            ekle.RowStyles.Add(new RowStyle(SizeType.Absolute, P(52)));
            ekle.RowStyles.Add(new RowStyle(SizeType.Absolute, P(56)));

            TextBox txt = GirisKutusu(11f);
            txt.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            txt.Margin = new Padding(0, P(8), 0, P(8));
            ekle.Controls.Add(txt, 0, 0);
            ekle.SetColumnSpan(txt, 2);

            DateTimePicker dtp = new DateTimePicker
            {
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "HH:mm",
                ShowUpDown = true,
                ShowCheckBox = true,
                Checked = false,
                Value = DateTime.Today.AddHours(9),
                Anchor = AnchorStyles.Left | AnchorStyles.Right,
                Margin = new Padding(0, P(8), P(8), P(8)),
                Font = Fontlar.Pt("Segoe UI", 11f)
            };
            ekle.Controls.Add(dtp, 0, 1);

            Dugme btnEkle = new Dugme
            {
                Text = "Ekle",
                Stil = DugmeStili.Birincil,
                Kalin = true,
                Dock = DockStyle.Fill,
                Margin = new Padding(P(8), P(4), 0, P(4)),
                Yaricap = 14
            };
            ekle.Controls.Add(btnEkle, 1, 1);

            void HatirlaticiEkle()
            {
                string metin = txt.Text.Trim();
                if (metin.Length == 0) return;
                string anahtar = secilenGun.ToString("yyyy-MM-dd");
                if (!Depo.Veri.Hatirlaticilar.TryGetValue(anahtar, out List<Hatirlatici>? liste))
                {
                    liste = new List<Hatirlatici>();
                    Depo.Veri.Hatirlaticilar[anahtar] = liste;
                }
                liste.Add(new Hatirlatici { Metin = metin, Saat = dtp.Checked ? dtp.Value.ToString("HH:mm") : "" });
                Depo.Kaydet();
                txt.Clear();
                TakvimiDoldur();
                HatirlaticiListesiniDoldur();
                txt.Focus();
            }

            btnEkle.Click += (s, e) => HatirlaticiEkle();
            txt.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    HatirlaticiEkle();
                }
            };

            sag.Controls.Add(hatirlaticiAkisi);
            sag.Controls.Add(ekle);
            sag.Controls.Add(basl);

            hedef.Controls.Add(sol);
            hedef.Controls.Add(sag);

            TakvimiDoldur();
            HatirlaticiListesiniDoldur();
        }

        private void GunSec(DateTime gun)
        {
            secilenGun = gun.Date;
            if (gun.Month != takvimAy.Month || gun.Year != takvimAy.Year)
            {
                takvimAy = new DateTime(gun.Year, gun.Month, 1);
            }
            TakvimiDoldur();
            HatirlaticiListesiniDoldur();
        }

        private void TakvimiDoldur()
        {
            if (lblTakvimAy == null) return;
            lblTakvimAy.Text = Tr.TextInfo.ToTitleCase(takvimAy.ToString("MMMM yyyy", Tr));

            int bas = Depo.Veri.Ayarlar.HaftaBaslangic;
            int ofset = ((int)takvimAy.DayOfWeek - bas + 7) % 7;
            DateTime ilk = takvimAy.AddDays(-ofset);

            for (int i = 0; i < 42; i++)
            {
                GunHucresi h = gunHucreleri[i];
                DateTime gun = ilk.AddDays(i);
                h.Tarih = gun;
                h.DigerAy = gun.Month != takvimAy.Month;
                h.Bugun = gun.Date == DateTime.Today;
                h.Secili = gun.Date == secilenGun.Date;
                h.Adet = Depo.Veri.Hatirlaticilar.TryGetValue(gun.ToString("yyyy-MM-dd"), out List<Hatirlatici>? l) ? l.Count : 0;
                h.Invalidate();
            }
        }

        private void HatirlaticiListesiniDoldur()
        {
            if (hatirlaticiAkisi == null || lblSecilenGun == null) return;
            TemaPaleti t = Tema.Guncel;
            lblSecilenGun.Text = secilenGun.ToString("d MMMM yyyy dddd", Tr);

            FlowLayoutPanel akis = hatirlaticiAkisi;
            akis.SuspendLayout();
            while (akis.Controls.Count > 0) akis.Controls[0].Dispose();

            // Resmî, dini ve özel günler
            IReadOnlyList<OzelGun> ozelGunler = ResmiGunler.Gunler(secilenGun);
            if (ozelGunler.Count > 0)
            {
                foreach (OzelGun og in ozelGunler)
                {
                    Label ogLbl = Etiket(OzelGunMetni(og), 9.5f, og.Tatil, t.Vurgu, t.Yuzey);
                    ogLbl.MaximumSize = new Size(Math.Max(P(200), akis.ClientSize.Width - P(16)), 0);
                    ogLbl.Margin = new Padding(0, P(2), 0, P(4));
                    akis.Controls.Add(ogLbl);
                }

                Panel ayirici = new Panel
                {
                    Height = 1,
                    Width = Math.Max(P(200), akis.ClientSize.Width - P(12)),
                    BackColor = t.Kenar,
                    Margin = new Padding(0, P(4), 0, P(8))
                };
                akis.Controls.Add(ayirici);
            }

            string anahtar = secilenGun.ToString("yyyy-MM-dd");
            if (Depo.Veri.Hatirlaticilar.TryGetValue(anahtar, out List<Hatirlatici>? liste) && liste.Count > 0)
            {
                foreach (Hatirlatici h in liste.OrderBy(x => x.Saat.Length == 0 ? "99:99" : x.Saat).ToList())
                {
                    Hatirlatici hh = h;
                    akis.Controls.Add(ListeSatiri(akis, hh.Metin, hh.Bitti, hh.Saat,
                        yeni =>
                        {
                            hh.Bitti = yeni;
                            Depo.Kaydet();
                            HatirlaticiListesiniDoldur();
                        },
                        () =>
                        {
                            liste.Remove(hh);
                            if (liste.Count == 0) Depo.Veri.Hatirlaticilar.Remove(anahtar);
                            Depo.Kaydet();
                            TakvimiDoldur();
                            HatirlaticiListesiniDoldur();
                        }));
                }
            }
            else
            {
                Label bos = Etiket("Bu gün için hatırlatıcı yok.", 10.5f, false, t.SolukMetin, t.Yuzey);
                bos.Margin = new Padding(0, P(8), 0, 0);
                akis.Controls.Add(bos);
            }
            akis.ResumeLayout(true);
        }

        // =====================================================================
        //  HEDEFLER (YAPILACAKLAR LİSTESİ)
        // =====================================================================
        private string hedefFiltre = "tumu";

        private void HedeflerSayfasi(Panel hedef)
        {
            TemaPaleti t = Tema.Guncel;
            Panel kap = new TamponluPanel { Dock = DockStyle.Fill, BackColor = t.Zemin, Padding = new Padding(P(4), 0, P(4), 0) };

            FlowLayoutPanel akis = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = t.Zemin
            };
            akis.Resize += (s, e) => AkisGenislikleriniAyarla(akis);

            Panel ilerleme = new TamponluPanel { Dock = DockStyle.Top, Height = P(74), BackColor = t.Zemin };
            ilerleme.Paint += (s, e) =>
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                int toplam = Depo.Veri.Hedefler.Count;
                int biten = Depo.Veri.Hedefler.Count(h => h.Bitti);
                float oran = toplam == 0 ? 0f : biten / (float)toplam;

                TextRenderer.DrawText(g, toplam == 0 ? "Henüz hedef eklemedin" : biten + " / " + toplam + " tamamlandı",
                    Fontlar.Pt("Segoe UI", 10.5f, FontStyle.Bold), new Rectangle(0, P(10), P(300), P(24)), t.Metin,
                    TextFormatFlags.Left | TextFormatFlags.NoPrefix);

                RectangleF iz = new RectangleF(0, P(40), Math.Min(ilerleme.Width - P(10), P(560)), P(12));
                using (GraphicsPath yol = SayfaCizici.YuvarlakYol(iz, iz.Height / 2f))
                using (SolidBrush b = new SolidBrush(t.Kenar))
                {
                    g.FillPath(b, yol);
                }
                if (oran > 0f)
                {
                    RectangleF dolu = new RectangleF(iz.X, iz.Y, Math.Max(iz.Height, iz.Width * oran), iz.Height);
                    using (GraphicsPath yol = SayfaCizici.YuvarlakYol(dolu, iz.Height / 2f))
                    using (SolidBrush b = new SolidBrush(t.Vurgu))
                    {
                        g.FillPath(b, yol);
                    }
                }
            };

            Panel filtre = new TamponluPanel { Dock = DockStyle.Top, Height = P(58), BackColor = t.Zemin };
            Panel ekle = new TamponluPanel { Dock = DockStyle.Top, Height = P(66), BackColor = t.Zemin };

            TextBox txt = GirisKutusu(12f);
            txt.Location = new Point(P(4), P(10));
            txt.Width = P(420);
            Dugme btnEkle = new Dugme
            {
                Text = "Hedef ekle",
                Ikon = "arti",
                Stil = DugmeStili.Birincil,
                Kalin = true,
                Size = new Size(P(150), P(40)),
                Location = new Point(txt.Right + P(10), P(8)),
                Yaricap = 14
            };
            ekle.Controls.AddRange(new Control[] { txt, btnEkle });

            void Doldur()
            {
                akis.SuspendLayout();
                while (akis.Controls.Count > 0) akis.Controls[0].Dispose();

                IEnumerable<Hedef> liste = Depo.Veri.Hedefler;
                if (hedefFiltre == "aktif") liste = liste.Where(h => !h.Bitti);
                else if (hedefFiltre == "bitti") liste = liste.Where(h => h.Bitti);

                foreach (Hedef h in liste.ToList())
                {
                    Hedef hh = h;
                    akis.Controls.Add(ListeSatiri(akis, hh.Metin, hh.Bitti, "",
                        yeni =>
                        {
                            hh.Bitti = yeni;
                            Depo.Kaydet();
                            Doldur();
                        },
                        () =>
                        {
                            Depo.Veri.Hedefler.Remove(hh);
                            Depo.Kaydet();
                            Doldur();
                        }));
                }

                if (akis.Controls.Count == 0)
                {
                    Label bos = Etiket("Burada gösterilecek hedef yok.", 10.5f, false, t.SolukMetin, t.Zemin);
                    bos.Margin = new Padding(P(4), P(10), 0, 0);
                    akis.Controls.Add(bos);
                }
                akis.ResumeLayout(true);
                ilerleme.Invalidate();
            }

            void HedefEkle()
            {
                string metin = txt.Text.Trim();
                if (metin.Length == 0) return;
                Depo.Veri.Hedefler.Insert(0, new Hedef { Metin = metin });
                Depo.Kaydet();
                txt.Clear();
                Doldur();
                txt.Focus();
            }

            btnEkle.Click += (s, e) => HedefEkle();
            txt.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    HedefEkle();
                }
            };

            // filtre düğmeleri
            (string Anahtar, string Ad)[] filtreler = { ("tumu", "Tümü"), ("aktif", "Devam eden"), ("bitti", "Tamamlanan") };
            List<Dugme> filtreDugmeleri = new List<Dugme>();
            int fx = P(4);
            foreach ((string Anahtar, string Ad) f in filtreler)
            {
                string key = f.Anahtar;
                Dugme d = new Dugme
                {
                    Text = f.Ad,
                    Size = new Size(P(key == "aktif" ? 120 : 100), P(38)),
                    Location = new Point(fx, P(10)),
                    Yaricap = 19,
                    Secili = hedefFiltre == key
                };
                d.Click += (s, e) =>
                {
                    hedefFiltre = key;
                    foreach (Dugme x in filtreDugmeleri) x.Secili = false;
                    d.Secili = true;
                    Doldur();
                };
                filtreDugmeleri.Add(d);
                filtre.Controls.Add(d);
                fx += d.Width + P(8);
            }

            Dugme temizle = new Dugme
            {
                Text = "Tamamlananları temizle",
                Stil = DugmeStili.Hayalet,
                Tehlikeli = true,
                Size = new Size(P(210), P(38)),
                Location = new Point(fx + P(10), P(10)),
                Yaricap = 19
            };
            temizle.Click += (s, e) =>
            {
                Depo.Veri.Hedefler.RemoveAll(h => h.Bitti);
                Depo.Kaydet();
                Doldur();
            };
            filtre.Controls.Add(temizle);

            kap.Controls.Add(akis);
            kap.Controls.Add(ilerleme);
            kap.Controls.Add(filtre);
            kap.Controls.Add(ekle);
            hedef.Controls.Add(kap);
            Doldur();
        }

        // =====================================================================
        //  STICKER'LARIM
        // =====================================================================
        private string? seciliPaketId;
        private bool hazirStickerAcik;
        private Panel? stickerDetay;
        private FlowLayoutPanel? paketListesi;

        private void StickerlarSayfasi(Panel hedef)
        {
            TemaPaleti t = Tema.Guncel;

            if (Depo.Veri.StickerPaketleri.All(p => p.Id != seciliPaketId))
            {
                seciliPaketId = Depo.Veri.StickerPaketleri.Count > 0 ? Depo.Veri.StickerPaketleri[0].Id : null;
            }

            Panel sol = new TamponluPanel
            {
                Dock = DockStyle.Left,
                Width = P(290),
                BackColor = t.Yuzey,
                Padding = new Padding(P(16), P(16), P(16), P(16))
            };
            sol.Paint += (s, e) =>
            {
                using (Pen p = new Pen(t.Kenar, 1.2f)) e.Graphics.DrawLine(p, sol.Width - 1, 0, sol.Width - 1, sol.Height);
            };

            paketListesi = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = t.Yuzey
            };

            Panel ustSol = new TamponluPanel { Dock = DockStyle.Top, Height = P(112), BackColor = t.Yuzey };
            Label l = Etiket("Paketlerim", 13f, true, t.Metin, t.Yuzey);
            l.Location = new Point(P(2), P(4));
            Dugme btnYeni = new Dugme
            {
                Text = "Yeni paket",
                Ikon = "arti",
                Stil = DugmeStili.Birincil,
                Kalin = true,
                Size = new Size(P(250), P(46)),
                Location = new Point(P(2), P(46)),
                Yaricap = 14
            };
            btnYeni.Click += (s, e) =>
            {
                string? ad = GirdiPenceresi.Sor(this, "Yeni sticker paketi", "Paketin adı:", "Yeni paket");
                if (ad == null) return;
                StickerPaketi p = new StickerPaketi { Ad = ad };
                Depo.Veri.StickerPaketleri.Add(p);
                seciliPaketId = p.Id;
                hazirStickerAcik = true;
                Depo.Kaydet();
                PaketListesiniDoldur();
                PaketDetayiniDoldur();
            };
            ustSol.Controls.AddRange(new Control[] { l, btnYeni });

            sol.Controls.Add(paketListesi);
            sol.Controls.Add(ustSol);

            stickerDetay = new TamponluPanel
            {
                Dock = DockStyle.Fill,
                BackColor = t.Zemin,
                Padding = new Padding(P(26), 0, 0, 0)
            };

            hedef.Controls.Add(stickerDetay);
            hedef.Controls.Add(sol);

            PaketListesiniDoldur();
            PaketDetayiniDoldur();
        }

        private void PaketListesiniDoldur()
        {
            if (paketListesi == null) return;
            while (paketListesi.Controls.Count > 0) paketListesi.Controls[0].Dispose();

            foreach (StickerPaketi p in Depo.Veri.StickerPaketleri)
            {
                StickerPaketi paket = p;
                Dugme d = new Dugme
                {
                    Stil = DugmeStili.Menu,
                    Text = paket.Ad + "  (" + paket.Ogeler.Count + ")",
                    Ikon = "stickerPaket",
                    Size = new Size(P(250), P(48)),
                    Margin = new Padding(0, 0, 0, P(4)),
                    Yaricap = 14,
                    Secili = paket.Id == seciliPaketId
                };
                d.Click += (s, e) =>
                {
                    seciliPaketId = paket.Id;
                    foreach (Control c in paketListesi.Controls)
                    {
                        if (c is Dugme dd) dd.Secili = false;
                    }
                    d.Secili = true;
                    PaketDetayiniDoldur();
                };
                paketListesi.Controls.Add(d);
            }
        }

        private void PaketDetayiniDoldur()
        {
            if (stickerDetay == null) return;
            TemaPaleti t = Tema.Guncel;
            while (stickerDetay.Controls.Count > 0) stickerDetay.Controls[0].Dispose();

            StickerPaketi? paket = Depo.Veri.StickerPaketleri.FirstOrDefault(x => x.Id == seciliPaketId);
            if (paket == null)
            {
                Label bos = Etiket("Soldan bir paket seç ya da yeni paket oluştur.", 11f, false, t.SolukMetin, t.Zemin);
                bos.Location = new Point(P(30), P(24));
                stickerDetay.Controls.Add(bos);
                return;
            }

            FlowLayoutPanel izgara = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                WrapContents = true,
                BackColor = t.Zemin,
                Padding = new Padding(0, P(6), 0, 0)
            };

            foreach (string kaynak in paket.Ogeler.ToList())
            {
                string k = kaynak;
                StickerKutusu kutu = new StickerKutusu { Kaynak = k, Size = new Size(P(88), P(88)), Margin = new Padding(0, 0, P(10), P(10)) };
                ContextMenuStrip menu = new ContextMenuStrip();
                menu.Items.Add("Paketten kaldır", null, (s, e) =>
                {
                    paket.Ogeler.Remove(k);
                    Depo.Kaydet();
                    PaketListesiniDoldur();
                    PaketDetayiniDoldur();
                });
                kutu.ContextMenuStrip = menu;
                kutu.Disposed += (s, e) => menu.Dispose();
                ipucu.SetToolTip(kutu, "Sağ tıkla: paketten kaldır");
                izgara.Controls.Add(kutu);
            }

            if (paket.Ogeler.Count == 0)
            {
                Label bos = Etiket("Bu paket boş. Resim ekle ya da hazır stickerlardan seç.", 10.5f, false, t.SolukMetin, t.Zemin);
                bos.Margin = new Padding(0, P(8), 0, 0);
                izgara.Controls.Add(bos);
            }

            Panel hazir = new TamponluPanel
            {
                Dock = DockStyle.Top,
                Height = hazirStickerAcik ? P(210) : 0,
                Visible = hazirStickerAcik,
                BackColor = t.Yuzey,
                Padding = new Padding(P(12))
            };
            FlowLayoutPanel hazirAkis = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, WrapContents = true, BackColor = t.Yuzey };
            foreach (string kaynak in SayfaCizici.HazirStickerler.Concat(SayfaCizici.Semboller))
            {
                string k = kaynak;
                StickerKutusu kutu = new StickerKutusu { Kaynak = k, Size = new Size(P(64), P(64)), Margin = new Padding(0, 0, P(8), P(8)) };
                kutu.Click += (s, e) =>
                {
                    if (!paket.Ogeler.Contains(k)) paket.Ogeler.Add(k);
                    Depo.Kaydet();
                    PaketListesiniDoldur();
                    PaketDetayiniDoldur();
                };
                hazirAkis.Controls.Add(kutu);
            }
            hazir.Controls.Add(hazirAkis);

            Panel arac = new TamponluPanel { Dock = DockStyle.Top, Height = P(62), BackColor = t.Zemin };
            Dugme btnResim = new Dugme
            {
                Text = "Resim ekle…",
                Ikon = "foto",
                Stil = DugmeStili.Birincil,
                Kalin = true,
                Size = new Size(P(170), P(44)),
                Location = new Point(0, P(8)),
                Yaricap = 14
            };
            btnResim.Click += (s, e) => PaketeResimEkle(paket);
            Dugme btnHazir = new Dugme
            {
                Text = "Hazır stickerlar",
                Ikon = "sticker",
                Size = new Size(P(190), P(44)),
                Location = new Point(btnResim.Right + P(10), P(8)),
                Yaricap = 14,
                Secili = hazirStickerAcik
            };
            btnHazir.Click += (s, e) =>
            {
                hazirStickerAcik = !hazirStickerAcik;
                BeginInvoke(new Action(PaketDetayiniDoldur));
            };
            arac.Controls.AddRange(new Control[] { btnResim, btnHazir });

            Panel baslik = new TamponluPanel { Dock = DockStyle.Top, Height = P(66), BackColor = t.Zemin };
            TextBox adKutusu = new TextBox
            {
                Text = paket.Ad,
                BorderStyle = BorderStyle.None,
                BackColor = t.Zemin,
                ForeColor = t.Metin,
                Font = Fontlar.Pt("Segoe UI", 17f, FontStyle.Bold),
                Location = new Point(0, P(14)),
                Width = P(420),
                MaxLength = 30
            };
            adKutusu.Leave += (s, e) =>
            {
                string yeni = adKutusu.Text.Trim();
                if (yeni.Length == 0) yeni = paket.Ad;
                if (yeni != paket.Ad)
                {
                    paket.Ad = yeni;
                    Depo.Kaydet();
                    PaketListesiniDoldur();
                }
                adKutusu.Text = paket.Ad;
            };
            adKutusu.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    ActiveControl = null;
                }
            };
            ipucu.SetToolTip(adKutusu, "Paket adını değiştirmek için tıkla");

            Dugme btnSil = new Dugme
            {
                Text = "Paketi sil",
                Ikon = "sil",
                Stil = DugmeStili.Hayalet,
                Tehlikeli = true,
                Size = new Size(P(130), P(40)),
                Yaricap = 14,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            baslik.Controls.AddRange(new Control[] { adKutusu, btnSil });
            baslik.Resize += (s, e) => btnSil.Location = new Point(baslik.ClientSize.Width - btnSil.Width - P(4), P(14));
            btnSil.Location = new Point(P(500), P(14));
            btnSil.Click += (s, e) =>
            {
                if (Depo.Veri.Ayarlar.SilOnay)
                {
                    DialogResult r = MessageBox.Show(this, "\"" + paket.Ad + "\" paketi silinsin mi?", "Paketi sil",
                        MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                    if (r != DialogResult.Yes) return;
                }
                Depo.Veri.StickerPaketleri.Remove(paket);
                seciliPaketId = Depo.Veri.StickerPaketleri.Count > 0 ? Depo.Veri.StickerPaketleri[0].Id : null;
                Depo.Kaydet();
                BeginInvoke(new Action(() =>
                {
                    PaketListesiniDoldur();
                    PaketDetayiniDoldur();
                }));
            };

            stickerDetay.Controls.Add(izgara);
            stickerDetay.Controls.Add(hazir);
            stickerDetay.Controls.Add(arac);
            stickerDetay.Controls.Add(baslik);
        }

        private void PaketeResimEkle(StickerPaketi paket)
        {
            using (OpenFileDialog ofd = new OpenFileDialog
            {
                Title = "Sticker resimleri seç",
                Filter = "Resimler|*.png;*.jpg;*.jpeg;*.bmp;*.gif",
                Multiselect = true
            })
            {
                if (ofd.ShowDialog(this) != DialogResult.OK) return;
                int hatali = 0;
                foreach (string dosya in ofd.FileNames)
                {
                    try
                    {
                        paket.Ogeler.Add("g:" + Depo.GorselKaydet(dosya));
                    }
                    catch (Exception)
                    {
                        hatali++;
                    }
                }
                Depo.Kaydet();
                if (hatali > 0) MessageBox.Show(this, hatali + " dosya resim olarak açılamadı.", "CutePlanner");
            }
            PaketListesiniDoldur();
            PaketDetayiniDoldur();
        }

        // =====================================================================
        //  TEMA
        // =====================================================================
        private string temaSecim = "pembe";
        private int vurguSecim;
        private bool koyuSecim;

        private void TemaSayfasi(Panel hedef)
        {
            TemaPaleti t = Tema.Guncel;
            Ayarlar ay = Depo.Veri.Ayarlar;
            temaSecim = ay.TemaAnahtari;
            vurguSecim = ay.Vurgu;
            koyuSecim = ay.Koyu;

            FlowLayoutPanel akis = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = t.Zemin
            };

            FlowLayoutPanel kartlar = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MaximumSize = new Size(P(960), 0),
                WrapContents = true,
                BackColor = t.Zemin,
                Margin = new Padding(0, P(4), 0, P(10))
            };
            List<TemaKarti> kartListesi = new List<TemaKarti>();
            foreach ((string Anahtar, string Ad) tm in Tema.Liste)
            {
                string key = tm.Anahtar;
                TemaKarti k = new TemaKarti
                {
                    Anahtari = key,
                    Ad = tm.Ad,
                    Size = new Size(P(222), P(180)),
                    Margin = new Padding(0, 0, P(14), P(14)),
                    Secili = key == temaSecim
                };
                k.Click += (s, e) =>
                {
                    temaSecim = key;
                    foreach (TemaKarti x in kartListesi) x.Secili = false;
                    k.Secili = true;
                };
                kartListesi.Add(k);
                kartlar.Controls.Add(k);
            }
            akis.Controls.Add(kartlar);

            // vurgu rengi
            FlowLayoutPanel vurguSatiri = new FlowLayoutPanel
            {
                AutoSize = true,
                WrapContents = false,
                BackColor = t.Zemin,
                Margin = new Padding(0, 0, 0, P(8))
            };
            Label vl = Etiket("Vurgu rengi", 11f, true, t.Metin, t.Zemin);
            vl.Margin = new Padding(0, P(10), P(14), 0);
            vurguSatiri.Controls.Add(vl);

            List<Dugme> renkDugmeleri = new List<Dugme>();
            Dugme temaRengi = new Dugme
            {
                Text = "Temanın rengi",
                Size = new Size(P(150), P(38)),
                Yaricap = 19,
                Margin = new Padding(0, P(2), P(10), 0),
                Secili = vurguSecim == 0
            };
            temaRengi.Click += (s, e) =>
            {
                vurguSecim = 0;
                foreach (Dugme x in renkDugmeleri) x.Secili = false;
                temaRengi.Secili = true;
            };
            vurguSatiri.Controls.Add(temaRengi);

            foreach (Color c in Tema.VurguRenkleri)
            {
                Color renk = c;
                Dugme d = new Dugme
                {
                    OzelRenk = renk,
                    Size = new Size(P(40), P(40)),
                    Margin = new Padding(0, P(1), P(6), 0),
                    Secili = vurguSecim == renk.ToArgb()
                };
                d.Click += (s, e) =>
                {
                    vurguSecim = renk.ToArgb();
                    temaRengi.Secili = false;
                    foreach (Dugme x in renkDugmeleri) x.Secili = false;
                    d.Secili = true;
                };
                renkDugmeleri.Add(d);
                vurguSatiri.Controls.Add(d);
            }
            akis.Controls.Add(vurguSatiri);

            // koyu mod
            FlowLayoutPanel koyuSatiri = new FlowLayoutPanel
            {
                AutoSize = true,
                WrapContents = false,
                BackColor = t.Zemin,
                Margin = new Padding(0, 0, 0, P(14))
            };
            Label kl = Etiket("Koyu mod", 11f, true, t.Metin, t.Zemin);
            kl.Margin = new Padding(0, P(6), P(14), 0);
            Anahtar kA = new Anahtar { Acik = koyuSecim };
            kA.DegerDegisti += (s, e) => koyuSecim = kA.Acik;
            Label kn = Etiket("Gece teması ve “Sade” zaten kendi karanlık düzenini kullanır.", 9.5f, false, t.SolukMetin, t.Zemin);
            kn.Margin = new Padding(P(14), P(8), 0, 0);
            koyuSatiri.Controls.AddRange(new Control[] { kl, kA, kn });
            akis.Controls.Add(koyuSatiri);

            // düğmeler
            FlowLayoutPanel dugmeler = new FlowLayoutPanel { AutoSize = true, WrapContents = false, BackColor = t.Zemin };
            Dugme uygula = new Dugme
            {
                Text = "Uygula",
                Stil = DugmeStili.Birincil,
                Kalin = true,
                Size = new Size(P(160), P(48)),
                Yaricap = 16,
                Margin = new Padding(0, 0, P(10), 0)
            };
            uygula.Click += (s, e) =>
            {
                ay.TemaAnahtari = temaSecim;
                ay.Vurgu = vurguSecim;
                ay.Koyu = koyuSecim;
                BeginInvoke(new Action(TemayiUygulaVeYenile));
            };
            Dugme varsayilan = new Dugme
            {
                Text = "Varsayılana dön",
                Size = new Size(P(190), P(48)),
                Yaricap = 16
            };
            varsayilan.Click += (s, e) =>
            {
                ay.TemaAnahtari = "pembe";
                ay.Vurgu = 0;
                ay.Koyu = false;
                BeginInvoke(new Action(TemayiUygulaVeYenile));
            };
            dugmeler.Controls.AddRange(new Control[] { uygula, varsayilan });
            akis.Controls.Add(dugmeler);

            hedef.Controls.Add(akis);
        }

        // =====================================================================
        //  AYARLAR
        // =====================================================================
        private Control AyarSatiri(string baslik, string aciklama, Control kontrol)
        {
            TemaPaleti t = Tema.Guncel;
            TableLayoutPanel tl = new TableLayoutPanel
            {
                ColumnCount = 2,
                RowCount = 1,
                Height = P(74),
                Width = P(800),
                BackColor = t.Yuzey,
                Margin = new Padding(0, 0, 0, P(2)),
                Tag = "satir"
            };
            tl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            tl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, P(260)));
            tl.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            Panel metin = new TamponluPanel { Dock = DockStyle.Fill, BackColor = t.Yuzey };
            Label b = Etiket(baslik, 11f, true, t.Metin, t.Yuzey);
            b.Location = new Point(P(20), P(12));
            Label a = Etiket(aciklama, 9.5f, false, t.SolukMetin, t.Yuzey);
            a.Location = new Point(P(20), P(40));
            metin.Controls.AddRange(new Control[] { b, a });

            kontrol.Anchor = AnchorStyles.Right;
            kontrol.Margin = new Padding(0, 0, P(20), 0);
            tl.Controls.Add(metin, 0, 0);
            tl.Controls.Add(kontrol, 1, 0);
            return tl;
        }

        private ComboBox AyarCombo(string[] secenekler, int secili, Action<int> degisti)
        {
            TemaPaleti t = Tema.Guncel;
            ComboBox cb = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat,
                BackColor = t.Yuzey,
                ForeColor = t.Metin,
                Font = Fontlar.Pt("Segoe UI", 10.5f),
                Width = P(220)
            };
            cb.Items.AddRange(secenekler);
            cb.SelectedIndex = Math.Clamp(secili, 0, secenekler.Length - 1);
            cb.SelectedIndexChanged += (s, e) => degisti(cb.SelectedIndex);
            return cb;
        }

        private Anahtar AyarAnahtar(bool deger, Action<bool> degisti)
        {
            Anahtar a = new Anahtar { Acik = deger };
            a.DegerDegisti += (s, e) => degisti(a.Acik);
            return a;
        }

        private Dugme AyarDugme(string metin, bool tehlikeli, Action tikla)
        {
            Dugme d = new Dugme
            {
                Text = metin,
                Size = new Size(P(220), P(42)),
                Yaricap = 14,
                Tehlikeli = tehlikeli
            };
            d.Click += (s, e) => tikla();
            return d;
        }

        private void AyarlarSayfasi(Panel hedef)
        {
            TemaPaleti t = Tema.Guncel;
            Ayarlar ay = Depo.Veri.Ayarlar;

            FlowLayoutPanel akis = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = t.Zemin
            };
            akis.Resize += (s, e) =>
            {
                foreach (Control c in akis.Controls)
                {
                    if (c.Tag as string == "satir") c.Width = Math.Min(P(900), Math.Max(P(420), akis.ClientSize.Width - P(8)));
                }
            };

            void Grup(string baslik)
            {
                Label l = Etiket(baslik, 12.5f, true, t.Vurgu, t.Zemin);
                l.Margin = new Padding(P(2), P(16), 0, P(8));
                akis.Controls.Add(l);
            }

            void Satir(string baslik, string aciklama, Control kontrol)
            {
                akis.Controls.Add(AyarSatiri(baslik, aciklama, kontrol));
            }

            string[] baslangicAnahtarlari = { "ajandalar", "takvim", "hedefler" };
            string[] arkaPlanlar = { "bos", "cizgili", "kareli", "noktali" };
            string[] yaziAileleri = { "Segoe Script", "Segoe UI", "Georgia", "Consolas", "Segoe UI Light", "Monotype Corsiva" };

            Grup("Genel");
            Satir("Açılışta hangi sayfa görünsün?", "Uygulamayı açtığında ilk göreceğin bölüm",
                AyarCombo(new[] { "Ajandalarım", "Takvim", "Hedefler" },
                    Math.Max(0, Array.IndexOf(baslangicAnahtarlari, ay.BaslangicSayfasi)),
                    i => { ay.BaslangicSayfasi = baslangicAnahtarlari[i]; Depo.Kaydet(); }));
            Satir("Haftanın ilk günü", "Takvimi ve haftalık şablonları etkiler",
                AyarCombo(new[] { "Pazartesi", "Pazar" }, ay.HaftaBaslangic == 0 ? 1 : 0,
                    i => { ay.HaftaBaslangic = i == 1 ? 0 : 1; Depo.Kaydet(); }));
            Satir("Resmî ve özel günleri göster", "Takvimde tatilleri, bayramları ve özel günleri listeler",
                AyarAnahtar(ay.OzelGunleriGoster, v => { ay.OzelGunleriGoster = v; Depo.Kaydet(); }));
            Satir("Bugünün hatırlatıcılarını göster", "Ajandalarım sayfasının başlığında bugün kaç hatırlatıcın olduğunu yazar",
                AyarAnahtar(ay.AcilistaHatirlat, v => { ay.AcilistaHatirlat = v; Depo.Kaydet(); }));
            Satir("Silmeden önce sor", "Ajanda, paket ve sayfa silerken onay iste",
                AyarAnahtar(ay.SilOnay, v => { ay.SilOnay = v; Depo.Kaydet(); }));

            Grup("Düzenleyici");
            Satir("Otomatik kaydet", "Değişiklikler 30 saniyede bir ve ajandadan çıkarken kaydedilir",
                AyarAnahtar(ay.OtoKaydet, v => { ay.OtoKaydet = v; Depo.Kaydet(); }));
            Satir("Yeni sayfa arka planı", "Eklediğin yeni sayfaların başlangıç görünümü",
                AyarCombo(new[] { "Boş", "Çizgili", "Kareli", "Noktalı" }, Math.Max(0, Array.IndexOf(arkaPlanlar, ay.VarsayilanArkaPlan)),
                    i => { ay.VarsayilanArkaPlan = arkaPlanlar[i]; Depo.Kaydet(); }));
            Satir("Varsayılan yazı tipi", "Yeni yazılar ve yeni kapaklar için",
                AyarCombo(new[] { "El yazısı", "Yuvarlak", "Klasik", "Daktilo", "İnce", "Kaligrafi" },
                    Math.Max(0, Array.IndexOf(yaziAileleri, ay.VarsayilanYazi)),
                    i => { ay.VarsayilanYazi = yaziAileleri[i]; Depo.Kaydet(); }));
            Satir("Izgaraya yapış", "Öğeleri taşırken 10 birimlik ızgaraya hizalar",
                AyarAnahtar(ay.Izgara, v => { ay.Izgara = v; Depo.Kaydet(); }));

            Grup("Veriler");
            Satir("Veri klasörü", "Ajandalar ve görseller bu klasörde saklanır",
                AyarDugme("Klasörü aç", false, () =>
                {
                    try
                    {
                        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName = Depo.Klasor, UseShellExecute = true });
                    }
                    catch (Exception) { }
                }));
            Satir("Yedek al", "Tüm ajandalarını, hedeflerini ve görsellerini tek bir .zip dosyasına kaydet",
                AyarDugme("Yedeği kaydet…", false, () =>
                {
                    using (SaveFileDialog sfd = new SaveFileDialog
                    {
                        Filter = "CutePlanner yedeği (*.zip)|*.zip",
                        FileName = "CutePlanner-yedek-" + DateTime.Now.ToString("yyyyMMdd") + ".zip"
                    })
                    {
                        if (sfd.ShowDialog(this) != DialogResult.OK) return;
                        MessageBox.Show(this, Depo.Yedekle(sfd.FileName) ? "Yedek kaydedildi." : "Yedek alınamadı.", "CutePlanner");
                    }
                }));
            Satir("Yedekten geri yükle", "Mevcut verilerin yedekteki verilerle değiştirilir",
                AyarDugme("Yedeği aç…", false, () =>
                {
                    using (OpenFileDialog ofd = new OpenFileDialog { Filter = "CutePlanner yedeği (*.zip)|*.zip" })
                    {
                        if (ofd.ShowDialog(this) != DialogResult.OK) return;
                        DialogResult r = MessageBox.Show(this, "Mevcut verilerin yedekteki verilerle değiştirilecek. Devam edilsin mi?",
                            "Geri yükle", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                        if (r != DialogResult.Yes) return;
                        if (Depo.GeriYukle(ofd.FileName))
                        {
                            foreach (Bitmap b in onizlemeler.Values) b.Dispose();
                            onizlemeler.Clear();
                            SayfaCizici.GorselOnbellekTemizle();
                            Tema.Uygula(Depo.Veri.Ayarlar);
                            BeginInvoke(new Action(AnaEkranOlustur));
                        }
                        else
                        {
                            MessageBox.Show(this, "Yedek dosyası okunamadı.", "CutePlanner");
                        }
                    }
                }));
            Satir("Tüm verileri sil", "Ajandalar, hedefler, hatırlatıcılar ve sticker paketleri silinir (ayarların kalır)",
                AyarDugme("Verileri sil…", true, () =>
                {
                    DialogResult r = MessageBox.Show(this, "Tüm verilerin kalıcı olarak silinecek. Emin misin?",
                        "Tüm verileri sil", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                    if (r != DialogResult.Yes) return;
                    Depo.TumunuSil();
                    foreach (Bitmap b in onizlemeler.Values) b.Dispose();
                    onizlemeler.Clear();
                    SayfaCizici.GorselOnbellekTemizle();
                    BeginInvoke(new Action(BolumuGoster));
                }));

            Grup("Kısayollar");
            Label kisayol = Etiket(
                "Ctrl+S  Kaydet        Ctrl+Z / Ctrl+Y  Geri al / Yinele        PageUp / PageDown  Önceki / sonraki sayfa\r\n" +
                "Ctrl + +  /  Ctrl + -  Yakınlaştır / uzaklaştır        Delete  Seçili öğeyi sil        Ctrl+D  Çoğalt\r\n" +
                "Ok tuşları  Seçili öğeyi oynat (Shift ile 10 birim)        Çift tıklama  Yazıyı düzenle",
                10f, false, t.SolukMetin, t.Zemin);
            kisayol.Margin = new Padding(P(2), 0, 0, P(24));
            akis.Controls.Add(kisayol);

            hedef.Controls.Add(akis);
        }
    }
}