using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;

namespace CutePlanner
{
    /// <summary>Bir sayfayı (kapak ya da iç sayfa) verilen Graphics üzerine 440x560 mantıksal birimle çizer.</summary>
    public static class SayfaCizici
    {
        public const float G = 440f;
        public const float Y = 560f;

        public static readonly string[] HazirStickerler =
            { "v:kalp", "v:yildiz", "v:cicek", "v:bulut", "v:gunes", "v:ay", "v:parilti", "v:bant" };

        public static readonly string[] Semboller =
            { "s:♥", "s:★", "s:✿", "s:✦", "s:♡", "s:❀", "s:☀", "s:☁", "s:♪", "s:✂", "s:✈", "s:☕", "s:✓", "s:➜" };

        public static readonly (string Anahtar, string Ad)[] Sablonlar =
        {
            ("haftalik", "Haftalık"),
            ("gunluk", "Günlük"),
            ("aylik", "Aylık takvim"),
            ("yapilacaklar", "Yapılacaklar"),
            ("hedefler", "Hedefler"),
            ("aliskanlik", "Alışkanlık"),
            ("yemek", "Yemek planı"),
            ("butce", "Bütçe"),
            ("ruh", "Ruh hali"),
            ("sukran", "Minnet günlüğü"),
            ("ders", "Ders programı"),
            ("matris", "Öncelik matrisi"),
            ("alisveris", "Alışveriş"),
            ("cornell", "Cornell not")
        };

        public static readonly Color[] KagitRenkleri =
        {
            Color.FromArgb(255, 255, 255), Color.FromArgb(255, 247, 250), Color.FromArgb(253, 235, 243),
            Color.FromArgb(255, 244, 229), Color.FromArgb(255, 251, 226), Color.FromArgb(236, 247, 239),
            Color.FromArgb(232, 244, 252), Color.FromArgb(240, 235, 252), Color.FromArgb(246, 241, 234),
            Color.FromArgb(48, 42, 54)
        };

        public static readonly Color[] SeritRenkleri =
        {
            Color.FromArgb(247, 177, 206), Color.FromArgb(214, 84, 134), Color.FromArgb(200, 180, 240),
            Color.FromArgb(168, 214, 240), Color.FromArgb(170, 220, 196), Color.FromArgb(248, 214, 140),
            Color.FromArgb(244, 168, 140), Color.FromArgb(120, 100, 130)
        };

        private static readonly Dictionary<string, Image?> gorseller = new Dictionary<string, Image?>();
        private static readonly Bitmap olcBmp = new Bitmap(1, 1);
        private static readonly Graphics olcG = Graphics.FromImage(olcBmp);
        private static readonly CultureInfo Tr = new CultureInfo("tr-TR");

        private static readonly Color SablonCizgi = Color.FromArgb(240, 206, 218);
        private static readonly Color SablonMetin = Color.FromArgb(176, 80, 116);
        private static readonly Color SablonSoluk = Color.FromArgb(172, 140, 154);
        private static readonly Color SablonDolgu = Color.FromArgb(253, 244, 248);

