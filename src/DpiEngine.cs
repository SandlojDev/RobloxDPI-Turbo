using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.ServiceProcess;
using System.Text;
using System.Threading;

namespace RobloxDPITurbo
{
    public enum DpiMode
    {
        ZeroStutterAutoTtl = 0,
        PureFragmentation = 1,
        ClassicFixedTtl5 = 2,
        FilteredRobloxDiscord = 3,
        SuperonlineBadSeq = 4
    }

    public sealed class DpiEngineConfig
    {
        public DpiMode Mode { get; set; }
        public string DnsIpv4 { get; set; }
        public ushort DnsPort { get; set; }
        public string BlacklistFilePath { get; set; }
        public bool PrewarmDnsOnStart { get; set; }
        public bool BlockIpv6Dns { get; set; }
        public bool EnableDiscordRtcFix { get; set; }
        public bool SplitAtMidSni { get; set; }
        public bool RandomizeSniSplit { get; set; }
        public bool BlockQuicInitial { get; set; }
        public bool UseDohProxy { get; set; }
        public string DohEndpointUrl { get; set; }
        public bool EnableDohFailover { get; set; }
        public bool DynamicFakeTls { get; set; }
        public bool EnableWhitelist { get; set; }
        public string ExcludeListFilePath { get; set; }
        public bool EnableDiscordMultiDesync { get; set; }

        public DpiEngineConfig()
        {
            Mode = DpiMode.ZeroStutterAutoTtl;
            DnsIpv4 = "1.1.1.1";
            DnsPort = 53;
            BlacklistFilePath = null;
            PrewarmDnsOnStart = true;
            BlockIpv6Dns = true;
            EnableDiscordRtcFix = true;
            SplitAtMidSni = true;
            RandomizeSniSplit = true;
            BlockQuicInitial = true;
            UseDohProxy = false;
            DohEndpointUrl = "https://1.1.1.1/dns-query";
            EnableDohFailover = true;
            DynamicFakeTls = true;
            EnableWhitelist = true;
            ExcludeListFilePath = null;
            EnableDiscordMultiDesync = true;
        }
    }

    public sealed class DpiStatsSnapshot
    {
        public bool IsRunning { get; set; }
        public long TlsHandshakesFragmented { get; set; }
        public long HttpRequestsFragmented { get; set; }
        public long FakePacketsSent { get; set; }
        public long DnsQueriesRedirected { get; set; }
        public long Ipv6DnsBlocked { get; set; }
        public long DiscordVoiceDesyncs { get; set; }
        public long QuicInitialsBlocked { get; set; }
        public long TotalPacketsProcessed { get; set; }
        public long TotalBytesProcessed { get; set; }
        public long DohFailoverSwitches { get; set; }
        public long WhitelistedBypassCount { get; set; }
        public long TcpRetransmissions { get; set; }
        public string ActiveDohEndpoint { get; set; }
        public string LastSniDomain { get; set; }
        public DateTime StartTimeUtc { get; set; }
    }

    public sealed class DpiEngine : IDisposable
    {
        private const int MaxPacketSize = 65536;
        private const int FakeBufferSize = 2048;
        private const int AutoTtlA1 = 1;
        private const int AutoTtlA2 = 4;
        private const int AutoTtlMax = 10;
        private const int AutoTtlMinDistance = 3;
        private const byte AutoTtlFallback = 4;

        // Source ports registered by NetworkTools DNS benchmark so live tests bypass DNS redirection
        private static readonly bool[] BypassDnsSrcPorts = new bool[65536];

        public static void SetBypassDnsSourcePort(ushort localPort, bool bypass)
        {
            BypassDnsSrcPorts[localPort] = bypass;
        }

        private static readonly byte[] FakeHttpPayload = Encoding.ASCII.GetBytes(
            "GET / HTTP/1.1\r\n" +
            "Host: www.w3.org\r\n" +
            "User-Agent: curl/7.65.3\r\n" +
            "Accept: */*\r\n" +
            "Accept-Encoding: deflate, gzip, br\r\n" +
            "\r\n");

        private static readonly byte[] FakeTlsPayload = BuildFakeTlsClientHello("www.w3.org");

        private static readonly string[] DynamicFakeSniHosts = new string[]
        {
            "www.microsoft.com",
            "update.googleapis.com",
            "cloudflare.com",
            "cdn.jsdelivr.net",
            "www.apple.com",
            "ajax.googleapis.com",
            "assets.github.com",
            "www.w3.org"
        };

        private static readonly byte[] HttpPrefixGet = Encoding.ASCII.GetBytes("GET ");
        private static readonly byte[] HttpPrefixPost = Encoding.ASCII.GetBytes("POST ");
        private static readonly byte[] HttpPrefixHead = Encoding.ASCII.GetBytes("HEAD ");
        private static readonly byte[] HttpPrefixPut = Encoding.ASCII.GetBytes("PUT ");
        private static readonly byte[] HttpPrefixDelete = Encoding.ASCII.GetBytes("DELETE ");
        private static readonly byte[] HttpPrefixOptions = Encoding.ASCII.GetBytes("OPTIONS ");
        private static readonly byte[] HttpPrefixConnect = Encoding.ASCII.GetBytes("CONNECT ");
        private static readonly byte[] Http302V11 = Encoding.ASCII.GetBytes("HTTP/1.1 302 ");
        private static readonly byte[] Http302V10 = Encoding.ASCII.GetBytes("HTTP/1.0 302 ");
        private static readonly byte[] LocationHttpPrefix = Encoding.ASCII.GetBytes("location:");
        private static readonly byte[] HttpSchemeBytes = Encoding.ASCII.GetBytes("http://");

        public static readonly string[] DohFailoverPool = new string[]
        {
            "https://1.1.1.1/dns-query",
            "https://94.140.14.140/dns-query",
            "https://8.8.8.8/dns-query",
            "https://208.67.222.222/dns-query",
            "https://1.0.0.1/dns-query"
        };

