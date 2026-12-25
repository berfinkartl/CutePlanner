using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text.Json;
using System.Windows.Forms;

namespace CutePlanner
{
    /// <summary>Sayfayı gösteren ve düzenlenmesini sağlayan tuval (kapak ve iç sayfalar için ortak).</summary>
    public sealed class SayfaTuvali : Control
    {
        public event EventHandler? Degisti;
        public event EventHandler? SecimDegisti;
        public event EventHandler? GecmisDegisti;

        private enum Mod { Yok, Tasi, Boyut, Cizim, Silgi }

        private Sayfa? sayfa;
        private double zoom = 1.0;
        private Oge? secili;
        private TextBox? duzenKutusu;
        private Oge? duzenlenen;
        private bool duzenYeni;

        private Mod mod = Mod.Yok;
        private PointF ofset;
        private PointF baslangicNokta;
        private bool hareketOldu;
        private float ilkOran = 1f;
        private bool duzenleAday;
        private Cizgi? aktifCizgi;
        private bool silgiDegisti;
        private string? sonBirlestirAnahtar;
        private DateTime sonBirlestirZamani = DateTime.MinValue;

        public string Arac { get; set; } = "yazi";
        public string CizimAraci { get; set; } = "kalem";
        public Color CizimRengi { get; set; } = Color.FromArgb(166, 52, 102);
        public float CizimKalinligi { get; set; } = 4f;
        public int CizimOpaklik { get; set; } = 100;
        public bool CizimDolgu { get; set; }

        /// <summary>Yeni eklenen yazıların başlangıç stili.</summary>
        public Oge YeniMetin { get; set; } = new Oge { Tur = "metin", Aile = "Segoe UI", Boyut = 16f };

        public Oge? Secili => secili;
        public bool DuzenlemeVar => duzenKutusu != null;
        public bool GeriAlinabilir => sayfa != null && sayfa.Gecmis.Count > 0;
        public bool Yinelenebilir => sayfa != null && sayfa.Ileri.Count > 0;