        // =====================================================================
        //  YARDIMCILAR
        // =====================================================================
        public static GraphicsPath KoseliYol(RectangleF r, float solR, float sagR)
        {
            GraphicsPath p = new GraphicsPath();
            solR = Math.Max(0.5f, Math.Min(solR, Math.Min(r.Width, r.Height) / 2f));
            sagR = Math.Max(0.5f, Math.Min(sagR, Math.Min(r.Width, r.Height) / 2f));
            p.AddArc(r.Left, r.Top, solR * 2, solR * 2, 180, 90);
            p.AddArc(r.Right - sagR * 2, r.Top, sagR * 2, sagR * 2, 270, 90);
            p.AddArc(r.Right - sagR * 2, r.Bottom - sagR * 2, sagR * 2, sagR * 2, 0, 90);
            p.AddArc(r.Left, r.Bottom - solR * 2, solR * 2, solR * 2, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static GraphicsPath YuvarlakYol(RectangleF r, float rad)
        {
            return KoseliYol(r, rad, rad);
        }

        public static GraphicsPath SayfaYolu(bool kapak)
        {
            return KoseliYol(new RectangleF(0, 0, G, Y), kapak ? 8f : 16f, kapak ? 26f : 16f);
        }

        public static Color Renk(int argb, int opaklik)
        {
            Color c = Color.FromArgb(argb);
            int a = (int)Math.Round(c.A * Math.Clamp(opaklik, 0, 100) / 100.0);
            return Color.FromArgb(a, c.R, c.G, c.B);
        }

        public static Image? GorselAl(string ad)
        {
            if (string.IsNullOrEmpty(ad)) return null;
            if (gorseller.TryGetValue(ad, out Image? mevcut)) return mevcut;

            Image? sonuc = null;
            try
            {
                string yol = Depo.GorselYolu(ad);
                if (File.Exists(yol))
                {
                    using (FileStream fs = File.OpenRead(yol))
                    using (Image gecici = Image.FromStream(fs))
                    {
                        sonuc = new Bitmap(gecici);
                    }
                }
            }
            catch (Exception)
            {
                sonuc = null;
            }

            gorseller[ad] = sonuc;
            return sonuc;
        }

        public static void GorselOnbellekTemizle()
        {
            foreach (Image? img in gorseller.Values) img?.Dispose();
            gorseller.Clear();
        }

        public static Bitmap Onizleme(Sayfa s, int genislik, int yukseklik)
        {
            Bitmap bmp = new Bitmap(genislik, yukseklik, PixelFormat.Format32bppArgb);
            using (Graphics gr = Graphics.FromImage(bmp))
            {
                gr.ScaleTransform(genislik / G, yukseklik / Y);
                Ciz(gr, s, null);
            }
            return bmp;
        }

        public static float MetinYuksekligi(Oge o)
        {
            Font f = Fontlar.Px(o.Aile, o.Boyut * 4f / 3f, StilAl(o));
            using (StringFormat sf = new StringFormat { Trimming = StringTrimming.None })
            {
                string metin = o.Metin.Length == 0 ? " " : o.Metin;
                SizeF sz = olcG.MeasureString(metin, f, (int)Math.Max(10f, o.G - 8f), sf);
                return Math.Max(o.Boyut * 2f, sz.Height + 8f);
            }
        }

        private static FontStyle StilAl(Oge o)
        {
            FontStyle st = FontStyle.Regular;
            if (o.Kalin) st |= FontStyle.Bold;
            if (o.Italik) st |= FontStyle.Italic;
            if (o.AltCizgi) st |= FontStyle.Underline;
            return st;
        }

        // =====================================================================
        //  SAYFA
        // =====================================================================
        public static void Ciz(Graphics g, Sayfa s, string? gizliOge)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;

            using (GraphicsPath yol = SayfaYolu(s.Kapak))
            {
                GraphicsState durum = g.Save();
                g.SetClip(yol, CombineMode.Replace);

                using (SolidBrush kagit = new SolidBrush(Color.FromArgb(s.KagitRengi)))
                {
                    g.FillRectangle(kagit, 0, 0, G, Y);
                }

                if (s.Kapak)
                {
                    KapakSeridi(g, s);
                }
                else
                {
                    ArkaPlanCiz(g, s.ArkaPlan, Color.FromArgb(s.KagitRengi));
                    if (!string.IsNullOrEmpty(s.Sablon)) SablonCiz(g, s.Sablon, s.SablonVeri);
                    DelikleriCiz(g);
                }

                foreach (Oge o in s.Ogeler)
                {
                    if (o.Id != gizliOge) OgeCiz(g, o);
                }

                foreach (Cizgi c in s.Cizimler)
                {
                    CizgiCiz(g, c);
                }

                g.Restore(durum);

                using (Pen kenar = new Pen(Color.FromArgb(70, 120, 80, 100), 1.2f))
                {
                    g.DrawPath(kenar, yol);
                }
            }
        }

        private static void KapakSeridi(Graphics g, Sayfa s)
        {
            Color serit = Color.FromArgb(s.SeritRengi);
            using (SolidBrush b = new SolidBrush(serit))
            {
                g.FillRectangle(b, 0, 0, 34, Y);
            }

            Color delik = Tema.Karistir(serit, Color.White, 0.35);
            using (SolidBrush db = new SolidBrush(delik))
            {
                for (int i = 0; i < 5; i++)
                {
                    g.FillEllipse(db, 9f, 70f + i * 100f, 16f, 16f);
                }
            }
        }

        private static void DelikleriCiz(Graphics g)
        {
            using (SolidBrush b = new SolidBrush(Color.FromArgb(150, 215, 205, 210)))
            {
                for (int i = 0; i < 8; i++)
                {
                    g.FillEllipse(b, 9.5f, 36f + i * 68f, 7f, 7f);
                }
            }
        }

        private static void ArkaPlanCiz(Graphics g, string ad, Color kagit)
        {
            bool koyuKagit = (kagit.R + kagit.G + kagit.B) / 3 < 110;
            Color cizgi = koyuKagit ? Color.FromArgb(70, 255, 255, 255) : Color.FromArgb(200, 228, 206, 216);

            switch (ad)
            {
                case "cizgili":
                    using (Pen p = new Pen(cizgi, 1f))
                    {
                        for (float y = 60f; y <= 530f; y += 26f) g.DrawLine(p, 30f, y, 424f, y);
                    }
                    break;
                case "kareli":
                    using (Pen p = new Pen(cizgi, 0.9f))
                    {
                        for (float x = 30f; x <= 425f; x += 22f) g.DrawLine(p, x, 34f, x, 534f);
                        for (float y = 34f; y <= 535f; y += 22f) g.DrawLine(p, 30f, y, 424f, y);
                    }
                    break;
                case "noktali":
                    using (SolidBrush b = new SolidBrush(koyuKagit ? Color.FromArgb(110, 255, 255, 255) : Color.FromArgb(190, 205, 183, 195)))
                    {
                        for (float x = 36f; x <= 420f; x += 22f)
                        {
                            for (float y = 34f; y <= 535f; y += 22f)
                            {
                                g.FillEllipse(b, x - 1.3f, y - 1.3f, 2.6f, 2.6f);
                            }
                        }
                    }
                    break;
            }
        }

        // =====================================================================
        //  ÖĞELER
        // =====================================================================
        private static void OgeCiz(Graphics g, Oge o)
        {
            switch (o.Tur)
            {
                case "metin": MetinCiz(g, o); break;
                case "sticker": StickerCiz(g, o.Kaynak, new RectangleF(o.X, o.Y, o.G, o.Yuk), Color.FromArgb(o.Renk), o.Opaklik); break;
                case "foto": FotoCiz(g, o); break;
            }
        }

        private static void MetinCiz(Graphics g, Oge o)
        {
            if (string.IsNullOrEmpty(o.Metin)) return;
            Font f = Fontlar.Px(o.Aile, o.Boyut * 4f / 3f, StilAl(o));
            using (SolidBrush br = new SolidBrush(Renk(o.Renk, o.Opaklik)))
            using (StringFormat sf = new StringFormat
            {
                Alignment = o.Hiza == 1 ? StringAlignment.Center : (o.Hiza == 2 ? StringAlignment.Far : StringAlignment.Near),
                Trimming = StringTrimming.None
            })
            {
                g.DrawString(o.Metin, f, br, new RectangleF(o.X + 4f, o.Y + 4f, o.G - 8f, o.Yuk - 8f), sf);
            }
        }

        private static void ResimCiz(Graphics g, Image img, RectangleF hedef, RectangleF? kaynak, int alfa)
        {
            using (ImageAttributes ia = new ImageAttributes())
            {
                ia.SetWrapMode(WrapMode.TileFlipXY);
                if (alfa < 255)
                {
                    ColorMatrix cm = new ColorMatrix { Matrix33 = alfa / 255f };
                    ia.SetColorMatrix(cm);
                }
                RectangleF k = kaynak ?? new RectangleF(0, 0, img.Width, img.Height);
                PointF[] dp = { new PointF(hedef.Left, hedef.Top), new PointF(hedef.Right, hedef.Top), new PointF(hedef.Left, hedef.Bottom) };
                g.DrawImage(img, dp, k, GraphicsUnit.Pixel, ia);
            }
        }

        private static void FotoCiz(Graphics g, Oge o)
        {
            RectangleF r = new RectangleF(o.X, o.Y, o.G, o.Yuk);
            int a = (int)Math.Round(255 * Math.Clamp(o.Opaklik, 0, 100) / 100.0);

            using (GraphicsPath golge = YuvarlakYol(new RectangleF(r.X + 1f, r.Y + 3f, r.Width, r.Height), 10f))
            using (SolidBrush gb = new SolidBrush(Color.FromArgb(a * 45 / 255, 90, 50, 70)))
            {
                g.FillPath(gb, golge);
            }

            using (GraphicsPath yol = YuvarlakYol(r, 10f))
            using (SolidBrush wb = new SolidBrush(Color.FromArgb(a, 255, 255, 255)))
            {
                g.FillPath(wb, yol);
            }

            RectangleF ic = RectangleF.Inflate(r, -5f, -5f);
            if (ic.Width < 4 || ic.Height < 4) return;

            Image? img = GorselAl(o.Kaynak);
            if (img == null)
            {
                using (GraphicsPath yp = YuvarlakYol(ic, 6f))
                using (SolidBrush pb = new SolidBrush(Color.FromArgb(a, 251, 224, 236)))
                {
                    g.FillPath(pb, yp);
                }
                return;
            }

            GraphicsState st = g.Save();
            using (GraphicsPath kes = YuvarlakYol(ic, 6f))
            {
                g.SetClip(kes, CombineMode.Intersect);
            }

            float hedefOran = ic.Width / ic.Height;
            float kaynakOran = (float)img.Width / img.Height;
            RectangleF k;
            if (kaynakOran > hedefOran)
            {
                float w = img.Height * hedefOran;
                k = new RectangleF((img.Width - w) / 2f, 0, w, img.Height);
            }
            else
            {
                float h = img.Width / hedefOran;
                k = new RectangleF(0, (img.Height - h) / 2f, img.Width, h);
            }
            ResimCiz(g, img, ic, k, a);
            g.Restore(st);
        }

        // =====================================================================
        //  STICKER
        // =====================================================================
        public static void StickerCiz(Graphics g, string kaynak, RectangleF r, Color renk, int opaklik)
        {
            int a = (int)Math.Round(255 * Math.Clamp(opaklik, 0, 100) / 100.0);

            if (kaynak.StartsWith("v:"))
            {
                VektorSticker(g, kaynak.Substring(2), r, a);
            }
            else if (kaynak.StartsWith("s:"))
            {
                string sembol = kaynak.Substring(2);
                Font f = Fontlar.Px("Segoe UI Symbol", Math.Max(6f, Math.Min(r.Width, r.Height) * 0.8f));
                using (SolidBrush b = new SolidBrush(Color.FromArgb(Math.Min(a, renk.A), renk.R, renk.G, renk.B)))
                using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    g.DrawString(sembol, f, b, r, sf);
                }
            }
            else if (kaynak.StartsWith("g:"))
            {
                Image? img = GorselAl(kaynak.Substring(2));
                if (img == null) return;
                float oran = Math.Min(r.Width / img.Width, r.Height / img.Height);
                float w = img.Width * oran;
                float h = img.Height * oran;
                RectangleF d = new RectangleF(r.X + (r.Width - w) / 2f, r.Y + (r.Height - h) / 2f, w, h);
                ResimCiz(g, img, d, null, a);
            }
        }

