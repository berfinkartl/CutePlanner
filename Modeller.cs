using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows.Forms;

namespace CutePlanner
{
    /// <summary>Sayfadaki bir öğe: yazı, sticker ya da fotoğraf. Konumlar 440x560 "mantıksal" sayfa birimindedir.</summary>
    public sealed class Oge
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string Tur { get; set; } = "metin";           // metin | sticker | foto
        public float X { get; set; }
        public float Y { get; set; }
        public float G { get; set; } = 200f;
        public float Yuk { get; set; } = 60f;
        public string Metin { get; set; } = "";
        public string Aile { get; set; } = "Segoe UI";
        public float Boyut { get; set; } = 16f;
        public bool Kalin { get; set; }
        public bool Italik { get; set; }
        public bool AltCizgi { get; set; }
        public int Hiza { get; set; }                         // 0 sol, 1 orta, 2 sağ
        public int Renk { get; set; } = Color.FromArgb(75, 65, 70).ToArgb();
        public int Opaklik { get; set; } = 100;
        public string Kaynak { get; set; } = "";              // sticker: "v:kalp" | "s:♥" | "g:dosya.png"; foto: dosya adı

        public Oge Kopya()
        {
            Oge o = (Oge)MemberwiseClone();
            o.Id = Guid.NewGuid().ToString("N");
            return o;
        }
    }

    /// <summary>Serbest çizim ya da şekil. N: x0,y0,x1,y1,... düz liste.</summary>
    public sealed class Cizgi
    {
        public string Arac { get; set; } = "kalem";           // kalem | fosforlu | cizgi | ok | dikdortgen | elips | ucgen
        public int Renk { get; set; } = Color.Black.ToArgb();
        public float Kalinlik { get; set; } = 4f;
        public int Opaklik { get; set; } = 100;
        public bool Dolgu { get; set; }
        public List<float> N { get; set; } = new List<float>();
    }

    public sealed class Sayfa
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public bool Kapak { get; set; }
        public int KagitRengi { get; set; } = Color.White.ToArgb();
        public int SeritRengi { get; set; } = Color.FromArgb(247, 177, 206).ToArgb();
        public string ArkaPlan { get; set; } = "bos";         // bos | cizgili | kareli | noktali
        public string Sablon { get; set; } = "";
        public string SablonVeri { get; set; } = "";
        public List<Oge> Ogeler { get; set; } = new List<Oge>();
        public List<Cizgi> Cizimler { get; set; } = new List<Cizgi>();

        [JsonIgnore] public List<string> Gecmis { get; } = new List<string>();
        [JsonIgnore] public List<string> Ileri { get; } = new List<string>();

        public void KopyalaDan(Sayfa k)
        {
            KagitRengi = k.KagitRengi;
            SeritRengi = k.SeritRengi;
            ArkaPlan = k.ArkaPlan;
            Sablon = k.Sablon;
            SablonVeri = k.SablonVeri;
            Ogeler = k.Ogeler;
            Cizimler = k.Cizimler;
        }

        public Sayfa Klonla()
        {
            Sayfa k = Depo.Klonla(this);
            k.Id = Guid.NewGuid().ToString("N");
            return k;
        }
    }

    public sealed class Ajanda
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string Ad { get; set; } = "Yeni Ajanda";
        public DateTime Olusturma { get; set; } = DateTime.Now;
        public List<Sayfa> Sayfalar { get; set; } = new List<Sayfa>();
    }

    public sealed class Hatirlatici
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string Metin { get; set; } = "";
        public string Saat { get; set; } = "";
        public bool Bitti { get; set; }
    }

    public sealed class Hedef
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string Metin { get; set; } = "";
        public bool Bitti { get; set; }
        public DateTime Olusturma { get; set; } = DateTime.Now;
    }

    public sealed class StickerPaketi
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string Ad { get; set; } = "Yeni paket";
        public List<string> Ogeler { get; set; } = new List<string>();
    }

    public sealed class Ayarlar
    {
        public string TemaAnahtari { get; set; } = "pembe";
        public int Vurgu { get; set; }                         // 0 = temanın kendi rengi
        public bool Koyu { get; set; }
        public string BaslangicSayfasi { get; set; } = "ajandalar";
        public int HaftaBaslangic { get; set; } = 1;           // 1 Pazartesi, 0 Pazar
        public bool AcilistaHatirlat { get; set; } = true;
        public bool OtoKaydet { get; set; } = true;
        public string VarsayilanArkaPlan { get; set; } = "bos";
        public bool Izgara { get; set; }
        public bool SilOnay { get; set; } = true;
        public string VarsayilanYazi { get; set; } = "Segoe Script";
        public bool OzelGunleriGoster { get; set; } = true;
    }

    public sealed class UygulamaVerisi
    {
        public int Surum { get; set; } = 1;
        public List<Ajanda> Ajandalar { get; set; } = new List<Ajanda>();
        public Dictionary<string, List<Hatirlatici>> Hatirlaticilar { get; set; } = new Dictionary<string, List<Hatirlatici>>();
        public List<Hedef> Hedefler { get; set; } = new List<Hedef>();
        public List<StickerPaketi> StickerPaketleri { get; set; } = new List<StickerPaketi>();
        public Ayarlar Ayarlar { get; set; } = new Ayarlar();
    }

    /// <summary>Yeni ajanda / kapak / sayfa için varsayılanlar.</summary>
    public static class Varsayilan
    {
        private static readonly Color Koyu = Color.FromArgb(166, 52, 102);

        public static Sayfa YeniSayfa(string? arkaPlan = null)
        {
            return new Sayfa { ArkaPlan = arkaPlan ?? Depo.Veri.Ayarlar.VarsayilanArkaPlan };
        }

        public static Sayfa KapakOlustur()
        {
            Sayfa s = new Sayfa
            {
                Kapak = true,
                KagitRengi = Color.White.ToArgb(),
                SeritRengi = Color.FromArgb(247, 177, 206).ToArgb()
            };

            Oge baslik = new Oge
            {
                Tur = "metin",
                X = 40,
                Y = 210,
                G = 360,
                Metin = "Günlük Planlayıcı",
                Aile = "Segoe UI",
                Boyut = 26,
                Kalin = true,
                Hiza = 1,
                Renk = Koyu.ToArgb()
            };
            baslik.Yuk = SayfaCizici.MetinYuksekligi(baslik);

            Oge yil = new Oge
            {
                Tur = "metin",
                X = 40,
                Y = 265,
                G = 360,
                Metin = DateTime.Now.Year.ToString(),
                Aile = "Segoe UI",
                Boyut = 16,
                Kalin = false,
                Hiza = 1,
                Renk = Color.FromArgb(140, 110, 125).ToArgb()
            };
            yil.Yuk = SayfaCizici.MetinYuksekligi(yil);

            s.Ogeler.Add(baslik);
            s.Ogeler.Add(yil);
            return s;
        }

        public static Ajanda YeniAjanda(string ad = "Yeni Ajanda")
        {
            Ajanda a = new Ajanda { Ad = ad };
            a.Sayfalar.Add(KapakOlustur());
            a.Sayfalar.Add(YeniSayfa());
            return a;
        }

        public static void Ornekler(UygulamaVerisi v)
        {
            Ajanda a = YeniAjanda("Ajandam");
            a.Sayfalar[1].Sablon = "haftalik";
            Sayfa s2 = YeniSayfa();
            s2.Sablon = "yapilacaklar";
            a.Sayfalar.Add(s2);
            v.Ajandalar.Add(a);

            v.Hedefler.Add(new Hedef { Metin = "Kapağı kendime göre tasarla" });
            v.Hedefler.Add(new Hedef { Metin = "Bu haftanın planını doldur" });

            StickerPaketi p = new StickerPaketi { Ad = "Favorilerim" };
            p.Ogeler.Add("v:kalp");
            p.Ogeler.Add("v:yildiz");
            p.Ogeler.Add("v:cicek");
            v.StickerPaketleri.Add(p);
        }
    }

    /// <summary>Verilerin AppData altında JSON olarak saklanması.</summary>
    public static class Depo
    {
        public static readonly string Klasor = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CutePlanner");
        public static readonly string GorselKlasoru = Path.Combine(Klasor, "gorseller");
        private static readonly string DosyaYolu = Path.Combine(Klasor, "veri.json");

        public static readonly JsonSerializerOptions Secenek = new JsonSerializerOptions { WriteIndented = false };

        public static UygulamaVerisi Veri { get; private set; } = new UygulamaVerisi();

        public static void Yukle()
        {
            Directory.CreateDirectory(Klasor);
            Directory.CreateDirectory(GorselKlasoru);

            try
            {
                if (File.Exists(DosyaYolu))
                {
                    string json = File.ReadAllText(DosyaYolu);
                    Veri = JsonSerializer.Deserialize<UygulamaVerisi>(json, Secenek) ?? new UygulamaVerisi();
                }
                else
                {
                    Veri = new UygulamaVerisi();
                    Varsayilan.Ornekler(Veri);
                    Kaydet();
                }
            }
            catch (Exception)
            {
                try { File.Copy(DosyaYolu, DosyaYolu + ".bozuk", true); } catch (Exception) { }
                Veri = new UygulamaVerisi();
                Varsayilan.Ornekler(Veri);
            }

            if (Veri.StickerPaketleri.Count == 0)
            {
                Veri.StickerPaketleri.Add(new StickerPaketi { Ad = "Favorilerim" });
            }

            YetimGorselleriTemizle();
        }

        public static bool Kaydet()
        {
            try
            {
                Directory.CreateDirectory(Klasor);
                string gecici = DosyaYolu + ".tmp";
                File.WriteAllText(gecici, JsonSerializer.Serialize(Veri, Secenek));
                File.Move(gecici, DosyaYolu, true);
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Veriler kaydedilemedi:\n" + ex.Message, "CutePlanner");
                return false;
            }
        }

        public static T Klonla<T>(T nesne)
        {
            return JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(nesne, Secenek), Secenek)!;
        }

        public static string GorselYolu(string ad) => Path.Combine(GorselKlasoru, ad);

        /// <summary>Resmi uygulama klasörüne (en fazla 1600 px) kopyalar ve yeni dosya adını döndürür.</summary>
        public static string GorselKaydet(string kaynakDosya)
        {
            Directory.CreateDirectory(GorselKlasoru);
            using Image kaynak = Image.FromFile(kaynakDosya);
            double oran = Math.Min(1.0, 1600.0 / Math.Max(kaynak.Width, kaynak.Height));
            int g = Math.Max(1, (int)Math.Round(kaynak.Width * oran));
            int y = Math.Max(1, (int)Math.Round(kaynak.Height * oran));

            using Bitmap bmp = new Bitmap(g, y, PixelFormat.Format32bppArgb);
            using (Graphics gr = Graphics.FromImage(bmp))
            {
                gr.InterpolationMode = InterpolationMode.HighQualityBicubic;
                gr.PixelOffsetMode = PixelOffsetMode.HighQuality;
                gr.DrawImage(kaynak, 0, 0, g, y);
            }

            string ad = Guid.NewGuid().ToString("N") + ".png";
            bmp.Save(GorselYolu(ad), ImageFormat.Png);
            return ad;
        }

        /// <summary>Açılışta hiçbir yerde kullanılmayan görselleri siler.</summary>
        public static void YetimGorselleriTemizle()
        {
            try
            {
                HashSet<string> kullanilan = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (Ajanda a in Veri.Ajandalar)
                {
                    foreach (Sayfa s in a.Sayfalar)
                    {
                        foreach (Oge o in s.Ogeler)
                        {
                            if (o.Tur == "foto") kullanilan.Add(o.Kaynak);
                            else if (o.Kaynak.StartsWith("g:")) kullanilan.Add(o.Kaynak.Substring(2));
                        }
                    }
                }
                foreach (StickerPaketi p in Veri.StickerPaketleri)
                {
                    foreach (string k in p.Ogeler)
                    {
                        if (k.StartsWith("g:")) kullanilan.Add(k.Substring(2));
                    }
                }

                if (!Directory.Exists(GorselKlasoru)) return;
                foreach (string dosya in Directory.GetFiles(GorselKlasoru))
                {
                    if (!kullanilan.Contains(Path.GetFileName(dosya))) File.Delete(dosya);
                }
            }
            catch (Exception) { }
        }

        public static bool Yedekle(string zipYolu)
        {
            try
            {
                Kaydet();
                if (File.Exists(zipYolu)) File.Delete(zipYolu);
                ZipFile.CreateFromDirectory(Klasor, zipYolu, CompressionLevel.Optimal, false);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        public static bool GeriYukle(string zipYolu)
        {
            string gecici = Path.Combine(Path.GetTempPath(), "CutePlannerYedek_" + Guid.NewGuid().ToString("N"));
            try
            {
                ZipFile.ExtractToDirectory(zipYolu, gecici);
                string json = Path.Combine(gecici, "veri.json");
                if (!File.Exists(json)) return false;

                UygulamaVerisi? test = JsonSerializer.Deserialize<UygulamaVerisi>(File.ReadAllText(json), Secenek);
                if (test == null) return false;

                Directory.CreateDirectory(Klasor);
                Directory.CreateDirectory(GorselKlasoru);
                File.Copy(json, DosyaYolu, true);

                string kaynakGorseller = Path.Combine(gecici, "gorseller");
                if (Directory.Exists(kaynakGorseller))
                {
                    foreach (string dosya in Directory.GetFiles(kaynakGorseller))
                    {
                        File.Copy(dosya, GorselYolu(Path.GetFileName(dosya)), true);
                    }
                }

                Veri = test;
                if (Veri.StickerPaketleri.Count == 0) Veri.StickerPaketleri.Add(new StickerPaketi { Ad = "Favorilerim" });
                return true;
            }
            catch (Exception)
            {
                return false;
            }
            finally
            {
                try { Directory.Delete(gecici, true); } catch (Exception) { }
            }
        }

        public static void TumunuSil()
        {
            try
            {
                if (Directory.Exists(GorselKlasoru))
                {
                    foreach (string dosya in Directory.GetFiles(GorselKlasoru)) File.Delete(dosya);
                }
            }
            catch (Exception) { }

            Ayarlar eskiAyar = Veri.Ayarlar;
            Veri = new UygulamaVerisi { Ayarlar = eskiAyar };
            Veri.StickerPaketleri.Add(new StickerPaketi { Ad = "Favorilerim" });
            Kaydet();
        }
    }
}