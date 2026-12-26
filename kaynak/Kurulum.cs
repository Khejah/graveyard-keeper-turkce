using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace GraveyardKeeperTurkce
{
    public enum Durum { OyunYok, Orijinal, Yamali }

    /// <summary>Oyunu bulma, yedekleme, kurma ve geri alma.</summary>
    public static class Kurulum
    {
        const string OyunAdi = "Graveyard Keeper";
        const string YedekUzantisi = ".orijinal";

        public static string DosyaYolu(string oyunKlasoru)
        {
            return Path.Combine(Path.Combine(oyunKlasoru, OyunAdi + "_Data"), "resources.assets");
        }

        public static bool OyunKlasoruMu(string klasor)
        {
            try { return !string.IsNullOrEmpty(klasor) && File.Exists(DosyaYolu(klasor)); }
            catch (ArgumentException) { return false; }
        }

        /// <summary>exe'nin yaninda ceviri.txt varsa onu, yoksa icine gomulu olani kullanir.</summary>
        public static Dictionary<string, string> CeviriyiYukle()
        {
            string disarida = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ceviri.txt");
            if (File.Exists(disarida))
                using (var r = new StreamReader(disarida, Encoding.UTF8)) return Yama.CeviriOku(r);
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("ceviri.txt"))
            using (var r = new StreamReader(s, Encoding.UTF8)) return Yama.CeviriOku(r);
        }

        public static string OyunuBul()
        {
            foreach (string kutuphane in SteamKutuphaneleri())
            {
                string aday = Path.Combine(kutuphane, Path.Combine("steamapps", Path.Combine("common", OyunAdi)));
                if (OyunKlasoruMu(aday)) return aday;
            }
            string yanimda = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\', '/');
            return OyunKlasoruMu(yanimda) ? yanimda : "";
        }

        static IEnumerable<string> SteamKutuphaneleri()
        {
            var liste = new List<string>();
            foreach (string anahtar in new[] {
                @"HKEY_CURRENT_USER\Software\Valve\Steam|SteamPath",
                @"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam|InstallPath",
                @"HKEY_LOCAL_MACHINE\SOFTWARE\Valve\Steam|InstallPath" })
            {
                try
                {
                    string[] a = anahtar.Split(new[] { '|' });
                    string steam = Registry.GetValue(a[0], a[1], null) as string;
                    if (string.IsNullOrEmpty(steam)) continue;
                    steam = steam.Replace('/', Path.DirectorySeparatorChar);
                    liste.Add(steam);
                    string vdf = Path.Combine(Path.Combine(steam, "steamapps"), "libraryfolders.vdf");
                    if (!File.Exists(vdf)) continue;
                    foreach (Match m in Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s+\"([^\"]+)\""))
                        liste.Add(m.Groups[1].Value.Replace(@"\\", @"\"));
                }
                catch (Exception) { /* bu kayit okunamadi, digerine gec */ }
            }
            return liste;
        }

        public static Durum DurumOku(string klasor, Dictionary<string, string> ceviri)
        {
            if (!OyunKlasoruMu(klasor)) return Durum.OyunYok;
            return Yama.YamaliMi(File.ReadAllBytes(DosyaYolu(klasor)), ceviri) ? Durum.Yamali : Durum.Orijinal;
        }

        public static Sonuc Kur(string klasor, Dictionary<string, string> ceviri)
        {
            Kontrol(klasor);
            string dosya = DosyaYolu(klasor), yedek = dosya + YedekUzantisi;
            byte[] veri = File.ReadAllBytes(dosya);
            bool yamali = Yama.YamaliMi(veri, ceviri);
            var sonuc = new Sonuc();

            if (yamali && File.Exists(yedek))
            {
                // Eski ceviriyi yenile: her zaman temiz yedekten basla ki dosya her kurulumda buyumesin.
                byte[] temiz = File.ReadAllBytes(yedek);
                if (!Yama.YamaliMi(temiz, ceviri)) veri = temiz;
            }
            byte[] yeni = Yama.Uygula(veri, ceviri, sonuc);
            if (!yamali) GuvenliYaz(yedek, veri); // oyun guncellendiyse eski yedek de yenilenir
            GuvenliYaz(dosya, yeni);
            return sonuc;
        }

        public static void GeriAl(string klasor, Dictionary<string, string> ceviri)
        {
            Kontrol(klasor);
            string dosya = DosyaYolu(klasor), yedek = dosya + YedekUzantisi;
            if (!Yama.YamaliMi(File.ReadAllBytes(dosya), ceviri))
                throw new YamaHatasi("Türkçe yama zaten kurulu değil.");
            byte[] temiz = File.Exists(yedek) ? File.ReadAllBytes(yedek) : null;
            if (temiz == null || Yama.YamaliMi(temiz, ceviri))
                throw new YamaHatasi("Yedek dosya bulunamadı. Steam'de oyuna sağ tıkla → Özellikler → Yüklü Dosyalar → \"Dosya bütünlüğünü doğrula\" ile orijinaline dönebilirsin.");
            GuvenliYaz(dosya, temiz);
            File.Delete(yedek);
        }

        static void Kontrol(string klasor)
        {
            if (!OyunKlasoruMu(klasor)) throw new YamaHatasi("Bu klasörde Graveyard Keeper bulunamadı.");
            if (Process.GetProcessesByName(OyunAdi).Length > 0) throw new YamaHatasi("Oyun şu an açık. Önce oyunu kapat, sonra tekrar dene.");
        }

        /// <summary>Once gecici dosyaya yazar; yarida kesilirse asil dosya bozulmaz.</summary>
        static void GuvenliYaz(string hedef, byte[] veri)
        {
            string gecici = hedef + ".gecici";
            try
            {
                File.WriteAllBytes(gecici, veri);
                if (File.Exists(hedef)) File.Replace(gecici, hedef, null);
                else File.Move(gecici, hedef);
            }
            finally { if (File.Exists(gecici)) File.Delete(gecici); }
        }
    }
}