        public SayfaTuvali()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, true);
            TabStop = true;
        }

        private int Kenar => Dpi.P(26);
        private float Olcek => (float)(zoom * Dpi.Ol);

        public Sayfa? Aktif
        {
            get => sayfa;
            set
            {
                DuzenlemeyiBitir();
                sayfa = value;
                secili = null;
                aktifCizgi = null;
                mod = Mod.Yok;
                Boyutlandir();
                Invalidate();
                SecimDegisti?.Invoke(this, EventArgs.Empty);
                GecmisDegisti?.Invoke(this, EventArgs.Empty);
            }
        }

        public double Zoom
        {
            get => zoom;
            set
            {
                DuzenlemeyiBitir();
                zoom = Math.Clamp(value, 0.4, 2.5);
                Boyutlandir();
                Invalidate();
            }
        }

        private void Boyutlandir()
        {
            float s = Olcek;
            Size = new Size((int)Math.Ceiling(SayfaCizici.G * s) + 2 * Kenar, (int)Math.Ceiling(SayfaCizici.Y * s) + 2 * Kenar);
        }

        private PointF Mantiksal(Point p)
        {
            return new PointF((p.X - Kenar) / Olcek, (p.Y - Kenar) / Olcek);
        }

        private RectangleF EkranRect(Oge o)
        {
            float s = Olcek;
            return new RectangleF(Kenar + o.X * s, Kenar + o.Y * s, o.G * s, o.Yuk * s);
        }

        private RectangleF TutamacRect(Oge o)
        {
            RectangleF r = EkranRect(o);
            float d = Dpi.P(14);
            return new RectangleF(r.Right - d / 2f, r.Bottom - d / 2f, d, d);
        }

        private bool TutamacIsabet(Point p)
        {
            if (secili == null) return false;
            RectangleF t = RectangleF.Inflate(TutamacRect(secili), Dpi.P(6), Dpi.P(6));
            return t.Contains(p);
        }

        private Oge? IsabetOge(PointF p)
        {
            if (sayfa == null) return null;
            for (int i = sayfa.Ogeler.Count - 1; i >= 0; i--)
            {
                Oge o = sayfa.Ogeler[i];
                if (new RectangleF(o.X, o.Y, o.G, o.Yuk).Contains(p)) return o;
            }
            return null;
        }

        private static float Snap(float v)
        {
            return Depo.Veri.Ayarlar.Izgara ? (float)Math.Round(v / 10f) * 10f : v;
        }

        // =====================================================================
        //  ÇİZİM
        // =====================================================================
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Tema.Guncel.Calisma);
            if (sayfa == null) return;

            float s = Olcek;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            for (int i = 8; i >= 1; i--)
            {
                using (SolidBrush b = new SolidBrush(Color.FromArgb(7, 90, 40, 60)))
                using (GraphicsPath yol = SayfaCizici.YuvarlakYol(
                    new RectangleF(Kenar - i * 2f, Kenar - i * 2f + 4f, SayfaCizici.G * s + i * 4f, SayfaCizici.Y * s + i * 4f), 22f))
                {
                    g.FillPath(b, yol);
                }
            }

            GraphicsState st = g.Save();
            g.TranslateTransform(Kenar, Kenar);
            g.ScaleTransform(s, s);
            SayfaCizici.Ciz(g, sayfa, duzenlenen?.Id);
            g.Restore(st);

            SecimCiz(g);
        }

        private void SecimCiz(Graphics g)
        {
            if (secili == null || sayfa == null || !sayfa.Ogeler.Contains(secili) || Arac == "cizim") return;
            TemaPaleti t = Tema.Guncel;

            RectangleF r = EkranRect(secili);
            using (Pen pen = new Pen(t.Vurgu, Dpi.PF(1.6f)) { DashStyle = DashStyle.Dash })
            {
                g.DrawRectangle(pen, r.X, r.Y, r.Width, r.Height);
            }

            RectangleF h = TutamacRect(secili);
            using (SolidBrush b = new SolidBrush(Color.White)) g.FillEllipse(b, h);
            using (Pen p = new Pen(t.Vurgu, Dpi.PF(2f))) g.DrawEllipse(p, h);
        }

        // =====================================================================
        //  FARE
        // =====================================================================
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            if (sayfa == null) return;
            DuzenlemeyiBitir();
            PointF p = Mantiksal(e.Location);

            if (e.Button == MouseButtons.Right)
            {
                if (Arac == "cizim") return;
                Oge? sag = IsabetOge(p);
                if (sag != null)
                {
                    SeciliAyarla(sag);
                    BaglamMenusu(e.Location);
                }
                return;
            }

            if (e.Button != MouseButtons.Left) return;

            if (Arac == "cizim")
            {
                CizimBasla(p);
                return;
            }

            if (secili != null && TutamacIsabet(e.Location))
            {
                mod = Mod.Boyut;
                hareketOldu = false;
                ilkOran = secili.G > 0 ? secili.Yuk / secili.G : 1f;
                return;
            }

            Oge? hit = IsabetOge(p);
            if (hit != null)
            {
                bool zatenSecili = hit == secili;
                SeciliAyarla(hit);
                mod = Mod.Tasi;
                hareketOldu = false;
                ofset = new PointF(p.X - hit.X, p.Y - hit.Y);
                baslangicNokta = p;
                duzenleAday = Arac == "yazi" && hit.Tur == "metin" && zatenSecili;
                return;
            }

            if (Arac == "yazi")
            {
                MetinEkle(p);
                return;
            }

            SeciliAyarla(null);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (sayfa == null) return;
            PointF p = Mantiksal(e.Location);

            if (mod == Mod.Tasi && secili != null)
            {
                if (!hareketOldu)
                {
                    if (Math.Abs(p.X - baslangicNokta.X) + Math.Abs(p.Y - baslangicNokta.Y) < 2f) return;
                    GecmisKaydet();
                    hareketOldu = true;
                }
                secili.X = Snap(p.X - ofset.X);
                secili.Y = Snap(p.Y - ofset.Y);
                Invalidate();
                return;
            }

            if (mod == Mod.Boyut && secili != null)
            {
                if (!hareketOldu)
                {
                    GecmisKaydet();
                    hareketOldu = true;
                }
                float yeniG = Math.Max(30f, Snap(p.X) - secili.X);
                secili.G = yeniG;
                secili.Yuk = secili.Tur == "metin" ? SayfaCizici.MetinYuksekligi(secili) : yeniG * ilkOran;
                Invalidate();
                return;
            }

            if (mod == Mod.Cizim && aktifCizgi != null)
            {
                List<float> n = aktifCizgi.N;
                if (CizimAraciSekilMi())
                {
                    n[2] = p.X;
                    n[3] = p.Y;
                }
                else
                {
                    float dx = p.X - n[n.Count - 2];
                    float dy = p.Y - n[n.Count - 1];
                    if (dx * dx + dy * dy >= 0.64f)
                    {
                        n.Add(p.X);
                        n.Add(p.Y);
                    }
                }
                Invalidate();
                return;
            }

            if (mod == Mod.Silgi)
            {
                SilgiUygula(p);
                return;
            }

            // Fare düğmesi basılı değilken imleç
            if (Arac == "cizim")
            {
                Cursor = Cursors.Cross;
            }
            else if (secili != null && TutamacIsabet(e.Location))
            {
                Cursor = Cursors.SizeNWSE;
            }
            else if (IsabetOge(p) != null)
            {
                Cursor = Cursors.SizeAll;
            }
            else
            {
                Cursor = Arac == "yazi" ? Cursors.IBeam : Cursors.Default;
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);

            switch (mod)
            {
                case Mod.Tasi:
                case Mod.Boyut:
                    if (hareketOldu)
                    {
                        Degisti?.Invoke(this, EventArgs.Empty);
                    }
                    else if (mod == Mod.Tasi && duzenleAday && secili != null)
                    {
                        MetinDuzenle(secili, false);
                    }
                    break;

                case Mod.Cizim:
                    aktifCizgi = null;
                    Degisti?.Invoke(this, EventArgs.Empty);
                    break;

                case Mod.Silgi:
                    if (silgiDegisti) Degisti?.Invoke(this, EventArgs.Empty);
                    break;
            }

            mod = Mod.Yok;
            duzenleAday = false;
            hareketOldu = false;
            Invalidate();
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (sayfa == null || Arac == "cizim" || e.Button != MouseButtons.Left) return;
            Oge? o = IsabetOge(Mantiksal(e.Location));
            if (o != null && o.Tur == "metin")
            {
                SeciliAyarla(o);
                MetinDuzenle(o, false);
            }
        }

        // =====================================================================
        //  KLAVYE
        // =====================================================================
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (duzenKutusu == null && secili != null && Arac != "cizim")
            {
                switch (keyData)
                {
                    case Keys.Delete:
                        SeciliSil();
                        return true;
                    case Keys.Left: Oynat(-1f, 0f); return true;
                    case Keys.Right: Oynat(1f, 0f); return true;
                    case Keys.Up: Oynat(0f, -1f); return true;
                    case Keys.Down: Oynat(0f, 1f); return true;
                    case Keys.Shift | Keys.Left: Oynat(-10f, 0f); return true;
                    case Keys.Shift | Keys.Right: Oynat(10f, 0f); return true;
                    case Keys.Shift | Keys.Up: Oynat(0f, -10f); return true;
                    case Keys.Shift | Keys.Down: Oynat(0f, 10f); return true;
                    case Keys.Control | Keys.D:
                        SeciliCogalt();
                        return true;
                }
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void Oynat(float dx, float dy)
        {
            if (secili == null) return;
            SeciliyiDegistir(o =>
            {
                o.X += dx;
                o.Y += dy;
            }, "oynat");
        }

        // =====================================================================
        //  GEÇMİŞ (GERİ AL / YİNELE)
        // =====================================================================
        public void GecmisKaydet()
        {
            if (sayfa == null) return;
            sayfa.Gecmis.Add(JsonSerializer.Serialize(sayfa, Depo.Secenek));
            if (sayfa.Gecmis.Count > 60) sayfa.Gecmis.RemoveAt(0);
            sayfa.Ileri.Clear();
            GecmisDegisti?.Invoke(this, EventArgs.Empty);
        }

        public void GeriAl()
        {
            if (sayfa == null || sayfa.Gecmis.Count == 0) return;
            DuzenlemeyiBitir();
            sayfa.Ileri.Add(JsonSerializer.Serialize(sayfa, Depo.Secenek));
            string son = sayfa.Gecmis[sayfa.Gecmis.Count - 1];
            sayfa.Gecmis.RemoveAt(sayfa.Gecmis.Count - 1);
            Geriyukle(son);
        }

        public void Yinele()
        {
            if (sayfa == null || sayfa.Ileri.Count == 0) return;
            DuzenlemeyiBitir();
            sayfa.Gecmis.Add(JsonSerializer.Serialize(sayfa, Depo.Secenek));
            string ileri = sayfa.Ileri[sayfa.Ileri.Count - 1];
            sayfa.Ileri.RemoveAt(sayfa.Ileri.Count - 1);
            Geriyukle(ileri);
        }

        private void Geriyukle(string json)
        {
            if (sayfa == null) return;
            Sayfa? k = JsonSerializer.Deserialize<Sayfa>(json, Depo.Secenek);
            if (k != null) sayfa.KopyalaDan(k);
            SeciliAyarla(null);
            Invalidate();
            Degisti?.Invoke(this, EventArgs.Empty);
            GecmisDegisti?.Invoke(this, EventArgs.Empty);
        }

        private void BirlestirmeliKaydet(string? anahtar)
        {
            DateTime simdi = DateTime.Now;
            if (anahtar != null && anahtar == sonBirlestirAnahtar && (simdi - sonBirlestirZamani).TotalMilliseconds < 900)
            {
                sonBirlestirZamani = simdi;
                return;
            }
            GecmisKaydet();
            sonBirlestirAnahtar = anahtar;
            sonBirlestirZamani = simdi;
        }

        // =====================================================================
        //  SEÇİM VE ÖĞE İŞLEMLERİ
        // =====================================================================
        private void SeciliAyarla(Oge? o)
        {
            if (secili == o) return;
            secili = o;
            Invalidate();
            SecimDegisti?.Invoke(this, EventArgs.Empty);
        }

        public void SeciliyiDegistir(Action<Oge> islem, string? birlestirAnahtari = null)
        {
            if (sayfa == null || secili == null) return;
            BirlestirmeliKaydet(birlestirAnahtari);
            islem(secili);
            if (secili.Tur == "metin") secili.Yuk = SayfaCizici.MetinYuksekligi(secili);
            Invalidate();
            Degisti?.Invoke(this, EventArgs.Empty);
        }

        public void SayfaDegistir(Action<Sayfa> islem, string? birlestirAnahtari = null)
        {
            if (sayfa == null) return;
            DuzenlemeyiBitir();
            BirlestirmeliKaydet(birlestirAnahtari);
            islem(sayfa);
            Invalidate();
            Degisti?.Invoke(this, EventArgs.Empty);
        }

        public void SeciliSil()
        {
            if (sayfa == null || secili == null) return;
            GecmisKaydet();
            sayfa.Ogeler.Remove(secili);
            SeciliAyarla(null);
            Invalidate();
            Degisti?.Invoke(this, EventArgs.Empty);
        }

        public void SeciliCogalt()
        {
            if (sayfa == null || secili == null) return;
            GecmisKaydet();
            Oge k = secili.Kopya();
            k.X += 14f;
            k.Y += 14f;
            sayfa.Ogeler.Add(k);
            SeciliAyarla(k);
            Invalidate();
            Degisti?.Invoke(this, EventArgs.Empty);
        }

        public void OneGetir()
        {
            if (sayfa == null || secili == null) return;
            GecmisKaydet();
            sayfa.Ogeler.Remove(secili);
            sayfa.Ogeler.Add(secili);
            Invalidate();
            Degisti?.Invoke(this, EventArgs.Empty);
        }

        public void ArkayaGonder()
        {
            if (sayfa == null || secili == null) return;
            GecmisKaydet();
            sayfa.Ogeler.Remove(secili);
            sayfa.Ogeler.Insert(0, secili);
            Invalidate();
            Degisti?.Invoke(this, EventArgs.Empty);
        }

        private void BaglamMenusu(Point yer)
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            if (secili != null && secili.Tur == "metin")
            {
                menu.Items.Add("Yazıyı düzenle", null, (s, e) =>
                {
                    if (secili != null) MetinDuzenle(secili, false);
                });
            }
            menu.Items.Add("Öne getir", null, (s, e) => OneGetir());
            menu.Items.Add("Arkaya gönder", null, (s, e) => ArkayaGonder());
            menu.Items.Add("Çoğalt", null, (s, e) => SeciliCogalt());
            menu.Items.Add("Sil", null, (s, e) => SeciliSil());
            menu.Closed += (s, e) => BeginInvoke(new Action(() => menu.Dispose()));
            menu.Show(this, yer);
        }

        public void StickerEkle(string kaynak)
        {
            if (sayfa == null) return;
            DuzenlemeyiBitir();
            GecmisKaydet();

            float g = 110f;
            float y = 110f;
            if (kaynak.StartsWith("g:"))
            {
                System.Drawing.Image? img = SayfaCizici.GorselAl(kaynak.Substring(2));
                if (img != null)
                {
                    float oran = (float)img.Height / img.Width;
                    if (oran > 1f) { y = 130f; g = y / oran; }
                    else { g = 130f; y = g * oran; }
                }
            }
            else if (kaynak == "v:bant")
            {
                g = 140f;
                y = 44f;
            }

            Oge o = new Oge
            {
                Tur = "sticker",
                Kaynak = kaynak,
                G = g,
                Yuk = y,
                Renk = Tema.Guncel.Koyu ? Color.FromArgb(166, 52, 102).ToArgb() : Tema.Guncel.Vurgu.ToArgb()
            };

            int say = sayfa.Ogeler.Count % 6;
            o.X = (SayfaCizici.G - g) / 2f + say * 12f - 30f;
            o.Y = (SayfaCizici.Y - y) / 2f + say * 12f - 30f;
            sayfa.Ogeler.Add(o);
            SeciliAyarla(o);
            Invalidate();
            Degisti?.Invoke(this, EventArgs.Empty);
        }

        public void FotoEkle(string dosyaAdi)
        {
            if (sayfa == null) return;
            DuzenlemeyiBitir();
            GecmisKaydet();

            float g = 220f;
            float y = 160f;
            System.Drawing.Image? img = SayfaCizici.GorselAl(dosyaAdi);
            if (img != null)
            {
                float oran = (float)img.Height / img.Width;
                g = oran > 1.2f ? 180f : 240f;
                y = g * oran;
                if (y > 340f)
                {
                    y = 340f;
                    g = y / oran;
                }
            }

            int say = sayfa.Ogeler.Count % 6;
            Oge o = new Oge
            {
                Tur = "foto",
                Kaynak = dosyaAdi,
                G = g,
                Yuk = y,
                X = (SayfaCizici.G - g) / 2f + say * 10f - 25f,
                Y = (SayfaCizici.Y - y) / 2f + say * 10f - 25f
            };
            sayfa.Ogeler.Add(o);
            SeciliAyarla(o);
            Invalidate();
            Degisti?.Invoke(this, EventArgs.Empty);
        }

        // =====================================================================
        //  YAZI DÜZENLEME
        // =====================================================================
        public void MetinEkle(PointF? yer = null)
        {
            if (sayfa == null) return;
            DuzenlemeyiBitir();
            GecmisKaydet();

            Oge o = YeniMetin.Kopya();
            o.Tur = "metin";
            o.Metin = "";
            o.G = 240f;
            PointF q = yer ?? new PointF(SayfaCizici.G / 2f, SayfaCizici.Y / 2f);
            o.X = Snap(Math.Clamp(q.X - 20f, 10f, SayfaCizici.G - o.G - 10f));
            o.Y = Snap(Math.Clamp(q.Y - 10f, 10f, SayfaCizici.Y - 70f));
            o.Yuk = SayfaCizici.MetinYuksekligi(o);

            sayfa.Ogeler.Add(o);
            SeciliAyarla(o);
            Invalidate();
            MetinDuzenle(o, true);
        }

        private void MetinDuzenle(Oge o, bool yeni)
        {
            DuzenlemeyiBitir();
            if (sayfa == null) return;

            FontStyle st = FontStyle.Regular;
            if (o.Kalin) st |= FontStyle.Bold;
            if (o.Italik) st |= FontStyle.Italic;
            if (o.AltCizgi) st |= FontStyle.Underline;

            float s = Olcek;
            TextBox kutu = new TextBox
            {
                Multiline = true,
                AcceptsReturn = true,
                WordWrap = true,
                BorderStyle = BorderStyle.None,
                BackColor = Color.FromArgb(255, Color.FromArgb(sayfa.KagitRengi)),
                ForeColor = Color.FromArgb(255, Color.FromArgb(o.Renk)),
                Font = Fontlar.Pt(o.Aile, (float)(o.Boyut * zoom), st),
                TextAlign = o.Hiza == 1 ? HorizontalAlignment.Center : (o.Hiza == 2 ? HorizontalAlignment.Right : HorizontalAlignment.Left),
                Text = o.Metin,
                Bounds = new Rectangle(
                    (int)(Kenar + (o.X + 4f) * s),
                    (int)(Kenar + (o.Y + 4f) * s),
                    (int)Math.Max(20f, (o.G - 8f) * s),
                    (int)Math.Max(30f, (o.Yuk - 8f) * s))
            };

            kutu.Leave += (a, b) => BeginInvoke(new Action(DuzenlemeyiBitir));
            kutu.KeyDown += (a, b) =>
            {
                if (b.KeyCode == Keys.Escape)
                {
                    b.SuppressKeyPress = true;
                    BeginInvoke(new Action(() =>
                    {
                        DuzenlemeyiBitir();
                        Focus();
                    }));
                }
            };

            duzenKutusu = kutu;
            duzenlenen = o;
            duzenYeni = yeni;
            Controls.Add(kutu);
            kutu.Focus();
            kutu.SelectionStart = kutu.Text.Length;
            Invalidate();
        }

        public void DuzenlemeyiBitir()
        {
            if (duzenKutusu == null || duzenlenen == null) return;

            TextBox kutu = duzenKutusu;
            Oge o = duzenlenen;
            bool yeni = duzenYeni;
            duzenKutusu = null;
            duzenlenen = null;

            string metin = kutu.Text;
            Controls.Remove(kutu);
            kutu.Dispose();

            if (sayfa == null) return;

            if (string.IsNullOrWhiteSpace(metin))
            {
                if (yeni)
                {
                    if (sayfa.Gecmis.Count > 0) sayfa.Gecmis.RemoveAt(sayfa.Gecmis.Count - 1);
                    sayfa.Ogeler.Remove(o);
                }
                else
                {
                    GecmisKaydet();
                    sayfa.Ogeler.Remove(o);
                    Degisti?.Invoke(this, EventArgs.Empty);
                }
                if (secili == o) SeciliAyarla(null);
                Invalidate();
                return;
            }

            if (metin != o.Metin)
            {
                if (!yeni) GecmisKaydet();
                o.Metin = metin;
                o.Yuk = SayfaCizici.MetinYuksekligi(o);
                Degisti?.Invoke(this, EventArgs.Empty);
            }
            Invalidate();
        }

        // =====================================================================
        //  ÇİZİM ARAÇLARI
        // =====================================================================
        private bool CizimAraciSekilMi()
        {
            return CizimAraci == "cizgi" || CizimAraci == "ok" || CizimAraci == "dikdortgen" || CizimAraci == "elips" || CizimAraci == "ucgen";
        }

        private void CizimBasla(PointF p)
        {
            if (sayfa == null) return;
            GecmisKaydet();

            if (CizimAraci == "silgi")
            {
                mod = Mod.Silgi;
                silgiDegisti = false;
                SilgiUygula(p);
                return;
            }

            aktifCizgi = new Cizgi
            {
                Arac = CizimAraci,
                Renk = CizimRengi.ToArgb(),
                Kalinlik = CizimKalinligi,
                Opaklik = CizimOpaklik,
                Dolgu = CizimDolgu
            };
            aktifCizgi.N.Add(p.X);
            aktifCizgi.N.Add(p.Y);
            if (CizimAraciSekilMi())
            {
                aktifCizgi.N.Add(p.X);
                aktifCizgi.N.Add(p.Y);
            }

            sayfa.Cizimler.Add(aktifCizgi);
            mod = Mod.Cizim;
            Invalidate();
        }

        private void SilgiUygula(PointF p)
        {
            if (sayfa == null) return;
            float yaricap = Math.Max(6f, CizimKalinligi * 0.6f);
            for (int i = sayfa.Cizimler.Count - 1; i >= 0; i--)
            {
                Cizgi c = sayfa.Cizimler[i];
                if (Mesafe(c, p) <= yaricap + c.Kalinlik / 2f)
                {
                    sayfa.Cizimler.RemoveAt(i);
                    silgiDegisti = true;
                }
            }
            Invalidate();
        }

        private static float Mesafe(Cizgi c, PointF p)
        {
            List<float> n = c.N;
            if (n.Count < 2) return float.MaxValue;

            if (n.Count == 2)
            {
                return (float)Math.Sqrt((p.X - n[0]) * (p.X - n[0]) + (p.Y - n[1]) * (p.Y - n[1]));
            }

            float min = float.MaxValue;
            if (c.Arac == "dikdortgen" || c.Arac == "elips" || c.Arac == "ucgen")
            {
                float x0 = n[0];
                float y0 = n[1];
                float x1 = n[n.Count - 2];
                float y1 = n[n.Count - 1];
                float l = Math.Min(x0, x1);
                float r = Math.Max(x0, x1);
                float t = Math.Min(y0, y1);
                float b = Math.Max(y0, y1);
                min = Math.Min(Math.Min(SegMesafe(p, l, t, r, t), SegMesafe(p, r, t, r, b)),
                               Math.Min(SegMesafe(p, r, b, l, b), SegMesafe(p, l, b, l, t)));
            }
            else
            {
                for (int i = 0; i + 3 < n.Count; i += 2)
                {
                    min = Math.Min(min, SegMesafe(p, n[i], n[i + 1], n[i + 2], n[i + 3]));
                }
            }
            return min;
        }

        private static float SegMesafe(PointF p, float x1, float y1, float x2, float y2)
        {
            float dx = x2 - x1;
            float dy = y2 - y1;
            float uzunKare = dx * dx + dy * dy;
            float t = uzunKare < 0.0001f ? 0f : ((p.X - x1) * dx + (p.Y - y1) * dy) / uzunKare;
            t = Math.Clamp(t, 0f, 1f);
            float kx = x1 + t * dx;
            float ky = y1 + t * dy;
            return (float)Math.Sqrt((p.X - kx) * (p.X - kx) + (p.Y - ky) * (p.Y - ky));
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                duzenKutusu?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