        public static string NormalizeDohEndpointUrl(string rawUrl)
        {
            if (string.IsNullOrEmpty(rawUrl))
            {
                return "https://1.1.1.1/dns-query";
            }

            string trimmed = rawUrl.Trim();
            if (trimmed.Length == 0)
            {
                return "https://1.1.1.1/dns-query";
            }

            if (string.Equals(trimmed, "https://dns.quad9.net/dns-query", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(trimmed, "https://9.9.9.9/dns-query", StringComparison.OrdinalIgnoreCase))
            {
                return "https://208.67.222.222/dns-query";
            }
            if (string.Equals(trimmed, "https://dns.adguard-dns.com/dns-query", StringComparison.OrdinalIgnoreCase))
            {
                return "https://94.140.14.140/dns-query";
            }
            if (string.Equals(trimmed, "https://dns.google/dns-query", StringComparison.OrdinalIgnoreCase))
            {
                return "https://8.8.8.8/dns-query";
            }
            return trimmed;
        }

        private sealed class CachedDns
        {
            public readonly byte[] ResponseBytes;
            public readonly DateTime ExpiresUtc;

            public CachedDns(byte[] responseBytes, DateTime expiresUtc)
            {
                ResponseBytes = responseBytes;
                ExpiresUtc = expiresUtc;
            }
        }

        private readonly object _lifecycleLock = new object();
        private readonly object _stateLock = new object();
        private readonly object _dohSendLock = new object();
        private readonly object _dohFailoverLock = new object();
        private readonly ConcurrentDictionary<string, CachedDns> _dohCache = new ConcurrentDictionary<string, CachedDns>(StringComparer.Ordinal);
        private int _dohInFlight;

        // Single-thread owned packet tracking tables & PRNG state (no locking in packet hot path)
        private readonly uint[] _dnsOrigServerBySrcPort = new uint[65536];
        private readonly byte[] _serverTtlByClientPort = new byte[65536];
        private readonly ulong[] _retransKeys = new ulong[256];
        private readonly int[] _retransTicks = new int[256];
        private uint _rngState = 0x5EED1337u;

        // Pre-allocated buffers (zero heap allocation in steady-state packet loop)
        private readonly byte[] _packetBuffer = new byte[MaxPacketSize];
        private readonly byte[] _fakeBuffer = new byte[FakeBufferSize];
        private readonly byte[] _frag2Buffer = new byte[MaxPacketSize];

        private IntPtr _handle = NativeWinDivert.INVALID_HANDLE_VALUE;
        private Thread _workerThread;
        private volatile bool _stopRequested;
        private volatile bool _isRunning;
        private bool _disposed;

        private DpiMode _activeMode = DpiMode.ZeroStutterAutoTtl;
        private uint _targetDnsIpUint;
        private ushort _targetDnsPort = 53;
        private bool _blockIpv6Dns = true;
        private bool _enableDiscordRtcFix = true;
        private bool _splitAtMidSni = true;
        private bool _randomSplit = true;
        private bool _blockQuicInitial = true;
        private bool _useDohProxy;
        private bool _enableDohFailover = true;
        private bool _dynamicFakeTls = true;
        private bool _enableWhitelist = true;
        private bool _enableDiscordMultiDesync = true;
        private string _dohEndpointUrl = "https://1.1.1.1/dns-query";
        private volatile string _activeDohUrl = "https://1.1.1.1/dns-query";
        private volatile string _dohBootstrapHost;
        private int _lastQuicLogTick;
        private byte[][] _dynamicFakeTlsPool;
        private volatile HashSet<string> _allowedDomains;
        private volatile HashSet<string> _excludeDomains;

        public volatile bool SuppressVerbosePacketLogs;

        private long _tlsHandshakesFragmented;
        private long _httpRequestsFragmented;
        private long _fakePacketsSent;
        private long _dnsQueriesRedirected;
        private long _ipv6DnsQueriesBlocked;
        private long _discordVoiceDesyncs;
        private long _quicInitialsBlocked;
        private long _totalPacketsProcessed;
        private long _totalBytesProcessed;
        private long _dohFailoverSwitches;
        private long _whitelistedBypassCount;
        private long _tcpRetransmissions;
        private string _lastSniDomain;
        private DateTime _startTimeUtc = DateTime.MinValue;

        public DpiEngine()
        {
            _dynamicFakeTlsPool = BuildDynamicFakeTlsPool(0x5EED1337u);
        }

        public event Action<string> OnLog;
        public event Action<string> OnSniDetected;

        public bool IsRunning
        {
            get { return _isRunning; }
        }

        public static bool TestFilterCompilation(string dnsIpv4, out string error)
        {
            return TestFilterCompilation(dnsIpv4, 53, true, true, true, out error);
        }

        public static bool TestFilterCompilation(
            string dnsIpv4,
            ushort dnsPort,
            bool blockIpv6Dns,
            bool enableDiscordRtcFix,
            out string error)
        {
            return TestFilterCompilation(dnsIpv4, dnsPort, blockIpv6Dns, enableDiscordRtcFix, true, out error);
        }

        public static bool TestFilterCompilation(
            string dnsIpv4,
            ushort dnsPort,
            bool blockIpv6Dns,
            bool enableDiscordRtcFix,
            bool blockQuicInitial,
            out string error)
        {
            string filter = BuildFilterString(dnsIpv4, dnsPort, blockIpv6Dns, enableDiscordRtcFix, blockQuicInitial, out error);
            if (filter == null)
            {
                return false;
            }

            try
            {
                byte[] obj = new byte[8192];
                IntPtr errPtr;
                uint errPos;
                bool ok = NativeWinDivert.WinDivertHelperCompileFilter(
                    filter,
                    NativeWinDivert.WINDIVERT_LAYER_NETWORK,
                    obj,
                    (uint)obj.Length,
                    out errPtr,
                    out errPos);

                if (!ok)
                {
                    string errText = errPtr != IntPtr.Zero ? Marshal.PtrToStringAnsi(errPtr) : "Unknown filter compile error";
                    error = string.Format("WinDivert filtre derleme hatası (konum {0}): {1}", errPos, errText);
                    return false;
                }

                error = null;
                return true;
            }
            catch (DllNotFoundException)
            {
                error = "WinDivert.dll bulunamadı. Lütfen WinDivert.dll dosyasını uygulama klasörüne yerleştirin.";
                return false;
            }
            catch (Exception ex)
            {
                error = string.Format("Filtre doğrulama hatası: {0}", ex.Message);
                return false;
            }
        }

        public bool Start(DpiEngineConfig config, out string errorMessage)
        {
            errorMessage = null;

            lock (_lifecycleLock)
            {
                if (_disposed)
                {
                    errorMessage = "DPI motoru nesnesi kapatılmış (disposed).";
                    return false;
                }

                if (_isRunning)
                {
                    errorMessage = "DPI motoru zaten çalışıyor.";
                    return false;
                }

                DpiEngineConfig effective = config != null ? config : new DpiEngineConfig();
                string dnsStr = string.IsNullOrEmpty(effective.DnsIpv4) ? "1.1.1.1" : effective.DnsIpv4.Trim();
                ushort dnsPort = effective.DnsPort == 0 ? (ushort)53 : effective.DnsPort;

                IPAddress dnsAddr;
                if (!IPAddress.TryParse(dnsStr, out dnsAddr) || dnsAddr.AddressFamily != AddressFamily.InterNetwork)
                {
                    errorMessage = string.Format("Geçersiz DNS IPv4 adresi: {0}", dnsStr);
                    return false;
                }

                byte[] dnsBytes = dnsAddr.GetAddressBytes();
                _targetDnsIpUint = ((uint)dnsBytes[0] << 24) | ((uint)dnsBytes[1] << 16) | ((uint)dnsBytes[2] << 8) | dnsBytes[3];
                _targetDnsPort = dnsPort;
                _activeMode = effective.Mode;
                _blockIpv6Dns = effective.BlockIpv6Dns;
                _enableDiscordRtcFix = effective.EnableDiscordRtcFix;
                _splitAtMidSni = effective.SplitAtMidSni;
                _randomSplit = effective.RandomizeSniSplit;
                _blockQuicInitial = effective.BlockQuicInitial;
                _useDohProxy = effective.UseDohProxy;
                _enableDohFailover = effective.EnableDohFailover;
                _dynamicFakeTls = effective.DynamicFakeTls;
                _enableWhitelist = effective.EnableWhitelist;
                _enableDiscordMultiDesync = effective.EnableDiscordMultiDesync;
                _dohEndpointUrl = NormalizeDohEndpointUrl(effective.DohEndpointUrl);
                _activeDohUrl = _dohEndpointUrl;
                _dohBootstrapHost = null;
                _rngState = unchecked((uint)Environment.TickCount) | 1u;
                _dynamicFakeTlsPool = BuildDynamicFakeTlsPool(_rngState);

                if (_useDohProxy)
                {
                    Uri dohUri;
                    if (!Uri.TryCreate(_dohEndpointUrl, UriKind.Absolute, out dohUri) ||
                        !string.Equals(dohUri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
                    {
                        errorMessage = "Geçersiz DoH HTTPS adresi.";
                        return false;
                    }

                    PruneExpiredDohCache();
                    try
                    {
                        ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
                    }
                    catch
                    {
                    }

                    ConfigureDohServicePoint(dohUri);
                    if (_enableDohFailover)
                    {
                        for (int i = 0; i < DohFailoverPool.Length; i++)
                        {
                            Uri poolUri;
                            if (Uri.TryCreate(DohFailoverPool[i], UriKind.Absolute, out poolUri))
                            {
                                ConfigureDohServicePoint(poolUri);
                            }
                        }
                    }

                    if (dohUri.HostNameType == UriHostNameType.Dns)
                    {
                        _dohBootstrapHost = dohUri.Host.TrimEnd('.').ToLowerInvariant();
                        NetworkTools.FlushDnsCacheFast();
                        try
                        {
                            Dns.GetHostAddresses(dohUri.Host);
                        }
                        catch
                        {
                        }
                    }
                }

                // Load domain filter list if FilteredRobloxDiscord mode
                HashSet<string> domainSet = null;
                if (_activeMode == DpiMode.FilteredRobloxDiscord)
                {
                    string blacklistPath = effective.BlacklistFilePath;
                    if (string.IsNullOrEmpty(blacklistPath) || !File.Exists(blacklistPath))
                    {
                        string fallback = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "lists", "roblox_discord_only.txt");
                        if (File.Exists(fallback))
                        {
                            blacklistPath = fallback;
                        }
                    }

                    if (string.IsNullOrEmpty(blacklistPath) || !File.Exists(blacklistPath))
                    {
                        errorMessage = string.Format("Filtreli mod için alan adı listesi bulunamadı: {0}", blacklistPath ?? "(boş yol)");
                        return false;
                    }

                    string loadError;
                    domainSet = LoadDomainSet(blacklistPath, out loadError);
                    if (domainSet == null || domainSet.Count == 0)
                    {
                        errorMessage = string.IsNullOrEmpty(loadError)
                            ? "Alan adı listesi boş veya okunamadı."
                            : loadError;
                        return false;
                    }

                    RaiseLog(string.Format("[BİLGİ] Filtre listesi yüklendi ({0} alan adı): lists\\{1}", domainSet.Count, Path.GetFileName(blacklistPath)));
                }
                _allowedDomains = domainSet;

                // Load domain exclusion / whitelist (all DPI modes)
                if (_enableWhitelist)
                {
                    string excludePath = ResolveExcludeListPath(effective.ExcludeListFilePath);
                    ReloadExcludeList(excludePath);
                }
                else
                {
                    _excludeDomains = null;
                }

                // Verify WinDivert files exist next to executable/base directory
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string dllPath = Path.Combine(baseDir, "WinDivert.dll");
                string sysPath = Path.Combine(baseDir, "WinDivert64.sys");
                if (!File.Exists(dllPath) || !File.Exists(sysPath))
                {
                    errorMessage = string.Format(
                        "WinDivert sürücü dosyaları bulunamadı ({0} veya {1} eksik).",
                        dllPath,
                        sysPath);
                    return false;
                }

                // Build and pre-compile WinDivert filter
                string filterError;
                string filter = BuildFilterString(
                    dnsAddr.ToString(),
                    dnsPort,
                    _blockIpv6Dns,
                    _enableDiscordRtcFix,
                    _blockQuicInitial,
                    out filterError);
                if (filter == null)
                {
                    errorMessage = filterError;
                    return false;
                }

                if (!TestFilterCompilation(
                    dnsAddr.ToString(),
                    dnsPort,
                    _blockIpv6Dns,
                    _enableDiscordRtcFix,
                    _blockQuicInitial,
                    out filterError))
                {
                    errorMessage = filterError;
                    return false;
                }

                // Stop any legacy GoodbyeDPI service or process before opening WinDivert
                StopLegacyGoodbyeDpi();

                // Set process priority to High for zero-stutter packet forwarding
                try
                {
                    Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.High;
                }
                catch
                {
                }

                // Reset tracking arrays and counters
                Array.Clear(_dnsOrigServerBySrcPort, 0, _dnsOrigServerBySrcPort.Length);
                Array.Clear(_serverTtlByClientPort, 0, _serverTtlByClientPort.Length);
                Array.Clear(_retransKeys, 0, _retransKeys.Length);
                Array.Clear(_retransTicks, 0, _retransTicks.Length);
                ResetStats();

                // Open WinDivert handle (retry once after driver reset if stale handle/service blocks)
                IntPtr handle = IntPtr.Zero;
                int win32Err = 0;
                try
                {
                    handle = NativeWinDivert.WinDivertOpen(filter, NativeWinDivert.WINDIVERT_LAYER_NETWORK, 0, 0);
                    if (handle == IntPtr.Zero || handle == NativeWinDivert.INVALID_HANDLE_VALUE)
                    {
                        win32Err = Marshal.GetLastWin32Error();
                    }
                }
                catch (Exception ex)
                {
                    errorMessage = string.Format("WinDivertOpen çağrısı başarısız: {0}", ex.Message);
                    return false;
                }

                if (handle == IntPtr.Zero || handle == NativeWinDivert.INVALID_HANDLE_VALUE)
                {
                    TryStopDriverService("WinDivert");
                    TryStopDriverService("WinDivert14");
                    Thread.Sleep(500);

                    try
                    {
                        handle = NativeWinDivert.WinDivertOpen(filter, NativeWinDivert.WINDIVERT_LAYER_NETWORK, 0, 0);
                        if (handle == IntPtr.Zero || handle == NativeWinDivert.INVALID_HANDLE_VALUE)
                        {
                            win32Err = Marshal.GetLastWin32Error();
                        }
                    }
                    catch (Exception ex)
                    {
                        errorMessage = string.Format("WinDivertOpen çağrısı başarısız: {0}", ex.Message);
                        return false;
                    }
                }

                if (handle == IntPtr.Zero || handle == NativeWinDivert.INVALID_HANDLE_VALUE)
                {
                    errorMessage = FormatWinDivertOpenError(win32Err);
                    return false;
                }

                // Tune kernel queue parameters for bursts (safe if ignored)
                try
                {
                    NativeWinDivert.WinDivertSetParam(handle, NativeWinDivert.WINDIVERT_PARAM_QUEUE_LENGTH, 8192);
                    NativeWinDivert.WinDivertSetParam(handle, NativeWinDivert.WINDIVERT_PARAM_QUEUE_TIME, 2000);
                    NativeWinDivert.WinDivertSetParam(handle, NativeWinDivert.WINDIVERT_PARAM_QUEUE_SIZE, 8 * 1024 * 1024);
                }
                catch
                {
                }

                _handle = handle;
                _stopRequested = false;
                _isRunning = true;
                lock (_stateLock)
                {
                    _startTimeUtc = DateTime.UtcNow;
                }

                _workerThread = new Thread(PacketLoop);
                _workerThread.Name = "RobloxDPI_WinDivertLoop";
                _workerThread.IsBackground = true;
                _workerThread.Priority = ThreadPriority.Highest;
                _workerThread.Start();

                RaiseLog(string.Format(
                    "[MOTOR] Başlatıldı -> Mod: {0} | DNS: {1}:{2} | Mid-SNI: {3} | Dinamik-SNI: {4} | Sahte-TLS: {5} | Whitelist: {6} | IPv6-DNS: {7} | RTC: {8} | QUIC: {9} | DoH: {10} | DoH-Yedek: {11}",
                    _activeMode,
                    dnsAddr,
                    dnsPort,
                    _splitAtMidSni ? "Açık" : "Kapalı",
                    (_splitAtMidSni && _randomSplit) ? "Açık" : "Kapalı",
                    _dynamicFakeTls ? "Dinamik" : "Sabit",
                    _enableWhitelist ? "Açık" : "Kapalı",
                    _blockIpv6Dns ? "Engelli" : "Açık",
                    _enableDiscordRtcFix ? (_enableDiscordMultiDesync ? "2x-Desync" : "Açık") : "Kapalı",
                    _blockQuicInitial ? "Engelli" : "Açık",
                    _useDohProxy ? "Açık" : "Kapalı",
                    (_useDohProxy && _enableDohFailover) ? "Açık" : "Kapalı"));

                // Flush DNS cache so stale ISP-poisoned entries are cleared immediately (preserve bootstrap host if custom DoH hostname used)
                if (_dohBootstrapHost == null)
                {
                    NetworkTools.FlushDnsCache(RaiseLog);
                }

                if (effective.PrewarmDnsOnStart)
                {
                    NetworkTools.PrewarmRobloxDnsAsync(string.Format("{0}:{1}", dnsAddr, dnsPort), _useDohProxy, RaiseLog);
                }

                return true;
            }
        }

        public void Stop()
        {
            lock (_lifecycleLock)
            {
                if (!_isRunning && _handle == NativeWinDivert.INVALID_HANDLE_VALUE && _workerThread == null)
                {
                    return;
                }

                _stopRequested = true;

                IntPtr h = _handle;
                if (h != IntPtr.Zero && h != NativeWinDivert.INVALID_HANDLE_VALUE)
                {
                    try
                    {
                        NativeWinDivert.WinDivertShutdown(h, NativeWinDivert.WINDIVERT_SHUTDOWN_BOTH);
                    }
                    catch
                    {
                    }
                }

                Thread t = _workerThread;
                if (t != null && t.IsAlive)
                {
                    t.Join(3000);
                }
                _workerThread = null;

                _isRunning = false;
                lock (_dohSendLock)
                {
                    if (h != IntPtr.Zero && h != NativeWinDivert.INVALID_HANDLE_VALUE)
                    {
                        try
                        {
                            NativeWinDivert.WinDivertClose(h);
                        }
                        catch
                        {
                        }
                    }
                    _handle = NativeWinDivert.INVALID_HANDLE_VALUE;
                }
                PruneExpiredDohCache();

                lock (_stateLock)
                {
                    _startTimeUtc = DateTime.MinValue;
                }

                RaiseLog("[MOTOR] Durduruldu ve WinDivert tutamacı kapatıldı.");
            }
        }

        public DpiStatsSnapshot GetSnapshot()
        {
            DpiStatsSnapshot snap = new DpiStatsSnapshot();
            snap.IsRunning = _isRunning;
            snap.TlsHandshakesFragmented = Interlocked.Read(ref _tlsHandshakesFragmented);
            snap.HttpRequestsFragmented = Interlocked.Read(ref _httpRequestsFragmented);
            snap.FakePacketsSent = Interlocked.Read(ref _fakePacketsSent);
            snap.DnsQueriesRedirected = Interlocked.Read(ref _dnsQueriesRedirected);
            snap.Ipv6DnsBlocked = Interlocked.Read(ref _ipv6DnsQueriesBlocked);
            snap.DiscordVoiceDesyncs = Interlocked.Read(ref _discordVoiceDesyncs);
            snap.QuicInitialsBlocked = Interlocked.Read(ref _quicInitialsBlocked);
            snap.TotalPacketsProcessed = Interlocked.Read(ref _totalPacketsProcessed);
            snap.TotalBytesProcessed = Interlocked.Read(ref _totalBytesProcessed);
            snap.DohFailoverSwitches = Interlocked.Read(ref _dohFailoverSwitches);
            snap.WhitelistedBypassCount = Interlocked.Read(ref _whitelistedBypassCount);
            snap.TcpRetransmissions = Interlocked.Read(ref _tcpRetransmissions);
            string activeDoh = _activeDohUrl;
            snap.ActiveDohEndpoint = _useDohProxy ? (activeDoh ?? string.Empty) : string.Empty;

            lock (_stateLock)
            {
                snap.LastSniDomain = _lastSniDomain;
                snap.StartTimeUtc = _startTimeUtc;
            }
            return snap;
        }

        public void ClearDohCache()
        {
            try
            {
                _dohCache.Clear();
            }
            catch
            {
            }
        }

        private void PruneExpiredDohCache()
        {
            try
            {
                DateTime utcNow = DateTime.UtcNow;
                foreach (KeyValuePair<string, CachedDns> kv in _dohCache)
                {
                    if (kv.Value == null || kv.Value.ExpiresUtc <= utcNow)
                    {
                        CachedDns removed;
                        _dohCache.TryRemove(kv.Key, out removed);
                    }
                }
            }
            catch
            {
            }
        }

        public List<string> ExportDohCacheEntries(int maxEntries = 32)
        {
            List<string> result = new List<string>();
            if (maxEntries <= 0)
            {
                return result;
            }

            try
            {
                DateTime utcNow = DateTime.UtcNow;
                foreach (KeyValuePair<string, CachedDns> kv in _dohCache)
                {
                    if (result.Count >= maxEntries)
                    {
                        break;
                    }

                    CachedDns entry = kv.Value;
                    if (string.IsNullOrEmpty(kv.Key) ||
                        entry == null ||
                        entry.ResponseBytes == null ||
                        entry.ResponseBytes.Length < 12 ||
                        entry.ExpiresUtc <= utcNow)
                    {
                        continue;
                    }

                    if (kv.Key.IndexOf('|') >= 0 || kv.Key.IndexOf('\r') >= 0 || kv.Key.IndexOf('\n') >= 0)
                    {
                        continue;
                    }

                    result.Add(kv.Key + "|" + Convert.ToBase64String(entry.ResponseBytes));
                }
            }
            catch
            {
            }

            return result;
        }

        public int ImportDohCacheEntries(IEnumerable<string> entries, int bootTtlSeconds = 120)
        {
            if (entries == null)
            {
                return 0;
            }

            if (bootTtlSeconds < 30)
            {
                bootTtlSeconds = 30;
            }
            else if (bootTtlSeconds > 300)
            {
                bootTtlSeconds = 300;
            }

            DateTime expiresUtc = DateTime.UtcNow.AddSeconds(bootTtlSeconds);
            int imported = 0;

            foreach (string rawLine in entries)
            {
                if (string.IsNullOrEmpty(rawLine))
                {
                    continue;
                }

                string line = rawLine.Trim();
                if (line.Length == 0 || line[0] == '#')
                {
                    continue;
                }

                int sepIdx = line.IndexOf('|');
                if (sepIdx <= 0 || sepIdx + 1 >= line.Length || line.IndexOf('|', sepIdx + 1) >= 0)
                {
                    continue;
                }

                string cacheKey = line.Substring(0, sepIdx).Trim();
                string b64 = line.Substring(sepIdx + 1).Trim();
                if (string.IsNullOrEmpty(cacheKey) || cacheKey.Length > 512 || string.IsNullOrEmpty(b64))
                {
                    continue;
                }

                bool hasWhitespace = false;
                for (int i = 0; i < cacheKey.Length; i++)
                {
                    if (char.IsWhiteSpace(cacheKey[i]))
                    {
                        hasWhitespace = true;
                        break;
                    }
                }
                if (hasWhitespace)
                {
                    continue;
                }

                byte[] respBytes;
                try
                {
                    respBytes = Convert.FromBase64String(b64);
                }
                catch
                {
                    continue;
                }

                if (respBytes == null || respBytes.Length < 12 || respBytes.Length > 65500)
                {
                    continue;
                }

                string canonicalKey = BuildDnsCacheKey(respBytes);
                if (!string.IsNullOrEmpty(canonicalKey))
                {
                    cacheKey = canonicalKey;
                }

                if (_dohCache.Count >= 2047 && !_dohCache.ContainsKey(cacheKey))
                {
                    break;
                }

                _dohCache[cacheKey] = new CachedDns(respBytes, expiresUtc);
                imported++;
            }

            return imported;
        }

        public void ResetStats()
        {
            Interlocked.Exchange(ref _tlsHandshakesFragmented, 0);
            Interlocked.Exchange(ref _httpRequestsFragmented, 0);
            Interlocked.Exchange(ref _fakePacketsSent, 0);
            Interlocked.Exchange(ref _dnsQueriesRedirected, 0);
            Interlocked.Exchange(ref _ipv6DnsQueriesBlocked, 0);
            Interlocked.Exchange(ref _discordVoiceDesyncs, 0);
            Interlocked.Exchange(ref _quicInitialsBlocked, 0);
            Interlocked.Exchange(ref _totalPacketsProcessed, 0);
            Interlocked.Exchange(ref _totalBytesProcessed, 0);
            Interlocked.Exchange(ref _dohFailoverSwitches, 0);
            Interlocked.Exchange(ref _whitelistedBypassCount, 0);
            Interlocked.Exchange(ref _tcpRetransmissions, 0);

            lock (_stateLock)
            {
                _lastSniDomain = null;
                if (_isRunning)
                {
                    _startTimeUtc = DateTime.UtcNow;
                }
                else
                {
                    _startTimeUtc = DateTime.MinValue;
                }
            }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }
            Stop();
            ClearDohCache();
            _disposed = true;
        }

        private void PacketLoop()
        {
            byte[] pkt = _packetBuffer;
            byte[] fakeBuf = _fakeBuffer;
            byte[] frag2Buf = _frag2Buffer;

            uint recvLen;
            uint sentLen;
            WINDIVERT_ADDRESS addr;

            while (!_stopRequested)
            {
                bool recvOk = NativeWinDivert.WinDivertRecv(_handle, pkt, (uint)pkt.Length, out recvLen, out addr);
                if (!recvOk)
                {
                    int err = Marshal.GetLastWin32Error();
                    if (_stopRequested || err == 995 || err == 6 || err == 232)
                    {
                        break;
                    }
                    if (err == 122)
                    {
                        continue;
                    }
                    RaiseLog(string.Format("[UYARI] WinDivertRecv hatası (Win32 {0}). Döngü sonlandırılıyor.", err));
                    break;
                }

                Interlocked.Increment(ref _totalPacketsProcessed);
                Interlocked.Add(ref _totalBytesProcessed, (long)recvLen);

                if (recvLen < 1)
                {
                    continue;
                }

                int ipVersion = pkt[0] >> 4;
                if (ipVersion == 6)
                {
                    if (_blockIpv6Dns &&
                        addr.IsOutbound &&
                        IsIpv6UdpDnsPacket(pkt, recvLen))
                    {
                        Interlocked.Increment(ref _ipv6DnsQueriesBlocked);
                        continue;
                    }

                    NativeWinDivert.WinDivertSend(_handle, pkt, recvLen, out sentLen, ref addr);
                    continue;
                }

                if (recvLen < 20 || ipVersion != 4)
                {
                    NativeWinDivert.WinDivertSend(_handle, pkt, recvLen, out sentLen, ref addr);
                    continue;
                }

                int ipHdrLen = (pkt[0] & 0x0F) * 4;
                if (ipHdrLen < 20 || ipHdrLen > recvLen)
                {
                    NativeWinDivert.WinDivertSend(_handle, pkt, recvLen, out sentLen, ref addr);
                    continue;
                }

                int ipTotalLen = ReadUInt16BE(pkt, 2);
                if (ipTotalLen < ipHdrLen || ipTotalLen > recvLen)
                {
                    NativeWinDivert.WinDivertSend(_handle, pkt, recvLen, out sentLen, ref addr);
                    continue;
                }

                // Skip IPv4 fragmented packets unchanged
                ushort fragField = ReadUInt16BE(pkt, 6);
                if ((fragField & 0x3FFF) != 0)
                {
                    NativeWinDivert.WinDivertSend(_handle, pkt, recvLen, out sentLen, ref addr);
                    continue;
                }

                byte protocol = pkt[9];
                bool isOutbound = addr.IsOutbound;

                if (protocol == 17)
                {
                    HandleUdpPacket(pkt, fakeBuf, recvLen, ipHdrLen, ipTotalLen, isOutbound, ref addr);
                    continue;
                }

                if (protocol == 6)
                {
                    HandleTcpPacket(pkt, fakeBuf, frag2Buf, recvLen, ipHdrLen, ipTotalLen, isOutbound, ref addr);
                    continue;
                }

                NativeWinDivert.WinDivertSend(_handle, pkt, recvLen, out sentLen, ref addr);
            }

            _isRunning = false;
        }

        private void HandleUdpPacket(
            byte[] pkt,
            byte[] fakeBuf,
            uint recvLen,
            int ipHdrLen,
            int ipTotalLen,
            bool isOutbound,
            ref WINDIVERT_ADDRESS addr)
        {
            uint sentLen;
            if (ipTotalLen < ipHdrLen + 8)
            {
                NativeWinDivert.WinDivertSend(_handle, pkt, recvLen, out sentLen, ref addr);
                return;
            }

            ushort udpSrcPort = ReadUInt16BE(pkt, ipHdrLen);
            ushort udpDstPort = ReadUInt16BE(pkt, ipHdrLen + 2);

            if (isOutbound && udpDstPort == 53)
            {
                if (BypassDnsSrcPorts[udpSrcPort])
                {
                    NativeWinDivert.WinDivertSend(_handle, pkt, recvLen, out sentLen, ref addr);
                    return;
                }

                int dnsOffset = ipHdrLen + 8;
                int dnsLen = ipTotalLen - dnsOffset;
                if (IsLocalOrArpaDnsQuery(pkt, dnsOffset, dnsLen))
                {
                    NativeWinDivert.WinDivertSend(_handle, pkt, recvLen, out sentLen, ref addr);
                    return;
                }

                if (_useDohProxy && !IsDohBootstrapDnsQuery(pkt, dnsOffset, dnsLen, _dohBootstrapHost))
                {
                    if (dnsLen >= 12)
                    {
                        uint origSrcIp = ReadUInt32BE(pkt, 12);
                        uint origDstIp = ReadUInt32BE(pkt, 16);
                        ushort origIpId = ReadUInt16BE(pkt, 4);
                        byte[] dnsQueryCopy = new byte[dnsLen];
                        Buffer.BlockCopy(pkt, dnsOffset, dnsQueryCopy, 0, dnsLen);
                        WINDIVERT_ADDRESS capturedAddr = addr;
                        QueueDohResolution(dnsQueryCopy, origSrcIp, origDstIp, udpSrcPort, origIpId, capturedAddr);
                    }
                    return; // Drop original plaintext UDP 53 query
                }

                uint origDnsDstIp = ReadUInt32BE(pkt, 16);
                _dnsOrigServerBySrcPort[udpSrcPort] = origDnsDstIp;

                if (origDnsDstIp != _targetDnsIpUint || _targetDnsPort != 53)
                {
                    WriteUInt32BE(pkt, 16, _targetDnsIpUint);
                    if (_targetDnsPort != 53)
                    {
                        WriteUInt16BE(pkt, ipHdrLen + 2, _targetDnsPort);
                    }
                    pkt[10] = 0;
                    pkt[11] = 0;
                    pkt[ipHdrLen + 6] = 0;
                    pkt[ipHdrLen + 7] = 0;
                    addr.ClearChecksumFlags();
                    NativeWinDivert.WinDivertHelperCalcChecksums(pkt, recvLen, ref addr, 0);
                }

                NativeWinDivert.WinDivertSend(_handle, pkt, recvLen, out sentLen, ref addr);
                Interlocked.Increment(ref _dnsQueriesRedirected);
                return;
            }

            // QUIC (UDP 443) Initial packet blocking for fast TCP/TLS fallback
            if (isOutbound && _blockQuicInitial && udpDstPort == 443)
            {
                int quicOffset = ipHdrLen + 8;
                int quicLen = ipTotalLen - quicOffset;
                if (IsQuicInitialPacket(pkt, quicOffset, quicLen))
                {
                    Interlocked.Increment(ref _quicInitialsBlocked);
                    if (!SuppressVerbosePacketLogs && OnLog != null)
                    {
                        int nowQuicTick = Environment.TickCount;
                        if (unchecked((uint)(nowQuicTick - _lastQuicLogTick)) >= 1500u)
                        {
                            _lastQuicLogTick = nowQuicTick;
                            RaiseLog("[QUIC-DROP] HTTP/3 QUIC engellendi -> hızlı TCP/TLS geçişi");
                        }
                    }
                    return;
                }
            }

            // Discord Voice (RTC Connecting) UDP IP Discovery desync
            if (isOutbound && _enableDiscordRtcFix && udpDstPort >= 50000)
            {
                int udpPayloadOffset = ipHdrLen + 8;
                int udpPayloadLen = ipTotalLen - udpPayloadOffset;
                if (udpPayloadLen == 74 &&
                    pkt[udpPayloadOffset] == 0x00 &&
                    pkt[udpPayloadOffset + 1] == 0x01 &&
                    pkt[udpPayloadOffset + 2] == 0x00 &&
                    pkt[udpPayloadOffset + 3] == 0x46)
                {
                    ushort origIpId = ReadUInt16BE(pkt, 4);
                    bool sent1 = SendDiscordUdpDecoy(pkt, fakeBuf, ipHdrLen, udpPayloadOffset, origIpId, 1, 3, ref addr);
                    bool sent2 = false;
                    if (_enableDiscordMultiDesync)
                    {
                        sent2 = SendDiscordUdpDecoy(pkt, fakeBuf, ipHdrLen, udpPayloadOffset, origIpId, 2, 4, ref addr);
                    }

                    if (sent1 || sent2)
                    {
                        Interlocked.Increment(ref _discordVoiceDesyncs);
                        if (!SuppressVerbosePacketLogs && OnLog != null)
                        {
                            RaiseLog(string.Format(
                                "[DISCORD-RTC] Ses el sıkışma desync (Port: {0}, {1})",
                                udpDstPort,
                                _enableDiscordMultiDesync ? "2x TTL=3/4" : "TTL=3"));
                        }
                    }

                    NativeWinDivert.WinDivertSend(_handle, pkt, recvLen, out sentLen, ref addr);
                    return;
                }
            }

            if (!isOutbound && udpSrcPort == _targetDnsPort && !BypassDnsSrcPorts[udpDstPort])
            {
                uint srcIp = ReadUInt32BE(pkt, 12);
                if (srcIp == _targetDnsIpUint)
                {
                    uint origDstIp = _dnsOrigServerBySrcPort[udpDstPort];
                    if (origDstIp != 0 && (origDstIp != _targetDnsIpUint || _targetDnsPort != 53))
                    {
                        WriteUInt32BE(pkt, 12, origDstIp);
                        if (_targetDnsPort != 53)
                        {
                            WriteUInt16BE(pkt, ipHdrLen, 53);
                        }
                        pkt[10] = 0;
                        pkt[11] = 0;
                        pkt[ipHdrLen + 6] = 0;
                        pkt[ipHdrLen + 7] = 0;
                        addr.ClearChecksumFlags();
                        NativeWinDivert.WinDivertHelperCalcChecksums(pkt, recvLen, ref addr, 0);
                    }
                }
            }

            NativeWinDivert.WinDivertSend(_handle, pkt, recvLen, out sentLen, ref addr);
        }

        private bool SendDiscordUdpDecoy(
            byte[] pkt,
            byte[] fakeBuf,
            int ipHdrLen,
            int udpPayloadOffset,
            ushort origIpId,
            ushort ipIdDelta,
            byte ttl,
            ref WINDIVERT_ADDRESS addr)
        {
            const int decoyPayloadLen = 8;
            int decoyTotalLen = udpPayloadOffset + decoyPayloadLen;
            if (decoyTotalLen > fakeBuf.Length)
            {
                return false;
            }

            Buffer.BlockCopy(pkt, 0, fakeBuf, 0, udpPayloadOffset);
            Array.Clear(fakeBuf, udpPayloadOffset, decoyPayloadLen);

            WriteUInt16BE(fakeBuf, 2, (ushort)decoyTotalLen);
            WriteUInt16BE(fakeBuf, 4, unchecked((ushort)(origIpId - ipIdDelta)));
            fakeBuf[8] = ttl;
            fakeBuf[10] = 0;
            fakeBuf[11] = 0;
            WriteUInt16BE(fakeBuf, ipHdrLen + 4, (ushort)(8 + decoyPayloadLen));
            fakeBuf[ipHdrLen + 6] = 0;
            fakeBuf[ipHdrLen + 7] = 0;

            WINDIVERT_ADDRESS fakeAddr = addr;
            fakeAddr.IsImpostor = true;
            fakeAddr.ClearChecksumFlags();
            NativeWinDivert.WinDivertHelperCalcChecksums(fakeBuf, (uint)decoyTotalLen, ref fakeAddr, 0);

            uint sentLen;
            return NativeWinDivert.WinDivertSend(_handle, fakeBuf, (uint)decoyTotalLen, out sentLen, ref fakeAddr);
        }

        private void HandleTcpPacket(
            byte[] pkt,
            byte[] fakeBuf,
            byte[] frag2Buf,
            uint recvLen,
            int ipHdrLen,
            int ipTotalLen,
            bool isOutbound,
            ref WINDIVERT_ADDRESS addr)
        {
            uint sentLen;
            if (ipTotalLen < ipHdrLen + 20)
            {
                NativeWinDivert.WinDivertSend(_handle, pkt, recvLen, out sentLen, ref addr);
                return;
            }

            int tcpHdrLen = ((pkt[ipHdrLen + 12] >> 4) & 0x0F) * 4;
            if (tcpHdrLen < 20 || ipHdrLen + tcpHdrLen > ipTotalLen)
            {
                NativeWinDivert.WinDivertSend(_handle, pkt, recvLen, out sentLen, ref addr);
                return;
            }

            ushort tcpSrcPort = ReadUInt16BE(pkt, ipHdrLen);
            ushort tcpDstPort = ReadUInt16BE(pkt, ipHdrLen + 2);
            byte tcpFlags = pkt[ipHdrLen + 13];
            int payloadOffset = ipHdrLen + tcpHdrLen;
            int payloadLen = ipTotalLen - payloadOffset;

            // 2) Inbound SYN+ACK on port 80/443: record server TTL by client port
            if (!isOutbound && (tcpSrcPort == 80 || tcpSrcPort == 443) && (tcpFlags & 0x12) == 0x12)
            {
                _serverTtlByClientPort[tcpDstPort] = pkt[8];
                NativeWinDivert.WinDivertSend(_handle, pkt, recvLen, out sentLen, ref addr);
                return;
            }

            // 3) Inbound passive DPI HTTP 302 redirect on port 80 with ip.Id <= 15
            if (!isOutbound && tcpSrcPort == 80 && (tcpFlags & 0x10) != 0 && payloadLen > 0)
            {
                ushort ipId = ReadUInt16BE(pkt, 4);
                if (ipId <= 15 && IsPassiveDpiHttpRedirect(pkt, payloadOffset, payloadLen))
                {
                    RaiseLog(string.Format("[DPI-DROP] Pasif DPI HTTP 302 yönlendirmesi engellendi (ip.Id={0}).", ipId));
                    return; // Drop packet without re-sending
                }

                NativeWinDivert.WinDivertSend(_handle, pkt, recvLen, out sentLen, ref addr);
                return;
            }

            // 3b) Outbound TCP retransmission tracker on port 80/443 (zero-alloc 256-slot table)
            if (isOutbound && (tcpDstPort == 80 || tcpDstPort == 443) && payloadLen > 0)
            {
                uint dstIpUint = ReadUInt32BE(pkt, 16);
                uint seqNum = ReadUInt32BE(pkt, ipHdrLen + 4);
                ulong key = (((ulong)dstIpUint << 32) ^ ((ulong)tcpSrcPort << 16) ^ ((ulong)tcpDstPort << 4) ^ seqNum) | 1UL;
                int slot = (int)((key ^ (key >> 8)) & 255UL);
                int nowTick = Environment.TickCount;
                if (_retransKeys[slot] == key && unchecked((uint)(nowTick - _retransTicks[slot])) <= 2000u)
                {
                    Interlocked.Increment(ref _tcpRetransmissions);
                }
                else
                {
                    _retransKeys[slot] = key;
                    _retransTicks[slot] = nowTick;
                }
            }

            // 4) Outbound TLS ClientHello or HTTP Request on port 80/443
            if (!isOutbound || (tcpDstPort != 80 && tcpDstPort != 443) || (tcpFlags & 0x10) == 0 || payloadLen <= 2)
            {
                NativeWinDivert.WinDivertSend(_handle, pkt, recvLen, out sentLen, ref addr);
                return;
            }

            bool isTls = IsTlsClientHello(pkt, payloadOffset, payloadLen);
            bool isHttp = !isTls && IsHttpRequest(pkt, payloadOffset, payloadLen);

            if (!isTls && !isHttp)
            {
                NativeWinDivert.WinDivertSend(_handle, pkt, recvLen, out sentLen, ref addr);
                return;
            }

            int sniOffset = 0;
            int sniLen = 0;
            string domain = isTls
                ? TryExtractTlsSniWithOffset(pkt, payloadOffset, payloadLen, out sniOffset, out sniLen)
                : TryExtractHttpHost(pkt, payloadOffset, payloadLen);

            if (!string.IsNullOrEmpty(domain))
            {
                lock (_stateLock)
                {
                    _lastSniDomain = domain;
                }
                RaiseSniDetected(domain);
            }

            // Domain exclusion / whitelist: pass through untouched in ALL modes before any fake/fragmentation
            if (_enableWhitelist && !string.IsNullOrEmpty(domain) && IsDomainExcluded(domain))
            {
                NativeWinDivert.WinDivertSend(_handle, pkt, recvLen, out sentLen, ref addr);
                Interlocked.Increment(ref _whitelistedBypassCount);
                return;
            }

            // FilteredRobloxDiscord mode: only circumvent matching domains (or absent SNI per --allow-no-sni)
            if (_activeMode == DpiMode.FilteredRobloxDiscord && !string.IsNullOrEmpty(domain))
            {
                if (!IsDomainMatched(domain, _allowedDomains))
                {
                    NativeWinDivert.WinDivertSend(_handle, pkt, recvLen, out sentLen, ref addr);
                    return;
                }
            }

            // Equal-length HTTP Host tampering in SuperonlineBadSeq mode (no byte insertion/deletion)
            if (_activeMode == DpiMode.SuperonlineBadSeq && isHttp)
            {
                TamperHttpHostInPlace(pkt, payloadOffset, payloadLen);
            }

            // Send fake packet if active mode enables fake injection
            byte fakeTtlUsed = 0;
            bool usedBadSeq = false;
            if (_activeMode == DpiMode.SuperonlineBadSeq)
            {
                SendFakePacket(pkt, fakeBuf, ipHdrLen, tcpHdrLen, isTls, 128, true, ref addr);
                fakeTtlUsed = 128;
                usedBadSeq = true;
            }
            else if (_activeMode != DpiMode.PureFragmentation)
            {
                byte fakeTtl = 0;
                if (_activeMode == DpiMode.ClassicFixedTtl5)
                {
                    fakeTtl = 5;
                }
                else
                {
                    byte recordedServerTtl = _serverTtlByClientPort[tcpSrcPort];
                    fakeTtl = ComputeAutoTtl(recordedServerTtl);
                }

                if (fakeTtl > 0)
                {
                    SendFakePacket(pkt, fakeBuf, ipHdrLen, tcpHdrLen, isTls, fakeTtl, false, ref addr);
                    fakeTtlUsed = fakeTtl;
                }
            }

            int hdrTotalLen = ipHdrLen + tcpHdrLen;
            ushort origIpId = ReadUInt16BE(pkt, 4);
            uint origSeq = ReadUInt32BE(pkt, ipHdrLen + 4);

            // SuperonlineBadSeq 3-way reverse multi-split on TLS ClientHello (payloadLen > 10)
            if (_activeMode == DpiMode.SuperonlineBadSeq && isTls && payloadLen > 10)
            {
                int split1 = 2;
                int split2;
                if (_splitAtMidSni && sniOffset > 2 && sniLen > 2)
                {
                    int delta = (_randomSplit && sniLen >= 6) ? NextSplitJitter(-2, 2) : 0;
                    split2 = ComputeMidSniSplitPos(sniOffset, sniLen, payloadLen, delta, split1 + 2, payloadLen - 2);
                }
                else
                {
                    split2 = Math.Min(payloadLen / 2, payloadLen - 2);
                }
                if (split2 <= split1 + 1)
                {
                    split2 = Math.Min(payloadLen - 2, split1 + 2);
                }

                int frag3PayloadLen = payloadLen - split2;
                int frag2PayloadLen = split2 - split1;
                int frag3TotalLen = hdrTotalLen + frag3PayloadLen;
                int frag2TotalLen = hdrTotalLen + frag2PayloadLen;
                int frag1TotalLen = hdrTotalLen + split1;

                // Fragment 3 (split2 .. end)
                Buffer.BlockCopy(pkt, 0, frag2Buf, 0, hdrTotalLen);
                Buffer.BlockCopy(pkt, payloadOffset + split2, frag2Buf, hdrTotalLen, frag3PayloadLen);
                WriteUInt16BE(frag2Buf, 2, (ushort)frag3TotalLen);
                WriteUInt16BE(frag2Buf, 4, unchecked((ushort)(origIpId + 2)));
                WriteUInt32BE(frag2Buf, ipHdrLen + 4, unchecked(origSeq + (uint)split2));
                frag2Buf[10] = 0;
                frag2Buf[11] = 0;
                frag2Buf[ipHdrLen + 16] = 0;
                frag2Buf[ipHdrLen + 17] = 0;

                WINDIVERT_ADDRESS addr3 = addr;
                addr3.ClearChecksumFlags();
                NativeWinDivert.WinDivertHelperCalcChecksums(frag2Buf, (uint)frag3TotalLen, ref addr3, 0);
                NativeWinDivert.WinDivertSend(_handle, frag2Buf, (uint)frag3TotalLen, out sentLen, ref addr3);

                // Fragment 2 (split1 .. split2; clear FIN/PSH)
                Buffer.BlockCopy(pkt, 0, frag2Buf, 0, hdrTotalLen);
                Buffer.BlockCopy(pkt, payloadOffset + split1, frag2Buf, hdrTotalLen, frag2PayloadLen);
                WriteUInt16BE(frag2Buf, 2, (ushort)frag2TotalLen);
                WriteUInt16BE(frag2Buf, 4, unchecked((ushort)(origIpId + 1)));
                WriteUInt32BE(frag2Buf, ipHdrLen + 4, unchecked(origSeq + (uint)split1));
                frag2Buf[ipHdrLen + 13] = (byte)(frag2Buf[ipHdrLen + 13] & ~0x09);
                frag2Buf[10] = 0;
                frag2Buf[11] = 0;
                frag2Buf[ipHdrLen + 16] = 0;
                frag2Buf[ipHdrLen + 17] = 0;

                WINDIVERT_ADDRESS addr2 = addr;
                addr2.ClearChecksumFlags();
                NativeWinDivert.WinDivertHelperCalcChecksums(frag2Buf, (uint)frag2TotalLen, ref addr2, 0);
                NativeWinDivert.WinDivertSend(_handle, frag2Buf, (uint)frag2TotalLen, out sentLen, ref addr2);

                // Fragment 1 in place (0 .. split1; clear FIN/PSH)
                WriteUInt16BE(pkt, 2, (ushort)frag1TotalLen);
                pkt[ipHdrLen + 13] = (byte)(pkt[ipHdrLen + 13] & ~0x09);
                pkt[10] = 0;
                pkt[11] = 0;
                pkt[ipHdrLen + 16] = 0;
                pkt[ipHdrLen + 17] = 0;

                WINDIVERT_ADDRESS addr1 = addr;
                addr1.ClearChecksumFlags();
                NativeWinDivert.WinDivertHelperCalcChecksums(pkt, (uint)frag1TotalLen, ref addr1, 0);
                NativeWinDivert.WinDivertSend(_handle, pkt, (uint)frag1TotalLen, out sentLen, ref addr1);

                Interlocked.Increment(ref _tlsHandshakesFragmented);

                if (!SuppressVerbosePacketLogs && OnLog != null)
                {
                    string targetLabel3 = string.IsNullOrEmpty(domain) ? "(SNI yok)" : domain;
                    RaiseLog(string.Format(
                        "[TLS-SNI] {0} -> 3'lü Ters Parça ({1}+{2}+{3}B) + BadSeq(TTL=128)",
                        targetLabel3,
                        split1,
                        frag2PayloadLen,
                        frag3PayloadLen));
                }
                return;
            }

            // Reverse Native Fragmentation: split at Mid-SNI when enabled and valid, otherwise offset 2; send Fragment 2 FIRST, Fragment 1 SECOND
            int splitPos = 2;
            if (isTls && _splitAtMidSni && sniOffset > 2 && sniLen > 2 && payloadLen > 4)
            {
                int delta = (_randomSplit && sniLen >= 6) ? NextSplitJitter(-2, 2) : 0;
                splitPos = ComputeMidSniSplitPos(sniOffset, sniLen, payloadLen, delta, 2, payloadLen - 2);
            }

            int frag2SinglePayloadLen = payloadLen - splitPos;
            int frag2SingleTotalLen = hdrTotalLen + frag2SinglePayloadLen;
            int frag1SingleTotalLen = hdrTotalLen + splitPos;

            // Build Fragment 2 (remaining bytes, SeqNum = origSeq + splitPos)
            Buffer.BlockCopy(pkt, 0, frag2Buf, 0, hdrTotalLen);
            Buffer.BlockCopy(pkt, payloadOffset + splitPos, frag2Buf, hdrTotalLen, frag2SinglePayloadLen);
            WriteUInt16BE(frag2Buf, 2, (ushort)frag2SingleTotalLen);
            WriteUInt16BE(frag2Buf, 4, unchecked((ushort)(origIpId + 1)));
            WriteUInt32BE(frag2Buf, ipHdrLen + 4, unchecked(origSeq + (uint)splitPos));
            frag2Buf[10] = 0;
            frag2Buf[11] = 0;
            frag2Buf[ipHdrLen + 16] = 0;
            frag2Buf[ipHdrLen + 17] = 0;

            WINDIVERT_ADDRESS addr2Single = addr;
            addr2Single.ClearChecksumFlags();
            NativeWinDivert.WinDivertHelperCalcChecksums(frag2Buf, (uint)frag2SingleTotalLen, ref addr2Single, 0);
            NativeWinDivert.WinDivertSend(_handle, frag2Buf, (uint)frag2SingleTotalLen, out sentLen, ref addr2Single);

            // Build Fragment 1 in place (first splitPos bytes, SeqNum = origSeq; clear FIN/PSH on leading slice)
            WriteUInt16BE(pkt, 2, (ushort)frag1SingleTotalLen);
            pkt[ipHdrLen + 13] = (byte)(pkt[ipHdrLen + 13] & ~0x09);
            pkt[10] = 0;
            pkt[11] = 0;
            pkt[ipHdrLen + 16] = 0;
            pkt[ipHdrLen + 17] = 0;

            WINDIVERT_ADDRESS addr1Single = addr;
            addr1Single.ClearChecksumFlags();
            NativeWinDivert.WinDivertHelperCalcChecksums(pkt, (uint)frag1SingleTotalLen, ref addr1Single, 0);
            NativeWinDivert.WinDivertSend(_handle, pkt, (uint)frag1SingleTotalLen, out sentLen, ref addr1Single);

            if (isTls)
            {
                Interlocked.Increment(ref _tlsHandshakesFragmented);
            }
            else
            {
                Interlocked.Increment(ref _httpRequestsFragmented);
            }

            if (!SuppressVerbosePacketLogs && OnLog != null)
            {
                string targetLabel = string.IsNullOrEmpty(domain) ? "(SNI yok)" : domain;
                if (usedBadSeq)
                {
                    RaiseLog(string.Format(
                        "[{0}] {1} -> Ters Parça ({2}+{3}B) + BadSeq(TTL=128)",
                        isTls ? "TLS-SNI" : "HTTP",
                        targetLabel,
                        splitPos,
                        frag2SinglePayloadLen));
                }
                else if (fakeTtlUsed > 0)
                {
                    RaiseLog(string.Format(
                        "[{0}] {1} -> Ters Parça ({2}+{3}B) + Sahte (TTL={4})",
                        isTls ? "TLS-SNI" : "HTTP",
                        targetLabel,
                        splitPos,
                        frag2SinglePayloadLen,
                        fakeTtlUsed));
                }
                else
                {
                    RaiseLog(string.Format(
                        "[{0}] {1} -> Ters Parça ({2}+{3}B)",
                        isTls ? "TLS-SNI" : "HTTP",
                        targetLabel,
                        splitPos,
                        frag2SinglePayloadLen));
                }
            }
        }

        private void SendFakePacket(
            byte[] origPkt,
            byte[] fakeBuf,
            int ipHdrLen,
            int tcpHdrLen,
            bool isTls,
            byte fakeTtl,
            bool useBadSeq,
            ref WINDIVERT_ADDRESS origAddr)
        {
            byte[] payload;
            if (isTls)
            {
                if (_dynamicFakeTls && _dynamicFakeTlsPool != null && _dynamicFakeTlsPool.Length > 0)
                {
                    uint r = NextXorshift32();
                    payload = _dynamicFakeTlsPool[r % (uint)_dynamicFakeTlsPool.Length];
                }
                else
                {
                    payload = FakeTlsPayload;
                }
            }
            else
            {
                payload = FakeHttpPayload;
            }
            int hdrTotalLen = ipHdrLen + tcpHdrLen;
            int totalLen = hdrTotalLen + payload.Length;
            if (totalLen > fakeBuf.Length)
            {
                return;
            }

            Buffer.BlockCopy(origPkt, 0, fakeBuf, 0, hdrTotalLen);
            Buffer.BlockCopy(payload, 0, fakeBuf, hdrTotalLen, payload.Length);

            ushort origIpId = ReadUInt16BE(origPkt, 4);
            WriteUInt16BE(fakeBuf, 2, (ushort)totalLen);
            WriteUInt16BE(fakeBuf, 4, unchecked((ushort)(origIpId - 1)));
            if (useBadSeq)
            {
                uint origSeq = ReadUInt32BE(origPkt, ipHdrLen + 4);
                WriteUInt32BE(fakeBuf, ipHdrLen + 4, unchecked(origSeq - 10000u));
            }
            fakeBuf[8] = fakeTtl;
            fakeBuf[10] = 0;
            fakeBuf[11] = 0;
            fakeBuf[ipHdrLen + 16] = 0;
            fakeBuf[ipHdrLen + 17] = 0;

            WINDIVERT_ADDRESS fakeAddr = origAddr;
            fakeAddr.IsImpostor = true;
            fakeAddr.ClearChecksumFlags();
            NativeWinDivert.WinDivertHelperCalcChecksums(fakeBuf, (uint)totalLen, ref fakeAddr, 0);

            uint sentLen;
            if (NativeWinDivert.WinDivertSend(_handle, fakeBuf, (uint)totalLen, out sentLen, ref fakeAddr))
            {
                Interlocked.Increment(ref _fakePacketsSent);
            }
        }

        internal static byte ComputeAutoTtl(byte serverTtl)
        {
            // Unknown (SYN+ACK not observed): fallback TTL 4
            if (serverTtl == 0)
            {
                return AutoTtlFallback;
            }

            int initialTtl;
            if (serverTtl > 128)
            {
                initialTtl = 255;
            }
            else if (serverTtl > 64)
            {
                initialTtl = 128;
            }
            else
            {
                initialTtl = 64;
            }

            int distance = initialTtl - serverTtl;
            if (distance < AutoTtlMinDistance)
            {
                // Server is < 3 hops away; do not inject fake packet that could reach server
                return 0;
            }

            int decrement;
            if (distance <= 4)
            {
                decrement = AutoTtlA1; // 1
            }
            else if (distance <= 6)
            {
                decrement = 2;
            }
            else if (distance <= 9)
            {
                decrement = 3;
            }
            else
            {
                decrement = AutoTtlA2; // 4
            }

            int fakeTtl = distance - decrement;
            if (fakeTtl < 2)
            {
                fakeTtl = 2;
            }
            if (fakeTtl > AutoTtlMax)
            {
                fakeTtl = AutoTtlMax;
            }

            return (byte)fakeTtl;
        }

        private static uint Xorshift32Step(ref uint state)
        {
            uint x = state;
            if (x == 0u)
            {
                x = 0x5EED1337u;
            }
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            state = x;
            return x;
        }

        private uint NextXorshift32()
        {
            return Xorshift32Step(ref _rngState);
        }

        private int NextSplitJitter(int minDelta, int maxDelta)
        {
            if (maxDelta <= minDelta)
            {
                return minDelta;
            }

            uint x = NextXorshift32();
            ulong span = (ulong)((long)maxDelta - (long)minDelta + 1L);
            return (int)((long)minDelta + (long)(x % span));
        }

        public static int ComputeMidSniSplitPos(int sniOffset, int sniLen, int payloadLen, int delta, int minPos, int maxPos)
        {
            int effectiveMin = minPos < 1 ? 1 : minPos;
            int payloadLimit = payloadLen > 2 ? payloadLen - 2 : (payloadLen > 1 ? payloadLen - 1 : 1);
            int effectiveMax = maxPos < payloadLimit ? maxPos : payloadLimit;
            if (effectiveMax < effectiveMin)
            {
                effectiveMax = effectiveMin;
            }

            int pos = sniOffset + (sniLen / 2) + delta;

            int sniMin = sniOffset + 1;
            int sniMax = sniOffset + sniLen - 2;
            if (sniMax >= sniMin)
            {
                int low = effectiveMin > sniMin ? effectiveMin : sniMin;
                int high = effectiveMax < sniMax ? effectiveMax : sniMax;
                if (low <= high)
                {
                    if (pos < low)
                    {
                        return low;
                    }
                    if (pos > high)
                    {
                        return high;
                    }
                    return pos;
                }
            }

            if (pos < effectiveMin)
            {
                return effectiveMin;
            }
            if (pos > effectiveMax)
            {
                return effectiveMax;
            }
            return pos;
        }

        internal static string BuildFilterString(
            string dnsIpv4,
            ushort dnsPort,
            bool blockIpv6Dns,
            bool enableDiscordRtcFix,
            out string error)
        {
            return BuildFilterString(dnsIpv4, dnsPort, blockIpv6Dns, enableDiscordRtcFix, true, out error);
        }

        internal static string BuildFilterString(
            string dnsIpv4,
            ushort dnsPort,
            bool blockIpv6Dns,
            bool enableDiscordRtcFix,
            bool blockQuicInitial,
            out string error)
        {
            error = null;
            if (string.IsNullOrEmpty(dnsIpv4))
            {
                error = "DNS IPv4 adresi boş olamaz.";
                return null;
            }

            IPAddress parsed;
            if (!IPAddress.TryParse(dnsIpv4.Trim(), out parsed) || parsed.AddressFamily != AddressFamily.InterNetwork)
            {
                error = string.Format("Geçersiz DNS IPv4 adresi: {0}", dnsIpv4);
                return null;
            }

            if (dnsPort == 0)
            {
                dnsPort = 53;
            }

            string canonicalDns = parsed.ToString();

            const string privateDstExclusion =
                "(ip.DstAddr < 127.0.0.1 or ip.DstAddr > 127.255.255.255) and " +
                "(ip.DstAddr < 10.0.0.0 or ip.DstAddr > 10.255.255.255) and " +
                "(ip.DstAddr < 192.168.0.0 or ip.DstAddr > 192.168.255.255) and " +
                "(ip.DstAddr < 172.16.0.0 or ip.DstAddr > 172.31.255.255) and " +
                "(ip.DstAddr < 169.254.0.0 or ip.DstAddr > 169.254.255.255)";

            const string privateSrcExclusion =
                "(ip.SrcAddr < 127.0.0.1 or ip.SrcAddr > 127.255.255.255) and " +
                "(ip.SrcAddr < 10.0.0.0 or ip.SrcAddr > 10.255.255.255) and " +
                "(ip.SrcAddr < 192.168.0.0 or ip.SrcAddr > 192.168.255.255) and " +
                "(ip.SrcAddr < 172.16.0.0 or ip.SrcAddr > 172.31.255.255) and " +
                "(ip.SrcAddr < 169.254.0.0 or ip.SrcAddr > 169.254.255.255)";

            string ipv4Rules = string.Format(
                "(outbound and tcp and (tcp.DstPort == 80 or tcp.DstPort == 443) and tcp.Ack and tcp.PayloadLength > 0 and " +
                "(tcp.PayloadLength < 1200 or (tcp.PayloadLength >= 6 and tcp.Payload[0] == 0x16 and tcp.Payload[1] == 0x03 and tcp.Payload[5] == 0x01)) and {0}) or " +
                "(inbound and tcp and {1} and (((tcp.SrcPort == 80 or tcp.SrcPort == 443) and tcp.Syn and tcp.Ack) or " +
                "(tcp.SrcPort == 80 and tcp.Ack and tcp.PayloadLength > 0 and tcp.PayloadLength < 1200 and ip.Id >= 0 and ip.Id <= 15))) or " +
                "(outbound and udp and udp.DstPort == 53) or " +
                "(inbound and udp and udp.SrcPort == {2} and ip.SrcAddr == {3})",
                privateDstExclusion,
                privateSrcExclusion,
                dnsPort,
                canonicalDns);

            if (enableDiscordRtcFix)
            {
                ipv4Rules += " or (outbound and udp and udp.DstPort >= 50000 and udp.PayloadLength == 74)";
            }

            if (blockQuicInitial)
            {
                ipv4Rules += " or (outbound and udp and udp.DstPort == 443 and udp.PayloadLength >= 1200)";
            }

            if (blockIpv6Dns)
            {
                return "!impostor and !loopback and ((ip and (" + ipv4Rules + ")) or (ipv6 and outbound and udp and udp.DstPort == 53))";
            }

            return "!impostor and !loopback and ip and (" + ipv4Rules + ")";
        }

        private static bool IsTlsClientHello(byte[] pkt, int offset, int len)
        {
            return len >= 6 &&
                   pkt[offset] == 0x16 &&
                   pkt[offset + 1] == 0x03 &&
                   pkt[offset + 2] <= 0x04 &&
                   pkt[offset + 5] == 0x01;
        }

        private static bool IsHttpRequest(byte[] pkt, int offset, int len)
        {
            return StartsWithBytes(pkt, offset, len, HttpPrefixGet) ||
                   StartsWithBytes(pkt, offset, len, HttpPrefixPost) ||
                   StartsWithBytes(pkt, offset, len, HttpPrefixHead) ||
                   StartsWithBytes(pkt, offset, len, HttpPrefixPut) ||
                   StartsWithBytes(pkt, offset, len, HttpPrefixDelete) ||
                   StartsWithBytes(pkt, offset, len, HttpPrefixOptions) ||
                   StartsWithBytes(pkt, offset, len, HttpPrefixConnect);
        }

        private static bool IsPassiveDpiHttpRedirect(byte[] pkt, int offset, int len)
        {
            if (len < 20)
            {
                return false;
            }

            if (!StartsWithBytes(pkt, offset, len, Http302V11) && !StartsWithBytes(pkt, offset, len, Http302V10))
            {
                return false;
            }

            // Scan header lines for "Location: http://" (case-insensitive) without heap allocations
            int end = offset + len;
            int pos = offset;
            while (pos < end)
            {
                int lineStart = pos;
                int lineEnd = pos;
                while (lineEnd < end && pkt[lineEnd] != (byte)'\n' && pkt[lineEnd] != (byte)'\r')
                {
                    lineEnd++;
                }

                int lineLen = lineEnd - lineStart;
                if (lineLen >= LocationHttpPrefix.Length + HttpSchemeBytes.Length &&
                    StartsWithAsciiIgnoreCase(pkt, lineStart, lineLen, LocationHttpPrefix))
                {
                    int valPos = lineStart + LocationHttpPrefix.Length;
                    while (valPos < lineEnd && (pkt[valPos] == (byte)' ' || pkt[valPos] == (byte)'\t'))
                    {
                        valPos++;
                    }
                    int rem = lineEnd - valPos;
                    if (rem >= HttpSchemeBytes.Length && StartsWithAsciiIgnoreCase(pkt, valPos, rem, HttpSchemeBytes))
                    {
                        return true;
                    }
                }

                pos = lineEnd;
                while (pos < end && (pkt[pos] == (byte)'\r' || pkt[pos] == (byte)'\n'))
                {
                    pos++;
                }
            }

            return false;
        }

        internal static string TryExtractTlsSni(byte[] pkt, int payloadOffset, int payloadLen)
        {
            int sniOffset;
            int sniLen;
            return TryExtractTlsSniWithOffset(pkt, payloadOffset, payloadLen, out sniOffset, out sniLen);
        }

        internal static string TryExtractTlsSniWithOffset(
            byte[] pkt,
            int payloadOffset,
            int payloadLen,
            out int sniOffset,
            out int sniLen)
        {
            sniOffset = 0;
            sniLen = 0;

            if (pkt == null || payloadOffset < 0 || payloadLen < 6 || payloadOffset + payloadLen > pkt.Length)
            {
                return null;
            }

            if (!IsTlsClientHello(pkt, payloadOffset, payloadLen))
            {
                return null;
            }

            int payloadEnd = payloadOffset + payloadLen;
            int recordLen = ReadUInt16BE(pkt, payloadOffset + 3);
            int recordEnd = payloadOffset + 5 + recordLen;
            int end = recordEnd < payloadEnd ? recordEnd : payloadEnd;

            int pos = payloadOffset + 5;
            if (pos + 4 > end)
            {
                return null;
            }

            // Skip Handshake header (1 byte type + 3 bytes length)
            pos += 4;

            // ClientVersion (2) + Random (32)
            if (pos + 34 > end)
            {
                return null;
            }
            pos += 34;

            // SessionID
            if (pos + 1 > end)
            {
                return null;
            }
            int sidLen = pkt[pos];
            pos += 1 + sidLen;

            // CipherSuites
            if (pos + 2 > end)
            {
                return null;
            }
            int csLen = ReadUInt16BE(pkt, pos);
            pos += 2 + csLen;

            // CompressionMethods
            if (pos + 1 > end)
            {
                return null;
            }
            int compLen = pkt[pos];
            pos += 1 + compLen;

            // Extensions total length
            if (pos + 2 > end)
            {
                return null;
            }
            int extTotalLen = ReadUInt16BE(pkt, pos);
            pos += 2;

            int extEnd = pos + extTotalLen;
            if (extEnd > end)
            {
                extEnd = end;
            }

            while (pos + 4 <= extEnd)
            {
                ushort extType = ReadUInt16BE(pkt, pos);
                int extLen = ReadUInt16BE(pkt, pos + 2);
                pos += 4;

                if (pos + extLen > extEnd)
                {
                    break;
                }

                if (extType == 0x0000 && extLen >= 5)
                {
                    int listLen = ReadUInt16BE(pkt, pos);
                    int sniPos = pos + 2;
                    int sniEnd = sniPos + listLen;
                    if (sniEnd > pos + extLen)
                    {
                        sniEnd = pos + extLen;
                    }

                    while (sniPos + 3 <= sniEnd)
                    {
                        byte nameType = pkt[sniPos];
                        int nameLen = ReadUInt16BE(pkt, sniPos + 1);
                        sniPos += 3;

                        if (sniPos + nameLen > sniEnd)
                        {
                            break;
                        }

                        if (nameType == 0x00 && nameLen > 0 && nameLen <= 255)
                        {
                            sniOffset = sniPos - payloadOffset;
                            sniLen = nameLen;
                            return Encoding.ASCII.GetString(pkt, sniPos, nameLen).Trim().ToLowerInvariant();
                        }

                        sniPos += nameLen;
                    }
                }

                pos += extLen;
            }

            return null;
        }

        private static string TryExtractHttpHost(byte[] pkt, int payloadOffset, int payloadLen)
        {
            int end = payloadOffset + payloadLen;
            int pos = payloadOffset;

            // Skip request line
            while (pos < end && pkt[pos] != (byte)'\n')
            {
                pos++;
            }
            if (pos < end)
            {
                pos++;
            }

            while (pos < end)
            {
                int lineStart = pos;
                int lineEnd = pos;
                while (lineEnd < end && pkt[lineEnd] != (byte)'\r' && pkt[lineEnd] != (byte)'\n')
                {
                    lineEnd++;
                }

                int lineLen = lineEnd - lineStart;
                if (lineLen == 0)
                {
                    break;
                }

                if (lineLen > 5 &&
                    (pkt[lineStart] | 0x20) == 'h' &&
                    (pkt[lineStart + 1] | 0x20) == 'o' &&
                    (pkt[lineStart + 2] | 0x20) == 's' &&
                    (pkt[lineStart + 3] | 0x20) == 't' &&
                    pkt[lineStart + 4] == (byte)':')
                {
                    int valStart = lineStart + 5;
                    while (valStart < lineEnd && (pkt[valStart] == (byte)' ' || pkt[valStart] == (byte)'\t'))
                    {
                        valStart++;
                    }

                    int valEnd = lineEnd;
                    while (valEnd > valStart && (pkt[valEnd - 1] == (byte)' ' || pkt[valEnd - 1] == (byte)'\t'))
                    {
                        valEnd--;
                    }

                    if (valEnd > valStart)
                    {
                        string rawHost = Encoding.ASCII.GetString(pkt, valStart, valEnd - valStart);
                        if (rawHost.Length > 0 && rawHost[0] != '[')
                        {
                            int colon = rawHost.IndexOf(':');
                            if (colon > 0)
                            {
                                rawHost = rawHost.Substring(0, colon);
                            }
                        }
                        return rawHost.Trim().ToLowerInvariant();
                    }
                }

                pos = lineEnd;
                while (pos < end && (pkt[pos] == (byte)'\r' || pkt[pos] == (byte)'\n'))
                {
                    pos++;
                }
            }

            return null;
        }

        public void ReloadBlacklist(string filePath)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
            {
                return;
            }

            string loadError;
            HashSet<string> loaded = LoadDomainSet(filePath, out loadError);
            if (loaded != null && loaded.Count > 0)
            {
                _allowedDomains = loaded;
                RaiseLog(string.Format("[BİLGİ] Filtre listesi yenilendi ({0} alan adı): lists\\{1}", loaded.Count, Path.GetFileName(filePath)));
            }
            else if (!string.IsNullOrEmpty(loadError))
            {
                RaiseLog("[UYARI] " + loadError);
            }
        }

