<p align="center"><img src="src/logo.png" width="96" alt="Broken Hub"></p>

<h1 align="center">Broken Hub</h1>

<p align="center"><b>Bütün Broken araçları tek pencerede.</b><br>
Yalnızca Hub'ı kur: araçlar sol menüde durur, tıkladığın kurulu değilse Hub onu indirir, doğrular, kurar ve açar.</p>

<p align="center"><a href="#english">English</a> · <a href="https://github.com/HErkanuzun/BrokenHub/releases/latest">İndir / Download</a> · <a href="CHANGELOG.md">Sürüm geçmişi</a></p>

![Broken Hub](docs/images/screenshot-tr.png)
![Broken Opener, Broken Hub'ın içinde](docs/images/inside-tr.png)

## Tek pencere

| | |
|---|---|
| **Hub'ın içinde açılanlar** | Broken Space Finder, Broken Opener. Hub'ın bir sayfası gibi çalışırlar; aralarında geçerken işleri sürer. |
| **Kendi penceresinde açılanlar** (↗) | Broken Screen Resizer ve Broken Microphone (Hub kapansa da arka planda çalışmaları gerekir), Broken Disk Resizer (yönetici izni ister). Menüden tek tıkla açılır, zaten açıksa öne gelir. |
| **Tek başına kullanmak** | Her araç eskisi gibi Başlat menüsünden kendi penceresinde de açılır. Menüde sağ tıklayıp **Ayrı pencerede aç** da diyebilirsin. |
| **İşaretler** | Yeşil nokta: açık · turuncu nokta: yeni sürüm var · ↓: tıklayınca kurulur |
| **Dil** | Hub'ın dili içeride açılan araçlarda da geçerlidir. |

## Broken ailesi

Windows'ta bozuk ya da sorunlu bir şeyi bulup onunla yaşamanı sağlayan küçük araçlar. Hepsi aynı tasarım dilinde, ücretsiz ve açık kaynak.

| | |
|---|---|
| [Broken Screen Resizer](https://github.com/HErkanuzun/BrokenScreenResizer) | Monitörün bozuk kısmını Windows'un dışında bırakır. |
| [Broken Disk Resizer](https://github.com/HErkanuzun/BrokenDiskResizer) | Hard diskin bozuk sektörlerini bulur, sadece sağlam kısımları bölümler. |
| [Broken Space Finder](https://github.com/HErkanuzun/BrokenSpaceFinder) | Diski neyin doldurduğunu bulur ve güvenle temizler. |
| [Broken Microphone](https://github.com/HErkanuzun/BrokenMicrophone) | Telefonu ya da tableti bilgisayarın mikrofonu yapar. |
| [Broken Opener](https://github.com/HErkanuzun/BrokenOpener) | Açılmayan indirmeleri açar, içindeki kurulumu bulur. *(beta)* |
| **Broken Hub** | Hepsi tek pencerede: kurar, günceller, açar. |

## Kurulum

1. [Son sürümden](https://github.com/HErkanuzun/BrokenHub/releases/latest) `BrokenHub-1.4-Setup.exe`'yi indir ve çalıştır. Yönetici izni istemez.
2. Başlat menüsünden **Broken Hub**'ı aç.

Kurulum istemiyorsan `Portable.zip`'i aç, içindeki exe'yi çalıştır.

> Exe imzalı olmadığı için Windows SmartScreen ilk açılışta "Windows bilgisayarınızı korudu" diyebilir: **Ek bilgi → Yine de çalıştır**.

## Nasıl çalışır

| | |
|---|---|
| **Kurulu sürüm** | Her aracın Windows "Uygulamalar" kaydından okunur (kurulum paketinin sabit kimliğiyle). |
| **Son sürüm** | GitHub sürümlerinden okunur. **Önizleme sürümleri** açıksa önizlemeler de hesaba katılır. Yanıt yarım saat saklanır, **Yenile** hep yeniden sorar; GitHub'a ulaşılamazsa son bilinen sürümler gösterilir. |
| **Kur / Güncelle** | Kurulum paketi `%Temp%\BrokenHub`'a indirilir, SHA-256 özeti sürümle gelen `SHA256SUMS.txt` ile karşılaştırılır; uyuşmazsa dosya silinir ve hiçbir şey kurulmaz. Uyuşursa kurulum sessiz çalışır, bitince paket silinir. Araç açıksa kurulum onu düzgünce kapatır. |
| **Hepsini güncelle** | Birden fazla güncelleme varsa hepsini sırayla kurar. |
| **Hub'ın kendi sürümü** | Yeni sürümü çıkınca listenin başında görünür; tek tıkla aynı doğrulamayla güncellenir ve kendini yeniden açar. Aileye eklenen araçlar Hub'ın yeni sürümüyle listeye gelir. |
| **Kaldır** | Aracın kendi kaldırma aracını açar; verilerin silinip silinmeyeceğini o sorar. |
| **Yönetici izni** | Broken Hub istemez. Broken Disk Resizer, Broken Space Finder ve Broken Microphone'un kurulumu ister; Windows sorar. |

Ayarlar `%AppData%\BrokenHub` klasöründe tutulur. **F5** yeniler.

## Kaynaktan derleme

Ek bir araç gerekmez; Windows'un kendi .NET Framework 4 derleyicisi kullanılır.

| Dosya | Ne yapar |
|---|---|
| `build.bat` | Sadece programı derler → `bin\BrokenHub.exe` |
| `paketle.bat` | Programı derler, Inno Setup yoksa `winget` ile kurar, `dist\` klasörüne **Setup.exe**, **Portable.zip** ve **SHA256SUMS.txt** üretir |
| `scripts\make-icon.ps1` | Logoyu ve simgeyi yeniden çizer |

Yeni bir araç eklemek için `src\Catalog.cs`'teki listeye bir satır ve `src\tool-<ad>.png` logosu yeterli. Hub'ın içinde açılabilmesi için aracın projesinde `src\Plugin.cs` bulunur (Broken Opener'dakinin aynısı): Hub aracın exe'sini yükler ve ana penceresini `Plugin.Create` ile alır. `Plugin` sınıfı olmayan araç kendi penceresinde açılır.

---

## English

**Broken Hub** puts all the Broken tools in one window. Install only the Hub: the tools are in the side menu, and clicking one that isn't installed downloads, verifies, installs and opens it.

**One window:** Broken Space Finder and Broken Opener open inside the Hub like pages and keep working while you switch between them. Broken Screen Resizer and Broken Microphone (they must keep running when the Hub closes) and Broken Disk Resizer (needs administrator rights) open in their own windows with one click. Every tool still works on its own from the Start menu, or right-click it and choose *Open in its own window*.

**Install:** download `BrokenHub-1.4-Setup.exe` from the [latest release](https://github.com/HErkanuzun/BrokenHub/releases/latest) (or use the portable ZIP). It doesn't need administrator rights.

**How it works:** the installed version comes from each tool's Windows "Apps" entry; the latest version from its GitHub releases (turn on *Preview versions* to include previews; answers are kept for half an hour, *Refresh* always asks again, and the last known versions are shown when GitHub can't be reached). *Install/Update* downloads the setup to `%Temp%\BrokenHub`, checks its SHA-256 against the release's `SHA256SUMS.txt` (a mismatch deletes the file and installs nothing), runs it silently and deletes it afterwards. *Update all* installs every available update in turn. When Broken Hub itself has a new version it appears at the top of the list, updates the same way and reopens. *Uninstall* runs the tool's own uninstaller. Windows asks for administrator rights only for the tools whose setup needs them.

**The Broken family:** [Broken Screen Resizer](https://github.com/HErkanuzun/BrokenScreenResizer) · [Broken Disk Resizer](https://github.com/HErkanuzun/BrokenDiskResizer) · [Broken Space Finder](https://github.com/HErkanuzun/BrokenSpaceFinder) · [Broken Microphone](https://github.com/HErkanuzun/BrokenMicrophone) · [Broken Opener](https://github.com/HErkanuzun/BrokenOpener) · **Broken Hub**.

![Broken Hub](docs/images/screenshot-en.png)
![Broken Opener inside Broken Hub](docs/images/inside-en.png)

**[Code signing policy](SECURITY.md#code-signing-policy)** · Free code signing by SignPath Foundation · Kod imzalama politikası

MIT License.
