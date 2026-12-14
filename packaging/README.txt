Broken Hub
==========
Bütün Broken araçları tek pencerede: kur, güncelle, aç, kaldır.
All the Broken tools in one window: install, update, open, remove.
https://github.com/HErkanuzun/BrokenHub

TÜRKÇE
------
1. BrokenHub.exe'yi aç. Yönetici izni istemez.
2. Her aracın kartında kurulu sürüm ve GitHub'daki son sürüm görünür.
3. "Kur" ya da "Güncelle": kurulum paketi GitHub'dan indirilir, SHA-256 özeti
   sürümle gelen SHA256SUMS.txt ile karşılaştırılır, sonra kurulum çalışır.
   Aracın kendisi yönetici izni istiyorsa Windows bunu sorar.
4. Sol menüden aracı seç: kurulu değilse önce kurulur. Space Finder ve Opener
   Hub'ın içinde, diğerleri kendi penceresinde açılır.
5. "Kaldır" aracın kendi kaldırma aracını açar.

Ayarlar: %AppData%\BrokenHub
İndirilen kurulum paketleri: %Temp%\BrokenHub (kurulumdan sonra silinir)

ENGLISH
-------
1. Open BrokenHub.exe. It doesn't need administrator rights.
2. Each tool's card shows the installed version and the latest one on GitHub.
3. "Install" or "Update" downloads the setup from GitHub, checks its SHA-256
   against the release's SHA256SUMS.txt and runs it. If the tool itself needs
   administrator rights, Windows asks.
4. Pick a tool in the side menu; it is installed first if needed. Space Finder
   and Opener open inside the Hub, the others in their own windows.
5. "Uninstall" runs the tool's own uninstaller.

Settings: %AppData%\BrokenHub
Downloaded setups: %Temp%\BrokenHub (deleted after installing)

MIT License.