        public void ReloadExcludeList(string filePath)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
            {
                _excludeDomains = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                return;
            }

            string loadError;
            HashSet<string> loaded = LoadDomainSet(filePath, out loadError);
            if (loaded != null)
            {
                _excludeDomains = loaded;
                RaiseLog(string.Format("[BİLGİ] Hariç tutma listesi yüklendi ({0} alan adı): lists\\{1}", loaded.Count, Path.GetFileName(filePath)));
            }
            else if (!string.IsNullOrEmpty(loadError))
            {
                RaiseLog("[UYARI] " + loadError);
            }
        }

        public bool IsDomainExcluded(string domain)
        {
            HashSet<string> set = _excludeDomains;
            return DomainSetMatches(domain, set, false);
        }

        private static string ResolveExcludeListPath(string configuredPath)
        {
            if (!string.IsNullOrEmpty(configuredPath))
            {
                return configuredPath;
            }

            string baseCandidate = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "lists", "exclude_whitelist.txt");
            if (File.Exists(baseCandidate))
            {
                return baseCandidate;
            }

            string cwdCandidate = Path.Combine(Directory.GetCurrentDirectory(), "lists", "exclude_whitelist.txt");
            if (File.Exists(cwdCandidate))
            {
                return cwdCandidate;
            }

