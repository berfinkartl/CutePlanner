using System;
using System.Drawing;
using Microsoft.Win32;

namespace CutePlanner
{
    public sealed class TemaPaleti
    {
        public Color Zemin;
        public Color Yuzey;
        public Color Vurgu;
        public Color VurguYumusak;
        public Color Kenar;
        public Color Metin;
        public Color SolukMetin;
        public Color Calisma;
        public bool Koyu;
    }

    public static class Tema
    {
        public static TemaPaleti Guncel { get; private set; } = Olustur("pembe", 0, false);

        public static readonly (string Anahtar, string Ad)[] Liste =
        {
            ("pembe", "Toz pembe"),
            ("lavanta", "Lavanta"),
            ("nane", "Nane"),
            ("krem", "Krem"),
            ("bulut", "Bulut mavisi"),
            ("gece", "Gece"),
            ("sade", "Sade (sistem)")
        };

        public static readonly Color[] VurguRenkleri =
        {
            Color.FromArgb(214, 84, 134),
            Color.FromArgb(140, 100, 210),
            Color.FromArgb(52, 152, 118),
            Color.FromArgb(200, 140, 30),
            Color.FromArgb(60, 124, 210),
            Color.FromArgb(236, 120, 160)
        };

        public static void Uygula(Ayarlar a)
        {
            Guncel = Olustur(a.TemaAnahtari, a.Vurgu, a.Koyu);
        }

        private static Color C(int r, int g, int b) => Color.FromArgb(r, g, b);

        public static TemaPaleti Olustur(string anahtar, int vurguArgb, bool koyu)
        {
            bool sade = anahtar == "sade";
            bool karanlik = koyu || anahtar == "gece" || (sade && SistemKoyuMu());
            string baz = anahtar == "gece" ? "pembe" : anahtar;

            // zemin, vurgu, yumuşak, kenar, metin, soluk, çalışma, koyuVurgu
            var a = baz switch
            {
                "lavanta" => (C(245, 241, 252), C(124, 92, 196), C(232, 224, 248), C(214, 203, 238), C(74, 56, 110), C(110, 92, 148), C(238, 232, 250), C(176, 150, 236)),
                "nane" => (C(239, 248, 244), C(47, 133, 104), C(210, 236, 224), C(190, 224, 208), C(36, 84, 68), C(70, 120, 100), C(227, 243, 236), C(110, 200, 165)),
                "krem" => (C(251, 246, 236), C(176, 118, 30), C(246, 232, 200), C(232, 214, 170), C(96, 70, 30), C(130, 100, 56), C(245, 236, 214), C(232, 185, 90)),
                "bulut" => (C(238, 245, 252), C(48, 110, 190), C(214, 230, 248), C(194, 214, 238), C(36, 64, 100), C(70, 100, 140), C(226, 238, 250), C(120, 175, 240)),
                "sade" => (C(243, 243, 243), C(0, 103, 192), C(222, 235, 248), C(222, 222, 222), C(32, 32, 32), C(96, 96, 96), C(234, 234, 234), C(96, 165, 235)),
                _ => (C(253, 243, 245), C(190, 70, 120), C(252, 224, 236), C(240, 201, 211), C(122, 63, 82), C(138, 69, 96), C(251, 230, 236), C(240, 143, 180))
            };

            TemaPaleti p = new TemaPaleti { Koyu = karanlik };

            if (!karanlik)
            {
                p.Zemin = a.Item1;
                p.Yuzey = Color.White;
                p.Vurgu = a.Item2;
                p.VurguYumusak = a.Item3;
                p.Kenar = a.Item4;
                p.Metin = a.Item5;
                p.SolukMetin = a.Item6;
                p.Calisma = a.Item7;
                if (vurguArgb != 0)
                {
                    p.Vurgu = Color.FromArgb(vurguArgb);
                    p.VurguYumusak = Karistir(p.Vurgu, Color.White, 0.14);
                }
            }
            else
            {
                p.Zemin = sade ? C(32, 32, 32) : C(30, 26, 34);
                p.Yuzey = sade ? C(43, 43, 43) : C(42, 36, 48);
                p.Calisma = sade ? C(24, 24, 24) : C(24, 20, 28);
                p.Kenar = sade ? C(66, 66, 66) : C(68, 60, 76);
                p.Metin = C(242, 234, 240);
                p.SolukMetin = C(184, 174, 182);
                p.Vurgu = vurguArgb != 0 ? Color.FromArgb(vurguArgb) : a.Item8;
                p.VurguYumusak = Karistir(p.Vurgu, p.Yuzey, 0.22);
            }
            return p;
        }

        /// <summary>a ile b'yi karıştırır; w, a'nın ağırlığıdır (0-1). Sonuç opaktır.</summary>
        public static Color Karistir(Color a, Color b, double w)
        {
            w = Math.Clamp(w, 0.0, 1.0);
            int r = (int)Math.Round(b.R + (a.R - b.R) * w);
            int g = (int)Math.Round(b.G + (a.G - b.G) * w);
            int bl = (int)Math.Round(b.B + (a.B - b.B) * w);
            return Color.FromArgb(255, r, g, bl);
        }

        /// <summary>Verilen zemin üzerinde okunaklı yazı rengi (koyu ya da beyaz).</summary>
        public static Color UstundeMetin(Color zemin)
        {
            double l = 0.299 * zemin.R + 0.587 * zemin.G + 0.114 * zemin.B;
            return l > 165 ? Color.FromArgb(40, 30, 36) : Color.White;
        }

        public static bool SistemKoyuMu()
        {
            try
            {
                using RegistryKey? k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
                return k?.GetValue("AppsUseLightTheme") is int v && v == 0;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
