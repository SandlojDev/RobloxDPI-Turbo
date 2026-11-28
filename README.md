<div align="center">

# 🛡️ VeloDPI v2.0.0 — Final Edition (RobloxDPI-Turbo)

**VeloDPI v2.0.0 — Final Edition (RobloxDPI-Turbo) — Akıllı Engel Aşma & Oyun Ağı Hızlandırıcı**

**Roblox ve Discord için `%0 Hız Etkisi` öncelikli 6 kademeli En Hafif-Önce (`✨ En Hafif Ayarı Bul`) sihirbazı, Dinamik Gerçekçi Sahte TLS Paketleri (`DynamicFakeTls`), Banka/e-Devlet/Anti-Cheat Hariç Tutma Listesi (`lists\exclude_whitelist.txt`), Discord Ses (`RTC`) 2x Kısa-TTL Çoklu UDP Desync, Canlı Paket Kaybı (`% Loss`) & TCP Yeniden İletim Sayacı, Kompakt ↔ Gelişmiş Görünüm, Oyun İçi Şeffaf Mini Bilgi Çubuğu (`Ctrl+Shift+O`), Tam Sessiz Oyun Modu, Ağ/ISS Parmak İzi Hafızası, Sıcak DoH Önbelleği ve Otomatik Üst Kademe Yükseltme (`[OTO-YÜKSELTME]`) sunan native 64-bit Windows DPI aracı.**

