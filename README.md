<div align="center">

# 🛡️ RobloxDPI-Turbo

**Roblox ve Discord için sıfır takılma (Anti-Stutter), düşük pingli (Cloudflare 6 ms CDN) ve tek tıkla çalışan native 64-bit Windows DPI aracı.**

[![Platform](https://img.shields.io/badge/Platform-Windows%2010%2F11%20(x64)-0F172A?style=for-the-badge&logo=windows&logoColor=10B981)](https://github.com/SandL0J/RobloxDPI-Turbo/releases/latest)
[![Engine](https://img.shields.io/badge/Engine-In--Process%20WinDivert%202.2-1E293B?style=for-the-badge&color=3B82F6)](https://github.com/SandL0J/RobloxDPI-Turbo)
[![Release](https://img.shields.io/badge/Download-v1.0.0%20ZIP-10B981?style=for-the-badge)](https://github.com/SandL0J/RobloxDPI-Turbo/releases/latest/download/RobloxDPI-Turbo-v1.0.0-win64.zip)

**[⬇️ Doğrudan İndir (v1.0.0 — Windows x64)](https://github.com/SandL0J/RobloxDPI-Turbo/releases/latest/download/RobloxDPI-Turbo-v1.0.0-win64.zip)** &nbsp;•&nbsp; **[📦 Tüm Sürümler (Releases)](https://github.com/SandL0J/RobloxDPI-Turbo/releases)** &nbsp;•&nbsp; **[🌐 Proje Sayfası](https://sandl0j.github.io/RobloxDPI-Turbo/)**

</div>

---

## 🚀 3 Adımda Hızlı Kurulum

Harici `goodbyedpi.exe`, `.cmd` veya `.ps1` betikleriyle uğraşmanıza gerek yok. Her şey tek bir native uygulamada toplanmıştır:

1. **[RobloxDPI-Turbo-v1.0.0-win64.zip](https://github.com/SandL0J/RobloxDPI-Turbo/releases/latest/download/RobloxDPI-Turbo-v1.0.0-win64.zip)** dosyasını indirin ve masaüstünde yeni bir klasöre çıkarın.
2. **`RobloxDPITurbo.exe`** dosyasına çift tıklayın *(yönetici izni otomatik istenir)*.
3. Üstten profilinizi (varsayılan: **`Sıfır Donma Modu [Auto-TTL]`**) ve DNS'inizi (varsayılan: **`Cloudflare 1.1.1.1`**) seçip **`MOTORU BAŞLAT`** düğmesine basın.

> **İpucu:** Pencereyi kapattığınızda uygulama **Sistem Tepsisi (Tray)** kalkan simgesine küçülerek arka planda çalışmayı sürdürür. Tamamen kapatmak için sağ alttaki kalkan simgesine sağ tıklayıp **`Tamamen Çıkış`** seçin.

---

## ✨ Neden RobloxDPI-Turbo?

### 1. Süreç İçi (In-Process) WinDivert 2.2 x64 Motoru
- **Windows 10 & Windows 11 Tam Uyumlu:** Windows 10 (1809–22H2 x64) ve Windows 11 ile yerleşik gelen **.NET Framework 4.x** üzerinde çalışır; ek çalışma zamanı kurulumu gerektirmez, DPI ölçekleme (%100–%150) ve karanlık başlık çubuğu ile uyumludur.
- **Tek Uygulama, Sıfır Konsol Penceresi:** `goodbyedpi.exe` veya toplu iş dosyaları içermez; paket yakalama ve ters parçalama doğrudan `RobloxDPITurbo.exe` içindeki `WinDivert.dll` + `WinDivert64.sys` C# P/Invoke katmanı (`src/NativeWinDivert.cs`, `src/DpiEngine.cs`) ile yürütülür.
- **Yüksek Öncelikli Zero-Allocation Döngü:** Süreç `High`, paket işleme iş parçacığı `ThreadPriority.Highest` önceliğinde ve ön-ayrılmış sabit tamponlarla çalışır; oyun sırasında bellek toplama (GC) kaynaklı takılma yapmaz.
- **Otomatik Çakışma Koruması:** Motor başlatılırken arka planda unutulmuş eski bir `GoodbyeDPI` servisi veya süreci varsa otomatik olarak durdurur.

### 2. Oyun İçi Saniyelik Donma (Anti-Stutter) ve Düşük Ping Optimizasyonu
- **Geçerli Checksum ile Auto-TTL:** Donanımsal TCP/IP checksum offloading açık ağ kartlarında (ör. Realtek PCIe GbE) `--wrong-chksum` kaynaklı ~200–300 ms TCP yeniden iletim donmalarını önlemek için `WinDivertHelperCalcChecksums` ile geçerli checksum'lı Auto-TTL sahte paketi + Ters Yerel Parçalama kullanılır.
- **İstanbul CDN Yönlendirmesi & Port 5353 Alternatifi:** Rus Yandex DNS (`77.88.8.8`) yerine **Cloudflare (`1.1.1.1`)**, **Quad9 (`9.9.9.9`)**, **AdGuard (`94.140.14.140`)** veya 53. portu engelleyen ISS'ler için **AdGuard Port 5353 (`94.140.14.140:5353`)** kullanarak Roblox varlıklarını (`tr.rbxcdn.com`) doğrudan düşük pingli yakın CDN düğümlerine yönlendirir ve başlangıçta 25 Roblox/CDN alan adını önceden ısıtır.

---

## 🎛️ 4 Çalışma Profili

| Profil | Teknik Davranış | Ne Zaman Kullanılır? |
| :--- | :--- | :--- |
| **`Sıfır Donma Modu [Auto-TTL]`** *(Varsayılan)* | Gelen `SYN+ACK` TTL değerini izleyerek dinamik Auto-TTL (`1-4-10`, min. mesafe 3, bilinmiyorsa 4) ile geçerli checksum'lı sahte paket + Ters Parçalama uygular. | Günlük Roblox ve Discord kullanımı için en akıcı, takılmasız mod. |
| **`Saf Parçalama Modu [Sıfır Sahte Paket]`** | Sahte paket göndermeden yalnızca 2 bayt ters parçalama, pasif DPI engelleme ve DNS yönlendirme yapar. | Sahte paketlere hassas ağ kartları veya modem/router cihazlarında alternatif mod olarak. |
| **`Klasik Mod [TTL=5]`** | Sabit `TTL=5` geçerli checksum'lı sahte paket + Ters Parçalama uygular. | Geleneksel TTL=5 davranışının gerektiği ISS hatlarında. |
| **`Sadece Roblox & Discord Filtreli Mod`** | Yalnızca `lists/roblox_discord_only.txt` içindeki alan adlarına (ve alt alan adlarına; SNI yoksa izin verilir) Auto-TTL + Ters Parçalama uygular. | Diğer oyunlar, Steam, banka ve genel sitelere hiç dokunulmaması istendiğinde. |

---

## 🖥️ Arayüz Özellikleri

- **4 Canlı Telemetri Kartı:** `tr.rbxcdn.com CDN Ping`, `Parçalanan TLS (SNI)`, `Yönlendirilen DNS`, `Son Yakalanan Alan Adı`.
- **Canlı Paket & Motor Günlüğü:** Gerçek zamanlı olay akışı, **`Günlüğü Temizle`** ve **`DNS Önbelleğini Temizle & Isıt`** düğmeleri.
- **DNS & CDN Hız Testi:** Cloudflare (`1.1.1.1`), Quad9 (`9.9.9.9`), AdGuard (`94.140.14.140` / `5353`), Google (`8.8.8.8`) ve Yandex (`77.88.8.8`) sunucularını `www.roblox.com` ve `tr.rbxcdn.com` üzerinde canlı UDP DNS + ICMP ping ile karşılaştırır.
- **Alan Adı Listesi & Ayarlar:** `lists/roblox_discord_only.txt` dahili düzenleyicisi, **Windows Açılışında Otomatik Başlat** (`RobloxDPITurbo_AutoStart` / `--autostart`) ve **Sistem Tepsisine Küçült** ayarları.

---

## 🛠️ Kaynak Koddan Derleme (.NET Framework 4.x x64)

```cmd
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe ^
  /target:winexe /platform:x64 /optimize+ /debug- /unsafe ^
  /win32manifest:src\app.manifest /win32icon:src\app.ico ^
  /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.ServiceProcess.dll ^
  /out:RobloxDPITurbo.exe ^
  src\NativeWinDivert.cs src\DpiEngine.cs src\NetworkTools.cs src\AppIcon.cs src\MainForm.cs src\Program.cs
```

---

## ⚠️ Güvenlik ve Sık Sorulan Sorular

- **Antivirüs uyarısı (`WinDivert.dll` / `WinDivert64.sys`):** WinDivert açık kaynaklı bir ağ paket sürücüsüdür. Windows Defender yanlış alarm verirse uygulama klasörünü **Dışlamalar / İstisnalar** listesine ekleyin. Kaspersky antivirüs yazılımları sürücü düzeyinde WinDivert ile çakışabilmektedir.
- **Aynı anda iki DPI aracı çalıştırabilir miyim?** Hayır. Birden fazla WinDivert tabanlı araç çakışmaya yol açar; `RobloxDPITurbo.exe` başlatılırken eski `GoodbyeDPI` servisini/sürecini otomatik olarak kapatır.
- **Klasörü taşırsam ne olur?** Otomatik başlatma açıksa Ayarlar sekmesinden kapatıp yeni konumda tekrar açmanız yeterlidir.
