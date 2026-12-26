# Graveyard Keeper Türkçe Yama

Graveyard Keeper'ın ve dört ek paketinin (Breaking Dead, Stranger Sins, Game of Crone, Better Save Soul) gayriresmî Türkçe çevirisi. Hobi olarak yapıldı, ücretsiz.

**[⬇ Graveyard Keeper Türkçe yamayı indir](https://github.com/Khejah/graveyard-keeper-turkce/releases/latest)** (Windows, Steam sürümü 1.407)

**Durum: beta (0.1).** Metinlerin tamamı çevrildi ama oyunun her yerinde tek tek denenmedi. Tuhaf duran bir cümle görürsen [bildir](../../issues).

## Kurulum

1. Oyunu kapat.
2. [Releases](../../releases) sayfasından `GraveyardKeeperTurkce.exe` dosyasını indir ve çalıştır.
3. **Türkçe yamayı kur** düğmesine bas. Program oyunu bulamazsa "Gözat" ile klasörünü göster.
4. Oyunda **Options → Language** bölümünden **Italiano** seç. Türkçe, İtalyancanın yerine geçer.

Windows 10 ve 11'de ek bir şey kurman gerekmez. Program imzalı olmadığı için Windows "bilinmeyen yayıncı" uyarısı gösterebilir. İstersen kaynak kodu inceleyip programı kendin derleyebilirsin.

## Kaldırma

Programı aç ve **Orijinale dön** düğmesine bas. Alternatif: Steam'de oyuna sağ tıkla → Özellikler → Yüklü Dosyalar → Dosya bütünlüğünü doğrula.

## Bilmen gerekenler

- Steam sürümü **1.407** ile hazırlandı. Başka sürümler ve mağazalar denenmedi.
- Oyun güncellenirse yama silinebilir. Programı yeniden çalıştırman yeterli. Yeni eklenen metinler İngilizce görünür.
- Menüde dil adı "Italiano" olarak kalır.
- Çeviri yapay zekâ (Claude) yardımıyla yapıldı.

## Çeviriye katkı

Metinler `ceviri.txt` dosyasında; her satır `anahtar<SEKME>Türkçe metin` biçiminde. Dikkat edilecekler:

- Anahtarı değiştirme.
- `%1`, `%2`, `(skull)`, `(gld)`, `<...>` gibi işaretleri koru.
- Satır sonu için `\n` yaz.
- "%10" yerine "yüzde 10" yaz; oyun `%1`'i değişken sanıyor.

Değişikliğini denemek için `ceviri.txt` dosyasını exe'nin yanına koyup yeniden kur; program önce yanındaki dosyayı kullanır.

## Derleme

`kaynak\derle.bat` dosyasını çalıştır. Windows'la gelen .NET Framework derleyicisini kullanır.

## Nasıl çalışıyor?

Program, senin bilgisayarındaki `resources.assets` dosyasının yedeğini alır ve içindeki İtalyanca dil tablosunun yerine Türkçesini yazar. Başka hiçbir nesneye dokunmaz. Bu depoda oyunun kendi dosyaları yoktur; oyuna sahip olman gerekir.

## Yasal

Resmî değildir. Lazy Bear Games ve tinyBuild ile bir bağlantısı yoktur. Graveyard Keeper ve ilgili tüm haklar sahiplerine aittir. Hak sahipleri isterse bu çalışma kaldırılır.
