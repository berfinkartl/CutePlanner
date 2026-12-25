using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace CutePlanner
{
    public enum GunTuru { Resmi, Dini, Ozel }

    public sealed class OzelGun
    {
        public DateTime Tarih { get; set; }
        public string Ad { get; set; } = "";
        public GunTuru Tur { get; set; }
        public bool Tatil { get; set; }
        public bool YarimGun { get; set; }
        public bool Tahmini { get; set; }
    }

    /// <summary>
    /// Türkiye'nin resmî tatilleri, dini günleri ve bilinen özel günler.
    /// 2026 ve 2027 dini günleri Diyanet takviminden alınmıştır. Diğer yıllar için hicri takvimden
    /// hesaplanan (±1 gün sapabilen) tahmini tarihler kullanılır ve "tahmini" olarak işaretlenir.
    /// </summary>
    public static class ResmiGunler
    {
        private static readonly Dictionary<int, Dictionary<DateTime, List<OzelGun>>> onbellek =
            new Dictionary<int, Dictionary<DateTime, List<OzelGun>>>();

        private static readonly IReadOnlyList<OzelGun> Bos = new List<OzelGun>();

        public static IReadOnlyList<OzelGun> Gunler(DateTime gun)
        {
            if (!Depo.Veri.Ayarlar.OzelGunleriGoster) return Bos;
            Dictionary<DateTime, List<OzelGun>> yil = YilAl(gun.Year);
            if (yil.TryGetValue(gun.Date, out List<OzelGun>? liste)) return liste;
            return Bos;
        }

        /// <summary>Tam gün resmî ya da dini tatil mi?</summary>
        public static bool TatilMi(DateTime gun)
        {
            foreach (OzelGun g in Gunler(gun))
            {
                if (g.Tatil) return true;
            }
            return false;
        }

        public static string Ozet(DateTime gun)
        {
            return string.Join(", ", Gunler(gun).Select(x => x.Ad));
        }

        private static Dictionary<DateTime, List<OzelGun>> YilAl(int yil)
        {
            if (onbellek.TryGetValue(yil, out Dictionary<DateTime, List<OzelGun>>? mevcut)) return mevcut;

            List<OzelGun> liste = new List<OzelGun>();

            void E(DateTime t, string ad, GunTuru tur, bool tatil = false, bool yarim = false, bool tahmini = false)
            {
                liste.Add(new OzelGun { Tarih = t.Date, Ad = ad, Tur = tur, Tatil = tatil, YarimGun = yarim, Tahmini = tahmini });
            }

            DateTime D(int ay, int gun) => new DateTime(yil, ay, gun);

            // ---- Resmî tatiller
            E(D(1, 1), "Yılbaşı", GunTuru.Resmi, true);
            E(D(4, 23), "Ulusal Egemenlik ve Çocuk Bayramı", GunTuru.Resmi, true);
            E(D(5, 1), "Emek ve Dayanışma Günü", GunTuru.Resmi, true);
            E(D(5, 19), "Atatürk'ü Anma, Gençlik ve Spor Bayramı", GunTuru.Resmi, true);
            E(D(7, 15), "Demokrasi ve Millî Birlik Günü", GunTuru.Resmi, true);
            E(D(8, 30), "Zafer Bayramı", GunTuru.Resmi, true);
            E(D(10, 28), "Cumhuriyet Bayramı Arifesi", GunTuru.Resmi, false, true);
            E(D(10, 29), "Cumhuriyet Bayramı", GunTuru.Resmi, true);

            // ---- Özel günler
            E(D(2, 14), "Sevgililer Günü", GunTuru.Ozel);
            E(D(3, 8), "Dünya Kadınlar Günü", GunTuru.Ozel);
            E(D(3, 12), "İstiklal Marşı'nın Kabulü", GunTuru.Ozel);
            E(D(3, 14), "Tıp Bayramı", GunTuru.Ozel);
            E(D(3, 18), "Çanakkale Zaferi ve Şehitleri Anma Günü", GunTuru.Ozel);
            E(D(3, 21), "Nevruz", GunTuru.Ozel);
            E(D(5, 6), "Hıdırellez", GunTuru.Ozel);
            E(NinciHaftaGunu(yil, 5, DayOfWeek.Sunday, 2), "Anneler Günü", GunTuru.Ozel);
            E(D(5, 29), "İstanbul'un Fethi", GunTuru.Ozel);
            E(D(6, 5), "Dünya Çevre Günü", GunTuru.Ozel);
            E(NinciHaftaGunu(yil, 6, DayOfWeek.Sunday, 3), "Babalar Günü", GunTuru.Ozel);
            E(D(11, 10), "Atatürk'ü Anma Günü", GunTuru.Ozel);
            E(D(11, 24), "Öğretmenler Günü", GunTuru.Ozel);
            E(D(12, 31), "Yılbaşı Gecesi", GunTuru.Ozel);

            // ---- Dini günler
            List<OzelGun>? diyanet = DiyanetListesi(yil);
            liste.AddRange(diyanet ?? Hesapla(yil));

            Dictionary<DateTime, List<OzelGun>> sonuc = liste
                .GroupBy(x => x.Tarih.Date)
                .ToDictionary(
                    g => g.Key,
                    g => g.OrderBy(x => x.Tatil ? 0 : (x.YarimGun ? 1 : 2)).ThenBy(x => (int)x.Tur).ToList());

            onbellek[yil] = sonuc;
            return sonuc;
        }

        private static DateTime NinciHaftaGunu(int yil, int ay, DayOfWeek gun, int n)
        {
            DateTime ilk = new DateTime(yil, ay, 1);
            int fark = ((int)gun - (int)ilk.DayOfWeek + 7) % 7;
            return ilk.AddDays(fark + 7 * (n - 1));
        }

        // =====================================================================
        //  DİYANET TAKVİMİ (doğrulanmış yıllar)
        // =====================================================================
        private static List<OzelGun>? DiyanetListesi(int yil)
        {
            List<OzelGun> l = new List<OzelGun>();

            void E(int ay, int gun, string ad, bool tatil = false, bool yarim = false)
            {
                l.Add(new OzelGun { Tarih = new DateTime(yil, ay, gun), Ad = ad, Tur = GunTuru.Dini, Tatil = tatil, YarimGun = yarim });
            }

            switch (yil)
            {
                case 2026:
                    E(1, 15, "Miraç Kandili");
                    E(2, 2, "Berat Kandili");
                    E(2, 19, "Ramazan Başlangıcı");
                    E(3, 16, "Kadir Gecesi");
                    E(3, 19, "Ramazan Bayramı Arifesi", false, true);
                    E(3, 20, "Ramazan Bayramı (1. gün)", true);
                    E(3, 21, "Ramazan Bayramı (2. gün)", true);
                    E(3, 22, "Ramazan Bayramı (3. gün)", true);
                    E(5, 26, "Kurban Bayramı Arifesi", false, true);
                    E(5, 27, "Kurban Bayramı (1. gün)", true);
                    E(5, 28, "Kurban Bayramı (2. gün)", true);
                    E(5, 29, "Kurban Bayramı (3. gün)", true);
                    E(5, 30, "Kurban Bayramı (4. gün)", true);
                    E(6, 16, "Hicri Yılbaşı");
                    E(6, 25, "Aşure Günü");
                    E(8, 24, "Mevlid Kandili");
                    E(12, 10, "Üç Aylar Başlangıcı");
                    E(12, 10, "Regaib Kandili");
                    return l;

                case 2027:
                    E(1, 4, "Miraç Kandili");
                    E(1, 22, "Berat Kandili");
                    E(2, 8, "Ramazan Başlangıcı");
                    E(3, 5, "Kadir Gecesi");
                    E(3, 8, "Ramazan Bayramı Arifesi", false, true);
                    E(3, 9, "Ramazan Bayramı (1. gün)", true);
                    E(3, 10, "Ramazan Bayramı (2. gün)", true);
                    E(3, 11, "Ramazan Bayramı (3. gün)", true);
                    E(5, 15, "Kurban Bayramı Arifesi", false, true);
                    E(5, 16, "Kurban Bayramı (1. gün)", true);
                    E(5, 17, "Kurban Bayramı (2. gün)", true);
                    E(5, 18, "Kurban Bayramı (3. gün)", true);
                    E(5, 19, "Kurban Bayramı (4. gün)", true);
                    E(6, 6, "Hicri Yılbaşı");
                    E(6, 15, "Aşure Günü");
                    E(8, 13, "Mevlid Kandili");
                    E(11, 29, "Üç Aylar Başlangıcı");
                    E(12, 2, "Regaib Kandili");
                    E(12, 24, "Miraç Kandili");
                    return l;
            }
            return null;
        }

        // =====================================================================
        //  HİCRİ TAKVİMDEN TAHMİN (Diyanet takvimi yayımlanmamış yıllar için)
        // =====================================================================
        private static List<OzelGun> Hesapla(int yil)
        {
            List<OzelGun> r = new List<OzelGun>();
            UmAlQuraCalendar cal = new UmAlQuraCalendar();
            DateTime ilk = new DateTime(yil, 1, 1);
            int gunSayisi = DateTime.IsLeapYear(yil) ? 366 : 365;

            if (ilk < cal.MinSupportedDateTime || ilk.AddDays(gunSayisi) > cal.MaxSupportedDateTime) return r;

            void E(DateTime t, string ad, bool tatil = false, bool yarim = false)
            {
                r.Add(new OzelGun { Tarih = t.Date, Ad = ad, Tur = GunTuru.Dini, Tatil = tatil, YarimGun = yarim, Tahmini = true });
            }

            for (int i = 0; i < gunSayisi; i++)
            {
                DateTime d = ilk.AddDays(i);
                int ay = cal.GetMonth(d);
                int gun = cal.GetDayOfMonth(d);

                if (ay == 1 && gun == 1) E(d, "Hicri Yılbaşı");
                else if (ay == 1 && gun == 10) E(d, "Aşure Günü");
                else if (ay == 3 && gun == 11) E(d, "Mevlid Kandili");
                else if (ay == 7 && gun == 1) E(d, "Üç Aylar Başlangıcı");
                else if (ay == 7 && gun <= 7 && d.DayOfWeek == DayOfWeek.Thursday) E(d, "Regaib Kandili");
                else if (ay == 7 && gun == 26) E(d, "Miraç Kandili");
                else if (ay == 8 && gun == 14) E(d, "Berat Kandili");
                else if (ay == 9 && gun == 1) E(d, "Ramazan Başlangıcı");
                else if (ay == 9 && gun == 26) E(d, "Kadir Gecesi");
                else if (ay == 10 && gun >= 1 && gun <= 3)
                {
                    if (gun == 1) E(d.AddDays(-1), "Ramazan Bayramı Arifesi", false, true);
                    E(d, "Ramazan Bayramı (" + gun + ". gün)", true);
                }
                else if (ay == 12 && gun >= 10 && gun <= 13)
                {
                    if (gun == 10) E(d.AddDays(-1), "Kurban Bayramı Arifesi", false, true);
                    E(d, "Kurban Bayramı (" + (gun - 9) + ". gün)", true);
                }
            }
            return r;
        }
    }
}