        private static Color Ac(int r, int gg, int b, int alfa)
        {
            return Color.FromArgb(Math.Clamp(alfa, 0, 255), r, gg, b);
        }

        private static PointF[] YildizNoktalari(RectangleF r, float ic, int uc)
        {
            float cx = r.X + r.Width / 2f;
            float cy = r.Y + r.Height / 2f;
            float rd = Math.Min(r.Width, r.Height) / 2f;
            PointF[] p = new PointF[uc * 2];
            for (int i = 0; i < uc * 2; i++)
            {
                double aci = -Math.PI / 2 + i * Math.PI / uc;
                float rr = i % 2 == 0 ? rd : rd * ic;
                p[i] = new PointF(cx + (float)(Math.Cos(aci) * rr), cy + (float)(Math.Sin(aci) * rr));
            }
            return p;
        }

        private static void VektorSticker(Graphics g, string ad, RectangleF r, int a)
        {
            float m = Math.Min(r.Width, r.Height);
            float cx = r.X + r.Width / 2f;
            float cy = r.Y + r.Height / 2f;

            switch (ad)
            {
                case "kalp":
                    {
                        PointF[] pts = new PointF[72];
                        for (int i = 0; i < 72; i++)
                        {
                            double t = 2 * Math.PI * i / 72;
                            double x = 16 * Math.Pow(Math.Sin(t), 3);
                            double y = -(13 * Math.Cos(t) - 5 * Math.Cos(2 * t) - 2 * Math.Cos(3 * t) - Math.Cos(4 * t));
                            pts[i] = new PointF(r.X + r.Width * (0.06f + 0.88f * (float)((x + 16) / 32)),
                                                r.Y + r.Height * (0.06f + 0.88f * (float)((y + 12.5) / 30)));
                        }
                        using (SolidBrush b = new SolidBrush(Ac(245, 143, 176, a)))
                        using (Pen p = new Pen(Ac(226, 100, 144, a), Math.Max(1f, m * 0.035f)) { LineJoin = LineJoin.Round })
                        {
                            g.FillPolygon(b, pts);
                            g.DrawPolygon(p, pts);
                        }
                        break;
                    }
                case "yildiz":
                    {
                        PointF[] pts = YildizNoktalari(RectangleF.Inflate(r, -m * 0.04f, -m * 0.04f), 0.46f, 5);
                        using (SolidBrush b = new SolidBrush(Ac(252, 216, 100, a)))
                        using (Pen p = new Pen(Ac(232, 180, 64, a), Math.Max(1f, m * 0.04f)) { LineJoin = LineJoin.Round })
                        {
                            g.FillPolygon(b, pts);
                            g.DrawPolygon(p, pts);
                        }
                        break;
                    }
                case "cicek":
                    {
                        float pr = m * 0.2f;
                        float yar = m * 0.26f;
                        using (SolidBrush b = new SolidBrush(Ac(253, 214, 228, a)))
                        using (Pen p = new Pen(Ac(232, 111, 154, a), Math.Max(1f, m * 0.03f)))
                        {
                            for (int i = 0; i < 5; i++)
                            {
                                double aci = -Math.PI / 2 + i * 2 * Math.PI / 5;
                                float px = cx + (float)Math.Cos(aci) * yar;
                                float py = cy + (float)Math.Sin(aci) * yar;
                                g.FillEllipse(b, px - pr, py - pr, pr * 2, pr * 2);
                                g.DrawEllipse(p, px - pr, py - pr, pr * 2, pr * 2);
                            }
                        }
                        float mr = m * 0.15f;
                        using (SolidBrush mb = new SolidBrush(Ac(250, 208, 96, a)))
                        using (Pen mp = new Pen(Ac(226, 168, 60, a), Math.Max(1f, m * 0.03f)))
                        {
                            g.FillEllipse(mb, cx - mr, cy - mr, mr * 2, mr * 2);
                            g.DrawEllipse(mp, cx - mr, cy - mr, mr * 2, mr * 2);
                        }
                        break;
                    }
                case "bulut":
                    {
                        List<GraphicsPath> sekiller = new List<GraphicsPath>();
                        GraphicsPath taban = YuvarlakYol(new RectangleF(r.X + r.Width * 0.08f, r.Y + r.Height * 0.46f, r.Width * 0.84f, r.Height * 0.38f), r.Height * 0.19f);
                        sekiller.Add(taban);
                        GraphicsPath e1 = new GraphicsPath(); e1.AddEllipse(r.X + r.Width * 0.16f, r.Y + r.Height * 0.3f, r.Width * 0.34f, r.Height * 0.42f); sekiller.Add(e1);
                        GraphicsPath e2 = new GraphicsPath(); e2.AddEllipse(r.X + r.Width * 0.34f, r.Y + r.Height * 0.12f, r.Width * 0.4f, r.Height * 0.52f); sekiller.Add(e2);
                        GraphicsPath e3 = new GraphicsPath(); e3.AddEllipse(r.X + r.Width * 0.58f, r.Y + r.Height * 0.3f, r.Width * 0.3f, r.Height * 0.4f); sekiller.Add(e3);

                        using (Pen kalin = new Pen(Ac(143, 180, 232, a), Math.Max(2f, m * 0.07f)) { LineJoin = LineJoin.Round })
                        {
                            foreach (GraphicsPath sp in sekiller) g.DrawPath(kalin, sp);
                        }
                        using (SolidBrush b = new SolidBrush(Ac(214, 232, 250, a)))
                        {
                            foreach (GraphicsPath sp in sekiller) g.FillPath(b, sp);
                        }
                        foreach (GraphicsPath sp in sekiller) sp.Dispose();
                        break;
                    }
                case "gunes":
                    {
                        float rd = m * 0.24f;
                        using (Pen p = new Pen(Ac(250, 190, 70, a), Math.Max(2f, m * 0.06f)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        {
                            for (int i = 0; i < 8; i++)
                            {
                                double aci = i * Math.PI / 4;
                                g.DrawLine(p,
                                    cx + (float)Math.Cos(aci) * m * 0.34f, cy + (float)Math.Sin(aci) * m * 0.34f,
                                    cx + (float)Math.Cos(aci) * m * 0.46f, cy + (float)Math.Sin(aci) * m * 0.46f);
                            }
                        }
                        using (SolidBrush b = new SolidBrush(Ac(255, 224, 130, a)))
                        using (Pen p = new Pen(Ac(250, 190, 70, a), Math.Max(1f, m * 0.04f)))
                        {
                            g.FillEllipse(b, cx - rd, cy - rd, rd * 2, rd * 2);
                            g.DrawEllipse(p, cx - rd, cy - rd, rd * 2, rd * 2);
                        }
                        break;
                    }
                case "ay":
                    {
                        float rd = m * 0.4f;
                        using (GraphicsPath dis = new GraphicsPath())
                        using (GraphicsPath ic = new GraphicsPath())
                        {
                            dis.AddEllipse(cx - rd, cy - rd, rd * 2, rd * 2);
                            float r2 = rd * 0.82f;
                            ic.AddEllipse(cx - r2 + rd * 0.45f, cy - r2 - rd * 0.2f, r2 * 2, r2 * 2);
                            using (Region reg = new Region(dis))
                            using (SolidBrush b = new SolidBrush(Ac(252, 214, 120, a)))
                            {
                                reg.Exclude(ic);
                                g.FillRegion(b, reg);
                            }
                        }
                        break;
                    }
                case "parilti":
                    {
                        PointF[] pts = new PointF[8];
                        float rd = m * 0.5f;
                        for (int i = 0; i < 8; i++)
                        {
                            double aci = -Math.PI / 2 + i * Math.PI / 4;
                            float rr = i % 2 == 0 ? rd : rd * 0.22f;
                            pts[i] = new PointF(cx + (float)Math.Cos(aci) * rr, cy + (float)Math.Sin(aci) * rr);
                        }
                        using (SolidBrush b = new SolidBrush(Ac(199, 181, 245, a)))
                        using (Pen p = new Pen(Ac(150, 120, 220, a), Math.Max(1f, m * 0.035f)) { LineJoin = LineJoin.Round })
                        {
                            g.FillPolygon(b, pts);
                            g.DrawPolygon(p, pts);
                        }
                        break;
                    }
                case "bant":
                    {
                        GraphicsState st = g.Save();
                        g.TranslateTransform(cx, cy);
                        g.RotateTransform(-6f);
                        RectangleF bandi = new RectangleF(-r.Width / 2f, -r.Height * 0.22f, r.Width, r.Height * 0.44f);
                        using (SolidBrush b = new SolidBrush(Ac(247, 224, 152, (int)(a * 0.82))))
                        {
                            g.FillRectangle(b, bandi);
                        }
                        using (Pen p = new Pen(Ac(255, 255, 255, (int)(a * 0.55)), Math.Max(1f, r.Height * 0.06f)))
                        {
                            for (float x = bandi.Left - bandi.Height; x < bandi.Right; x += bandi.Height * 0.7f)
                            {
                                g.DrawLine(p, x, bandi.Bottom, x + bandi.Height, bandi.Top);
                            }
                        }
                        g.Restore(st);
                        break;
                    }
            }
        }

        // =====================================================================
        //  ÇİZİMLER
        // =====================================================================
        private static void CizgiCiz(Graphics g, Cizgi c)
        {
            if (c.N.Count < 2) return;

            Color renk = Renk(c.Renk, c.Opaklik);
            float w = Math.Max(0.5f, c.Kalinlik);
            List<float> n = c.N;
            int adet = n.Count / 2;

            switch (c.Arac)
            {
                case "kalem":
                case "fosforlu":
                    {
                        if (adet == 1)
                        {
                            using (SolidBrush b = new SolidBrush(renk))
                            {
                                g.FillEllipse(b, n[0] - w / 2f, n[1] - w / 2f, w, w);
                            }
                            break;
                        }

                        PointF[] pts = new PointF[adet];
                        for (int i = 0; i < adet; i++) pts[i] = new PointF(n[i * 2], n[i * 2 + 1]);

                        using (Pen pen = new Pen(renk, w) { LineJoin = LineJoin.Round })
                        {
                            if (c.Arac == "fosforlu")
                            {
                                pen.StartCap = LineCap.Square;
                                pen.EndCap = LineCap.Square;
                            }
                            else
                            {
                                pen.StartCap = LineCap.Round;
                                pen.EndCap = LineCap.Round;
                            }
                            g.DrawLines(pen, pts);
                        }
                        break;
                    }

                default:
                    {
                        float x0 = n[0];
                        float y0 = n[1];
                        float x1 = n[n.Count - 2];
                        float y1 = n[n.Count - 1];
                        float sol = Math.Min(x0, x1);
                        float ust = Math.Min(y0, y1);
                        float gen = Math.Abs(x1 - x0);
                        float yuk = Math.Abs(y1 - y0);

                        using (Pen pen = new Pen(renk, w) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
                        using (SolidBrush dolgu = new SolidBrush(Color.FromArgb((int)(renk.A * 0.35), renk.R, renk.G, renk.B)))
                        {
                            switch (c.Arac)
                            {
                                case "cizgi":
                                    g.DrawLine(pen, x0, y0, x1, y1);
                                    break;
                                case "ok":
                                    using (AdjustableArrowCap cap = new AdjustableArrowCap(3.5f, 3.5f, true))
                                    {
                                        pen.CustomEndCap = cap;
                                        g.DrawLine(pen, x0, y0, x1, y1);
                                    }
                                    break;
                                case "dikdortgen":
                                    if (c.Dolgu) g.FillRectangle(dolgu, sol, ust, gen, yuk);
                                    g.DrawRectangle(pen, sol, ust, gen, yuk);
                                    break;
                                case "elips":
                                    if (c.Dolgu) g.FillEllipse(dolgu, sol, ust, gen, yuk);
                                    g.DrawEllipse(pen, sol, ust, gen, yuk);
                                    break;
                                case "ucgen":
                                    {
                                        PointF[] tri = { new PointF(sol + gen / 2f, ust), new PointF(sol + gen, ust + yuk), new PointF(sol, ust + yuk) };
                                        if (c.Dolgu) g.FillPolygon(dolgu, tri);
                                        g.DrawPolygon(pen, tri);
                                        break;
                                    }
                            }
                        }
                        break;
                    }
            }
        }

        // =====================================================================
        //  ŞABLONLAR
        // =====================================================================
        private static readonly string[] TrGun = { "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma", "Cumartesi", "Pazar" };

        private static int HaftaBas()
        {
            return Depo.Veri.Ayarlar.HaftaBaslangic == 0 ? 6 : 0;
        }

        private static string[] GunAdlari()
        {
            int b = HaftaBas();
            string[] r = new string[7];
            for (int i = 0; i < 7; i++) r[i] = TrGun[(b + i) % 7];
            return r;
        }

        private static void Yz(Graphics g, string metin, float x, float y, float px, Color renk,
            FontStyle stil = FontStyle.Regular, StringAlignment hiza = StringAlignment.Near, float w = 380f, string aile = "Segoe UI")
        {
            Font f = Fontlar.Px(aile, px, stil);
            using (SolidBrush b = new SolidBrush(renk))
            using (StringFormat sf = new StringFormat { Alignment = hiza, Trimming = StringTrimming.None, FormatFlags = StringFormatFlags.NoWrap })
            {
                g.DrawString(metin, f, b, new RectangleF(x, y, w, px * 1.8f), sf);
            }
        }

        private static void Ln(Graphics g, float x1, float y1, float x2, float y2, float kalinlik = 1f)
        {
            using (Pen p = new Pen(SablonCizgi, kalinlik)) g.DrawLine(p, x1, y1, x2, y2);
        }

        private static void Kt(Graphics g, float x, float y, float w, float h, float rad = 8f, bool dolgu = false)
        {
            using (GraphicsPath yol = YuvarlakYol(new RectangleF(x, y, w, h), rad))
            {
                if (dolgu)
                {
                    using (SolidBrush b = new SolidBrush(SablonDolgu)) g.FillPath(b, yol);
                }
                using (Pen p = new Pen(SablonCizgi, 1.2f)) g.DrawPath(p, yol);
            }
        }

        private static void Daire(Graphics g, float cx, float cy, float r, Color? dolgu = null)
        {
            if (dolgu.HasValue)
            {
                using (SolidBrush b = new SolidBrush(dolgu.Value)) g.FillEllipse(b, cx - r, cy - r, r * 2, r * 2);
            }
            using (Pen p = new Pen(SablonCizgi, 1.3f)) g.DrawEllipse(p, cx - r, cy - r, r * 2, r * 2);
        }

        private static void BaslikCiz(Graphics g, string baslik, string alt = "")
        {
            Yz(g, baslik, 34f, 18f, 28f, SablonMetin, FontStyle.Bold, StringAlignment.Near, 380f, "Segoe Script");
            if (alt.Length > 0) Yz(g, alt, 36f, 56f, 12f, SablonSoluk);
        }

        public static void SablonCiz(Graphics g, string ad, string veri)
        {
            switch (ad)
            {
                case "haftalik":
                    {
                        BaslikCiz(g, "Haftalık Plan", "Hafta: ____ / ____ / ______");
                        string[] gun = GunAdlari();
                        for (int i = 0; i < 7; i++)
                        {
                            float y = 82f + i * 62f;
                            Kt(g, 30f, y, 390f, 56f, 10f, true);
                            Yz(g, gun[i], 42f, y + 7f, 13f, SablonMetin, FontStyle.Bold);
                            Ln(g, 42f, y + 42f, 408f, y + 42f);
                        }
                        break;
                    }
                case "gunluk":
                    {
                        BaslikCiz(g, "Günlük Plan", "Tarih: ______________");
                        for (int i = 0; i < 15; i++)
                        {
                            float y = 86f + i * 29f;
                            Yz(g, (7 + i).ToString("00") + ":00", 30f, y + 6f, 11f, SablonSoluk);
                            Ln(g, 76f, y + 27f, 270f, y + 27f);
                        }
                        Kt(g, 284f, 86f, 136f, 150f, 10f, true);
                        Yz(g, "Öncelikler", 294f, 92f, 12f, SablonMetin, FontStyle.Bold);
                        for (int j = 0; j < 3; j++)
                        {
                            Daire(g, 301f, 132f + j * 34f, 6f);
                            Ln(g, 313f, 138f + j * 34f, 410f, 138f + j * 34f);
                        }
                        Kt(g, 284f, 250f, 136f, 266f, 10f, true);
                        Yz(g, "Notlar", 294f, 256f, 12f, SablonMetin, FontStyle.Bold);
                        for (int j = 0; j < 7; j++) Ln(g, 294f, 304f + j * 30f, 410f, 304f + j * 30f);
                        break;
                    }
                case "aylik":
                    {
                        DateTime d;
                        if (!DateTime.TryParseExact(veri, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) d = DateTime.Today;
                        DateTime ilk = new DateTime(d.Year, d.Month, 1);
                        BaslikCiz(g, Tr.TextInfo.ToTitleCase(ilk.ToString("MMMM yyyy", Tr)));

                        int bas = HaftaBas();
                        float hw = 390f / 7f;
                        for (int c = 0; c < 7; c++)
                        {
                            int pazartesiTabanli = (bas + c) % 7;
                            string kisa = Tr.DateTimeFormat.AbbreviatedDayNames[(pazartesiTabanli + 1) % 7];
                            Yz(g, kisa, 30f + c * hw, 74f, 11f, SablonMetin, FontStyle.Bold, StringAlignment.Center, hw);
                        }

                        float y0 = 98f;
                        float ch = 70f;
                        for (int r = 0; r <= 6; r++) Ln(g, 30f, y0 + r * ch, 420f, y0 + r * ch);
                        for (int c = 0; c <= 7; c++) Ln(g, 30f + c * hw, y0, 30f + c * hw, y0 + 6 * ch);

                        int mon = ((int)ilk.DayOfWeek + 6) % 7;
                        int ofset = (mon - bas + 7) % 7;
                        int gunSayisi = DateTime.DaysInMonth(ilk.Year, ilk.Month);
                        for (int gun = 1; gun <= gunSayisi; gun++)
                        {
                            int idx = ofset + gun - 1;
                            Yz(g, gun.ToString(), 30f + (idx % 7) * hw + 5f, y0 + (idx / 7) * ch + 3f, 11f, SablonSoluk);
                        }
                        break;
                    }
                case "yapilacaklar":
                    {
                        BaslikCiz(g, "Yapılacaklar");
                        for (int i = 0; i < 14; i++)
                        {
                            float y = 76f + i * 32f;
                            Daire(g, 43f, y + 13f, 8f);
                            Ln(g, 60f, y + 24f, 412f, y + 24f);
                        }
                        break;
                    }
                case "hedefler":
                    {
                        BaslikCiz(g, "Hedeflerim");
                        Kt(g, 30f, 76f, 390f, 66f, 10f, true);
                        Yz(g, "Büyük hedef", 42f, 82f, 12f, SablonMetin, FontStyle.Bold);
                        Ln(g, 42f, 128f, 408f, 128f);
                        Yz(g, "Adımlar", 36f, 156f, 13f, SablonMetin, FontStyle.Bold);
                        for (int i = 0; i < 6; i++)
                        {
                            float y = 184f + i * 34f;
                            Daire(g, 43f, y + 11f, 7f);
                            Ln(g, 58f, y + 24f, 412f, y + 24f);
                        }
                        Yz(g, "Son tarih: ____ / ____ / ______", 36f, 398f, 12f, SablonSoluk);
                        Yz(g, "Neden önemli?", 36f, 424f, 13f, SablonMetin, FontStyle.Bold);
                        Kt(g, 30f, 452f, 390f, 78f, 10f, true);
                        for (int i = 0; i < 2; i++) Ln(g, 42f, 486f + i * 28f, 408f, 486f + i * 28f);
                        break;
                    }
                case "aliskanlik":
                    {
                        BaslikCiz(g, "Alışkanlık Takibi", "Ay: ____________");
                        string[] gun = GunAdlari();
                        for (int c = 0; c < 7; c++)
                        {
                            Yz(g, gun[c].Substring(0, 1), 150f + c * 38f, 88f, 12f, SablonMetin, FontStyle.Bold, StringAlignment.Center, 38f);
                        }
                        for (int r = 0; r < 10; r++)
                        {
                            float y = 112f + r * 40f;
                            Ln(g, 36f, y + 30f, 142f, y + 30f);
                            for (int c = 0; c < 7; c++) Daire(g, 169f + c * 38f, y + 17f, 11f);
                        }
                        break;
                    }
                case "yemek":
                    {
                        BaslikCiz(g, "Yemek Planı");
                        string[] ogun = { "Kahvaltı", "Öğle", "Akşam" };
                        for (int c = 0; c < 3; c++)
                        {
                            Yz(g, ogun[c], 100f + c * 106f, 82f, 12f, SablonMetin, FontStyle.Bold, StringAlignment.Center, 106f);
                        }
                        string[] gun = GunAdlari();
                        for (int i = 0; i < 7; i++)
                        {
                            float y = 108f + i * 58f;
                            Kt(g, 30f, y, 390f, 54f, 8f, i % 2 == 0);
                            Yz(g, gun[i], 38f, y + 19f, 11f, SablonMetin, FontStyle.Bold, StringAlignment.Near, 64f);
                            for (int c = 0; c < 3; c++) Ln(g, 100f + c * 106f, y + 4f, 100f + c * 106f, y + 50f);
                        }
                        break;
                    }
                case "butce":
                    {
                        BaslikCiz(g, "Bütçe Takibi", "Ay: ____________");
                        string[] kutu = { "Gelir", "Gider", "Kalan" };
                        for (int i = 0; i < 3; i++)
                        {
                            float x = 30f + i * 132f;
                            Kt(g, x, 84f, 126f, 54f, 10f, true);
                            Yz(g, kutu[i], x + 10f, 90f, 11f, SablonMetin, FontStyle.Bold);
                            Ln(g, x + 10f, 126f, x + 116f, 126f);
                        }
                        Kt(g, 30f, 154f, 390f, 28f, 6f, true);
                        Yz(g, "Tarih", 40f, 159f, 11f, SablonMetin, FontStyle.Bold);
                        Yz(g, "Açıklama", 112f, 159f, 11f, SablonMetin, FontStyle.Bold);
                        Yz(g, "Tutar", 346f, 159f, 11f, SablonMetin, FontStyle.Bold);
                        for (int i = 0; i < 12; i++) Ln(g, 30f, 210f + i * 28f, 420f, 210f + i * 28f);
                        Ln(g, 100f, 182f, 100f, 518f);
                        Ln(g, 330f, 182f, 330f, 518f);
                        break;
                    }
                case "ruh":
                    {
                        BaslikCiz(g, "Ruh Hali Takibi", "Ay: ____________");
                        Color[] renkler =
                        {
                            Color.FromArgb(255, 206, 92), Color.FromArgb(150, 214, 150), Color.FromArgb(150, 200, 236),
                            Color.FromArgb(190, 170, 230), Color.FromArgb(240, 150, 170)
                        };
                        string[] adlar = { "Harika", "İyi", "Normal", "Yorgun", "Üzgün" };
                        for (int i = 0; i < 5; i++)
                        {
                            float x = 40f + i * 80f;
                            Daire(g, x, 98f, 7f, renkler[i]);
                            Yz(g, adlar[i], x + 11f, 90f, 10f, SablonSoluk, FontStyle.Regular, StringAlignment.Near, 60f);
                        }
                        for (int i = 0; i < 31; i++)
                        {
                            float cx = 62f + (i % 7) * 54f;
                            float cy = 158f + (i / 7) * 64f;
                            Daire(g, cx, cy, 19f);
                            Yz(g, (i + 1).ToString(), cx - 19f, cy - 8f, 11f, SablonSoluk, FontStyle.Regular, StringAlignment.Center, 38f);
                        }
                        Yz(g, "Notlar", 36f, 440f, 12f, SablonMetin, FontStyle.Bold);
                        Ln(g, 36f, 484f, 412f, 484f);
                        Ln(g, 36f, 514f, 412f, 514f);
                        break;
                    }
                case "sukran":
                    {
                        BaslikCiz(g, "Minnet Günlüğü", "Tarih: ______________");
                        Yz(g, "Bugün minnettar olduğum 3 şey", 36f, 84f, 13f, SablonMetin, FontStyle.Bold);
                        for (int i = 0; i < 3; i++)
                        {
                            Yz(g, (i + 1) + ".", 38f, 114f + i * 38f, 14f, SablonMetin, FontStyle.Bold, StringAlignment.Near, 30f);
                            Ln(g, 60f, 140f + i * 38f, 412f, 140f + i * 38f);
                        }
                        Yz(g, "Bugünün en güzel anı", 36f, 240f, 13f, SablonMetin, FontStyle.Bold);
                        Kt(g, 30f, 268f, 390f, 112f, 12f, true);
                        for (int i = 0; i < 3; i++) Ln(g, 44f, 306f + i * 28f, 406f, 306f + i * 28f);
                        Yz(g, "Yarın için niyetim", 36f, 398f, 13f, SablonMetin, FontStyle.Bold);
                        for (int i = 0; i < 3; i++) Ln(g, 36f, 450f + i * 32f, 412f, 450f + i * 32f);
                        break;
                    }
                case "ders":
                    {
                        BaslikCiz(g, "Ders Programı");
                        string[] gun = { "Pzt", "Sal", "Çar", "Per", "Cum" };
                        float kw = (390f - 46f) / 5f;
                        for (int c = 0; c < 5; c++)
                        {
                            Yz(g, gun[c], 76f + c * kw, 80f, 11f, SablonMetin, FontStyle.Bold, StringAlignment.Center, kw);
                        }
                        for (int r = 0; r <= 8; r++) Ln(g, 30f, 104f + r * 52f, 420f, 104f + r * 52f);
                        for (int c = 0; c <= 5; c++) Ln(g, 76f + c * kw, 104f, 76f + c * kw, 104f + 8 * 52f);
                        Ln(g, 30f, 104f, 30f, 104f + 8 * 52f);
                        for (int r = 0; r < 8; r++)
                        {
                            Yz(g, (8 + r).ToString("00") + ":00", 32f, 104f + r * 52f + 4f, 10f, SablonSoluk);
                        }
                        break;
                    }
                case "matris":
                    {
                        BaslikCiz(g, "Öncelik Matrisi");
                        string[] baslik = { "Acil ve önemli", "Önemli, acil değil", "Acil, önemli değil", "Ne acil ne önemli" };
                        string[] alt = { "Hemen yap", "Planla", "Devret", "Ele" };
                        float[] xs = { 30f, 230f, 30f, 230f };
                        float[] ys = { 84f, 84f, 298f, 298f };
                        for (int i = 0; i < 4; i++)
                        {
                            Kt(g, xs[i], ys[i], 190f, 206f, 12f, i == 0 || i == 3);
                            Yz(g, baslik[i], xs[i] + 12f, ys[i] + 10f, 12f, SablonMetin, FontStyle.Bold, StringAlignment.Near, 170f);
                            Yz(g, alt[i], xs[i] + 12f, ys[i] + 30f, 10f, SablonSoluk, FontStyle.Regular, StringAlignment.Near, 170f);
                            for (int k = 0; k < 5; k++) Ln(g, xs[i] + 12f, ys[i] + 78f + k * 25f, xs[i] + 178f, ys[i] + 78f + k * 25f);
                        }
                        break;
                    }
                case "alisveris":
                    {
                        BaslikCiz(g, "Alışveriş Listesi", "Bütçe: ______________");
                        for (int c = 0; c < 2; c++)
                        {
                            float x0 = 30f + c * 202f;
                            for (int i = 0; i < 14; i++)
                            {
                                float y = 84f + i * 31f;
                                Daire(g, x0 + 10f, y + 12f, 7f);
                                Ln(g, x0 + 24f, y + 23f, x0 + 188f, y + 23f);
                            }
                        }
                        break;
                    }
                case "cornell":
                    {
                        BaslikCiz(g, "Cornell Notları");
                        Kt(g, 30f, 74f, 390f, 44f, 8f, true);
                        Yz(g, "Konu:", 40f, 86f, 12f, SablonMetin, FontStyle.Bold, StringAlignment.Near, 60f);
                        Yz(g, "Tarih:", 296f, 86f, 12f, SablonMetin, FontStyle.Bold, StringAlignment.Near, 60f);
                        Ln(g, 162f, 128f, 162f, 440f, 1.4f);
                        Yz(g, "İpuçları / Sorular", 36f, 130f, 11f, SablonMetin, FontStyle.Bold, StringAlignment.Near, 120f);
                        Yz(g, "Notlar", 172f, 130f, 11f, SablonMetin, FontStyle.Bold, StringAlignment.Near, 120f);
                        for (int i = 0; i < 10; i++) Ln(g, 168f, 168f + i * 27f, 420f, 168f + i * 27f);
                        Ln(g, 30f, 440f, 420f, 440f, 1.4f);
                        Kt(g, 30f, 450f, 390f, 80f, 8f, true);
                        Yz(g, "Özet", 40f, 456f, 11f, SablonMetin, FontStyle.Bold, StringAlignment.Near, 60f);
                        break;
                    }
            }
        }
    }
}
