using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace CutePlanner
{
    /// <summary>Ekran ölçeği (DPI). Kodla üretilen tüm piksel değerleri P() ile ölçeklenir.</summary>
    public static class Dpi
    {
        public static float Ol { get; set; } = 1f;
        public static int P(int piksel) => (int)Math.Round(piksel * Ol);
        public static float PF(float piksel) => piksel * Ol;
    }

    /// <summary>Font önbelleği: her çağrıda yeni Font üretilip bellek sızdırılmaz.</summary>
    public static class Fontlar
    {
        private static readonly Dictionary<string, Font> onbellek = new Dictionary<string, Font>();

        public static Font Pt(string aile, float pt, FontStyle stil = FontStyle.Regular)
        {
            return Al(aile, pt, stil, GraphicsUnit.Point, "p");
        }

        public static Font Px(string aile, float px, FontStyle stil = FontStyle.Regular)
        {
            return Al(aile, px, stil, GraphicsUnit.Pixel, "x");
        }

        private static Font Al(string aile, float boyut, FontStyle stil, GraphicsUnit birim, string on)
        {
            boyut = Math.Max(1f, boyut);
            string anahtar = on + "|" + aile + "|" + boyut.ToString("0.##") + "|" + (int)stil;
            if (onbellek.TryGetValue(anahtar, out Font? mevcut)) return mevcut;

            Font yeni;
            try
            {
                yeni = new Font(aile, boyut, stil, birim);
            }
            catch (ArgumentException)
            {
                try
                {
                    yeni = new Font(aile, boyut, FontStyle.Regular, birim);
                }
                catch (ArgumentException)
                {
                    yeni = new Font("Segoe UI", boyut, FontStyle.Regular, birim);
                }
            }

            onbellek[anahtar] = yeni;
            return yeni;
        }
    }

    /// <summary>Çizgi ikonlar: 24x24'lük merkezli birimlerle çizilip istenen alana ölçeklenir.</summary>
    public static class Ikonlar
    {
        public static void Ciz(Graphics g, string ad, RectangleF r, Color renk, float kalinlik = 2f)
        {
            if (string.IsNullOrEmpty(ad)) return;

            GraphicsState durum = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TranslateTransform(r.X + r.Width / 2f, r.Y + r.Height / 2f);
            float sc = Math.Min(r.Width, r.Height) / 24f;
            g.ScaleTransform(sc, sc);

            using Pen pen = new Pen(renk, kalinlik)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
                LineJoin = LineJoin.Round
            };
            using SolidBrush br = new SolidBrush(renk);

            switch (ad)
            {
                case "geri": g.DrawLines(pen, new PointF[] { new PointF(4, -8), new PointF(-4, 0), new PointF(4, 8) }); break;
                case "ileri": g.DrawLines(pen, new PointF[] { new PointF(-4, -8), new PointF(4, 0), new PointF(-4, 8) }); break;
                case "asagi": g.DrawLines(pen, new PointF[] { new PointF(-7, -3), new PointF(0, 4), new PointF(7, -3) }); break;
                case "menu":
                    g.DrawLine(pen, -8f, -6f, 8f, -6f);
                    g.DrawLine(pen, -8f, 0f, 8f, 0f);
                    g.DrawLine(pen, -8f, 6f, 8f, 6f);
                    break;
                case "arti":
                    g.DrawLine(pen, -7f, 0f, 7f, 0f);
                    g.DrawLine(pen, 0f, -7f, 0f, 7f);
                    break;
                case "eksi": g.DrawLine(pen, -7f, 0f, 7f, 0f); break;
                case "carpi":
                    g.DrawLine(pen, -6f, -6f, 6f, 6f);
                    g.DrawLine(pen, 6f, -6f, -6f, 6f);
                    break;
                case "tik": g.DrawLines(pen, new PointF[] { new PointF(-7, 0), new PointF(-2, 5), new PointF(7, -6) }); break;
                case "sec":
                    g.DrawPolygon(pen, new PointF[]
                    {
                        new PointF(-6, -9), new PointF(7, 1), new PointF(1, 2),
                        new PointF(5, 9), new PointF(1, 10), new PointF(-2, 4), new PointF(-6, 7)
                    });
                    break;
                case "yazi":
                    g.DrawLine(pen, -7f, -8f, 7f, -8f);
                    g.DrawLine(pen, 0f, -8f, 0f, 9f);
                    break;
                case "foto":
                    g.DrawRectangle(pen, -10f, -7f, 20f, 14f);
                    g.DrawEllipse(pen, 3f, -4f, 3f, 3f);
                    g.DrawLines(pen, new PointF[] { new PointF(-9, 6), new PointF(-3, 0), new PointF(1, 4), new PointF(4, 1), new PointF(9, 6) });
                    break;
                case "sticker": g.DrawPolygon(pen, Yildiz(0, 0.5f, 10, 4.2f)); break;
                case "sablon":
                    g.DrawRectangle(pen, -8f, -9f, 16f, 18f);
                    g.DrawLine(pen, -8f, -3f, 8f, -3f);
                    g.DrawLine(pen, -2f, -3f, -2f, 9f);
                    break;
                case "cizim":
                    g.DrawPolygon(pen, new PointF[] { new PointF(-8, 8), new PointF(-8, 4), new PointF(4, -8), new PointF(8, -4), new PointF(-4, 8) });
                    g.DrawLine(pen, 1f, -5f, 5f, -1f);
                    break;
                case "arkaplan":
                    g.DrawEllipse(pen, -6f, -2f, 12f, 12f);
                    g.DrawLine(pen, 0f, -10f, -5f, 1f);
                    g.DrawLine(pen, 0f, -10f, 5f, 1f);
                    break;
                case "ajanda":
                    g.DrawRectangle(pen, -7f, -9f, 14f, 18f);
                    g.DrawLine(pen, -3f, -9f, -3f, 9f);
                    g.DrawLine(pen, 0f, -4f, 4f, -4f);
                    g.DrawLine(pen, 0f, 0f, 4f, 0f);
                    break;
                case "takvim":
                    g.DrawRectangle(pen, -9f, -7f, 18f, 16f);
                    g.DrawLine(pen, -9f, -2f, 9f, -2f);
                    g.DrawLine(pen, -4f, -10f, -4f, -5f);
                    g.DrawLine(pen, 4f, -10f, 4f, -5f);
                    break;
                case "hedef":
                    g.DrawEllipse(pen, -9f, -9f, 18f, 18f);
                    g.DrawEllipse(pen, -5f, -5f, 10f, 10f);
                    g.FillEllipse(br, -1.6f, -1.6f, 3.2f, 3.2f);
                    break;
                case "stickerPaket":
                    g.DrawEllipse(pen, -9f, -9f, 18f, 18f);
                    g.DrawArc(pen, -5f, -3f, 10f, 8f, 20f, 140f);
                    g.FillEllipse(br, -4.5f, -4.5f, 2.6f, 2.6f);
                    g.FillEllipse(br, 1.9f, -4.5f, 2.6f, 2.6f);
                    break;
                case "tema":
                    g.DrawEllipse(pen, -9f, -9f, 18f, 18f);
                    g.FillEllipse(br, -5.5f, -4f, 3f, 3f);
                    g.FillEllipse(br, 0f, -6.5f, 3f, 3f);
                    g.FillEllipse(br, 3.5f, -1f, 3f, 3f);
                    break;
                case "ayar":
                    g.DrawLine(pen, -8f, -5f, 8f, -5f);
                    g.DrawLine(pen, -8f, 0f, 8f, 0f);
                    g.DrawLine(pen, -8f, 5f, 8f, 5f);
                    g.FillEllipse(br, -4f, -7.2f, 4.4f, 4.4f);
                    g.FillEllipse(br, 2f, -2.2f, 4.4f, 4.4f);
                    g.FillEllipse(br, -5f, 2.8f, 4.4f, 4.4f);
                    break;
                case "bilgi":
                    g.DrawEllipse(pen, -9f, -9f, 18f, 18f);
                    g.DrawLine(pen, 0f, -1f, 0f, 5f);
                    g.FillEllipse(br, -1.4f, -6f, 2.8f, 2.8f);
                    break;
                case "sil":
                    g.DrawLine(pen, -8f, -5f, 8f, -5f);
                    g.DrawLines(pen, new PointF[] { new PointF(-3, -5), new PointF(-3, -8), new PointF(3, -8), new PointF(3, -5) });
                    g.DrawPolygon(pen, new PointF[] { new PointF(-6, -5), new PointF(-5, 9), new PointF(5, 9), new PointF(6, -5) });
                    break;
                case "kopya":
                    g.DrawRectangle(pen, -8f, -4f, 12f, 12f);
                    g.DrawLines(pen, new PointF[] { new PointF(-4, -4), new PointF(-4, -8), new PointF(8, -8), new PointF(8, 4), new PointF(4, 4) });
                    break;
                case "daha":
                    g.FillEllipse(br, -8f, -1.8f, 3.6f, 3.6f);
                    g.FillEllipse(br, -1.8f, -1.8f, 3.6f, 3.6f);
                    g.FillEllipse(br, 4.4f, -1.8f, 3.6f, 3.6f);
                    break;
                case "geriAl":
                    g.DrawBezier(pen, -7f, -2f, -2f, -9f, 8f, -6f, 8f, 3f);
                    g.DrawLines(pen, new PointF[] { new PointF(-3, -7), new PointF(-8, -2), new PointF(-3, 3) });
                    break;
                case "yinele":
                    g.DrawBezier(pen, 7f, -2f, 2f, -9f, -8f, -6f, -8f, 3f);
                    g.DrawLines(pen, new PointF[] { new PointF(3, -7), new PointF(8, -2), new PointF(3, 3) });
                    break;
                case "silgi":
                    g.DrawPolygon(pen, new PointF[] { new PointF(-9, 3), new PointF(1, -7), new PointF(9, 1), new PointF(-1, 9) });
                    g.DrawLine(pen, -4f, -1f, 4f, 7f);
                    break;
                case "fosforlu":
                    using (SolidBrush soluk = new SolidBrush(Color.FromArgb(90, renk)))
                    {
                        g.FillRectangle(soluk, -9f, 3f, 18f, 6f);
                    }
                    g.DrawPolygon(pen, new PointF[] { new PointF(-4, 3), new PointF(2, -9), new PointF(7, -6), new PointF(2, 3) });
                    break;
                case "cizgi": g.DrawLine(pen, -8f, 8f, 8f, -8f); break;
                case "ok":
                    g.DrawLine(pen, -8f, 8f, 8f, -8f);
                    g.DrawLines(pen, new PointF[] { new PointF(1, -8), new PointF(8, -8), new PointF(8, -1) });
                    break;
                case "dikdortgen": g.DrawRectangle(pen, -9f, -7f, 18f, 14f); break;
                case "elips": g.DrawEllipse(pen, -9f, -7f, 18f, 14f); break;
                case "ucgen": g.DrawPolygon(pen, new PointF[] { new PointF(0, -8), new PointF(9, 8), new PointF(-9, 8) }); break;
                case "kalem":
                    g.DrawPolygon(pen, new PointF[] { new PointF(-8, 8), new PointF(-7, 4), new PointF(4, -7), new PointF(7, -4), new PointF(-4, 7) });
                    break;
                case "sigdir":
                    g.DrawLines(pen, new PointF[] { new PointF(-8, -3), new PointF(-8, -8), new PointF(-3, -8) });
                    g.DrawLines(pen, new PointF[] { new PointF(3, -8), new PointF(8, -8), new PointF(8, -3) });
                    g.DrawLines(pen, new PointF[] { new PointF(8, 3), new PointF(8, 8), new PointF(3, 8) });
                    g.DrawLines(pen, new PointF[] { new PointF(-3, 8), new PointF(-8, 8), new PointF(-8, 3) });
                    break;
                case "klasor":
                    g.DrawPolygon(pen, new PointF[] { new PointF(-9, -6), new PointF(-3, -6), new PointF(-1, -3), new PointF(9, -3), new PointF(9, 8), new PointF(-9, 8) });
                    break;
            }

            g.Restore(durum);
        }

        private static PointF[] Yildiz(float cx, float cy, float rd, float ri)
        {
            PointF[] p = new PointF[10];
            for (int i = 0; i < 10; i++)
            {
                double aci = -Math.PI / 2 + i * Math.PI / 5;
                float r = i % 2 == 0 ? rd : ri;
                p[i] = new PointF(cx + (float)(Math.Cos(aci) * r), cy + (float)(Math.Sin(aci) * r));
            }
            return p;
        }
    }

    public class TamponluPanel : Panel
    {
        public TamponluPanel()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }
    }

    public enum DugmeStili { Birincil, Ikincil, Hayalet, Menu, Arac, Kutucuk }

    /// <summary>Tema renklerini kullanan, yalnızca renk değiştiren (yazı kaymayan) özel buton.</summary>
    public sealed class Dugme : Control
    {
        private bool ustunde;
        private bool basili;
        private bool secili;

        public DugmeStili Stil { get; set; } = DugmeStili.Ikincil;
        public string Ikon { get; set; } = "";
        public int Yaricap { get; set; } = 12;
        public Color? OzelRenk { get; set; }
        public bool Tehlikeli { get; set; }
        public float MetinPt { get; set; } = 10f;
        public bool Kalin { get; set; }
        public string YaziAilesi { get; set; } = "Segoe UI";

        public bool Secili
        {
            get => secili;
            set
            {
                if (secili == value) return;
                secili = value;
                Invalidate();
            }
        }

        public Dugme()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            Cursor = Cursors.Hand;
            Size = new Size(Dpi.P(100), Dpi.P(40));
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            ustunde = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            ustunde = false;
            basili = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                basili = true;
                Invalidate();
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            basili = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Invalidate();
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            TemaPaleti t = Tema.Guncel;
            Color arka = Parent != null && Parent.BackColor.A == 255 ? Parent.BackColor : t.Zemin;
            g.Clear(arka);

            bool aktif = Enabled;
            bool vurgulu = aktif && (ustunde || secili);

            // Renk örnekleri (daire)
            if (OzelRenk.HasValue)
            {
                float d = Math.Min(Width, Height) - Dpi.P(6);
                RectangleF cr = new RectangleF((Width - d) / 2f, (Height - d) / 2f, d, d);
                using (SolidBrush rb = new SolidBrush(OzelRenk.Value)) g.FillEllipse(rb, cr);
                using (Pen rp = new Pen(secili ? t.Metin : (ustunde ? t.Vurgu : t.Kenar), secili ? Dpi.PF(2.6f) : Dpi.PF(1.2f)))
                {
                    g.DrawEllipse(rp, cr);
                }
                return;
            }

            // Onay kutusu
            if (Stil == DugmeStili.Kutucuk)
            {
                float d = Math.Min(Width, Height) - Dpi.P(6);
                RectangleF kr = new RectangleF((Width - d) / 2f, (Height - d) / 2f, d, d);
                using (GraphicsPath kyol = SayfaCizici.YuvarlakYol(kr, d * 0.3f))
                {
                    using (SolidBrush kb = new SolidBrush(secili ? t.Vurgu : (ustunde ? t.VurguYumusak : t.Yuzey))) g.FillPath(kb, kyol);
                    using (Pen kp = new Pen(secili ? t.Vurgu : t.Kenar, Dpi.PF(1.6f))) g.DrawPath(kp, kyol);
                }
                if (secili)
                {
                    RectangleF tr = RectangleF.Inflate(kr, -d * 0.2f, -d * 0.2f);
                    Ikonlar.Ciz(g, "tik", tr, Tema.UstundeMetin(t.Vurgu), 2.6f);
                }
                return;
            }

            Color? dolgu = null;
            Color? kenar = null;
            Color yazi = t.Metin;

            switch (Stil)
            {
                case DugmeStili.Birincil:
                    {
                        Color d0 = t.Vurgu;
                        if (basili) d0 = Tema.Karistir(d0, Color.Black, 0.82);
                        else if (ustunde) d0 = Tema.Karistir(d0, Color.Black, 0.92);
                        if (!aktif) d0 = Tema.Karistir(d0, arka, 0.45);
                        dolgu = d0;
                        yazi = Tema.UstundeMetin(d0);
                        break;
                    }
                case DugmeStili.Ikincil:
                    dolgu = vurgulu ? t.VurguYumusak : t.Yuzey;
                    kenar = secili ? t.Vurgu : (ustunde ? Tema.Karistir(t.Vurgu, t.Kenar, 0.5) : t.Kenar);
                    yazi = secili ? t.Vurgu : t.Metin;
                    break;
                case DugmeStili.Hayalet:
                case DugmeStili.Menu:
                    dolgu = vurgulu ? t.VurguYumusak : (Color?)null;
                    yazi = vurgulu ? t.Vurgu : t.Metin;
                    break;
                case DugmeStili.Arac:
                    dolgu = vurgulu ? t.VurguYumusak : (Color?)null;
                    kenar = vurgulu ? Tema.Karistir(t.Vurgu, arka, 0.45) : (Color?)null;
                    yazi = vurgulu ? t.Vurgu : t.SolukMetin;
                    break;
            }

            if (Tehlikeli && Stil != DugmeStili.Birincil)
            {
                yazi = Color.FromArgb(214, 70, 84);
                if (ustunde) dolgu = Tema.Karistir(Color.FromArgb(214, 70, 84), arka, 0.14);
            }

            if (!aktif && Stil != DugmeStili.Birincil) yazi = Tema.Karistir(yazi, arka, 0.4);

            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 2f, Height - 2f);
            float rad = Math.Min(Dpi.P(Yaricap), Math.Min(r.Width, r.Height) / 2f);
            using (GraphicsPath yol = SayfaCizici.YuvarlakYol(r, rad))
            {
                if (dolgu.HasValue)
                {
                    using (SolidBrush fb = new SolidBrush(dolgu.Value)) g.FillPath(fb, yol);
                }
                if (kenar.HasValue)
                {
                    using (Pen kp = new Pen(kenar.Value, Dpi.PF(1.2f))) g.DrawPath(kp, yol);
                }
            }

            Font f = Fontlar.Pt(YaziAilesi, MetinPt, Kalin ? FontStyle.Bold : FontStyle.Regular);
            TextFormatFlags bayrak = TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis |
                                     TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter;
            bool ikonVar = Ikon.Length > 0;
            bool metinVar = Text.Length > 0;
            int ib = Dpi.P(Stil == DugmeStili.Arac ? 28 : 20);

            if (Stil == DugmeStili.Arac)
            {
                if (ikonVar)
                {
                    Ikonlar.Ciz(g, Ikon, new RectangleF((Width - ib) / 2f, Height * 0.12f, ib, ib), yazi, 1.9f);
                }
                if (metinVar)
                {
                    Rectangle tr = new Rectangle(0, (int)(Height * 0.58f), Width, (int)(Height * 0.36f));
                    TextRenderer.DrawText(g, Text, f, tr, yazi, bayrak | TextFormatFlags.HorizontalCenter);
                }
            }
            else if (Stil == DugmeStili.Menu)
            {
                int x = Dpi.P(16);
                if (ikonVar)
                {
                    Ikonlar.Ciz(g, Ikon, new RectangleF(x, (Height - ib) / 2f, ib, ib), yazi, 1.9f);
                    x += ib + Dpi.P(14);
                }
                if (metinVar)
                {
                    TextRenderer.DrawText(g, Text, f, new Rectangle(x, 0, Math.Max(10, Width - x - Dpi.P(8)), Height), yazi, bayrak | TextFormatFlags.Left);
                }
            }
            else
            {
                int bosluk = Dpi.P(8);
                int tw = 0;
                if (metinVar)
                {
                    tw = TextRenderer.MeasureText(g, Text, f, new Size(Width, Height),
                        TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
                }
                int toplam = (ikonVar ? ib : 0) + (ikonVar && metinVar ? bosluk : 0) + tw;
                int x = Math.Max(Dpi.P(6), (Width - toplam) / 2);
                if (ikonVar)
                {
                    Ikonlar.Ciz(g, Ikon, new RectangleF(x, (Height - ib) / 2f, ib, ib), yazi, 1.9f);
                    x += ib + bosluk;
                }
                if (metinVar)
                {
                    TextRenderer.DrawText(g, Text, f, new Rectangle(x, 0, Math.Max(10, Width - x - Dpi.P(6)), Height), yazi, bayrak | TextFormatFlags.Left);
                }
            }
        }
    }

    public sealed class Kaydirici : Control
    {
        public event EventHandler? DegerDegisti;

        private int min;
        private int max = 100;
        private int deger = 50;
        private bool surukleniyor;

        public int Minimum { get => min; set { min = value; Invalidate(); } }
        public int Maksimum { get => max; set { max = value; Invalidate(); } }

        /// <summary>Kodla değer atamak olay tetiklemez.</summary>
        public int Deger
        {
            get => deger;
            set
            {
                int v = Math.Clamp(value, min, max);
                if (v == deger) return;
                deger = v;
                Invalidate();
            }
        }

        public Kaydirici()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            Cursor = Cursors.Hand;
            Size = new Size(Dpi.P(280), Dpi.P(28));
        }

        private void KonumdanDegerAl(int x)
        {
            float pad = Dpi.P(11);
            float t = (x - pad) / Math.Max(1f, Width - 2 * pad);
            int yeni = Math.Clamp((int)Math.Round(min + t * (max - min)), min, max);
            if (yeni == deger) return;
            deger = yeni;
            Invalidate();
            DegerDegisti?.Invoke(this, EventArgs.Empty);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            surukleniyor = true;
            Capture = true;
            KonumdanDegerAl(e.X);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (surukleniyor) KonumdanDegerAl(e.X);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            surukleniyor = false;
            Capture = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            TemaPaleti t = Tema.Guncel;
            Color arka = Parent != null && Parent.BackColor.A == 255 ? Parent.BackColor : t.Zemin;
            g.Clear(arka);

            float pad = Dpi.P(11);
            float cy = Height / 2f;
            float th = Dpi.P(6);
            RectangleF iz = new RectangleF(pad, cy - th / 2f, Width - 2 * pad, th);
            float oran = max == min ? 0f : (deger - min) / (float)(max - min);
            float kx = pad + oran * (Width - 2 * pad);

            using (GraphicsPath yol = SayfaCizici.YuvarlakYol(iz, th / 2f))
            using (SolidBrush b = new SolidBrush(t.Kenar))
            {
                g.FillPath(b, yol);
            }

            RectangleF dolu = new RectangleF(iz.X, iz.Y, Math.Max(th, kx - iz.X), iz.Height);
            using (GraphicsPath yol = SayfaCizici.YuvarlakYol(dolu, th / 2f))
            using (SolidBrush b = new SolidBrush(t.Vurgu))
            {
                g.FillPath(b, yol);
            }

            float kd = Dpi.P(20);
            RectangleF top = new RectangleF(kx - kd / 2f, cy - kd / 2f, kd, kd);
            using (SolidBrush b = new SolidBrush(Color.White)) g.FillEllipse(b, top);
            using (Pen p = new Pen(t.Vurgu, Dpi.PF(2.6f))) g.DrawEllipse(p, top);
        }
    }

    public sealed class Anahtar : Control
    {
        public event EventHandler? DegerDegisti;
        private bool acik;

        public bool Acik
        {
            get => acik;
            set
            {
                if (acik == value) return;
                acik = value;
                Invalidate();
            }
        }

        public Anahtar()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            Cursor = Cursors.Hand;
            Size = new Size(Dpi.P(50), Dpi.P(28));
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            acik = !acik;
            Invalidate();
            DegerDegisti?.Invoke(this, EventArgs.Empty);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            TemaPaleti t = Tema.Guncel;
            Color arka = Parent != null && Parent.BackColor.A == 255 ? Parent.BackColor : t.Zemin;
            g.Clear(arka);

            RectangleF r = new RectangleF(1, 1, Width - 3, Height - 3);
            using (GraphicsPath yol = SayfaCizici.YuvarlakYol(r, r.Height / 2f))
            using (SolidBrush b = new SolidBrush(acik ? t.Vurgu : t.Kenar))
            {
                g.FillPath(b, yol);
            }

            float d = r.Height - Dpi.P(6);
            float x = acik ? r.Right - d - Dpi.P(3) : r.X + Dpi.P(3);
            using (SolidBrush b = new SolidBrush(Color.White))
            {
                g.FillEllipse(b, x, r.Y + (r.Height - d) / 2f, d, d);
            }
        }
    }

    /// <summary>Şablon önizleme kartı: gerçek şablonu küçültüp çizer.</summary>
    public sealed class SablonKarti : Control
    {
        private bool ustunde;
        private bool secili;
        public string Anahtari { get; set; } = "";
        public string Ad { get; set; } = "";

        public bool Secili
        {
            get => secili;
            set
            {
                if (secili == value) return;
                secili = value;
                Invalidate();
            }
        }

        public SablonKarti()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { ustunde = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { ustunde = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            TemaPaleti t = Tema.Guncel;
            Color arka = Parent != null && Parent.BackColor.A == 255 ? Parent.BackColor : t.Zemin;
            g.Clear(arka);

            RectangleF kart = new RectangleF(1, 1, Width - 3, Height - 3);
            using (GraphicsPath yol = SayfaCizici.YuvarlakYol(kart, Dpi.P(12)))
            {
                using (SolidBrush b = new SolidBrush(secili || ustunde ? t.VurguYumusak : t.Yuzey)) g.FillPath(b, yol);
                using (Pen p = new Pen(secili ? t.Vurgu : t.Kenar, secili ? Dpi.PF(2.2f) : Dpi.PF(1.2f))) g.DrawPath(p, yol);
            }

            int etiketY = Dpi.P(28);
            float pad = Dpi.P(8);
            RectangleF alan = new RectangleF(kart.X + pad, kart.Y + pad, kart.Width - 2 * pad, kart.Height - 2 * pad - etiketY);
            float s = Math.Min(alan.Width / SayfaCizici.G, alan.Height / SayfaCizici.Y);
            float pw = SayfaCizici.G * s;
            float ph = SayfaCizici.Y * s;
            float px = alan.X + (alan.Width - pw) / 2f;
            float py = alan.Y + (alan.Height - ph) / 2f;

            GraphicsState st = g.Save();
            g.TranslateTransform(px, py);
            g.ScaleTransform(s, s);
            using (GraphicsPath sy = SayfaCizici.YuvarlakYol(new RectangleF(0, 0, SayfaCizici.G, SayfaCizici.Y), 14))
            {
                g.SetClip(sy);
                g.FillRectangle(Brushes.White, 0, 0, SayfaCizici.G, SayfaCizici.Y);
                if (Anahtari.Length > 0) SayfaCizici.SablonCiz(g, Anahtari, "");
                g.ResetClip();
                using (Pen kp = new Pen(Color.FromArgb(220, 210, 216), 2f)) g.DrawPath(kp, sy);
            }
            g.Restore(st);

            Rectangle tr = new Rectangle(0, Height - etiketY - Dpi.P(4), Width, etiketY);
            TextRenderer.DrawText(g, Ad, Fontlar.Pt("Segoe UI", 9f, FontStyle.Bold), tr, secili ? t.Vurgu : t.Metin,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    public sealed class StickerKutusu : Control
    {
        private bool ustunde;
        public string Kaynak { get; set; } = "";

        public StickerKutusu()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            Cursor = Cursors.Hand;
            Size = new Size(Dpi.P(72), Dpi.P(72));
        }

        protected override void OnMouseEnter(EventArgs e) { ustunde = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { ustunde = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            TemaPaleti t = Tema.Guncel;
            Color arka = Parent != null && Parent.BackColor.A == 255 ? Parent.BackColor : t.Zemin;
            g.Clear(arka);

            RectangleF r = new RectangleF(1, 1, Width - 3, Height - 3);
            using (GraphicsPath yol = SayfaCizici.YuvarlakYol(r, Dpi.P(12)))
            {
                using (SolidBrush b = new SolidBrush(ustunde ? t.VurguYumusak : Color.White)) g.FillPath(b, yol);
                using (Pen p = new Pen(ustunde ? t.Vurgu : t.Kenar, Dpi.PF(1.2f))) g.DrawPath(p, yol);
            }

            float m = Dpi.P(10);
            RectangleF ic = new RectangleF(m, m, Width - 2 * m, Height - 2 * m);
            Color renk = t.Koyu ? Color.FromArgb(166, 52, 102) : t.Vurgu;
            SayfaCizici.StickerCiz(g, Kaynak, ic, renk, 100);
        }
    }

    public sealed class TemaKarti : Control
    {
        private bool ustunde;
        private bool secili;
        private TemaPaleti onizleme = Tema.Olustur("pembe", 0, false);
        private string anahtari = "pembe";

        public string Ad { get; set; } = "";

        public string Anahtari
        {
            get => anahtari;
            set
            {
                anahtari = value;
                onizleme = Tema.Olustur(value, 0, false);
                Invalidate();
            }
        }

        public bool Secili
        {
            get => secili;
            set
            {
                if (secili == value) return;
                secili = value;
                Invalidate();
            }
        }

        public TemaKarti()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { ustunde = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { ustunde = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            TemaPaleti t = Tema.Guncel;
            Color arka = Parent != null && Parent.BackColor.A == 255 ? Parent.BackColor : t.Zemin;
            g.Clear(arka);

            RectangleF kart = new RectangleF(1, 1, Width - 3, Height - 3);
            using (GraphicsPath yol = SayfaCizici.YuvarlakYol(kart, Dpi.P(16)))
            {
                using (SolidBrush b = new SolidBrush(t.Yuzey)) g.FillPath(b, yol);
                using (Pen p = new Pen(secili ? t.Vurgu : (ustunde ? Tema.Karistir(t.Vurgu, t.Kenar, 0.5) : t.Kenar), secili ? Dpi.PF(2.6f) : Dpi.PF(1.2f)))
                {
                    g.DrawPath(p, yol);
                }
            }

            int etiketY = Dpi.P(34);
            RectangleF pv = new RectangleF(kart.X + Dpi.P(8), kart.Y + Dpi.P(8), kart.Width - Dpi.P(16), kart.Height - Dpi.P(16) - etiketY);
            using (GraphicsPath pyol = SayfaCizici.YuvarlakYol(pv, Dpi.P(10)))
            {
                using (SolidBrush b = new SolidBrush(onizleme.Zemin)) g.FillPath(b, pyol);
            }

            using (SolidBrush ab = new SolidBrush(onizleme.Vurgu))
            {
                g.FillRectangle(ab, pv.X + Dpi.P(10), pv.Y + Dpi.P(10), Dpi.P(18), Dpi.P(8));
            }

            float kw = pv.Width * 0.22f;
            float kh = pv.Height * 0.52f;
            float ky = pv.Y + pv.Height * 0.32f;
            RectangleF kapak = new RectangleF(pv.X + pv.Width * 0.24f, ky, kw, kh);
            using (SolidBrush b = new SolidBrush(onizleme.Yuzey)) g.FillRectangle(b, kapak);
            using (SolidBrush b = new SolidBrush(onizleme.VurguYumusak)) g.FillRectangle(b, kapak.X, kapak.Y, kw * 0.22f, kh);

            RectangleF yeni = new RectangleF(pv.X + pv.Width * 0.56f, ky, kw, kh);
            using (Pen dp = new Pen(onizleme.Vurgu, Dpi.PF(1.4f)) { DashStyle = DashStyle.Dash }) g.DrawRectangle(dp, yeni.X, yeni.Y, yeni.Width, yeni.Height);
            float dr = Math.Min(kw, kh) * 0.28f;
            using (SolidBrush b = new SolidBrush(onizleme.Vurgu)) g.FillEllipse(b, yeni.X + yeni.Width / 2f - dr, yeni.Y + yeni.Height / 2f - dr, dr * 2, dr * 2);

            Rectangle tr = new Rectangle(0, Height - etiketY - Dpi.P(4), Width, etiketY);
            TextRenderer.DrawText(g, Ad, Fontlar.Pt("Segoe UI", 10f, FontStyle.Bold), tr, t.Metin,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            if (secili)
            {
                float d = Dpi.P(24);
                RectangleF cr = new RectangleF(kart.Right - d - Dpi.P(14), kart.Y + Dpi.P(14), d, d);
                using (SolidBrush b = new SolidBrush(t.Vurgu)) g.FillEllipse(b, cr);
                Ikonlar.Ciz(g, "tik", RectangleF.Inflate(cr, -d * 0.2f, -d * 0.2f), Tema.UstundeMetin(t.Vurgu), 2.4f);
            }
        }
    }

    public sealed class GunHucresi : Control
    {
        private bool ustunde;
        public DateTime Tarih { get; set; } = DateTime.Today;
        public bool DigerAy { get; set; }
        public bool Bugun { get; set; }
        public bool Secili { get; set; }
        public int Adet { get; set; }

        public GunHucresi()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { ustunde = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { ustunde = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            TemaPaleti t = Tema.Guncel;
            Color arka = Parent != null && Parent.BackColor.A == 255 ? Parent.BackColor : t.Zemin;
            g.Clear(arka);

            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 2f, Height - 2f);
            Color dolgu = Secili ? t.Vurgu : (ustunde ? t.VurguYumusak : t.Yuzey);
            Color yazi = Secili ? Tema.UstundeMetin(t.Vurgu) : (DigerAy ? Tema.Karistir(t.SolukMetin, dolgu, 0.55) : t.Metin);

            using (GraphicsPath yol = SayfaCizici.YuvarlakYol(r, Dpi.P(12)))
            {
                using (SolidBrush b = new SolidBrush(dolgu)) g.FillPath(b, yol);
                using (Pen p = new Pen(Bugun && !Secili ? t.Vurgu : t.Kenar, Bugun && !Secili ? Dpi.PF(2f) : Dpi.PF(1f))) g.DrawPath(p, yol);
            }

            TextRenderer.DrawText(g, Tarih.Day.ToString(), Fontlar.Pt("Segoe UI", 11f, Bugun ? FontStyle.Bold : FontStyle.Regular),
                new Rectangle(Dpi.P(10), Dpi.P(6), Width - Dpi.P(20), Dpi.P(26)), yazi,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.NoPrefix);

            if (Adet > 0)
            {
                int n = Math.Min(Adet, 3);
                float d = Dpi.P(7);
                float toplam = n * d + (n - 1) * Dpi.P(4);
                float x = (Width - toplam) / 2f;
                using (SolidBrush b = new SolidBrush(Secili ? Tema.UstundeMetin(t.Vurgu) : t.Vurgu))
                {
                    for (int i = 0; i < n; i++)
                    {
                        g.FillEllipse(b, x + i * (d + Dpi.P(4)), Height - d - Dpi.P(10), d, d);
                    }
                }
            }
        }
    }

    /// <summary>Temaya uygun küçük metin girişi penceresi.</summary>
    public sealed class GirdiPenceresi : Form
    {
        private readonly TextBox kutu = new TextBox();
        public string Deger => kutu.Text.Trim();

        public GirdiPenceresi(string baslik, string aciklama, string varsayilan)
        {
            TemaPaleti t = Tema.Guncel;
            Text = baslik;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(Dpi.P(440), Dpi.P(200));
            BackColor = t.Zemin;

            Label lbl = new Label
            {
                Text = aciklama,
                AutoSize = true,
                Location = new Point(Dpi.P(24), Dpi.P(22)),
                ForeColor = t.Metin,
                BackColor = t.Zemin,
                Font = Fontlar.Pt("Segoe UI", 11f)
            };

            kutu.Text = varsayilan;
            kutu.Location = new Point(Dpi.P(24), Dpi.P(66));
            kutu.Width = Dpi.P(392);
            kutu.BorderStyle = BorderStyle.FixedSingle;
            kutu.BackColor = t.Yuzey;
            kutu.ForeColor = t.Metin;
            kutu.Font = Fontlar.Pt("Segoe UI", 12f);
            kutu.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    Onayla();
                }
                else if (e.KeyCode == Keys.Escape)
                {
                    e.SuppressKeyPress = true;
                    DialogResult = DialogResult.Cancel;
                }
            };

            Dugme tamam = new Dugme
            {
                Text = "Tamam",
                Stil = DugmeStili.Birincil,
                Size = new Size(Dpi.P(120), Dpi.P(44)),
                Location = new Point(Dpi.P(176), Dpi.P(132)),
                Yaricap = 14,
                Kalin = true
            };
            tamam.Click += (s, e) => Onayla();

            Dugme iptal = new Dugme
            {
                Text = "Vazgeç",
                Stil = DugmeStili.Ikincil,
                Size = new Size(Dpi.P(120), Dpi.P(44)),
                Location = new Point(Dpi.P(306), Dpi.P(132)),
                Yaricap = 14
            };
            iptal.Click += (s, e) => DialogResult = DialogResult.Cancel;

            Controls.AddRange(new Control[] { lbl, kutu, tamam, iptal });
            Shown += (s, e) =>
            {
                kutu.Focus();
                kutu.SelectAll();
            };
        }

        private void Onayla()
        {
            if (Deger.Length == 0) return;
            DialogResult = DialogResult.OK;
        }

        public static string? Sor(IWin32Window sahip, string baslik, string aciklama, string varsayilan = "")
        {
            using (GirdiPenceresi f = new GirdiPenceresi(baslik, aciklama, varsayilan))
            {
                return f.ShowDialog(sahip) == DialogResult.OK ? f.Deger : null;
            }
        }
    }
}