            return null;
        }

        private static HashSet<string> LoadDomainSet(string path, out string error)
        {
            error = null;
            try
            {
                HashSet<string> set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i];
                    if (string.IsNullOrEmpty(line))
                    {
                        continue;
                    }

                    int commentIdx = line.IndexOf('#');
                    if (commentIdx >= 0)
                    {
                        line = line.Substring(0, commentIdx);
                    }

                    line = line.Trim().TrimStart('*').Trim('.').ToLowerInvariant();
                    if (!string.IsNullOrEmpty(line))
                    {
                        set.Add(line);
                    }
                }
                return set;
            }
            catch (Exception ex)
            {
                error = string.Format("Alan adı listesi okunamadı: {0}", ex.Message);
                return null;
            }
        }

        private static bool IsDomainMatched(string domain, HashSet<string> allowedDomains)
        {
            return DomainSetMatches(domain, allowedDomains, true);
        }

        private static bool DomainSetMatches(string domain, HashSet<string> domainSet, bool emptyOrNullResult)
        {
            if (domainSet == null || domainSet.Count == 0 || string.IsNullOrEmpty(domain))
            {
                return emptyOrNullResult;
            }

            string normalized = domain.Trim().TrimStart('*').Trim('.');
            if (normalized.Length == 0)
            {
                return emptyOrNullResult;
            }

            if (domainSet.Contains(normalized))
            {
                return true;
            }

            int dot = normalized.IndexOf('.');
            while (dot >= 0 && dot + 1 < normalized.Length)
            {
                string parent = normalized.Substring(dot + 1);
                if (domainSet.Contains(parent))
                {
                    return true;
                }
                dot = normalized.IndexOf('.', dot + 1);
            }

            return false;
        }

        private void StopLegacyGoodbyeDpi()
        {
            try
            {
                using (ServiceController sc = new ServiceController("GoodbyeDPI"))
                {
                    ServiceControllerStatus st = sc.Status;
                    if (st != ServiceControllerStatus.Stopped && st != ServiceControllerStatus.StopPending)
                    {
                        RaiseLog("[BİLGİ] Eski GoodbyeDPI Windows servisi durduruluyor...");
                        sc.Stop();
                        sc.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(4));
                    }
                    else if (st == ServiceControllerStatus.StopPending)
                    {
                        sc.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(4));
                    }
                }
            }
            catch
            {
                // Service not installed or already stopped
            }

            try
            {
                Process[] procs = Process.GetProcessesByName("goodbyedpi");
                for (int i = 0; i < procs.Length; i++)
                {
                    Process p = procs[i];
                    try
                    {
                        RaiseLog(string.Format("[BİLGİ] Çalışan legacy goodbyedpi.exe kapatılıyor (PID: {0})...", p.Id));
                        p.Kill();
                        p.WaitForExit(3000);
                    }
                    catch
                    {
                    }
                    finally
                    {
                        p.Dispose();
                    }
                }
            }
            catch
            {
            }
        }

        private static void TryStopDriverService(string serviceName)
        {
            try
            {
                RunScSilent("stop " + serviceName);
                RunScSilent("delete " + serviceName);
            }
            catch
            {
            }
        }

        private static void RunScSilent(string arguments)
        {
            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = "sc.exe";
            psi.Arguments = arguments;
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;

            using (Process p = Process.Start(psi))
            {
                if (p != null)
                {
                    p.WaitForExit(2500);
                }
            }
        }

        private static string FormatWinDivertOpenError(int win32Err)
        {
            if (win32Err == 5)
            {
                return "Yönetici izni reddedildi veya güvenlik yazılımı (Antivirüs/Kaspersky) WinDivert64.sys sürücüsünü engelliyor (Win32 Hata 5).";
            }
            if (win32Err == 2)
            {
                return "WinDivert.dll veya WinDivert64.sys bulunamadı (Win32 Hata 2).";
            }
            if (win32Err == 577 || win32Err == 1275)
            {
                return string.Format("WinDivert64.sys sürücüsü dijital imza veya sistem politikası tarafından engellendi (Win32 Hata {0}).", win32Err);
            }
            if (win32Err == 87)
            {
                return "WinDivert filtre sözdizimi veya yüklü sürücü sürümü uyumsuz (Win32 Hata 87).";
            }
            if (win32Err == 1060 || win32Err == 1072)
            {
                return string.Format("Eski WinDivert servisi silinmeyi bekliyor (Win32 Hata {0}). Birkaç saniye sonra tekrar deneyin.", win32Err);
            }

            string sysMsg = new Win32Exception(win32Err).Message;
            return string.Format("WinDivert açılamadı (Win32 Hata {0}): {1}", win32Err, sysMsg);
        }

        private static byte[][] BuildDynamicFakeTlsPool(uint seed)
        {
            byte[][] pool = new byte[DynamicFakeSniHosts.Length][];
            uint state = seed != 0u ? seed : 0x5EED1337u;
            for (int i = 0; i < DynamicFakeSniHosts.Length; i++)
            {
                byte[] random32 = new byte[32];
                state ^= unchecked((uint)((i + 1) * 0x9E3779B9u));
                if (state == 0u)
                {
                    state = (uint)(i + 1);
                }
                for (int b = 0; b < 32; b++)
                {
                    random32[b] = (byte)(Xorshift32Step(ref state) & 0xFFu);
                }
                pool[i] = BuildFakeTlsClientHello(DynamicFakeSniHosts[i], random32);
            }
            return pool;
        }

        public static byte[] BuildFakeTlsClientHello(string sniHost)
        {
            return BuildFakeTlsClientHello(sniHost, null);
        }

        public static byte[] BuildFakeTlsClientHello(string sniHost, byte[] random32Bytes)
        {
            string effectiveHost = string.IsNullOrEmpty(sniHost) ? "www.w3.org" : sniHost.Trim();
            if (effectiveHost.Length == 0)
            {
                effectiveHost = "www.w3.org";
            }
            byte[] hostBytes = Encoding.ASCII.GetBytes(effectiveHost);

            // SNI extension (0x0000)
            int sniBodyLen = 2 + 1 + 2 + hostBytes.Length;
            List<byte> ext = new List<byte>(80);
            ext.Add(0x00); ext.Add(0x00); // type = server_name
            ext.Add((byte)(sniBodyLen >> 8)); ext.Add((byte)(sniBodyLen & 0xFF));
            int sniListLen = 1 + 2 + hostBytes.Length;
            ext.Add((byte)(sniListLen >> 8)); ext.Add((byte)(sniListLen & 0xFF));
            ext.Add(0x00); // host_name
            ext.Add((byte)(hostBytes.Length >> 8)); ext.Add((byte)(hostBytes.Length & 0xFF));
            ext.AddRange(hostBytes);

            // ec_point_formats (0x000B)
            ext.AddRange(new byte[] { 0x00, 0x0B, 0x00, 0x02, 0x01, 0x00 });
            // supported_groups (0x000A): x25519, secp256r1, secp384r1
            ext.AddRange(new byte[] { 0x00, 0x0A, 0x00, 0x08, 0x00, 0x06, 0x00, 0x1D, 0x00, 0x17, 0x00, 0x18 });
            // signature_algorithms (0x000D)
            ext.AddRange(new byte[] { 0x00, 0x0D, 0x00, 0x0A, 0x00, 0x08, 0x04, 0x03, 0x08, 0x04, 0x04, 0x01, 0x05, 0x03 });
            // supported_versions (0x002B): TLS 1.3, TLS 1.2
            ext.AddRange(new byte[] { 0x00, 0x2B, 0x00, 0x05, 0x04, 0x03, 0x04, 0x03, 0x03 });

            byte[] cipherSuites = new byte[]
            {
                0x13, 0x01, 0x13, 0x02, 0x13, 0x03,
                0xC0, 0x2B, 0xC0, 0x2F, 0xC0, 0x2C, 0xC0, 0x30,
                0xCC, 0xA9, 0xCC, 0xA8, 0x00, 0x9C, 0x00, 0x9D
            };

            List<byte> body = new List<byte>(160);
            // Client version TLS 1.2
            body.Add(0x03); body.Add(0x03);
            // 32-byte ClientHello Random (caller-supplied or deterministic fallback)
            for (int i = 0; i < 32; i++)
            {
                if (random32Bytes != null && i < random32Bytes.Length)
                {
                    body.Add(random32Bytes[i]);
                }
                else
                {
                    body.Add((byte)((i * 37 + 0x5A) & 0xFF));
                }
            }
            // Session ID length = 0
            body.Add(0x00);
            // Cipher suites
            body.Add((byte)(cipherSuites.Length >> 8));
            body.Add((byte)(cipherSuites.Length & 0xFF));
            body.AddRange(cipherSuites);
            // Compression methods: 1 method (null)
            body.Add(0x01); body.Add(0x00);
            // Extensions
            body.Add((byte)(ext.Count >> 8));
            body.Add((byte)(ext.Count & 0xFF));
            body.AddRange(ext);

            int handshakeLen = body.Count;
            int recordPayloadLen = 4 + handshakeLen;
            List<byte> packet = new List<byte>(5 + recordPayloadLen);
            // TLS Record header: Handshake (0x16), TLS 1.0 (0x03 0x01)
            packet.Add(0x16);
            packet.Add(0x03);
            packet.Add(0x01);
            packet.Add((byte)(recordPayloadLen >> 8));
            packet.Add((byte)(recordPayloadLen & 0xFF));
            // Handshake header: ClientHello (0x01), 24-bit length
            packet.Add(0x01);
            packet.Add((byte)((handshakeLen >> 16) & 0xFF));
            packet.Add((byte)((handshakeLen >> 8) & 0xFF));
            packet.Add((byte)(handshakeLen & 0xFF));
            packet.AddRange(body);

            return packet.ToArray();
        }

        private static bool StartsWithBytes(byte[] buf, int offset, int len, byte[] prefix)
        {
            if (len < prefix.Length)
            {
                return false;
            }
            for (int i = 0; i < prefix.Length; i++)
            {
                if (buf[offset + i] != prefix[i])
                {
                    return false;
                }
            }
            return true;
        }

        private static bool StartsWithAsciiIgnoreCase(byte[] buf, int offset, int len, byte[] lowerAsciiPrefix)
        {
            if (len < lowerAsciiPrefix.Length)
            {
                return false;
            }
            for (int i = 0; i < lowerAsciiPrefix.Length; i++)
            {
                byte b = buf[offset + i];
                if (b >= (byte)'A' && b <= (byte)'Z')
                {
                    b = (byte)(b | 0x20);
                }
                if (b != lowerAsciiPrefix[i])
                {
                    return false;
                }
            }
            return true;
        }

        private static ushort ReadUInt16BE(byte[] buf, int offset)
        {
            return (ushort)((buf[offset] << 8) | buf[offset + 1]);
        }

        private static void WriteUInt16BE(byte[] buf, int offset, ushort value)
        {
            buf[offset] = (byte)(value >> 8);
            buf[offset + 1] = (byte)(value & 0xFF);
        }

        private static uint ReadUInt32BE(byte[] buf, int offset)
        {
            return ((uint)buf[offset] << 24) |
                   ((uint)buf[offset + 1] << 16) |
                   ((uint)buf[offset + 2] << 8) |
                   buf[offset + 3];
        }

        private static void WriteUInt32BE(byte[] buf, int offset, uint value)
        {
            buf[offset] = (byte)(value >> 24);
            buf[offset + 1] = (byte)((value >> 16) & 0xFF);
            buf[offset + 2] = (byte)((value >> 8) & 0xFF);
            buf[offset + 3] = (byte)(value & 0xFF);
        }

        internal static bool IsQuicInitialPacket(byte[] pkt, int udpPayloadOffset, int udpPayloadLen)
        {
            if (pkt == null || udpPayloadOffset < 0 || udpPayloadLen < 1200 || udpPayloadOffset + udpPayloadLen > pkt.Length)
            {
                return false;
            }

            byte firstByte = pkt[udpPayloadOffset];
            byte headerType = (byte)(firstByte & 0xF0);
            uint quicVersion = ReadUInt32BE(pkt, udpPayloadOffset + 1);
            if (headerType == 0xC0 && (quicVersion == 0x00000001u || quicVersion == 0x6b3343cfu))
            {
                return true;
            }
            if (headerType == 0xD0 && quicVersion == 0x6b3343cfu)
            {
                return true;
            }
            return false;
        }

        internal static void TamperHttpHostInPlace(byte[] pkt, int payloadOffset, int payloadLen)
        {
            if (pkt == null || payloadOffset < 0 || payloadLen <= 6 || payloadOffset + payloadLen > pkt.Length)
            {
                return;
            }

            int end = payloadOffset + payloadLen;
            int pos = payloadOffset;

            // Skip request line
            while (pos < end && pkt[pos] != (byte)'\n')
            {
                pos++;
            }
            if (pos < end)
            {
                pos++;
            }

            while (pos < end)
            {
                int lineStart = pos;
                int lineEnd = pos;
                while (lineEnd < end && pkt[lineEnd] != (byte)'\r' && pkt[lineEnd] != (byte)'\n')
                {
                    lineEnd++;
                }

                int lineLen = lineEnd - lineStart;
                if (lineLen == 0)
                {
                    break;
                }

                if (lineLen > 5 &&
                    (pkt[lineStart] | 0x20) == 'h' &&
                    (pkt[lineStart + 1] | 0x20) == 'o' &&
                    (pkt[lineStart + 2] | 0x20) == 's' &&
                    (pkt[lineStart + 3] | 0x20) == 't' &&
                    pkt[lineStart + 4] == (byte)':')
                {
                    // Equal-length header name tampering: "Host:" -> "hoSt:"
                    pkt[lineStart] = (byte)'h';
                    pkt[lineStart + 1] = (byte)'o';
                    pkt[lineStart + 2] = (byte)'S';
                    pkt[lineStart + 3] = (byte)'t';
                    pkt[lineStart + 4] = (byte)':';

                    int valStart = lineStart + 5;
                    while (valStart < lineEnd && (pkt[valStart] == (byte)' ' || pkt[valStart] == (byte)'\t'))
                    {
                        valStart++;
                    }

                    int valEnd = lineEnd;
                    while (valEnd > valStart && (pkt[valEnd - 1] == (byte)' ' || pkt[valEnd - 1] == (byte)'\t'))
                    {
                        valEnd--;
                    }

                    if (valStart < valEnd && pkt[valStart] != (byte)'[')
                    {
                        for (int c = valStart; c < valEnd; c++)
                        {
                            if (pkt[c] == (byte)':')
                            {
                                valEnd = c;
                                break;
                            }
                        }
                    }

                    int letterIdx = 0;
                    for (int idx = valStart; idx < valEnd; idx++)
                    {
                        byte b = pkt[idx];
                        bool isLower = b >= (byte)'a' && b <= (byte)'z';
                        bool isUpper = b >= (byte)'A' && b <= (byte)'Z';
                        if (!isLower && !isUpper)
                        {
                            continue;
                        }

                        if ((letterIdx & 1) == 0)
                        {
                            pkt[idx] = (byte)(b | 0x20);
                        }
                        else
                        {
                            pkt[idx] = (byte)(b & ~0x20);
                        }
                        letterIdx++;
                    }
                    return;
                }

                pos = lineEnd;
                while (pos < end && (pkt[pos] == (byte)'\r' || pkt[pos] == (byte)'\n'))
                {
                    pos++;
                }
            }
        }

        private void QueueDohResolution(
            byte[] dnsQueryCopy,
            uint origSrcIp,
            uint origDstIp,
            ushort origSrcPort,
            ushort origIpId,
            WINDIVERT_ADDRESS capturedAddr)
        {
            if (_stopRequested || !_isRunning)
            {
                return;
            }

            if (Interlocked.Increment(ref _dohInFlight) > 64)
            {
                Interlocked.Decrement(ref _dohInFlight);
                return;
            }

            try
            {
                ThreadPool.QueueUserWorkItem(delegate
                {
                    try
                    {
                        ResolveAndInjectDohReply(dnsQueryCopy, origSrcIp, origDstIp, origSrcPort, origIpId, capturedAddr);
                    }
                    catch
                    {
                    }
                    finally
                    {
                        Interlocked.Decrement(ref _dohInFlight);
                    }
                });
            }
            catch
            {
                Interlocked.Decrement(ref _dohInFlight);
            }
        }

        private void ResolveAndInjectDohReply(
            byte[] dnsQueryCopy,
            uint origSrcIp,
            uint origDstIp,
            ushort origSrcPort,
            ushort origIpId,
            WINDIVERT_ADDRESS capturedAddr)
        {
            if (_stopRequested || !_isRunning || dnsQueryCopy == null || dnsQueryCopy.Length < 12)
            {
                return;
            }

            string cacheKey = BuildDnsCacheKey(dnsQueryCopy);
            byte[] responseBytes = null;

            if (cacheKey != null)
            {
                CachedDns cached;
                if (_dohCache.TryGetValue(cacheKey, out cached))
                {
                    if (DateTime.UtcNow < cached.ExpiresUtc)
                    {
                        responseBytes = cached.ResponseBytes;
                    }
                    else
                    {
                        CachedDns removed;
                        _dohCache.TryRemove(cacheKey, out removed);
                    }
                }
            }

            if (responseBytes == null)
            {
                string triedUrl = _activeDohUrl;
                if (string.IsNullOrEmpty(triedUrl))
                {
                    triedUrl = _dohEndpointUrl;
                }

                responseBytes = QueryDohBytes(triedUrl, dnsQueryCopy);

                if ((responseBytes == null || responseBytes.Length < 12) && _enableDohFailover)
                {
                    if (_stopRequested || !_isRunning)
                    {
                        return;
                    }

                    string latestActive = _activeDohUrl;
                    if (!string.IsNullOrEmpty(latestActive) &&
                        !string.Equals(latestActive, triedUrl, StringComparison.OrdinalIgnoreCase))
                    {
                        byte[] latestResp = QueryDohBytes(latestActive, dnsQueryCopy);
                        if (latestResp != null && latestResp.Length >= 12)
                        {
                            responseBytes = latestResp;
                        }
                        else
                        {
                            triedUrl = latestActive;
                        }
                    }

                    if (responseBytes == null || responseBytes.Length < 12)
                    {
                        for (int i = 0; i < DohFailoverPool.Length; i++)
                        {
                            if (_stopRequested || !_isRunning)
                            {
                                return;
                            }

                            string fallbackUrl = DohFailoverPool[i];
                            if (string.Equals(fallbackUrl, triedUrl, StringComparison.OrdinalIgnoreCase))
                            {
                                continue;
                            }

                            byte[] fallbackResp = QueryDohBytes(fallbackUrl, dnsQueryCopy);
                            if (fallbackResp != null && fallbackResp.Length >= 12)
                            {
                                responseBytes = fallbackResp;

                                bool switched = false;
                                lock (_dohFailoverLock)
                                {
                                    if (string.Equals(_activeDohUrl, triedUrl, StringComparison.OrdinalIgnoreCase) &&
                                        !string.Equals(_activeDohUrl, fallbackUrl, StringComparison.OrdinalIgnoreCase))
                                    {
                                        _activeDohUrl = fallbackUrl;
                                        switched = true;
                                    }
                                }

                                if (switched)
                                {
                                    Interlocked.Increment(ref _dohFailoverSwitches);
                                    RaiseLog(string.Format("[DoH-YEDEK] Birincil DoH yanıt vermedi -> Yedek DoH aktif: {0}", fallbackUrl));
                                }
                                break;
                            }
                        }
                    }
                }

                if (responseBytes == null || responseBytes.Length < 12)
                {
                    return;
                }

                if (cacheKey != null && (responseBytes[3] & 0x0F) == 0)
                {
                    if (_dohCache.Count >= 2048)
                    {
                        _dohCache.Clear();
                    }
                    int ttlSec = ExtractMinDnsTtlSeconds(responseBytes);
                    _dohCache[cacheKey] = new CachedDns(responseBytes, DateTime.UtcNow.AddSeconds(ttlSec));
                }
            }

            if (_stopRequested || !_isRunning || 28 + responseBytes.Length > 65535)
            {
                return;
            }

            int replyTotalLen = 28 + responseBytes.Length;
            byte[] replyPkt = new byte[replyTotalLen];

            // IPv4 header (20 bytes)
            replyPkt[0] = 0x45;
            replyPkt[1] = 0x00;
            WriteUInt16BE(replyPkt, 2, (ushort)replyTotalLen);
            WriteUInt16BE(replyPkt, 4, unchecked((ushort)(origIpId + 1)));
            replyPkt[6] = 0x40;
            replyPkt[7] = 0x00;
            replyPkt[8] = 64;
            replyPkt[9] = 17;
            replyPkt[10] = 0;
            replyPkt[11] = 0;
            WriteUInt32BE(replyPkt, 12, origDstIp);
            WriteUInt32BE(replyPkt, 16, origSrcIp);

            // UDP header (8 bytes)
            WriteUInt16BE(replyPkt, 20, 53);
            WriteUInt16BE(replyPkt, 22, origSrcPort);
            WriteUInt16BE(replyPkt, 24, (ushort)(8 + responseBytes.Length));
            replyPkt[26] = 0;
            replyPkt[27] = 0;

            // DNS payload with incoming query Transaction ID & 0x20 Question casing preserved
            Buffer.BlockCopy(responseBytes, 0, replyPkt, 28, responseBytes.Length);
            replyPkt[28] = dnsQueryCopy[0];
            replyPkt[29] = dnsQueryCopy[1];
            CopyQuestionCasingIfMatching(dnsQueryCopy, replyPkt, 28, responseBytes.Length);

            WINDIVERT_ADDRESS replyAddr = capturedAddr;
            replyAddr.IsOutbound = false;
            replyAddr.IsImpostor = true;
            replyAddr.ClearChecksumFlags();
            NativeWinDivert.WinDivertHelperCalcChecksums(replyPkt, (uint)replyTotalLen, ref replyAddr, 0);

            lock (_dohSendLock)
            {
                IntPtr h = _handle;
                if (_stopRequested || !_isRunning || h == IntPtr.Zero || h == NativeWinDivert.INVALID_HANDLE_VALUE)
                {
                    return;
                }

                uint sentLen;
                if (NativeWinDivert.WinDivertSend(h, replyPkt, (uint)replyTotalLen, out sentLen, ref replyAddr))
                {
                    Interlocked.Increment(ref _dnsQueriesRedirected);
                }
            }
        }

        private static void ConfigureDohServicePoint(Uri uri)
        {
            if (uri == null)
            {
                return;
            }
            try
            {
                ServicePoint sp = ServicePointManager.FindServicePoint(uri);
                sp.ConnectionLimit = 32;
                sp.Expect100Continue = false;
                sp.UseNagleAlgorithm = false;
            }
            catch
            {
            }
        }

        private static byte[] QueryDohBytes(string endpointUrl, byte[] dnsQueryBytes)
        {
            if (string.IsNullOrEmpty(endpointUrl) || dnsQueryBytes == null || dnsQueryBytes.Length == 0)
            {
                return null;
            }

            try
            {
                try
                {
                    ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
                }
                catch
                {
                }

                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(endpointUrl);
                req.Method = "POST";
                req.ContentType = "application/dns-message";
                req.Accept = "application/dns-message";
                req.Timeout = 2500;
                req.ReadWriteTimeout = 2500;
                req.KeepAlive = true;
                req.ContentLength = dnsQueryBytes.Length;

                using (Stream reqStream = req.GetRequestStream())
                {
                    reqStream.Write(dnsQueryBytes, 0, dnsQueryBytes.Length);
                }

                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                {
                    if (resp.StatusCode != HttpStatusCode.OK)
                    {
                        return null;
                    }

                    using (Stream respStream = resp.GetResponseStream())
                    {
                        if (respStream == null)
                        {
                            return null;
                        }

                        using (MemoryStream ms = new MemoryStream())
                        {
                            byte[] buf = new byte[1024];
                            int n;
                            while ((n = respStream.Read(buf, 0, buf.Length)) > 0)
                            {
                                if (ms.Length + n > 65500)
                                {
                                    return null;
                                }
                                ms.Write(buf, 0, n);
                            }
                            return ms.ToArray();
                        }
                    }
                }
            }
            catch
            {
                return null;
            }
        }

        internal static string BuildDnsCacheKey(byte[] query)
        {
            if (query == null || query.Length < 17)
            {
                return null;
            }

            if (ReadUInt16BE(query, 4) != 1)
            {
                return null;
            }

            int pos = 12;
            while (pos < query.Length)
            {
                byte labelLen = query[pos];
                if (labelLen == 0)
                {
                    pos++;
                    break;
                }
                if ((labelLen & 0xC0) != 0 || pos + 1 + labelLen > query.Length)
                {
                    return null;
                }
                pos += 1 + labelLen;
            }

            if (pos + 4 > query.Length)
            {
                return null;
            }

            int qSectionLen = (pos + 4) - 12;
            byte[] norm = new byte[qSectionLen];
            Buffer.BlockCopy(query, 12, norm, 0, qSectionLen);

            int p = 0;
            int qNameEnd = pos - 12;
            while (p < qNameEnd)
            {
                byte len = norm[p];
                if (len == 0)
                {
                    break;
                }
                p++;
                for (int c = 0; c < len && p < qNameEnd; c++, p++)
                {
                    byte ch = norm[p];
                    if (ch >= (byte)'A' && ch <= (byte)'Z')
                    {
                        norm[p] = (byte)(ch | 0x20);
                    }
                }
            }

            return Convert.ToBase64String(norm);
        }

        internal static void CopyQuestionCasingIfMatching(byte[] queryBytes, byte[] replyPkt, int dnsPayloadOffset, int dnsPayloadLen)
        {
            if (queryBytes == null || replyPkt == null || queryBytes.Length < 17 || dnsPayloadLen < 17)
            {
                return;
            }
            if (dnsPayloadOffset < 0 || dnsPayloadOffset + dnsPayloadLen > replyPkt.Length)
            {
                return;
            }
            if (ReadUInt16BE(queryBytes, 4) < 1 || ReadUInt16BE(replyPkt, dnsPayloadOffset + 4) < 1)
            {
                return;
            }

            int qPos = 12;
            int rPos = dnsPayloadOffset + 12;
            int rEnd = dnsPayloadOffset + dnsPayloadLen;

            while (qPos < queryBytes.Length && rPos < rEnd)
            {
                byte qLen = queryBytes[qPos];
                byte rLen = replyPkt[rPos];
                if (qLen != rLen)
                {
                    return;
                }
                if (qLen == 0)
                {
                    qPos++;
                    rPos++;
                    break;
                }
                if ((qLen & 0xC0) != 0 || qPos + 1 + qLen > queryBytes.Length || rPos + 1 + rLen > rEnd)
                {
                    return;
                }

                for (int i = 1; i <= qLen; i++)
                {
                    byte qb = queryBytes[qPos + i];
                    byte rb = replyPkt[rPos + i];
                    byte ql = (qb >= (byte)'A' && qb <= (byte)'Z') ? (byte)(qb | 0x20) : qb;
                    byte rl = (rb >= (byte)'A' && rb <= (byte)'Z') ? (byte)(rb | 0x20) : rb;
                    if (ql != rl)
                    {
                        return;
                    }
                }

                qPos += 1 + qLen;
                rPos += 1 + rLen;
            }

            if (qPos + 4 > queryBytes.Length || rPos + 4 > rEnd)
            {
                return;
            }

            for (int t = 0; t < 4; t++)
            {
                if (queryBytes[qPos + t] != replyPkt[rPos + t])
                {
                    return;
                }
            }

            int qNameWireLen = qPos - 12;
            if (qNameWireLen > 0)
            {
                Buffer.BlockCopy(queryBytes, 12, replyPkt, dnsPayloadOffset + 12, qNameWireLen);
            }
        }

        internal static bool IsIpv6UdpDnsPacket(byte[] pkt, uint recvLen)
        {
            if (pkt == null || recvLen < 48 || (pkt[0] >> 4) != 6)
            {
                return false;
            }

            byte nextHeader = pkt[6];
            int offset = 40;
            for (int hop = 0; hop < 6 && offset < (int)recvLen; hop++)
            {
                if (nextHeader == 17)
                {
                    if (offset + 8 > (int)recvLen)
                    {
                        return false;
                    }
                    return ReadUInt16BE(pkt, offset + 2) == 53;
                }

                if (nextHeader == 0 || nextHeader == 43 || nextHeader == 60)
                {
                    if (offset + 2 > (int)recvLen)
                    {
                        return false;
                    }
                    int extLen = (pkt[offset + 1] + 1) * 8;
                    nextHeader = pkt[offset];
                    offset += extLen;
                }
                else if (nextHeader == 44)
                {
                    if (offset + 8 > (int)recvLen)
                    {
                        return false;
                    }
                    ushort fragOff = ReadUInt16BE(pkt, offset + 2);
                    if ((fragOff & 0xFFF8) != 0)
                    {
                        return false;
                    }
                    nextHeader = pkt[offset];
                    offset += 8;
                }
                else if (nextHeader == 51)
                {
                    if (offset + 2 > (int)recvLen)
                    {
                        return false;
                    }
                    int ahLen = (pkt[offset + 1] + 2) * 4;
                    nextHeader = pkt[offset];
                    offset += ahLen;
                }
                else
                {
                    return false;
                }
            }

            return false;
        }

        internal static bool IsLocalOrArpaDnsQuery(byte[] pkt, int dnsOffset, int dnsLen)
        {
            if (pkt == null || dnsOffset < 0 || dnsLen < 17 || dnsOffset + dnsLen > pkt.Length)
            {
                return false;
            }

            if (ReadUInt16BE(pkt, dnsOffset + 4) != 1)
            {
                return false;
            }

            int pos = dnsOffset + 12;
            int end = dnsOffset + dnsLen;
            int labelCount = 0;
            int lastLabelPos = -1;
            int lastLabelLen = 0;

            while (pos < end)
            {
                byte len = pkt[pos];
                if (len == 0)
                {
                    pos++;
                    break;
                }
                if ((len & 0xC0) != 0 || pos + 1 + len >= end)
                {
                    return false;
                }

                labelCount++;
                lastLabelPos = pos + 1;
                lastLabelLen = len;
                pos += 1 + len;
            }

            if (labelCount <= 0)
            {
                return false;
            }

            // Single-label unqualified local hostnames (e.g. router, desktop-pc, wpad)
            if (labelCount == 1)
            {
                return true;
            }

            return DnsLabelEqualsAsciiIgnoreCase(pkt, lastLabelPos, lastLabelLen, "local") ||
                   DnsLabelEqualsAsciiIgnoreCase(pkt, lastLabelPos, lastLabelLen, "lan") ||
                   DnsLabelEqualsAsciiIgnoreCase(pkt, lastLabelPos, lastLabelLen, "home") ||
                   DnsLabelEqualsAsciiIgnoreCase(pkt, lastLabelPos, lastLabelLen, "internal") ||
                   DnsLabelEqualsAsciiIgnoreCase(pkt, lastLabelPos, lastLabelLen, "localdomain") ||
                   DnsLabelEqualsAsciiIgnoreCase(pkt, lastLabelPos, lastLabelLen, "arpa");
        }

        internal static bool IsDohBootstrapDnsQuery(byte[] pkt, int dnsOffset, int dnsLen, string lowerHost)
        {
            if (string.IsNullOrEmpty(lowerHost) || pkt == null || dnsOffset < 0 || dnsLen < 17 || dnsOffset + dnsLen > pkt.Length)
            {
                return false;
            }

            int pos = dnsOffset + 12;
            int end = dnsOffset + dnsLen;
            int hostIdx = 0;
            bool firstLabel = true;

            while (pos < end)
            {
                byte len = pkt[pos];
                if (len == 0)
                {
                    return hostIdx == lowerHost.Length;
                }
                if ((len & 0xC0) != 0 || pos + 1 + len >= end)
                {
                    return false;
                }

                if (!firstLabel)
                {
                    if (hostIdx >= lowerHost.Length || lowerHost[hostIdx] != '.')
                    {
                        return false;
                    }
                    hostIdx++;
                }
                firstLabel = false;

                if (hostIdx + len > lowerHost.Length)
                {
                    return false;
                }

                pos++;
                for (int i = 0; i < len; i++)
                {
                    byte b = pkt[pos + i];
                    char c = (char)((b >= (byte)'A' && b <= (byte)'Z') ? (b | 0x20) : b);
                    if (c != lowerHost[hostIdx + i])
                    {
                        return false;
                    }
                }

                pos += len;
                hostIdx += len;
            }

            return false;
        }

        private static bool DnsLabelEqualsAsciiIgnoreCase(byte[] buf, int offset, int len, string lowerExpected)
        {
            if (len != lowerExpected.Length || offset < 0 || offset + len > buf.Length)
            {
                return false;
            }
            for (int i = 0; i < len; i++)
            {
                byte b = buf[offset + i];
                char c = (char)((b >= (byte)'A' && b <= (byte)'Z') ? (b | 0x20) : b);
                if (c != lowerExpected[i])
                {
                    return false;
                }
            }
            return true;
        }

        private static bool SkipDnsName(byte[] buf, ref int pos, int end)
        {
            int steps = 0;
            while (pos < end && steps < 128)
            {
                steps++;
                byte b = buf[pos];
                if (b == 0)
                {
                    pos++;
                    return true;
                }
                if ((b & 0xC0) == 0xC0)
                {
                    if (pos + 2 > end)
                    {
                        return false;
                    }
                    pos += 2;
                    return true;
                }
                if ((b & 0xC0) != 0)
                {
                    return false;
                }
                pos += 1 + b;
            }
            return false;
        }

        internal static int ExtractMinDnsTtlSeconds(byte[] resp)
        {
            if (resp == null || resp.Length < 12)
            {
                return 60;
            }

            int qdCount = ReadUInt16BE(resp, 4);
            int anCount = ReadUInt16BE(resp, 6);
            if (anCount <= 0)
            {
                return 60;
            }

            int pos = 12;
            int end = resp.Length;
            for (int i = 0; i < qdCount; i++)
            {
                if (!SkipDnsName(resp, ref pos, end) || pos + 4 > end)
                {
                    return 60;
                }
                pos += 4;
            }

            uint minTtl = uint.MaxValue;
            bool found = false;
            for (int i = 0; i < anCount; i++)
            {
                if (!SkipDnsName(resp, ref pos, end) || pos + 10 > end)
                {
                    break;
                }
                uint ttl = ReadUInt32BE(resp, pos + 4);
                ushort rdLen = ReadUInt16BE(resp, pos + 8);
                pos += 10;
                if (pos + rdLen > end)
                {
                    break;
                }
                if (ttl < minTtl)
                {
                    minTtl = ttl;
                }
                found = true;
                pos += rdLen;
            }

            if (!found)
            {
                return 60;
            }
            if (minTtl < 15u)
            {
                return 15;
            }
            if (minTtl > 300u)
            {
                return 300;
            }
            return (int)minTtl;
        }

        private void RaiseLog(string message)
        {
            Action<string> handler = OnLog;
            if (handler != null && !string.IsNullOrEmpty(message))
            {
                try
                {
                    handler(message);
                }
                catch
                {
                }
            }
        }

        private void RaiseSniDetected(string domain)
        {
            Action<string> handler = OnSniDetected;
            if (handler != null && !string.IsNullOrEmpty(domain))
            {
                try
                {
                    handler(domain);
                }
                catch
                {
                }
            }
        }
    }
}
