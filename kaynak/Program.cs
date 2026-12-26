using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

[assembly: AssemblyTitle("Graveyard Keeper Türkçe Yama")]
[assembly: AssemblyProduct("Graveyard Keeper Türkçe Yama")]
[assembly: AssemblyVersion("0.1.0.0")]

namespace GraveyardKeeperTurkce
{
    static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            // Komut satiri: --kur "klasor"  |  --geri-al "klasor"
            if (args.Length == 2 && (args[0] == "--kur" || args[0] == "--geri-al"))
            {
                try
                {
                    var c = Kurulum.CeviriyiYukle();
                    if (args[0] == "--kur")
                    {
                        Sonuc s = Kurulum.Kur(args[1], c);
                        Console.WriteLine("Kuruldu. Turkce: " + s.Cevrilen + ", Ingilizce kalan: " + s.IngilizceKalan);
                    }
                    else { Kurulum.GeriAl(args[1], c); Console.WriteLine("Geri alindi."); }
                    return 0;
                }
                catch (Exception h) { Console.Error.WriteLine("HATA: " + h.Message); return 1; }
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new AnaPencere());
            return 0;
        }
    }

    class AnaPencere : Form
    {
        readonly TextBox klasor = new TextBox();
        readonly Button gozat = new Button(), kur = new Button(), geriAl = new Button();
        readonly Label durum = new Label();
        readonly ProgressBar cubuk = new ProgressBar();
        Dictionary<string, string> ceviri;

        public AnaPencere()
        {
            Text = "Graveyard Keeper Türkçe Yama " + Assembly.GetExecutingAssembly().GetName().Version.ToString(3);
            Font = new Font("Segoe UI", 9.75f);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(560, 290);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;

            var baslik = new Label { Text = "Graveyard Keeper Türkçe Yama", Font = new Font("Segoe UI", 15f, FontStyle.Bold), Location = new Point(20, 16), AutoSize = true };
            var aciklama = new Label { Text = "Oyun klasörü:", Location = new Point(22, 62), AutoSize = true };
            klasor.SetBounds(24, 86, 406, 26);
            gozat.SetBounds(440, 84, 98, 30); gozat.Text = "Gözat...";
            durum.SetBounds(22, 126, 516, 66);
            cubuk.SetBounds(24, 198, 514, 8); cubuk.Style = ProgressBarStyle.Marquee; cubuk.Visible = false;
            kur.SetBounds(24, 218, 250, 48); kur.Text = "Türkçe yamayı kur"; kur.Font = new Font("Segoe UI", 11f, FontStyle.Bold);
            geriAl.SetBounds(288, 218, 250, 48); geriAl.Text = "Orijinale dön";
            Controls.AddRange(new Control[] { baslik, aciklama, klasor, gozat, durum, cubuk, kur, geriAl });

            gozat.Click += delegate
            {
                using (var d = new FolderBrowserDialog { Description = "Graveyard Keeper'ın kurulu olduğu klasörü seç" })
                {
                    if (Kurulum.OyunKlasoruMu(klasor.Text)) d.SelectedPath = klasor.Text;
                    if (d.ShowDialog(this) == DialogResult.OK) klasor.Text = d.SelectedPath;
                }
            };
            klasor.TextChanged += delegate { DurumuYenile(); };
            kur.Click += delegate { KurTikla(); };
            geriAl.Click += delegate { GeriAlTikla(); };
            Shown += delegate
            {
                try { ceviri = Kurulum.CeviriyiYukle(); }
                catch (Exception h) { HataGoster(h); Close(); return; }
                klasor.Text = Kurulum.OyunuBul();
                DurumuYenile();
            };
        }

        void DurumuYenile()
        {
            if (ceviri == null) return;
            string yol = klasor.Text.Trim();
            if (!Kurulum.OyunKlasoruMu(yol))
            {
                durum.ForeColor = Color.Firebrick;
                durum.Text = yol == "" ? "Oyun otomatik bulunamadı. \"Gözat\" ile oyunun klasörünü seç.\nSteam'de: oyuna sağ tıkla → Yönet → Yerel dosyalara göz at."
                                       : "Bu klasörde Graveyard Keeper bulunamadı.";
                kur.Enabled = geriAl.Enabled = false;
                return;
            }
            try { DurumYaz(Kurulum.DurumOku(yol, ceviri)); }
            catch (Exception h)
            {
                durum.ForeColor = Color.Firebrick; durum.Text = h.Message;
                kur.Enabled = geriAl.Enabled = false;
            }
        }

        void DurumYaz(Durum d)
        {
            bool yamali = d == Durum.Yamali;
            durum.ForeColor = yamali ? Color.DarkGreen : SystemColors.ControlText;
            durum.Text = yamali ? "Türkçe yama kurulu. ✔\nOyunda Options → Language bölümünden \"Italiano\" seç; Türkçe onun yerinde."
                                : "Oyun bulundu, Türkçe yama kurulu değil.\nOrijinal dosyanın yedeği otomatik alınır.";
            kur.Text = yamali ? "Yeniden kur / güncelle" : "Türkçe yamayı kur";
            kur.Enabled = true; geriAl.Enabled = yamali;
        }

        void KurTikla()
        {
            string yol = klasor.Text.Trim(); Sonuc s = null;
            Calistir(delegate { s = Kurulum.Kur(yol, ceviri); }, "Kuruluyor...", "--kur", delegate
            {
                string ek = s.IngilizceKalan > 0 ? "\n\nNot: Oyun yamadan yeni olabilir, " + s.IngilizceKalan + " satır İngilizce kaldı." : "";
                MessageBox.Show(this, "Kuruldu!\n\nOyunu aç ve Options → Language bölümünden \"Italiano\" seç." + ek + "\n\nİyi oyunlar!", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            });
        }

        void GeriAlTikla()
        {
            string yol = klasor.Text.Trim();
            Calistir(delegate { Kurulum.GeriAl(yol, ceviri); }, "Orijinal dosya geri yükleniyor...", "--geri-al", delegate
            {
                MessageBox.Show(this, "Oyun orijinal hâline döndü.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            });
        }

        void Calistir(MethodInvoker is_, string mesaj, string komut, MethodInvoker bitince)
        {
            Kilitle(true); durum.ForeColor = SystemColors.ControlText; durum.Text = mesaj;
            var isci = new BackgroundWorker();
            isci.DoWork += delegate { is_(); };
            isci.RunWorkerCompleted += delegate(object o, RunWorkerCompletedEventArgs e)
            {
                Kilitle(false);
                DurumuYenile();
                if (e.Error == null) bitince();
                else if (e.Error is UnauthorizedAccessException) YoneticiOner(komut);
                else HataGoster(e.Error);
            };
            isci.RunWorkerAsync();
        }

        void YoneticiOner(string komut)
        {
            if (MessageBox.Show(this, "Oyun klasörüne yazma izni yok. Yönetici olarak denensin mi?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try
            {
                var p = Process.Start(new ProcessStartInfo(Application.ExecutablePath, komut + " \"" + klasor.Text.Trim().TrimEnd(new[] { '\\' }) + "\"") { Verb = "runas", UseShellExecute = true });
                p.WaitForExit();
                DurumuYenile();
                if (p.ExitCode != 0) MessageBox.Show(this, "İşlem tamamlanamadı.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Win32Exception) { /* kullanici UAC penceresinde vazgecti */ }
        }

        void Kilitle(bool k)
        {
            klasor.Enabled = gozat.Enabled = kur.Enabled = geriAl.Enabled = !k;
            cubuk.Visible = k; UseWaitCursor = k;
        }

        void HataGoster(Exception h)
        {
            string m = h is YamaHatasi ? h.Message : h is IOException ? "Dosyaya erişilemedi. Oyun kapalı mı, diskte yer var mı?\n\n" + h.Message : h.ToString();
            MessageBox.Show(this, m, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
