<div align="center">

# 🛡️ RobloxDPI-Turbo

**Roblox ve Discord için Mid-SNI / 3'lü parçalama, `Superonline BadSeq` modu, dahili şifreli DoH proxy, QUIC hızlı TCP geçişi, Discord Ses (`RTC Connecting`) UDP desync ve canlı oyun sunucusu bölge takibi sunan native 64-bit Windows DPI aracı.**

[![Platform](https://img.shields.io/badge/Platform-Windows%2010%2F11%20(x64)-0F172A?style=for-the-badge&logo=windows&logoColor=10B981)](https://github.com/SandL0J/RobloxDPI-Turbo/releases/latest)
[![Engine](https://img.shields.io/badge/Engine-In--Process%20WinDivert%202.2-1E293B?style=for-the-badge&color=3B82F6)](https://github.com/SandL0J/RobloxDPI-Turbo)
[![Release](https://img.shields.io/badge/Download-v1.1.0%20ZIP-10B981?style=for-the-badge)](https://github.com/SandL0J/RobloxDPI-Turbo/releases/latest/download/RobloxDPI-Turbo-v1.1.0-win64.zip)
[![Release v1.1.0](https://img.shields.io/badge/S%C3%BCr%C3%BCm-v1.1.0-10b981?style=for-the-badge)](https://github.com/SandL0J/RobloxDPI-Turbo/releases/latest)

**[⬇️ Doğrudan İndir (v1.1.0 — Windows x64)](https://github.com/SandL0J/RobloxDPI-Turbo/releases/latest/download/RobloxDPI-Turbo-v1.1.0-win64.zip)** &nbsp;•&nbsp; **[📦 Tüm Sürümler (Releases)](https://github.com/SandL0J/RobloxDPI-Turbo/releases)** &nbsp;•&nbsp; **[🌐 Proje Sayfası](https://sandl0j.github.io/RobloxDPI-Turbo/)**

</div>

---

## 🚀 3 Adımda Hızlı Kurulum

Harici `goodbyedpi.exe`, `.cmd` veya `.ps1` betikleriyle uğraşmanıza gerek yok. Her şey tek bir native uygulamada toplanmıştır:

1. **[RobloxDPI-Turbo-v1.1.0-win64.zip](https://github.com/SandL0J/RobloxDPI-Turbo/releases/latest/download/RobloxDPI-Turbo-v1.1.0-win64.zip)** dosyasını indirin ve bilgisayarınızda yeni bir klasöre çıkarın.
2. **`RobloxDPITurbo.exe`** dosyasına çift tıklayın *(yönetici / UAC izni otomatik istenir)*.
3. Üstten profilinizi (varsayılan: **`Sıfır Donma Modu [Auto-TTL]`**, zorlu hatlarda **`Superonline / Agresif Mod [BadSeq + 3'lü Parça]`**) ve DNS'inizi (ör. **`Cloudflare 1.1.1.1`** veya **`Şifreli DoH Proxy`**) seçip **`MOTORU BAŞLAT`** düğmesine basın.

> **İpucu:** Pencereyi kapattığınızda uygulama **Sistem Tepsisi (Tray)** kalkan simgesine küçülür; motorun aktif/beklemede olma durumuna göre simge rengi dinamik olarak değişir. Uygulama arka plandayken bile **`Ctrl + Shift + D`** küresel kısayoluyla motoru anında açıp kapatabilirsiniz. Hangi profilin ISS hattınızda en iyi çalıştığını bilmiyorsanız **`Tanı & Bölge Ping`** sekmesindeki **`🔍 Oto-Bypass Tarayıcı`** düğmesini kullanın. Tamamen çıkmak için tepsi simgesine sağ tıklayıp **`Tamamen Çıkış`** seçin.

---

## 🆕 v1.1.0 Yenilikleri

### DPI Motoru & Şifreli Ağ Katmanı
- **🔥 `Superonline / Agresif Mod [BadSeq + 3'lü Parça]`:** Düşük TTL yerine `SeqNum = origSeq - 10000` (`TTL=128`, ekstra TCP option baytı olmadan) `BadSeq` sahte paketi gönderir; TLS `ClientHello` paketlerini **3'lü ters parçalama** (`[0..2]`, `[2..midSni]`, `[midSni..end]`) ile sıfır bellek tahsisiyle böler ve Port 80 HTTP üzerinde yalnızca **eşit bayt uzunluklu** in-place (`Host:` → `hoSt:` + harf dönüşümü) müdahale uygular.
- **✂️ Mid-SNI Parçalama:** TLS `ClientHello` paketlerini sabit 2 bayt yerine doğrudan tespit edilen SNI alan adı bayt aralığının tam ortasından (`sniOffset + sniLen / 2`, zero-allocation) ters sırayla parçalayarak DPI alan adı incelemelerini yüksek doğrulukla aşar.
- **🔐 Dahili Şifreli DoH Proxy (`DNS over HTTPS`) & Özel DNS (`IP:Port`):** Port 53'te soket açmaya gerek kalmadan giden UDP 53 sorgularını WinDivert düzeyinde yakalar, bellek içi TTL önbelleği (`15–300 sn`) veya TLS 1.2 POST (`application/dns-message`) üzerinden **`Cloudflare (1.1.1.1 HTTPS)`** / **`Quad9 (9.9.9.9 HTTPS)`** sunucularına şifreli olarak iletir ve yanıtı geri enjekte eder. Ayrıca kullanıcı tanımlı **`Özel DNS (IP:Port)`** girişi desteklenir.
- **⚡ QUIC (UDP 443) Engelleme → Hızlı TCP Geçişi:** Tarayıcı ve Discord masaüstü istemcisinin HTTP/3 (QUIC) takılmalarını önlemek için giden RFC 9000 QUIC Initial (`>= 1200` bayt) paketlerini UDP 443'te düşürerek anında TCP/TLS 443'e düşmesini sağlar *(varsayılan açık, Ayarlar'dan yönetilebilir)*.
- **🎙️ Discord Ses (`RTC Connecting`) UDP Desync:** 50000 ve üzeri hedef UDP portlarındaki 74 baytlık Discord IP Discovery paketlerini (`0x00 0x01 0x00 0x46` imzalı) yakalar, gerçek paketten hemen önce düşük TTL'li (`TTL=3`) tekil bir sahte UDP desync paketi gönderir ve normal oyun UDP trafiğine dokunmadan ses kanalı bağlanma sorunlarını çözer.
- **🔒 IPv6 DNS Sızıntı Koruması:** Çift yığınlı (IPv4 + IPv6) bağlantılarda giden IPv6 UDP/53 DNS sorgularını WinDivert düzeyinde engelleyerek ISS DNS yönlendirmelerini ve sızıntıları önler.
- **🌐 OpenDNS Port 5353 Desteği:** Cloudflare (`1.1.1.1`), Quad9 (`9.9.9.9`), AdGuard (`94.140.14.140`) ve AdGuard Port 5353 (`94.140.14.140:5353`) seçeneklerine ek olarak 53. portu kısıtlayan ISS hatları için **OpenDNS Port 5353 (`208.67.222.222:5353`)** eklenmiştir.

### Tanı, Bölge Takibi, Otomasyon & Sistem İnce Ayarları
- **🔍 Oto-Bypass ISS Tarayıcı (Blockcheck-Lite):** `ZeroStutterAutoTtl`, `SuperonlineBadSeq`, `PureFragmentation` ve `ClassicFixedTtl5` profillerini canlı `www.roblox.com`, `tr.rbxcdn.com` ve `discord.com` HTTPS/TLS testleriyle sınayarak hattınız için en uygun profili otomatik seçer ve uygular.
- **🛰️ Canlı Roblox UDMUX Oyun Sunucusu Bölge & Ping Takibi:** Aktif Roblox oturumundan (`FileShare.ReadWrite`) bağlanılan sunucuyu okuyup (hiçbir yerel dosya yolu göstermeden) AS22697 `128.116.*.*` alt ağları üzerinden oyun sunucusu bölgesini (**Frankfurt DE**, **Amsterdam NL**, **Londra UK**, **Varşova PL**, **Paris FR**) ve anlık ping değerini canlı gösterir.
- **📊 Anlık `KB/s` & `pkt/s` Telemetri + Ping/Jitter Ölçümü:** Gerçek zamanlı aktarım hızı (`KB/s`), paket hızı (`pkt/s`), `IPv6` / `RTC` / `QUIC` engelleme sayaçları ve 3 ardışık ICMP ölçümüyle ortalama `Ping ms` + **Jitter (`max - min ms`)** gösterimi sunar.
- **🌍 Bölge Ping Testi (Frankfurt / Amsterdam / Londra) & 1-Click Bağlantı Tanısı:** **İstanbul Roblox CDN**, **Frankfurt**, **Amsterdam**, **Londra** ve **Discord Gateway** ping/jitter ölçümleri ile tek tıkla WinDivert, çakışan yazılım (`GoodbyeDPI`, `winws`, `Cloudflare WARP`, `Kaspersky`), canlı HTTPS/TLS ve şifreli DoH tanısı çalıştırır.
- **⚡ Tek Tıkla Oto-Optimize:** 5 DNS sağlayıcısını `tr.rbxcdn.com` üzerinde test ederek en düşük `DNS + Ping + Jitter` toplamını veren sunucuyu otomatik uygular.
- **🛠️ Güvenli, Geri Alınabilir Windows Ağ Gecikme İnce Ayarı & Defender Rehberi:** Önceki değerleri `HKCU\Software\RobloxDPITurbo\LatencyBackup` altına kaydederek `NetworkThrottlingIndex` + etkin fiziksel IPv4 NIC'lerde `TcpAckFrequency` / `TCPNoDelay` (yalnızca TCP web/CDN/Discord hızlandırması için) tek tıkla uygular ve geri alır; ayrıca riskli otomatik dışlama komutları yerine güvenli **`🛡️ Defender İstisna Rehberi`** (`ms-settings:windowsdefender`) sunar.
- **🎮 Oyun Modu & Global Kısayol (`Ctrl + Shift + D`):** `RobloxPlayerBeta` / `RobloxStudioBeta` açıldığında motoru otomatik başlatır; uygulama arka plandayken bile `Ctrl + Shift + D` ile motoru açıp kapatır.
- **📋 Hazır Alan Adı Paketleri, Taşınabilir `settings.json` & Dışa/İçe Aktarma:** **`Roblox+Discord`**, **`Sadece Roblox`** ve **`Türkiye Genel`** (`lists/turkiye_genel_blacklist.txt`) hazır paketleri; taşınabilir **`settings.json`**; **`💾 Profil Dışa/İçe Aktar`**; **`📤 Rapor Dışa Aktar`** (kişisel yol içermeyen tanı/bölge/günlük raporu); GitHub sürüm **`🔄 Güncelleme Kontrol`** ve deterministik `csc.exe` + SHA-256 bütünlük doğrulaması içerir.

---

## ✨ Neden RobloxDPI-Turbo?

### 1. Süreç İçi (In-Process) WinDivert 2.2 x64 Motoru
- **Windows 10 & Windows 11 Tam Uyumlu:** Windows 10 (1809–22H2 x64) ve Windows 11 ile yerleşik gelen **.NET Framework 4.x** üzerinde çalışır; ek çalışma zamanı kurulumu gerektirmez, DPI ölçekleme (%100–%150) ve karanlık başlık çubuğu ile uyumludur.
- **Tek Uygulama, Sıfır Konsol Penceresi:** `goodbyedpi.exe` veya harici toplu iş dosyaları içermez; paket yakalama, Mid-SNI / 3'lü ters parçalama, `BadSeq`, DoH proxy, QUIC engelleme, IPv6 DNS engelleme ve Discord UDP desync doğrudan `RobloxDPITurbo.exe` içindeki `WinDivert.dll` + `WinDivert64.sys` C# P/Invoke katmanı (`src/NativeWinDivert.cs`, `src/DpiEngine.cs`) ile yürütülür.
- **Yüksek Öncelikli Zero-Allocation Döngü:** Süreç `High`, paket işleme iş parçacığı `ThreadPriority.Highest` önceliğinde ve ön-ayrılmış sabit tamponlarla çalışır; oyun sırasında bellek toplama (GC) kaynaklı takılma yapmaz.
- **Otomatik Çakışma Koruması:** Motor başlatılırken arka planda unutulmuş eski bir `GoodbyeDPI` servisi veya süreci varsa otomatik olarak durdurur.

### 2. Oyun İçi Saniyelik Donma (Anti-Stutter) ve Düşük Ping Optimizasyonu
- **Geçerli Checksum ile Auto-TTL / BadSeq & Mid-SNI:** Donanımsal TCP/IP checksum offloading açık ağ kartlarında (ör. Realtek PCIe GbE) `--wrong-chksum` kaynaklı ~200–300 ms TCP yeniden iletim donmalarını önlemek için `WinDivertHelperCalcChecksums` ile geçerli checksum'lı sahte paket + Mid-SNI Ters Yerel Parçalama kullanılır.
- **Şifreli DoH & Port 5353 Alternatifi:** **Cloudflare (`1.1.1.1`)**, **Quad9 (`9.9.9.9`)**, **AdGuard (`94.140.14.140`)**, 53. portu engelleyen ISS'ler için **AdGuard Port 5353** / **OpenDNS Port 5353 (`208.67.222.222:5353`)**, **Özel DNS (`IP:Port`)** ve **Dahili Şifreli DoH Proxy** kullanarak Roblox varlıklarını (`tr.rbxcdn.com`) düşük pingli CDN düğümlerine yönlendirir ve başlangıçta 25 Roblox/CDN alan adını önceden ısıtır.

---

## 🎛️ 5 Çalışma Profili

| Profil | Teknik Davranış | Ne Zaman Kullanılır? |
| :--- | :--- | :--- |
| **`Sıfır Donma Modu [Auto-TTL]`** *(Varsayılan)* | Gelen `SYN+ACK` TTL değerini izleyerek dinamik Auto-TTL (`1-4-10`, min. mesafe 3, bilinmiyorsa 4) ile geçerli checksum'lı sahte paket + Mid-SNI Ters Parçalama uygular. | Günlük Roblox ve Discord kullanımı için en akıcı, takılmasız mod. |
| **`Saf Parçalama Modu [Sıfır Sahte Paket]`** | Sahte paket göndermeden yalnızca Mid-SNI / ters parçalama, pasif DPI engelleme ve DNS yönlendirme yapar. | Sahte paketlere hassas ağ kartları veya modem/router cihazlarında alternatif mod olarak. |
| **`Klasik Mod [TTL=5]`** | Sabit `TTL=5` geçerli checksum'lı sahte paket + Mid-SNI Ters Parçalama uygular. | Geleneksel TTL=5 davranışının gerektiği ISS hatlarında. |
| **`Sadece Roblox & Discord Filtreli Mod`** | Yalnızca `lists/roblox_discord_only.txt` içindeki alan adlarına (ve alt alan adlarına; SNI yoksa izin verilir) Auto-TTL + Mid-SNI Ters Parçalama uygular. | Diğer oyunlar, Steam, banka ve genel sitelere hiç dokunulmaması istendiğinde. |
| **`Superonline / Agresif Mod [BadSeq + 3'lü Parça]`** | `SeqNum = origSeq - 10000` (`TTL=128`) sahte paketi + TLS için **3'lü ters parçalama** + Port 80 HTTP için **eşit bayt uzunluklu** in-place `Host` değişimi uygular. | Düşük TTL'li sahte paketleri geçemeyen agresif / hat içi ISS DPI sistemlerinde (ör. Superonline). |

---

## 🖥️ Arayüz Özellikleri (4 Sekmeli Modern Karanlık Panel)

- **4 Canlı Telemetri Kartı:** `tr.rbxcdn.com CDN Ping` *(IP, DNS ve Jitter `ms` bilgisiyle)*, `Parçalanan TLS (SNI)`, `Yönlendirilen DNS` *(anlık `KB/s • pkt/s` hızı + `IPv6` / `RTC` / `QUIC` sayaçlarıyla)*, `Son Yakalanan Alan Adı` *(ve canlı Roblox UDMUX Oyun Sunucusu Bölge & Ping durumu)*.
- **1. Sekme — `Canlı Paket & Motor Günlüğü`:** Gerçek zamanlı olay akışı, **`Günlüğü Temizle`** ve **`DNS Önbelleğini Temizle & Isıt`** düğmeleri.
- **2. Sekme — `DNS & CDN Hız Testi`:** Cloudflare, Quad9, AdGuard (`53` / `5353`), OpenDNS (`5353`), Google ve Yandex sunucularını `www.roblox.com` ve `tr.rbxcdn.com` üzerinde canlı UDP DNS + ICMP Ping + **Jitter** ile karşılaştırır; **`⚡ Oto-Optimize`** ile en hızlı DNS'i otomatik uygular.
- **3. Sekme — `Alan Adı Listesi & Ayarlar`:** `Roblox+Discord`, `Sadece Roblox` ve `Türkiye Genel` hazır alan adı paketleri; **Windows Açılışında Otomatik Başlat** (`--autostart`), **Sistem Tepsisine Küçült**, **IPv6 DNS Sızıntı Koruması**, **Discord Ses (RTC Connecting) UDP Desteği**, **QUIC (UDP 443) Engelleme -> Hızlı TCP Geçişi**, **Oyun Modu**, **Windows Ağ İnce Ayarı**, **`🛡️ Defender İstisna Rehberi`** ve **`💾 Profil Dışa/İçe Aktar`** (`settings.json` + Kayıt Defteri eşzamanlamalı).
- **4. Sekme — `Tanı & Bölge Ping`:** **`🔍 Bağlantı Tanısı Çalıştır`**, **`🌍 Bölge Ping Ölç`** (İstanbul CDN, Frankfurt, Amsterdam, Londra, Discord Gateway), **`🔍 Oto-Bypass Tarayıcı`**, **`📤 Rapor Dışa Aktar`** ve **`🔄 Güncelleme Kontrol`** araçları.
- **Dinamik Sistem Tepsisi Menüsü:** Aktif/bekleme durumuna göre renklenen kalkan simgesi, hızlı **Çalışma Profili** ve **DNS Sunucusu** alt menüleri ve **Güncellemeleri Kontrol Et** seçeneği.

---

## 🛠️ Kaynak Koddan Derleme & SHA-256 Bütünlük Doğrulaması

`RobloxDPITurbo.exe`, Windows 10/11 ile yerleşik gelen `.NET Framework 4.x x64` (`csc.exe`) derleyicisiyle harici bağımlılık olmadan deterministik biçimde derlenebilir ve `certutil` ile SHA-256 bütünlük özeti doğrulanabilir *(v1.1.0 resmi ikili SHA-256: `58F97DD097BD4369FCF2F8512BAA2134EA8EB5360508067541F3E939409040B1`)*:

```cmd
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe ^
  /target:winexe /platform:x64 /optimize+ /debug- /unsafe ^
  /win32manifest:src\app.manifest /win32icon:src\app.ico ^
  /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.ServiceProcess.dll ^
  /out:RobloxDPITurbo.exe ^
  src\NativeWinDivert.cs src\DpiEngine.cs src\NetworkTools.cs src\AppIcon.cs src\MainForm.cs src\Program.cs

certutil -hashfile RobloxDPITurbo.exe SHA256
```

---

## ⚠️ Güvenlik ve Sık Sorulan Sorular

- **Antivirüs uyarısı (`WinDivert.dll` / `WinDivert64.sys`):** WinDivert açık kaynaklı bir ağ paket sürücüsüdür. Uygulama sessiz PowerShell/antivirüs müdahalesi yapmaz; yanlış alarm durumunda Ayarlar sekmesindeki **`🛡️ Defender İstisna Rehberi`** üzerinden resmi Windows Güvenliği ekranını açıp uygulama klasörünü dışlamalara ekleyebilirsiniz. Kaspersky antivirüs yazılımları sürücü düzeyinde WinDivert ile çakışabilmektedir (`Bağlantı Tanısı` bunu otomatik bildirir).
- **Aynı anda iki DPI aracı çalıştırabilir miyim?** Hayır. Birden fazla WinDivert tabanlı araç veya Cloudflare WARP çakışmaya yol açar; `RobloxDPITurbo.exe` başlatılırken eski `GoodbyeDPI` servisini/sürecini otomatik olarak kapatır ve tanı aracı olası çakışmaları raporlar.
- **Klasörü taşırsam ne olur?** Tercihleriniz taşınabilir `settings.json` içinde saklanır (`💾 Profil Dışa/İçe Aktar` ile de dışa aktarılabilir); Windows Açılışında Otomatik Başlat açıksa Ayarlar sekmesinden kapatıp yeni konumda tekrar açmanız yeterlidir.