[![Platform](https://img.shields.io/badge/Platform-Windows%2010%2F11%20(x64)-0F172A?style=for-the-badge&logo=windows&logoColor=10B981)](https://github.com/SandlojDev/RobloxDPI-Turbo/releases/latest)
[![Engine](https://img.shields.io/badge/Engine-In--Process%20WinDivert%202.2-1E293B?style=for-the-badge&color=3B82F6)](https://github.com/SandlojDev/RobloxDPI-Turbo)
[![Release](https://img.shields.io/badge/Download-v2.0.0%20ZIP-10B981?style=for-the-badge)](https://github.com/SandlojDev/RobloxDPI-Turbo/releases/latest/download/RobloxDPI-Turbo-v2.0.0-win64.zip)
[![Release v2.0.0](https://img.shields.io/badge/S%C3%BCr%C3%BCm-v2.0.0%20Final-10b981?style=for-the-badge)](https://github.com/SandlojDev/RobloxDPI-Turbo/releases/tag/v2.0.0)

**[⬇️ Doğrudan İndir (v2.0.0 — Windows x64)](https://github.com/SandlojDev/RobloxDPI-Turbo/releases/latest/download/RobloxDPI-Turbo-v2.0.0-win64.zip)** &nbsp;•&nbsp; **[🏷️ v2.0.0 Sürüm Notları](https://github.com/SandlojDev/RobloxDPI-Turbo/releases/tag/v2.0.0)** &nbsp;•&nbsp; **[📦 Tüm Sürümler (Releases)](https://github.com/SandlojDev/RobloxDPI-Turbo/releases)** &nbsp;•&nbsp; **[🌐 Proje Sayfası](https://sandlojdev.github.io/RobloxDPI-Turbo/)**

</div>

---

## 🚀 3 Adımda Hızlı Kurulum

Harici `goodbyedpi.exe`, `.cmd` veya `.ps1` betikleriyle uğraşmanıza gerek yok. Her şey tek bir native uygulamada toplanmıştır:

1. **[RobloxDPI-Turbo-v2.0.0-win64.zip](https://github.com/SandlojDev/RobloxDPI-Turbo/releases/latest/download/RobloxDPI-Turbo-v2.0.0-win64.zip)** dosyasını indirin ve bilgisayarınızda yeni bir klasöre çıkarın.
2. **`RobloxDPITurbo.exe`** dosyasına çift tıklayın *(yönetici / UAC izni otomatik istenir; uygulama **`VeloDPI v2.0.0`** başlığıyla açılır ve başlangıç sağlık kontrolünü otomatik çalıştırır)*.
3. Hangi teknik ayarın hattınızda en hızlı çalıştığını bilmiyorsanız üst başlık çubuğundaki **`✨ En Hafif Ayar`** / **`✨ En Hafif Ayarı Bul`** düğmesine tıklayın *(veya üstten profil + DNS seçip **`MOTORU BAŞLAT`** düğmesine basın)*. Sihirbaz **%0 hız etkili en hafif kademeden** başlayarak çalışan ilk ayarı otomatik seçer ve motoru başlatır.

> **İpucu:** Pencereyi kapattığınızda uygulama **Sistem Tepsisi (Tray)** kalkan simgesine (`VeloDPI`) küçülür; motorun aktif/beklemede olma durumuna göre simge rengi dinamik olarak değişir. Uygulama arka plandayken bile **`Ctrl + Shift + D`** küresel kısayoluyla motoru anında açıp kapatabilir, **`Ctrl + Shift + O`** ile tıklama geçiren **Oyun İçi Şeffaf Mini Bilgi Çubuğu**nu açıp kapatabilir, tepsi simgesine sağ tıklayıp canlı **CDN Ping** / **Oyun Sunucusu** durumunu görebilir veya **`◱ Basit`** (`◱ Basit Görünüm`) ile Kompakt Görünüm'e geçebilirsiniz. Tamamen çıkmak için tepsi simgesine sağ tıklayıp **`Tamamen Çıkış`** seçin.

---

## ✨ Neden Önce En Hafif Yöntem? (`%0 Hız Etkisi`)

Çoğu kullanıcıya "en sert / en agresif" DPI ayarını açmak cazip gelse de, her ISS kısıtlaması aynı düzeyde müdahale gerektirmez:

- **Gereksiz paket yükünü sıfırlar:** Yalnızca hedef sitelere dokunan **`Sadece Oyun & Ses [Seçili Siteler]`** veya **`Saf Parçalama`** yöntemleri genel internet trafiğinize müdahale etmediği ve tüm trafiği DoH proxy'e yönlendirmediği için oyun hızında ve ping/jitter değerlerinde **`%0 Hız Etkisi`** sağlar.
- **Banka, e-Devlet ve Anti-Cheat trafiğine dokunmaz:** `lists\exclude_whitelist.txt` hariç tutma listesi sayesinde Türk bankaları, `turkiye.gov.tr` (e-Devlet) ve anti-cheat/oyun başlatıcı alan adları **5 profilin tamamında** hiçbir sahte paket veya parçalama uygulanmadan doğrudan iletilir.
- **Doğru ayarı teknik terim bilmeden bulur:** "Auto-TTL", "BadSeq" veya "Port 5353" kavramlarını bilmenize gerek kalmadan **VeloDPI**, en hafiften en güçlüye doğru sırayla dener ve temiz çalışan ilk ayarda durur.

---

## 🪄 6 Kademeli En Hafif-Önce Oto-Bypass Sihirbazı (`✨ En Hafif Ayarı Bul`)

**VeloDPI v2.0.0 — Final Edition**, başlık çubuğundaki **`✨ En Hafif Ayar`**, **`4. Akıllı Kurulum & Tanı`** sekmesindeki **`✨ En Hafif Ayarı Bul (Kademeli)`** ve **Sistem Tepsisi** menüsünden tek tıkla başlatılabilen **6 kademeli progresif sihirbaz** içerir:

| Kademe | Yöntem & Profil | Hız Etkisi | DNS / DoH & QUIC | Teknik Davranış |
| :--- | :--- | :--- | :--- | :--- |
| **Kademe 1** | `Sadece Oyun & Ses [Seçili Siteler]` | **`%0 Hız Etkisi (En Hafif)`** | Seçili DNS *(QUIC açık)* | Yalnızca Roblox/Discord alan adlarına dokunur (`FilteredRobloxDiscord`); whitelist + diğer tüm siteler ham hızda kalır. |
| **Kademe 2** | `Saf Parçalama [Sahte Paketsiz]` | **`%0 Hız Etkisi (Çok Hafif)`** | Seçili DNS + QUIC→TCP | Sahte paket göndermeden Dinamik Mid-SNI / ters parçalama + pasif DPI engelleme + QUIC hızlı TCP geçişi uygular. |
| **Kademe 3** | `Akıllı Otomatik [Auto-TTL]` | **`Sıfır Takılma (Dengeli)`** | Seçili DNS + QUIC→TCP | Gelen `SYN+ACK` TTL değerinden dinamik Auto-TTL (`1-4-10`) hesaplayarak Dinamik Gerçekçi Sahte TLS + Mid-SNI parçalar. |
| **Kademe 4** | `Auto-TTL + Port 5353 DNS` | **`Dengeli (Port 5353)`** | `OpenDNS 208.67.222.222:5353` + QUIC→TCP | 53. UDP portunu yönlendiren veya zehirleyen ISS'ler için Auto-TTL motorunu alternatif **5353** DNS portuyla birleştirir. |
| **Kademe 5** | `Superonline BadSeq + 3'lü Parça` | **`Tam Güç (Katı ISS)`** | `AdGuard 94.140.14.140:5353` + QUIC→TCP | `SeqNum - 10000` BadSeq Dinamik Gerçekçi Sahte TLS paketi + 3'lü Dinamik ters TLS parçalama + eşit uzunluklu HTTP `Host` dönüşümü uygular. |
| **Kademe 6** | `Tam Kalkan [BadSeq + Şifreli DoH]` | **`Maksimum Kalkan (DoH)`** | `DoH HTTPS (1.1.1.1 + Oto-Yedek)` + QUIC→TCP | En sert ISS filtreleri için `SuperonlineBadSeq` motorunu **Çoklu Yedekli Şifreli DoH Proxy (`Cloudflare → AdGuard → Google → OpenDNS`)** ve IPv6 DNS korumasıyla eşleştirir. |

### Sihirbazın Öne Çıkan Akıllı Özellikleri
- **⚡ Erken Durdurma (`İlk geçen en hafif ayarda dur`):** Varsayılan olarak işaretlidir (`StopOnFirstPass`). 4 hedefin tamamından temiz geçen en hafif kademede taramayı durdurur, kazanan satırı vurgular; profil, DNS/DoH, QUIC, Dinamik Sahte TLS, Whitelist ve 2x Discord UDP Desync ayarlarını otomatik uygulayıp **Ağ/ISS Parmak İzi Hafızası**na kaydeder ve motoru başlatır.
- **⏹️ Anında İptal:** Tarama sürerken **`⏹️ Taramayı Durdur`** düğmesine tıkladığınızda adımlar arası bekleme olmadan anında durdurulur (`⏹️ Durduruluyor...`).
- **🧹 Doğal `DnsFlushResolverCache` Temizliği:** Her kademe öncesinde harici `ipconfig` süreci başlatmadan doğrudan Windows `dnsapi.dll` (`DnsFlushResolverCache`) ve `ServicePointManager.DnsRefreshTimeout = 0` üzerinden DNS önbelleğini sıfırlar (`finally` bloğunda zaman aşımı değeri geri yüklenir).
- **🎯 4 Canlı Paralel Test Hedefi:** `www.roblox.com`, `apis.roblox.com`, `tr.rbxcdn.com` ve `discord.com` adreslerini canlı HTTPS/TLS el sıkışmasıyla paralel doğrular.

---

## 🆕 v2.0.0 — Final Edition Yenilikleri ve Çekirdek Teknoloji

### v2.0.0 — Final Edition İle Gelen Yenilikler
- **🎭 Dinamik Gerçekçi Sahte TLS Paketleri (`DynamicFakeTls`):** Sabit tek bir sahte paket imzası yerine motor başlatılırken 8 farklı meşru alan adına (`www.microsoft.com`, `update.googleapis.com`, `cloudflare.com`, `cdn.jsdelivr.net`, `www.apple.com`, `ajax.googleapis.com`, `assets.github.com`, `www.w3.org`) ve benzersiz 32 baytlık rastgele `ClientHello Random` alanlarına sahip gerçekçi TLS 1.2 paket havuzu önceden oluşturulur. Paket döngüsünde zero-allocation `xorshift32` ile her bağlantıda farklı bir gerçekçi paket seçilerek imza tabanlı DPI engelleri aşılır (`3. Sekme` → **`Dinamik Gerçekçi Sahte Paket (Anti-DPI)`**, varsayılan açık).
- **🛡️ Banka, e-Devlet ve Anti-Cheat Hariç Tutma Listesi (`lists\exclude_whitelist.txt` + Tab 3 Whitelist Editörü):** `turkiye.gov.tr`, Türk bankaları (`ziraatbank.com.tr`, `garantibbva.com.tr`, `isbank.com.tr`, `akbank.com`, `yapikredi.com.tr`, `vakifbank.com.tr`, `halkbank.com.tr`, `enpara.com`, `papara.com`, `qnb.com.tr`, `denizbank.com`) ve anti-cheat/oyun başlatıcılar (`riotgames.com`, `playvalorant.com`, `easy.ac`, `battleye.com`, `steampowered.com`, `epicgames.com`) tüm 5 çalışma profilinde TLS SNI ve HTTP `Host` düzeyinde daha parçalama/sahte paket aşamasına gelmeden ayırt edilip dokunulmadan geçirilir (`WhitelistedBypassCount`). 3. Sekme'deki **`Filtre Listesi`** / **`Hariç Tutma (Whitelist)`** düğmeleriyle doğrudan uygulama içinden düzenlenebilir.
- **🎙️ Discord Ses (`RTC`) 2x Kısa-TTL Çoklu UDP Desync:** `50000+` hedef UDP portundaki 74 baytlık Discord IP Discovery paketleri yakalandığında, gerçek paket gönderilmeden hemen önce art arda **2 adet** 8 baytlık sıfır yüklü sahte UDP paketi (`TTL=3, IpId-1` ve `TTL=4, IpId-2`, taze checksum) enjekte edilir (`EnableDiscordMultiDesync`, varsayılan açık); katı ISS'lerde `RTC Connecting` takılmalarını çok daha kararlı çözer.
- **📉 Canlı Paket Kaybı (`% Loss`) & TCP Yeniden İletim Sayacı (`TcpRetransmissions`):** `tr.rbxcdn.com` üzerinde 3 paketli ping ölçümüyle anlık **Kayıp Yüzdesi (`% Loss`)** hesaplanır; ayrıca motor içinde zero-allocation 256 yuvalı takipçi ile 80/443 giden TCP yeniden iletimleri (`TcpRetransmissions`) 2000 ms penceresinde sayılır. Her ikisi de `CDN Ping` telemetri kartında (`DNS: ... • Kayıp: %... • Tekrar: ...`) ve Kompakt Görünüm'de canlı gösterilir.
- **◱ Kompakt (`◱ Basit Görünüm`) ↔ Gelişmiş Görünüm Geçişi:** Üst başlıktaki **`◱ Basit`** düğmesi tek tıkla uygulamayı `460x325` boyutunda sade, koyu temalı mini kontrol paneline (**Başlat/Durdur**, **`✨ En Hafif Ayarı Bul`**, aktif profil/DNS özeti, canlı Ping/Kayıp/Tekrar/Bölge kartı) dönüştürür. **`◰ Gelişmiş`** düğmesiyle 4 sekmeli tam panele geri dönülür; tercih `settings.json` ve Kayıt Defteri'nde (`CompactMode`) saklanır.
- **🪟 Tıklama Geçiren Oyun İçi Şeffaf Mini Bilgi Çubuğu (`Ctrl+Shift+O`) & Sesli Bildirim Seçeneği:** Sağ üst çalışma alanında (`260x30`) konumlanan yarı saydam yuvarlatılmış bilgi kapsülü (`WS_EX_TRANSPARENT | WS_EX_LAYERED | WS_EX_NOACTIVATE`), oyun sırasında odak çalmaz ve fare tıklamalarını doğrudan oyuna geçirerek canlı VeloDPI durumunu, pingi ve sunucu bölgesini gösterir. **`Ctrl + Shift + O`** kısayolu, 3. Sekme veya Sistem Tepsisi ile açılıp kapatılabilir. İsteğe bağlı **`Kısayol & Durum Sesli Bildirimi`** *(varsayılan kapalı)* yalnızca kısayol geçişlerinde ve otomatik yükseltmelerde hafif Windows bildirim sesi verir.
- **🤫 Tam Sessiz Oyun Modu (Roblox Ön Plandayken Arka Plan Yükünü Sıfırlar):** `Tam Sessiz Oyun Modu (Arka Plan Yükünü Sıfırla)` *(varsayılan açık)* seçeneği, Roblox penceresi ön planda aktifken ve VeloDPI odakta değilken periyodik arka plan CDN ping taramalarını ve sparkline yeniden çizimlerini otomatik durdurarak oyun sırasında mikro takılmaları sıfırlar.
- **🧠 Ağ/ISS Parmak İzi Hafızası, Sıcak DoH Önbelleği & Otomatik Üst Kademe Yükseltme (`[OTO-YÜKSELTME]`):**
  - **Ağ/ISS Parmak İzi Hafızası:** Aktif ağ geçidi/NIC bilgisi üzerinden yalnızca tek yönlü 12 haneli anonim SHA-256 parmak izi üretir (ham MAC/IP/SSID kesinlikle saklanmaz); çalışan son profil/DNS/DoH ayarını o ağ için `settings.json` (`NetworkProfiles`) içinde hatırlar ve başka Wi-Fi/ISS hattına geçildiğinde uygun profili otomatik yükler (`[AĞ HAFIZASI]`).
  - **Sıcak DoH Önbelleği (`doh_cache.txt`):** DoH modu kullanıldığında geçerli DNS önbellek kayıtlarından en fazla 32 tanesi durdurma/kapanışta `doh_cache.txt` dosyasına kaydedilir ve DoH ile sonraki başlatmada bellek içi önbelleğe (`30–300 sn` TTL) anında ısıtılır.
  - **Otomatik Üst Kademe Yükseltme (`[OTO-YÜKSELTME]`):** Bağlantı bekçisi (`Oto-Onarım`), önbellek temizliği sonrası 2 ardışık HTTPS erişim kontrolünde (~4 sn arayla) başarısızlık tespit ederse motoru kesintisiz biçimde bir üst bypass kademesine (`Sadece Oyun & Ses` → `Saf Parçalama` → `Auto-TTL` → `Superonline BadSeq` → `Superonline BadSeq + DoH Cloudflare`) yükseltir ve tepsi balonu ile bildirir.
- **📜 Roblox Son 10 Sunucu Geçmişi (`📜 Sunucu Geçmişi`) & Başlangıç Sağlık Kontrolü:**
  - **Son 10 Sunucu Geçmişi:** Bağlanılan son 10 benzersiz Roblox UDMUX oyun sunucusunu (`Saat`, `Sunucu IP:Port`, `Bölge`, `Ping`, `Durum`) bellekte tutar ve **4. Sekme**deki **`📜 Sunucu Geçmişi`** düğmesiyle tabloda listeler.
  - **Başlangıç Sağlık Kontrolü:** Uygulama açılışında arayüzü kilitlemeden artakalan `goodbyedpi` süreç/servislerini temizler, `LatencyBackup` kayıt defteri okunabilirliğini doğrular ve 1. Sekme'ye **`[SAĞLIK]`** durum mesajı düşer.

### Çekirdek DPI Motoru, Şifreli Ağ Katmanı & Tanı Araçları
- **🎲 Dinamik Mid-SNI Bölme (Anti-Parmak İzi):** TLS `ClientHello` paketlerindeki SNI alan adı orta noktasını (`sniOffset + sniLen / 2`) her bağlantıda zero-allocation `xorshift32` ile `±2` bayt rastgele kaydırarak hem 2'li hem de `Superonline BadSeq` 3'lü ters parçalamada paket boyutu parmak izi tespitini önler.
- **🔥 `Superonline / Agresif Mod [BadSeq + 3'lü Parça]`:** `SeqNum = origSeq - 10000` (`TTL=128`, ekstra TCP option baytı olmadan) `DynamicFakeTls` destekli sahte paket + **3'lü Dinamik ters parçalama** + Port 80 HTTP için **eşit bayt uzunluklu** in-place `Host` dönüşümü uygular.
- **🔐 Dahili Çoklu Yedekli Şifreli DoH Proxy & Özel DNS (`IP:Port`):** Giden UDP 53 sorgularını WinDivert düzeyinde yakalar (yerel LAN/ARPA sorgularını koruyarak); sıcak önbellek (`doh_cache.txt`, 0x20 büyük/küçük harf uyumlu) ve DNS önyüklemesi gerektirmeyen IP tabanlı **`Cloudflare` (`1.1.1.1`) → `AdGuard` (`94.140.14.140`) → `Google` (`8.8.8.8`) → `OpenDNS` (`208.67.222.222`) → `Cloudflare` (`1.0.0.1`)** HTTPS oto-failover havuzuyla kesintisiz şifreli çözümleme sunar.
- **⚡ QUIC (UDP 443) Engelleme → Hızlı TCP Geçişi & IPv6 DNS Koruması:** RFC 9000 QUIC Initial (`>= 1200` bayt) paketlerini düşürerek anında TCP/TLS 443 geçişi sağlar; çift yığınlı bağlantılarda giden IPv6 UDP/53 DNS sızıntılarını çekirdekte engeller.
- **🎮 Gelişmiş Oyun Modu v2 & Küresel Kısayollar (`Ctrl+Shift+D`, `Ctrl+Shift+O`):** `RobloxPlayerBeta` / `RobloxStudioBeta` / `Discord` / `DiscordPTB` / `DiscordCanary` süreçlerini algılayarak motoru otomatik başlatır; isteğe bağlı 15 sn kapanma sonrası otomatik durdurma sunar.
- **🛰️ Canlı Roblox UDMUX Bölge, Uzak Sunucu Uyarısı & 1-Click Tanı:** AS22697 `128.116.*.*` alt ağlarında Avrupa (**Frankfurt DE**, **Amsterdam NL**, **Londra UK**, **Varşova PL**, **Paris FR**) ve Avrupa dışı sunucuları ayırt eder; **İstanbul CDN**, **Frankfurt**, **Amsterdam**, **Londra** ve **Discord Gateway** ping/jitter ölçer, çakışmaları (`GoodbyeDPI`, `winws`, `Cloudflare WARP`, `Kaspersky`) raporlar ve geri alınabilir Windows ağ ince ayarı + **`🛡️ Defender İstisna Rehberi`** sunar.

---

## ✨ Neden VeloDPI (Süreç İçi WinDivert 2.2 x64)?

- **Windows 10 & Windows 11 Tam Uyumlu:** Windows 10 (1809–22H2 x64) ve Windows 11 ile yerleşik gelen **.NET Framework 4.x** üzerinde çalışır; ek çalışma zamanı kurulumu gerektirmez, DPI ölçekleme (%100–%150) ve karanlık başlık çubuğu ile uyumludur.
- **Tek Uygulama, Sıfır Konsol Penceresi:** `goodbyedpi.exe` veya harici toplu iş dosyaları içermez; paket yakalama, Dinamik Gerçekçi Sahte TLS havuzu, Hariç Tutma Listesi, Dinamik Mid-SNI / 3'lü ters parçalama, `BadSeq`, çoklu yedekli DoH proxy, QUIC engelleme, IPv6 DNS engelleme ve 2x Discord UDP desync doğrudan `RobloxDPITurbo.exe` içindeki `WinDivert.dll` + `WinDivert64.sys` C# P/Invoke katmanı (`src/NativeWinDivert.cs`, `src/DpiEngine.cs`) ile yürütülür.
- **Yüksek Öncelikli Zero-Allocation Döngü:** Süreç `High`, paket işleme iş parçacığı `ThreadPriority.Highest` önceliğinde ve ön-ayrılmış sabit tamponlarla çalışır (`DynamicFakeTls` havuzu, 256 yuvalı TCP yeniden iletim takipçisi ve `xorshift32` rastgeleleştirme dâhil); oyun sırasında GC kaynaklı takılma yapmaz.
- **Geçerli Checksum ile Anti-Stutter:** Donanımsal TCP/IP checksum offloading açık ağ kartlarında `--wrong-chksum` kaynaklı ~200–300 ms TCP yeniden iletim donmalarını önlemek için `WinDivertHelperCalcChecksums` ile geçerli checksum'lı sahte paket + Dinamik Mid-SNI Ters Yerel Parçalama kullanılır.

---

## 🎛️ 5 Çalışma Profili

> **Not:** `lists\exclude_whitelist.txt` içindeki banka, e-Devlet ve anti-cheat alan adları aşağıdaki **5 profilin tamamında** hiçbir sahte paket veya parçalama uygulanmadan doğrudan geçirilir.

| Profil | Teknik Davranış | Ne Zaman Kullanılır? |
| :--- | :--- | :--- |
| **`🛡️ Akıllı Otomatik Mod [Önerilen • Auto-TTL]`** *(Varsayılan)* | Gelen `SYN+ACK` TTL değerini izleyerek dinamik Auto-TTL (`1-4-10`, min. mesafe 3, bilinmiyorsa 4) ile `DynamicFakeTls` sahte paketi + Dinamik Mid-SNI Ters Parçalama uygular. | Günlük Roblox ve Discord kullanımı için en akıcı, takılmasız mod. |
| **`⚡ Saf Parçalama [En Hızlı • %0 Ek Yük]`** | Sahte paket göndermeden yalnızca Dinamik Mid-SNI / ters parçalama, pasif DPI engelleme ve DNS yönlendirme yapar. | Sahte paketlere hassas ağ kartları/modemler veya `%0` ek yük istendiğinde. |
| **`🔧 Klasik Uyumluluk Modu [TTL=5]`** | Sabit `TTL=5` geçerli checksum'lı `DynamicFakeTls` sahte paketi + Dinamik Mid-SNI Ters Parçalama uygular. | Geleneksel TTL=5 davranışının gerektiği ISS hatlarında. |
| **`🎯 Sadece Oyun & Ses [En Hafif • Seçili Siteler]`** | Yalnızca `lists/roblox_discord_only.txt` içindeki alan adlarına (whitelist hariç; SNI yoksa izin verilir) Auto-TTL + Dinamik Mid-SNI Ters Parçalama uygular. | Diğer oyunlar, Steam, banka ve genel sitelere hiç dokunulmaması istendiğinde. |
| **`🔥 Superonline / Katı ISS [Tam Güç • BadSeq]`** | `SeqNum = origSeq - 10000` (`TTL=128`) `DynamicFakeTls` sahte paketi + TLS için **3'lü Dinamik ters parçalama** + Port 80 HTTP için **eşit bayt uzunluklu** in-place `Host` değişimi uygular. | Düşük TTL'li sahte paketleri geçemeyen agresif / hat içi ISS DPI sistemlerinde (ör. Superonline). |

---

## 🖥️ Arayüz Özellikleri (4 Sekmeli Karanlık Panel + Kompakt Görünüm)

- **Üst Başlık, Kompakt Görünüm & Hızlı Sihirbaz:** **`◱ Basit`** (`◱ Basit Görünüm` ↔ **`◰ Gelişmiş`** `460x325` / `940x620+`), **`✨ En Hafif Ayar`** tek tık sihirbaz düğmesi, 5 profil ve **9 varsayılan DNS/DoH** seçicisi (*Cloudflare, Quad9, AdGuard, AdGuard 5353, OpenDNS 5353 + Cloudflare/OpenDNS/AdGuard/Google Şifreli DoH Proxy*), özel `IP:Port` DNS butonu, canlı çalışma sayacı ve **`MOTORU BAŞLAT`** denetimi.
- **4 Canlı Telemetri Kartı:** `tr.rbxcdn.com CDN Ping` *(IP, DNS, **Kayıp `% Loss`**, **TCP Tekrar `TcpRetransmissions`** ve canlı **Ping Sparkline** grafiği)*, `Parçalanan TLS (SNI)` *(ve Dinamik SNI / Whitelist durumu)*, `Yönlendirilen DNS` *(anlık `KB/s • pkt/s` hızı, canlı **Hız Sparkline** grafiği + `IPv6` / `RTC` / `QUIC` / DoH failover durumu)*, `Son Yakalanan Alan Adı` *(ve canlı Roblox UDMUX Oyun Sunucusu Bölge, Ping & Uzak Sunucu uyarısı)*.
- **1. Sekme — `1. Canlı Paket & Motor Günlüğü`:** Gerçek zamanlı olay akışı (`[SAĞLIK]`, `[AĞ HAFIZASI]`, `[OTO-YÜKSELTME]`, `[DoH-YEDEK]`, `[OTO-ONARIM]`, `[UYARI]`, `[OYUN MODU]`), **`Günlüğü Temizle`** ve **`DNS Önbelleğini Temizle & Isıt`** düğmeleri.
- **2. Sekme — `2. DNS & CDN Hız Testi`:** DNS sağlayıcılarını `www.roblox.com` ve `tr.rbxcdn.com` üzerinde canlı UDP DNS + ICMP Ping + **Jitter** ile karşılaştırır; **`⚡ Oto-Optimize`** ile en hızlı DNS'i otomatik uygular.
- **3. Sekme — `3. Alan Adı Listesi & Ayarlar`:** **`Filtre Listesi`** / **`Hariç Tutma (Whitelist)`** düzenleyici geçişi (`lists\exclude_whitelist.txt` dâhil), hazır alan adı paketleri (`Roblox+Discord`, `Sadece Roblox`, `Sadece Discord`, `Türkiye Genel`), URL ayıklayıcı **`+ Site Ekle`** ve canlı **`Ara:`** çubuğu; **Hariç Tutma Listesi (Banka / e-Devlet Koruması)**, **Dinamik Gerçekçi Sahte Paket (Anti-DPI)**, **Dinamik SNI Bölme (Anti-Parmak İzi)**, **Otomatik Bağlantı Bekçisi (Kopma Onarımı)**, **Tam Sessiz Oyun Modu (Arka Plan Yükünü Sıfırla)**, **Oyun İçi Mini Bilgi Çubuğu (Ctrl+Shift+O)**, **Kısayol & Durum Sesli Bildirimi**, **Oyun Modu: Roblox / Discord Açılınca Başlat**, **Oyun/Discord Kapanınca Motoru Otomatik Durdur**, **Windows Açılışında Otomatik Başlat** (`--autostart`), **Sistem Tepsisine Küçült**, **IPv6 DNS Sızıntı Koruması**, **Discord Ses (RTC Connecting) UDP Desteği**, **QUIC (UDP 443) Engelleme -> Hızlı TCP Geçişi**, **Windows Ağ İnce Ayarı**, **`🛡️ Defender İstisna Rehberi`** ve **`💾 Profil Dışa/İçe Aktar`**.
- **4. Sekme — `4. Akıllı Kurulum & Tanı`:** **`✨ En Hafif Ayarı Bul (Kademeli)`**, **`İlk geçen en hafif ayarda dur (Hız için önerilen)`**, 6 sütunlu canlı ilerleme tablosu, **`🔍 Bağlantı Tanısı Çalıştır`**, **`🌍 Bölge Ping Ölç`**, **`📜 Sunucu Geçmişi`** (son 10 benzersiz Roblox oyun sunucusu), **`📤 Rapor Dışa Aktar`** ve **`🔄 Güncelleme Kontrol`** araçları.
- **Oyun İçi Şeffaf Mini Bilgi Çubuğu (`Ctrl+Shift+O`) & Dinamik Sistem Tepsisi Menüsü:** Fare tıklamalarını geçiren (`WS_EX_TRANSPARENT`) sağ üst durum kapsülü, renk değiştiren tepsi kalkan simgesi, canlı **CDN Ping** / **Oyun Sunucusu** satırları, **`🔄 Motoru Hızlı Yeniden Başlat`**, **`✨ En Hafif Ayarı Otomatik Bul`**, **`Oyun İçi Mini Bilgi Çubuğu (Ctrl+Shift+O)`**, **Çalışma Profili** ve **DNS Sunucusu** alt menüleri.

---

## 🛠️ Kaynak Koddan Derleme & SHA-256 Bütünlük Doğrulaması

`RobloxDPITurbo.exe`, Windows 10/11 ile yerleşik gelen `.NET Framework 4.x x64` (`csc.exe`) derleyicisiyle harici bağımlılık olmadan deterministik biçimde derlenebilir ve `certutil` ile SHA-256 bütünlük özeti doğrulanabilir *(güncel ikili SHA-256: `544983CE69A03534B7EA5C2C96D81CBB38BEBD9A51970E78FE8F4A7154AFC49F` • `301,568` bayt)*:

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
- **Banka, e-Devlet veya başka oyunlarda (Valorant, Steam, Epic) sorun çıkarır mı?** Hayır. `lists\exclude_whitelist.txt` hariç tutma listesi varsayılan olarak etkindir ve banka, `turkiye.gov.tr` ile anti-cheat/oyun başlatıcı trafiğini hiçbir DPI müdahalesi uygulamadan olduğu gibi geçirir.
- **Aynı anda iki DPI aracı çalıştırabilir miyim?** Hayır. Birden fazla WinDivert tabanlı araç veya Cloudflare WARP çakışmaya yol açar; VeloDPI açılışta **`Başlangıç Sağlık Kontrolü`** (`[SAĞLIK]`) ile artakalan eski `GoodbyeDPI` süreç/servislerini temizler ve tanı aracı olası çakışmaları raporlar.
- **Klasörü taşırsam ne olur?** Tercihleriniz taşınabilir `settings.json` ve sıcak DoH önbelleğiniz `doh_cache.txt` içinde saklanır (`💾 Profil Dışa/İçe Aktar` ile de dışa aktarılabilir); Windows Açılışında Otomatik Başlat açıksa Ayarlar sekmesinden kapatıp yeni konumda tekrar açmanız yeterlidir.
