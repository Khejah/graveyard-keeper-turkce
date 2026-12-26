using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace GraveyardKeeperTurkce
{
    /// <summary>Kullaniciya oldugu gibi gosterilebilecek hata.</summary>
    public class YamaHatasi : Exception
    {
        public YamaHatasi(string mesaj) : base(mesaj) { }
    }

    public class Sonuc
    {
        public int Cevrilen;      // Turkce yazilan satir
        public int IngilizceKalan; // cevirisi bulunmayan, Ingilizce birakilan satir
    }

    /// <summary>
    /// Unity'nin "resources.assets" dosyasindaki Italyanca dil tablosunu Turkcesiyle degistirir.
    /// Yeni tablo dosyanin sonuna eklenir, yalnizca nesne kaydindaki adres ve boyut guncellenir;
    /// diger hicbir nesneye dokunulmaz.
    /// </summary>
    public static class Yama
    {
        const string HedefTablo = "lng_it";
        const string KaynakTablo = "lng_en";
        const string IsaretAnahtari = "Loading prompt";
        const int NesneBasligi = 28; // MonoBehaviour: GameObject(12) + enabled(4) + script(12)

        class Nesne { public int KayitKonumu; public long Baslangic; public int Boyut; }

        class Dosya
        {
            public byte[] Veri;
            public long VeriBaslangici;
            public List<Nesne> Nesneler = new List<Nesne>();
        }

        class Tablo { public string Ad, Dil; public List<string[]> Diziler = new List<string[]>(); }

        // ---------------------------------------------------------------- disariya acik islemler

        public static Dictionary<string, string> CeviriOku(TextReader okuyucu)
        {
            var sozluk = new Dictionary<string, string>(StringComparer.Ordinal);
            string satir;
            while ((satir = okuyucu.ReadLine()) != null)
            {
                int sekme = satir.IndexOf('\t');
                if (sekme <= 0) continue;
                sozluk[satir.Substring(0, sekme)] = satir.Substring(sekme + 1).Replace("\\n", "\n");
            }
            if (sozluk.Count == 0) throw new YamaHatasi("Çeviri dosyası boş ya da bozuk.");
            return sozluk;
        }

        public static bool YamaliMi(byte[] veri, Dictionary<string, string> ceviri)
        {
            Dosya d = Coz(veri);
            Tablo t = TabloOku(d, TabloBul(d, HedefTablo));
            int i = Array.IndexOf(t.Diziler[0], IsaretAnahtari);
            // "Yükleniyor" Italyanca olamaz; eski surum yamalari da boyle taninir.
            return i >= 0 && t.Diziler[1][i].StartsWith("Yükleniyor", StringComparison.Ordinal);
        }

        public static byte[] Uygula(byte[] veri, Dictionary<string, string> ceviri, Sonuc sonuc)
        {
            Dosya d = Coz(veri);
            Nesne hedef = TabloBul(d, HedefTablo);
            Tablo it = TabloOku(d, hedef);
            Tablo en = TabloOku(d, TabloBul(d, KaynakTablo));

            string[] anahtarlar = it.Diziler[0];
            string[] metinler = it.Diziler[1];
            var ingilizce = new Dictionary<string, string>(StringComparer.Ordinal);
            for (int i = 0; i < en.Diziler[0].Length; i++) ingilizce[en.Diziler[0][i]] = en.Diziler[1][i];

            for (int i = 0; i < anahtarlar.Length; i++)
            {
                string tr, ing;
                ingilizce.TryGetValue(anahtarlar[i], out ing);
                if (ceviri.TryGetValue(anahtarlar[i], out tr)) { metinler[i] = tr; sonuc.Cevrilen++; }
                else if (ing != null)
                {
                    metinler[i] = ing;
                    if (ing.Trim().Length > 1) sonuc.IngilizceKalan++;
                }
            }
            if (sonuc.Cevrilen < anahtarlar.Length / 2)
                throw new YamaHatasi("Bu oyun sürümü yamayla uyumlu görünmüyor (metinlerin çoğu eşleşmedi). Hiçbir şey değiştirilmedi.");

            byte[] yeniNesne = TabloYaz(veri, hedef, it);
            long yeniKonum = Hizala(veri.LongLength, 16);
            byte[] cikti = new byte[yeniKonum + yeniNesne.Length];
            Buffer.BlockCopy(veri, 0, cikti, 0, veri.Length);
            Buffer.BlockCopy(yeniNesne, 0, cikti, (int)yeniKonum, yeniNesne.Length);

            Kopyala(BitConverter.GetBytes(yeniKonum - d.VeriBaslangici), cikti, hedef.KayitKonumu + 8);
            Kopyala(BitConverter.GetBytes((uint)yeniNesne.Length), cikti, hedef.KayitKonumu + 16);
            byte[] boyut = BitConverter.GetBytes(cikti.LongLength);
            Array.Reverse(boyut); // baslik buyuk uclu (big-endian)
            Kopyala(boyut, cikti, 24);

            if (!YamaliMi(cikti, ceviri)) throw new YamaHatasi("Oluşturulan dosya doğrulanamadı. Hiçbir şey değiştirilmedi.");
            return cikti;
        }

        // ---------------------------------------------------------------- Unity dosya bicimi (surum 22)

        static Dosya Coz(byte[] b)
        {
            const string tanimadim = "resources.assets tanınmadı. Oyunun bu sürümü desteklenmiyor olabilir.";
            try
            {
                if (b.Length < 64 || BuyukUclu32(b, 8) != 22 || b[16] != 0) throw new YamaHatasi(tanimadim);
                var d = new Dosya { Veri = b, VeriBaslangici = BuyukUclu64(b, 32) };
                if (BuyukUclu64(b, 24) != b.LongLength) throw new YamaHatasi("resources.assets eksik ya da bozuk. Steam'den dosya bütünlüğünü doğrula.");

                int p = 48;
                while (b[p] != 0) p++; // Unity surumu
                p += 1 + 4;            // sonlandirici + platform
                if (b[p++] != 0) throw new YamaHatasi(tanimadim); // tip agaci bekleniyor degil
                int tipSayisi = BitConverter.ToInt32(b, p); p += 4;
                for (int i = 0; i < tipSayisi; i++)
                {
                    int sinif = BitConverter.ToInt32(b, p);
                    p += 4 + 1 + 2;
                    if (sinif == 114) p += 16; // betik kimligi
                    p += 16;                   // tip ozeti
                }
                int nesneSayisi = BitConverter.ToInt32(b, p); p += 4;
                for (int i = 0; i < nesneSayisi; i++)
                {
                    p = (int)Hizala(p, 4);
                    var n = new Nesne
                    {
                        KayitKonumu = p,
                        Baslangic = BitConverter.ToInt64(b, p + 8) + d.VeriBaslangici,
                        Boyut = (int)BitConverter.ToUInt32(b, p + 16)
                    };
                    if (n.Baslangic < 0 || n.Baslangic + n.Boyut > b.LongLength) throw new YamaHatasi(tanimadim);
                    d.Nesneler.Add(n);
                    p += 24;
                }
                return d;
            }
            catch (IndexOutOfRangeException) { throw new YamaHatasi(tanimadim); }
            catch (ArgumentException) { throw new YamaHatasi(tanimadim); }
        }

        static Nesne TabloBul(Dosya d, string ad)
        {
            byte[] aranan = Encoding.ASCII.GetBytes(ad);
            foreach (Nesne n in d.Nesneler)
            {
                if (n.Boyut < 100000) continue;
                int p = (int)n.Baslangic + NesneBasligi;
                if (BitConverter.ToInt32(d.Veri, p) != aranan.Length) continue;
                bool ayni = true;
                for (int i = 0; i < aranan.Length && ayni; i++) ayni = d.Veri[p + 4 + i] == aranan[i];
                if (ayni) return n;
            }
            throw new YamaHatasi("Oyunun dil tablosu (" + ad + ") bulunamadı. Bu sürüm desteklenmiyor olabilir.");
        }

        static Tablo TabloOku(Dosya d, Nesne n)
        {
            int p = (int)n.Baslangic + NesneBasligi, son = (int)n.Baslangic + n.Boyut;
            var t = new Tablo();
            try
            {
                t.Ad = MetinOku(d.Veri, ref p);
                t.Dil = MetinOku(d.Veri, ref p);
                while (p < son)
                {
                    int adet = BitConverter.ToInt32(d.Veri, p); p += 4;
                    if (adet < 0 || adet > n.Boyut) throw new YamaHatasi("Dil tablosu okunamadı.");
                    var dizi = new string[adet];
                    for (int i = 0; i < adet; i++) dizi[i] = MetinOku(d.Veri, ref p);
                    t.Diziler.Add(dizi);
                }
            }
            catch (ArgumentException) { throw new YamaHatasi("Dil tablosu okunamadı."); }
            if (p != son || t.Diziler.Count < 2 || t.Diziler[0].Length != t.Diziler[1].Length)
                throw new YamaHatasi("Dil tablosu beklenen biçimde değil. Bu sürüm desteklenmiyor olabilir.");
            return t;
        }

        static byte[] TabloYaz(byte[] veri, Nesne n, Tablo t)
        {
            using (var ms = new MemoryStream())
            {
                ms.Write(veri, (int)n.Baslangic, NesneBasligi);
                MetinYaz(ms, t.Ad);
                MetinYaz(ms, t.Dil);
                foreach (string[] dizi in t.Diziler)
                {
                    ms.Write(BitConverter.GetBytes(dizi.Length), 0, 4);
                    foreach (string s in dizi) MetinYaz(ms, s);
                }
                return ms.ToArray();
            }
        }

        static string MetinOku(byte[] b, ref int p)
        {
            int n = BitConverter.ToInt32(b, p); p += 4;
            string s = Encoding.UTF8.GetString(b, p, n);
            p = (int)Hizala(p + n, 4); // tablolar 4'e hizali basladigi icin mutlak konum yeterli
            return s;
        }

        static void MetinYaz(MemoryStream ms, string s)
        {
            byte[] b = Encoding.UTF8.GetBytes(s);
            ms.Write(BitConverter.GetBytes(b.Length), 0, 4);
            ms.Write(b, 0, b.Length);
            while (ms.Length % 4 != 0) ms.WriteByte(0);
        }

        static long Hizala(long x, int k) { return (x + k - 1) / k * k; }
        static void Kopyala(byte[] kaynak, byte[] hedef, int konum) { Buffer.BlockCopy(kaynak, 0, hedef, konum, kaynak.Length); }
        static uint BuyukUclu32(byte[] b, int p) { return (uint)(b[p] << 24 | b[p + 1] << 16 | b[p + 2] << 8 | b[p + 3]); }
        static long BuyukUclu64(byte[] b, int p) { return (long)BuyukUclu32(b, p) << 32 | BuyukUclu32(b, p + 4); }
    }
}
