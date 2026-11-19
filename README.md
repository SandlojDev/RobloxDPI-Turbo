<div align="center">

# 🛡️ VeloDPI (RobloxDPI-Turbo v1.3.0)

**VeloDPI (RobloxDPI-Turbo v1.3.0) — Akıllı Engel Aşma & Oyun Ağı Hızlandırıcı**

**Roblox ve Discord için `%0 Hız Etkisi` öncelikli 6 kademeli En Hafif-Önce (`✨ En Hafif Ayarı Bul`) sihirbazı, Dinamik / Rastgele Kaydırmalı Mid-SNI bölme (Anti-Parmak İzi), 4 sağlayıcılı Çoklu Şifreli DoH oto-failover, Otomatik Bağlantı Bekçisi, Gelişmiş Oyun Modu v2, Canlı Mini Sparkline grafikleri, Uzak / Yüksek Pingli Roblox Sunucusu Uyarısı ve Discord Ses (`RTC Connecting`) UDP desync sunan native 64-bit Windows DPI aracı.**

[![Platform](https://img.shields.io/badge/Platform-Windows%2010%2F11%20(x64)-0F172A?style=for-the-badge&logo=windows&logoColor=10B981)](https://github.com/SandlojDev/RobloxDPI-Turbo/releases/latest)
[![Engine](https://img.shields.io/badge/Engine-In--Process%20WinDivert%202.2-1E293B?style=for-the-badge&color=3B82F6)](https://github.com/SandlojDev/RobloxDPI-Turbo)
[![Release](https://img.shields.io/badge/Download-v1.3.0%20ZIP-10B981?style=for-the-badge)](https://github.com/SandlojDev/RobloxDPI-Turbo/releases/latest/download/RobloxDPI-Turbo-v1.3.0-win64.zip)
[![Release v1.3.0](https://img.shields.io/badge/S%C3%BCr%C3%BCm-v1.3.0-10b981?style=for-the-badge)](https://github.com/SandlojDev/RobloxDPI-Turbo/releases/tag/v1.3.0)

**[⬇️ Doğrudan İndir (v1.3.0 — Windows x64)](https://github.com/SandlojDev/RobloxDPI-Turbo/releases/latest/download/RobloxDPI-Turbo-v1.3.0-win64.zip)** &nbsp;•&nbsp; **[🏷️ v1.3.0 Sürüm Notları](https://github.com/SandlojDev/RobloxDPI-Turbo/releases/tag/v1.3.0)** &nbsp;•&nbsp; **[📦 Tüm Sürümler (Releases)](https://github.com/SandlojDev/RobloxDPI-Turbo/releases)** &nbsp;•&nbsp; **[🌐 Proje Sayfası](https://sandlojdev.github.io/RobloxDPI-Turbo/)**

</div>

---

## 🚀 3 Adımda Hızlı Kurulum

Harici `goodbyedpi.exe`, `.cmd` veya `.ps1` betikleriyle uğraşmanıza gerek yok. Her şey tek bir native uygulamada toplanmıştır:

1. **[RobloxDPI-Turbo-v1.3.0-win64.zip](https://github.com/SandlojDev/RobloxDPI-Turbo/releases/latest/download/RobloxDPI-Turbo-v1.3.0-win64.zip)** dosyasını indirin ve bilgisayarınızda yeni bir klasöre çıkarın.
2. **`RobloxDPITurbo.exe`** dosyasına çift tıklayın *(yönetici / UAC izni otomatik istenir; uygulama **`VeloDPI v1.3.0`** başlığıyla açılır)*.
3. Hangi teknik ayarın hattınızda en hızlı çalıştığını bilmiyorsanız üst başlık çubuğundaki **`✨ En Hafif Ayarı Bul`** düğmesine tıklayın *(veya üstten profil + DNS seçip **`MOTORU BAŞLAT`** düğmesine basın)*. Sihirbaz **%0 hız etkili en hafif kademeden** başlayarak çalışan ilk ayarı otomatik seçer ve motoru başlatır.

> **İpucu:** Pencereyi kapattığınızda uygulama **Sistem Tepsisi (Tray)** kalkan simgesine (`VeloDPI`) küçülür; motorun aktif/beklemede olma durumuna göre simge rengi dinamik olarak değişir. Uygulama arka plandayken bile **`Ctrl + Shift + D`** küresel kısayoluyla motoru anında açıp kapatabilir, tepsi simgesine sağ tıklayıp canlı **CDN Ping** / **Oyun Sunucusu** durumunu görebilir, **`🔄 Motoru Hızlı Yeniden Başlat`** veya **`✨ En Hafif Ayarı Otomatik Bul`** işlemlerini doğrudan başlatabilirsiniz. Tamamen çıkmak için tepsi simgesine sağ tıklayıp **`Tamamen Çıkış`** seçin.

---

## ✨ Neden Önce En Hafif Yöntem? (`%0 Hız Etkisi`)

Çoğu kullanıcıya "en sert / en agresif" DPI ayarını açmak cazip gelse de, her ISS kısıtlaması aynı düzeyde müdahale gerektirmez:

- **Gereksiz paket yükünü sıfırlar:** Yalnızca hedef sitelere dokunan **`Sadece Oyun & Ses [Saf SNI]`** veya **`Saf Parçalama`** yöntemleri sahte paket enjekte etmediği ve tüm trafiği DoH proxy'e yönlendirmediği için oyun hızında ve ping/jitter değerlerinde **`%0 Hız Etkisi`** sağlar.
- **Takılma ve çakışma riskini düşürür:** Düşük TTL sahte paketleri veya QUIC engelleme yalnızca ISS'niz pasif SNI incelemesini aşıyorsa devreye alınır; böylece banka, e-Devlet, Steam ve diğer oyun trafiğiniz gereksiz yere dokunulmadan kalır.
- **Doğru ayarı teknik terim bilmeden bulur:** "Auto-TTL", "BadSeq" veya "Port 5353" kavramlarını bilmenize gerek kalmadan **VeloDPI**, en hafiften en güçlüye doğru sırayla dener ve temiz çalışan ilk ayarda durur.

---

## 🪄 6 Kademeli En Hafif-Önce Oto-Bypass Sihirbazı (`✨ En Hafif Ayarı Bul`)

**VeloDPI v1.3.0**, başlık çubuğundaki **`✨ En Hafif Ayarı Bul`**, **`4. Akıllı Kurulum & Tanı`** sekmesi ve **Sistem Tepsisi** menüsünden tek tıkla başlatılabilen **6 kademeli progresif sihirbaz** içerir:

| Kademe | Yöntem & Profil | Hız Etkisi | DNS / DoH & QUIC | Teknik Davranış |
| :--- | :--- | :--- | :--- | :--- |
| **Kademe 1** | `Sadece Oyun & Ses [Saf SNI]` | **`%0 Hız Etkisi (En Hafif)`** | Seçili DNS *(QUIC açık)* | Yalnızca Roblox/Discord alan adlarına dokunur (`FilteredRobloxDiscord`); diğer tüm siteler ve oyunlar ham hızda kalır. |
| **Kademe 2** | `Saf Parçalama [Sahte Paketsiz]` | **`%0 Hız Etkisi (Çok Hafif)`** | Seçili DNS + QUIC→TCP | Sahte paket göndermeden Dinamik Mid-SNI / ters parçalama + pasif DPI engelleme + QUIC hızlı TCP geçişi uygular. |
| **Kademe 3** | `Akıllı Otomatik [Auto-TTL]` | **`Sıfır Takılma (Dengeli)`** | Seçili DNS + QUIC→TCP | Gelen `SYN+ACK` TTL değerinden dinamik Auto-TTL (`1-4-10`) hesaplayarak geçerli checksum'lı sahte paket + Dinamik Mid-SNI parçalar. |
| **Kademe 4** | `Auto-TTL + Port 5353 DNS` | **`Dengeli (Port 5353)`** | `OpenDNS 208.67.222.222:5353` + QUIC→TCP | 53. UDP portunu yönlendiren veya zehirleyen ISS'ler için Auto-TTL motorunu alternatif **5353** DNS portuyla birleştirir. |
| **Kademe 5** | `Superonline BadSeq + 3'lü Parça` | **`Tam Güç (Katı ISS)`** | `AdGuard 94.140.14.140:5353` + QUIC→TCP | `SeqNum - 10000` BadSeq sahte paketi + 3'lü Dinamik ters TLS parçalama + eşit uzunluklu HTTP `Host` dönüşümü uygular. |
| **Kademe 6** | `Tam Kalkan [BadSeq + Şifreli DoH]` | **`Maksimum Kalkan (DoH)`** | `DoH HTTPS (1.1.1.1 + Oto-Yedek)` + QUIC→TCP | En sert ISS filtreleri için `SuperonlineBadSeq` motorunu **Çoklu Yedekli Şifreli DoH Proxy (`Cloudflare → Quad9 → AdGuard → Google`)** ve IPv6 DNS korumasıyla eşleştirir. |

### Sihirbazın Öne Çıkan Akıllı Özellikleri
- **⚡ Erken Durdurma (`İlk geçen en hafif ayarda dur`):** Varsayılan olarak işaretlidir (`StopOnFirstPass`). 4 hedefin tamamından temiz geçen en hafif kademede taramayı durdurur, kazanan satırı vurgular; profil, DNS/DoH, QUIC, Dinamik Mid-SNI ve Çoklu DoH Yedekleme ayarlarını otomatik uygulayıp motoru başlatır. Tüm 6 kademeyi kıyaslamak isterseniz kutucuğun işaretini kaldırabilirsiniz.
- **⏹️ Anında İptal:** Tarama sürerken **`⏹️ Taramayı Durdur`** (veya başlık çubuğundaki **`✨ En Hafif Ayarı Bul`**) düğmesine tıkladığınızda adımlar arası bekleme olmadan anında durdurulur (`⏹️ Durduruluyor...`).
- **🧹 Doğal `DnsFlushResolverCache` Temizliği:** Her kademe öncesinde harici `ipconfig` süreci başlatmadan doğrudan Windows `dnsapi.dll` (`DnsFlushResolverCache`) ve `ServicePointManager.DnsRefreshTimeout = 0` üzerinden DNS önbelleğini sıfırlar; önceki adımdan kalan önbellekli IP yanıtlarının sahte pozitif üretmesini engeller (`finally` bloğunda zaman aşımı değeri geri yüklenir).
- **🎯 4 Canlı Paralel Test Hedefi:** `www.roblox.com`, `apis.roblox.com`, `tr.rbxcdn.com` ve `discord.com` adreslerini canlı HTTPS/TLS el sıkışmasıyla paralel doğrular.
- **🖱️ Başlangıç Dostu Erişim:** Üst başlık çubuğundaki **`✨ En Hafif Ayarı Bul`** düğmesi, **`4. Akıllı Kurulum & Tanı`** sekmesi ve **Sistem Tepsisi** sağ tık menüsü (`✨ En Hafif Ayarı Otomatik Bul`) üzerinden tek tıkla çalışır.

---

## 🆕 v1.3.0 Yenilikleri ve Çekirdek Teknoloji

### v1.3.0 İle Gelen Yenilikler
- **🎲 Dinamik / Rastgele Kaydırmalı Mid-SNI Bölme (Anti-Parmak İzi):** TLS `ClientHello` paketlerindeki SNI alan adı orta noktasını (`sniOffset + sniLen / 2`) her bağlantıda zero-allocation (`xorshift32`) üreteciyle güvenli sınırlar içinde `±2` bayt rastgele kaydırır. Hem 2'li hem de `Superonline BadSeq` 3'lü ters parçalamada çalışarak sabit segment boyutlarına dayalı DPI parmak izi tespitini önler (`3. Sekme` → **`Dinamik SNI Bölme (Anti-Parmak İzi)`**, varsayılan açık).
- **🔁 Çoklu Şifreli DoH Yedekleme (`Cloudflare`, `Quad9`, `AdGuard`, `Google` HTTPS Oto-Failover):** Üst DNS seçicisine **`AdGuard (HTTPS)`** ve **`Google (8.8.8.8 HTTPS)`** seçenekleri eklenerek varsayılan liste **9 DNS seçeneğine** çıkarıldı (+ özel `IP:Port`). Seçili DoH sunucusu yanıt vermezse motor kesintisiz olarak **`Cloudflare` (`1.1.1.1`) → `Quad9` (`dns.quad9.net`) → `AdGuard` (`dns.adguard-dns.com`) → `Google` (`dns.google`)** havuzundaki çalışan ilk HTTPS DoH noktasına geçer, `[DoH-YEDEK]` kaydı düşer ve geçiş sayacını günceller.
- **🩺 Otomatik Bağlantı Bekçisi (Ağ Değişimi / Kopma Onarımı):** Windows ağ arayüzü ve bağlantı durumu olaylarını (`NetworkAddressChanged` & `NetworkAvailabilityChanged`) izler. Wi-Fi geçişi veya ağ kopması yaşandığında `5 sn` akıllı bekleme (debounce) ile Windows DNS önbelleğini ve dahili DoH önbelleğini (`ClearDohCache()`) sıfırlar, bağlantı geri geldiğinde Roblox alan adlarını sessizce yeniden ısıtır (`[OTO-ONARIM]`; varsayılan açık).
- **🎮 Gelişmiş Oyun Modu v2 (`Roblox` + `Discord` & İsteğe Bağlı Otomatik Durdurma):** Yalnızca `RobloxPlayerBeta` / `RobloxStudioBeta` değil, artık `Discord`, `DiscordPTB` ve `DiscordCanary` süreçlerini de algılayarak motoru otomatik başlatır (**`Oyun Modu: Roblox / Discord Açılınca Başlat`**). İsteğe bağlı **`Oyun/Discord Kapanınca Motoru Otomatik Durdur`** seçeneği *(varsayılan kapalı)* açıldığında, yalnızca Oyun Modu'nun başlattığı oturumlarda tüm hedef süreçler kesintisiz **15 saniye (3 ardışık kontrol)** kapalı kalırsa motoru durdurur; Roblox sunucu değişimlerinde (server hopping) kesinti yaşanmaz.
- **⚠️ Uzak / Yüksek Pingli Roblox Sunucusu Uyarısı:** AS22697 `128.116.*.*` alt ağlarında Avrupa (**Frankfurt DE**, **Amsterdam NL**, **Londra UK**, **Varşova PL**, **Paris FR**) ve Avrupa dışı (**Kuzey Amerika**, **Asya**, **Global**) sunucuları ayırt eder. Ping **≥ 110 ms** veya Avrupa dışı sunucuda **≥ 95 ms** algılandığında telemetri alt satırını kehribar uyarıyla vurgular, sunucu IP'si başına tek seferlik `[UYARI]` tavsiyesi yazar ve pencere küçültülmüşse sistem tepsisi balon uyarısı gösterir.
- **📈 Canlı Mini Ping & Hız Grafikleri (Sparkline), Zengin Tepsi Menüsü & 3. Sekme Hızlı Araçları:**
  - **Mini Sparkline Grafikleri:** `tr.rbxcdn.com CDN Ping` kartı içinde canlı **Ping (ms)** geçmişi ve `Yönlendirilen DNS` kartı içinde canlı **aktarım hızı (`KB/s`)** için sıfır-tahsisli akıcı sparkline grafikleri.
  - **Zengin Tepsi Menüsü:** Sağ tık menüsünde canlı **CDN Ping** ve **Oyun Sunucusu** salt-okunur bilgi satırları ile **`🔄 Motoru Hızlı Yeniden Başlat`** komutu.
  - **3. Sekme Hızlı URL Ekleme & Arama:** Yapıştırılan tam URL'den (`https://discord.com:443/channels/@me` → `discord.com`) temiz alan adı ayıklayıp tekrarları engelleyen **`+ Site Ekle`** çubuğu ve metni bozmadan satır eşleşmelerini sayıp ilk eşleşmeye odaklanan canlı **`Ara:`** kutusu.

### Çekirdek DPI Motoru, Şifreli Ağ Katmanı & Tanı Araçları
- **🔥 `Superonline / Agresif Mod [BadSeq + 3'lü Parça]`:** Düşük TTL yerine `SeqNum = origSeq - 10000` (`TTL=128`, ekstra TCP option baytı olmadan) `BadSeq` sahte paketi gönderir; TLS `ClientHello` paketlerini **3'lü Dinamik ters parçalama** (`[0..2]`, `[2..midSni±2]`, `[midSni±2..end]`) ile sıfır bellek tahsisiyle böler ve Port 80 HTTP üzerinde yalnızca **eşit bayt uzunluklu** in-place (`Host:` → `hoSt:` + harf dönüşümü) müdahale uygular.
- **✂️ Dinamik Mid-SNI Parçalama:** TLS `ClientHello` paketlerini sabit 2 bayt yerine doğrudan tespit edilen SNI alan adı bayt aralığının ortasından (`sniOffset + sniLen / 2` ± dinamik kaydırma, zero-allocation) ters sırayla parçalayarak DPI alan adı incelemelerini ve paket boyutu imzalamasını aşar.
- **🔐 Dahili Şifreli DoH Proxy (`DNS over HTTPS`) & Özel DNS (`IP:Port`):** Port 53'te soket açmaya gerek kalmadan giden UDP 53 sorgularını WinDivert düzeyinde yakalar, bellek içi TTL önbelleği (`15–300 sn`) veya TLS 1.2 POST (`application/dns-message`) üzerinden **`Cloudflare`**, **`Quad9`**, **`AdGuard`** ve **`Google`** DoH sunucularına oto-failover destekli şifreli sorgu iletir ve yanıtı geri enjekte eder. Ayrıca kullanıcı tanımlı **`Özel DNS (IP:Port)`** girişi desteklenir.
- **⚡ QUIC (UDP 443) Engelleme → Hızlı TCP Geçişi:** Tarayıcı ve Discord masaüstü istemcisinin HTTP/3 (QUIC) takılmalarını önlemek için giden RFC 9000 QUIC Initial (`>= 1200` bayt) paketlerini UDP 443'te düşürerek anında TCP/TLS 443'e düşmesini sağlar.
- **🎙️ Discord Ses (`RTC Connecting`) UDP Desync:** 50000 ve üzeri hedef UDP portlarındaki 74 baytlık Discord IP Discovery paketlerini (`0x00 0x01 0x00 0x46` imzalı) yakalar, gerçek paketten hemen önce düşük TTL'li (`TTL=3`) tekil bir sahte UDP desync paketi gönderir ve normal oyun UDP trafiğine dokunmadan ses kanalı bağlanma sorunlarını çözer.
- **🔒 IPv6 DNS Sızıntı Koruması & Port 5353 Desteği:** Çift yığınlı (IPv4 + IPv6) bağlantılarda giden IPv6 UDP/53 DNS sorgularını WinDivert düzeyinde engeller; Cloudflare (`1.1.1.1`), Quad9 (`9.9.9.9`), AdGuard (`94.140.14.140`), **AdGuard Port 5353 (`94.140.14.140:5353`)**, **OpenDNS Port 5353 (`208.67.222.222:5353`)** ve **4 şifreli DoH** seçeneğini sunar.
- **🛰️ Canlı Roblox UDMUX Oyun Sunucusu Bölge, Ping & Uzak Sunucu Takibi:** Aktif Roblox oturumundan (`FileShare.ReadWrite`) bağlanılan sunucuyu okuyup (hiçbir yerel dosya yolu göstermeden) AS22697 `128.116.*.*` alt ağları üzerinden oyun sunucusu bölgesini (**Frankfurt DE**, **Amsterdam NL**, **Londra UK**, **Varşova PL**, **Paris FR**, **Kuzey Amerika**, **Asya**, **Global**) ve anlık ping değerini canlı gösterir; yüksek pingli/uzak sunucularda uyarır.
- **📊 Anlık `KB/s` & `pkt/s` Telemetri + Sparkline + Ping/Jitter Ölçümü:** Gerçek zamanlı aktarım hızı (`KB/s`), paket hızı (`pkt/s`), `IPv6` / `RTC` / `QUIC` engelleme sayaçları, DoH failover geçiş bilgisi, canlı Ping/Hız sparkline grafikleri ve 3 ardışık ICMP ölçümüyle ortalama `Ping ms` + **Jitter (`max - min ms`)** gösterimi sunar.
- **🌍 Bölge Ping Testi (Frankfurt / Amsterdam / Londra) & 1-Click Bağlantı Tanısı:** **İstanbul Roblox CDN**, **Frankfurt**, **Amsterdam**, **Londra** ve **Discord Gateway** ping/jitter ölçümleri ile tek tıkla WinDivert, çakışan yazılım (`GoodbyeDPI`, `winws`, `Cloudflare WARP`, `Kaspersky`), canlı HTTPS/TLS ve şifreli DoH tanısı çalıştırır.
- **⚡ Tek Tıkla Oto-Optimize & Geri Alınabilir Windows Ağ İnce Ayarı:** DNS sağlayıcılarını `tr.rbxcdn.com` üzerinde test ederek en düşük gecikmeli sunucuyu seçer; önceki değerleri `HKCU\Software\RobloxDPITurbo\LatencyBackup` altına kaydederek `NetworkThrottlingIndex` + etkin fiziksel IPv4 NIC'lerde `TcpAckFrequency` / `TCPNoDelay` uygular/geri alır ve güvenli **`🛡️ Defender İstisna Rehberi`** (`ms-settings:windowsdefender`) sunar.
- **🎮 Oyun Modu v2, Global Kısayol (`Ctrl + Shift + D`) & Taşınabilir `settings.json`:** `RobloxPlayerBeta` / `RobloxStudioBeta` / `Discord` / `DiscordPTB` / `DiscordCanary` algılama + isteğe bağlı kapanınca otomatik durdurma; **`Roblox+Discord`**, **`Sadece Roblox`**, **`Sadece Discord`** ve **`Türkiye Genel`** (`lists/turkiye_genel_blacklist.txt`) hazır alan adı paketleri, **`💾 Profil Dışa/İçe Aktar`**, **`📤 Rapor Dışa Aktar`** ve GitHub sürüm **`🔄 Güncelleme Kontrol`** araçlarını içerir.

---

## ✨ Neden VeloDPI (Süreç İçi WinDivert 2.2 x64)?

- **Windows 10 & Windows 11 Tam Uyumlu:** Windows 10 (1809–22H2 x64) ve Windows 11 ile yerleşik gelen **.NET Framework 4.x** üzerinde çalışır; ek çalışma zamanı kurulumu gerektirmez, DPI ölçekleme (%100–%150) ve karanlık başlık çubuğu ile uyumludur.
- **Tek Uygulama, Sıfır Konsol Penceresi:** `goodbyedpi.exe` veya harici toplu iş dosyaları içermez; paket yakalama, Dinamik Mid-SNI / 3'lü ters parçalama, `BadSeq`, çoklu yedekli DoH proxy, QUIC engelleme, IPv6 DNS engelleme ve Discord UDP desync doğrudan `RobloxDPITurbo.exe` içindeki `WinDivert.dll` + `WinDivert64.sys` C# P/Invoke katmanı (`src/NativeWinDivert.cs`, `src/DpiEngine.cs`) ile yürütülür.
- **Yüksek Öncelikli Zero-Allocation Döngü:** Süreç `High`, paket işleme iş parçacığı `ThreadPriority.Highest` önceliğinde ve ön-ayrılmış sabit tamponlarla çalışır (`xorshift32` rastgeleleştirme dâhil); oyun sırasında bellek toplama (GC) kaynaklı takılma yapmaz.
- **Geçerli Checksum ile Anti-Stutter:** Donanımsal TCP/IP checksum offloading açık ağ kartlarında (ör. Realtek PCIe GbE) `--wrong-chksum` kaynaklı ~200–300 ms TCP yeniden iletim donmalarını önlemek için `WinDivertHelperCalcChecksums` ile geçerli checksum'lı sahte paket + Dinamik Mid-SNI Ters Yerel Parçalama kullanılır.
- **Otomatik Çakışma Koruması:** Motor başlatılırken arka planda unutulmuş eski bir `GoodbyeDPI` servisi veya süreci varsa otomatik olarak durdurur.

---

## 🎛️ 5 Çalışma Profili

| Profil | Teknik Davranış | Ne Zaman Kullanılır? |
| :--- | :--- | :--- |
| **`🛡️ Akıllı Otomatik Mod [Önerilen • Auto-TTL]`** *(Varsayılan)* | Gelen `SYN+ACK` TTL değerini izleyerek dinamik Auto-TTL (`1-4-10`, min. mesafe 3, bilinmiyorsa 4) ile geçerli checksum'lı sahte paket + Dinamik Mid-SNI Ters Parçalama uygular. | Günlük Roblox ve Discord kullanımı için en akıcı, takılmasız mod. |
| **`⚡ Saf Parçalama [En Hızlı • %0 Ek Yük]`** | Sahte paket göndermeden yalnızca Dinamik Mid-SNI / ters parçalama, pasif DPI engelleme ve DNS yönlendirme yapar. | Sahte paketlere hassas ağ kartları/modemler veya `%0` ek yük istendiğinde. |
| **`🔧 Klasik Uyumluluk Modu [TTL=5]`** | Sabit `TTL=5` geçerli checksum'lı sahte paket + Dinamik Mid-SNI Ters Parçalama uygular. | Geleneksel TTL=5 davranışının gerektiği ISS hatlarında. |
| **`🎯 Sadece Oyun & Ses [En Hafif • Seçili Siteler]`** | Yalnızca `lists/roblox_discord_only.txt` içindeki alan adlarına (ve alt alan adlarına; SNI yoksa izin verilir) Auto-TTL + Dinamik Mid-SNI Ters Parçalama uygular. | Diğer oyunlar, Steam, banka ve genel sitelere hiç dokunulmaması istendiğinde. |
| **`🔥 Superonline / Katı ISS [Tam Güç • BadSeq]`** | `SeqNum = origSeq - 10000` (`TTL=128`) sahte paketi + TLS için **3'lü Dinamik ters parçalama** + Port 80 HTTP için **eşit bayt uzunluklu** in-place `Host` değişimi uygular. | Düşük TTL'li sahte paketleri geçemeyen agresif / hat içi ISS DPI sistemlerinde (ör. Superonline). |

---

## 🖥️ Arayüz Özellikleri (4 Sekmeli Modern Karanlık Panel)

- **Üst Başlık & Hızlı Sihirbaz:** **`✨ En Hafif Ayarı Bul`** tek tık sihirbaz düğmesi, 5 profil ve **9 varsayılan DNS/DoH** seçicisi (*Cloudflare, Quad9, AdGuard, AdGuard 5353, OpenDNS 5353 + Cloudflare/Quad9/AdGuard/Google Şifreli DoH Proxy*), özel `IP:Port` DNS butonu, canlı çalışma sayacı ve **`MOTORU BAŞLAT`** denetimi.
- **4 Canlı Telemetri Kartı:** `tr.rbxcdn.com CDN Ping` *(IP, DNS, Jitter `ms` ve canlı **Ping Sparkline** grafiği)*, `Parçalanan TLS (SNI)` *(ve Dinamik SNI kaydırma durumu)*, `Yönlendirilen DNS` *(anlık `KB/s • pkt/s` hızı, canlı **Hız Sparkline** grafiği + `IPv6` / `RTC` / `QUIC` / DoH failover durumu)*, `Son Yakalanan Alan Adı` *(ve canlı Roblox UDMUX Oyun Sunucusu Bölge, Ping & Uzak Sunucu uyarısı)*.
- **1. Sekme — `1. Canlı Paket & Motor Günlüğü`:** Gerçek zamanlı olay akışı (`[DoH-YEDEK]`, `[OTO-ONARIM]`, `[UYARI]`, `[OYUN MODU]` vb.), **`Günlüğü Temizle`** ve **`DNS Önbelleğini Temizle & Isıt`** düğmeleri.
- **2. Sekme — `2. DNS & CDN Hız Testi`:** Cloudflare, Quad9, AdGuard (`53` / `5353`), OpenDNS (`5353`), Google ve Yandex sunucularını `www.roblox.com` ve `tr.rbxcdn.com` üzerinde canlı UDP DNS + ICMP Ping + **Jitter** ile karşılaştırır; **`⚡ Oto-Optimize`** ile en hızlı DNS'i otomatik uygular.
- **3. Sekme — `3. Alan Adı Listesi & Ayarlar`:** `Roblox+Discord`, `Sadece Roblox`, `Sadece Discord` ve `Türkiye Genel` hazır alan adı paketleri; URL'den otomatik alan adı ayıklayan **`+ Site Ekle`** ve canlı **`Ara:`** çubuğu; **Dinamik SNI Bölme (Anti-Parmak İzi)**, **Otomatik Bağlantı Bekçisi (Kopma Onarımı)**, **Oyun Modu: Roblox / Discord Açılınca Başlat**, **Oyun/Discord Kapanınca Motoru Otomatik Durdur**, **Windows Açılışında Otomatik Başlat** (`--autostart`), **Sistem Tepsisine Küçült**, **IPv6 DNS Sızıntı Koruması**, **Discord Ses (RTC Connecting) UDP Desteği**, **QUIC (UDP 443) Engelleme -> Hızlı TCP Geçişi**, **Windows Ağ İnce Ayarı**, **`🛡️ Defender İstisna Rehberi`** ve **`💾 Profil Dışa/İçe Aktar`** (`settings.json` + Kayıt Defteri eşzamanlamalı).
- **4. Sekme — `4. Akıllı Kurulum & Tanı`:** **`✨ En Hafif Ayarı Bul (Kademeli)`**, **`İlk geçen en hafif ayarda dur (Hız için önerilen)`** kutucuğu, 6 sütunlu canlı ilerleme tablosu (`Kademe & Yöntem`, `Hız Etkisi`, `DNS / DoH`, `Başarı`, `Ort. Süre`, `Durum / Detay`), **`🔍 Bağlantı Tanısı Çalıştır`**, **`🌍 Bölge Ping Ölç`**, **`📤 Rapor Dışa Aktar`** ve **`🔄 Güncelleme Kontrol`** araçları.
- **Zengin Dinamik Sistem Tepsisi Menüsü (`VeloDPI — Kapalı` / `VeloDPI — Aktif`):** Aktif/bekleme durumuna göre renklenen kalkan simgesi, üst kısımda canlı **CDN Ping** ve **Oyun Sunucusu** salt-okunur bilgi satırları, **`🔄 Motoru Hızlı Yeniden Başlat`**, **`✨ En Hafif Ayarı Otomatik Bul`**, **Çalışma Profili** ve **DNS Sunucusu** alt menüleri ile **Güncellemeleri Kontrol Et** seçeneği.

---

## 🛠️ Kaynak Koddan Derleme & SHA-256 Bütünlük Doğrulaması

`RobloxDPITurbo.exe`, Windows 10/11 ile yerleşik gelen `.NET Framework 4.x x64` (`csc.exe`) derleyicisiyle harici bağımlılık olmadan deterministik biçimde derlenebilir ve `certutil` ile SHA-256 bütünlük özeti doğrulanabilir *(v1.3.0 resmi ikili SHA-256: `87353D6940AD11579E15FF660215D0D57F24E4F2BB79FF1C184F5BC26D7E842B` • `256,512` bayt)*:

```cmd
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe ^
  /target:winexe /platform:x64 /optimize+ /debug- /unsafe /warn:4 /warnaserror+ ^
  /win32manifest:src\app.manifest /win32icon:src\app.ico ^
  /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.ServiceProcess.dll ^
  /out:RobloxDPITurbo.exe ^
  src\NativeWinDivert.cs src\DpiEngine.cs src\NetworkTools.cs src\AppIcon.cs src\MainForm.cs src\Program.cs

certutil -hashfile RobloxDPITurbo.exe SHA256
```

---

## ⚠️ Güvenlik ve Sık Sorulan Sorular

- **Antivirüs uyarısı (`WinDivert.dll` / `WinDivert64.sys`):** WinDivert açık kaynaklı bir ağ paket sürücüsüdür. Uygulama sessiz PowerShell/antivirüs müdahalesi yapmaz; yanlış alarm durumunda Ayarlar sekmesindeki **`🛡️ Defender İstisna Rehberi`** üzerinden resmi Windows Güvenliği ekranını açıp uygulama klasörünü dışlamalara ekleyebilirsiniz. Kaspersky antivirüs yazılımları sürücü düzeyinde WinDivert ile çakışabilmektedir (`Bağlantı Tanısı` bunu otomatik bildirir).
- **Aynı anda iki DPI aracı çalıştırabilir miyim?** Hayır. Birden fazla WinDivert tabanlı araç veya Cloudflare WARP çakışmaya yol açar; VeloDPI başlatılırken eski `GoodbyeDPI` servisini/sürecini otomatik olarak kapatır ve tanı aracı olası çakışmaları raporlar.
- **Klasörü taşırsam ne olur?** Tercihleriniz taşınabilir `settings.json` içinde saklanır (`💾 Profil Dışa/İçe Aktar` ile de dışa aktarılabilir); Windows Açılışında Otomatik Başlat açıksa Ayarlar sekmesinden kapatıp yeni konumda tekrar açmanız yeterlidir.
