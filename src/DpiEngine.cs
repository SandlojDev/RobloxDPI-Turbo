using System;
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
        FilteredRobloxDiscord = 3
    }

    public sealed class DpiEngineConfig
    {
        public DpiMode Mode { get; set; }
        public string DnsIpv4 { get; set; }
        public ushort DnsPort { get; set; }
        public string BlacklistFilePath { get; set; }
        public bool PrewarmDnsOnStart { get; set; }

        public DpiEngineConfig()
        {
            Mode = DpiMode.ZeroStutterAutoTtl;
            DnsIpv4 = "1.1.1.1";
            DnsPort = 53;
            BlacklistFilePath = null;
            PrewarmDnsOnStart = true;
        }
    }

    public sealed class DpiStatsSnapshot
    {
        public bool IsRunning { get; set; }
        public long TlsHandshakesFragmented { get; set; }
        public long HttpRequestsFragmented { get; set; }
        public long FakePacketsSent { get; set; }
        public long DnsQueriesRedirected { get; set; }
        public long TotalPacketsProcessed { get; set; }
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
        private const byte AutoTtlFallback = 3;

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

        private readonly object _lifecycleLock = new object();
        private readonly object _stateLock = new object();

        // Single-thread owned packet tracking tables (no locking in packet hot path)
        private readonly uint[] _dnsOrigServerBySrcPort = new uint[65536];
        private readonly byte[] _serverTtlByClientPort = new byte[65536];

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
        private HashSet<string> _allowedDomains;

        private long _tlsHandshakesFragmented;
        private long _httpRequestsFragmented;
        private long _fakePacketsSent;
        private long _dnsQueriesRedirected;
        private long _totalPacketsProcessed;
        private string _lastSniDomain;
        private DateTime _startTimeUtc = DateTime.MinValue;

        public event Action<string> OnLog;
        public event Action<string> OnSniDetected;

        public bool IsRunning
        {
            get { return _isRunning; }
        }

        public static bool TestFilterCompilation(string dnsIpv4, out string error)
        {
            return TestFilterCompilation(dnsIpv4, 53, out error);
        }

        private static bool TestFilterCompilation(string dnsIpv4, ushort dnsPort, out string error)
        {
            string filter = BuildFilterString(dnsIpv4, dnsPort, out error);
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
                string filter = BuildFilterString(dnsAddr.ToString(), dnsPort, out filterError);
                if (filter == null)
                {
                    errorMessage = filterError;
                    return false;
                }

                if (!TestFilterCompilation(dnsAddr.ToString(), dnsPort, out filterError))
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
                    "[MOTOR] Başlatıldı -> Mod: {0} | DNS: {1}:{2} | Öncelik: High/Highest",
                    _activeMode,
                    dnsAddr,
                    dnsPort));

                // Flush DNS cache so stale ISP-poisoned entries are cleared immediately
                NetworkTools.FlushDnsCache(RaiseLog);

                if (effective.PrewarmDnsOnStart)
                {
                    NetworkTools.PrewarmRobloxDnsAsync(string.Format("{0}:{1}", dnsAddr, dnsPort), RaiseLog);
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

                _isRunning = false;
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
            snap.TotalPacketsProcessed = Interlocked.Read(ref _totalPacketsProcessed);

            lock (_stateLock)
            {
                snap.LastSniDomain = _lastSniDomain;
                snap.StartTimeUtc = _startTimeUtc;
            }
            return snap;
        }

        public void ResetStats()
        {
            Interlocked.Exchange(ref _tlsHandshakesFragmented, 0);
            Interlocked.Exchange(ref _httpRequestsFragmented, 0);
            Interlocked.Exchange(ref _fakePacketsSent, 0);
            Interlocked.Exchange(ref _dnsQueriesRedirected, 0);
            Interlocked.Exchange(ref _totalPacketsProcessed, 0);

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

                if (recvLen < 20 || (pkt[0] >> 4) != 4)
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
                    HandleUdpPacket(pkt, recvLen, ipHdrLen, ipTotalLen, isOutbound, ref addr);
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

                uint origDstIp = ReadUInt32BE(pkt, 16);
                _dnsOrigServerBySrcPort[udpSrcPort] = origDstIp;

                if (origDstIp != _targetDnsIpUint || _targetDnsPort != 53)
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

            string domain = isTls
                ? TryExtractTlsSni(pkt, payloadOffset, payloadLen)
                : TryExtractHttpHost(pkt, payloadOffset, payloadLen);

            if (!string.IsNullOrEmpty(domain))
            {
                lock (_stateLock)
                {
                    _lastSniDomain = domain;
                }
                RaiseSniDetected(domain);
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

            // Send fake packet if active mode enables fake injection
            byte fakeTtlUsed = 0;
            if (_activeMode != DpiMode.PureFragmentation)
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
                    SendFakePacket(pkt, fakeBuf, ipHdrLen, tcpHdrLen, isTls, fakeTtl, ref addr);
                    fakeTtlUsed = fakeTtl;
                }
            }

            // Reverse Native Fragmentation: split at offset 2, send Fragment 2 FIRST, Fragment 1 SECOND
            int hdrTotalLen = ipHdrLen + tcpHdrLen;
            int frag2PayloadLen = payloadLen - 2;
            int frag2TotalLen = hdrTotalLen + frag2PayloadLen;
            int frag1TotalLen = hdrTotalLen + 2;

            ushort origIpId = ReadUInt16BE(pkt, 4);
            uint origSeq = ReadUInt32BE(pkt, ipHdrLen + 4);

            // Build Fragment 2 (remaining bytes, SeqNum = origSeq + 2)
            Buffer.BlockCopy(pkt, 0, frag2Buf, 0, hdrTotalLen);
            Buffer.BlockCopy(pkt, payloadOffset + 2, frag2Buf, hdrTotalLen, frag2PayloadLen);
            WriteUInt16BE(frag2Buf, 2, (ushort)frag2TotalLen);
            WriteUInt16BE(frag2Buf, 4, unchecked((ushort)(origIpId + 1)));
            WriteUInt32BE(frag2Buf, ipHdrLen + 4, unchecked(origSeq + 2u));
            frag2Buf[10] = 0;
            frag2Buf[11] = 0;
            frag2Buf[ipHdrLen + 16] = 0;
            frag2Buf[ipHdrLen + 17] = 0;

            WINDIVERT_ADDRESS addr2 = addr;
            addr2.ClearChecksumFlags();
            NativeWinDivert.WinDivertHelperCalcChecksums(frag2Buf, (uint)frag2TotalLen, ref addr2, 0);
            NativeWinDivert.WinDivertSend(_handle, frag2Buf, (uint)frag2TotalLen, out sentLen, ref addr2);

            // Build Fragment 1 in place (first 2 bytes, SeqNum = origSeq; clear FIN/PSH on leading slice)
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

            if (isTls)
            {
                Interlocked.Increment(ref _tlsHandshakesFragmented);
            }
            else
            {
                Interlocked.Increment(ref _httpRequestsFragmented);
            }

            if (OnLog != null)
            {
                string targetLabel = string.IsNullOrEmpty(domain) ? "(SNI yok)" : domain;
                if (fakeTtlUsed > 0)
                {
                    RaiseLog(string.Format(
                        "[{0}] {1} -> Ters Parça (2+{2}B) + Sahte (TTL={3})",
                        isTls ? "TLS-SNI" : "HTTP",
                        targetLabel,
                        frag2PayloadLen,
                        fakeTtlUsed));
                }
                else
                {
                    RaiseLog(string.Format(
                        "[{0}] {1} -> Ters Parça (2+{2}B)",
                        isTls ? "TLS-SNI" : "HTTP",
                        targetLabel,
                        frag2PayloadLen));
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
            ref WINDIVERT_ADDRESS origAddr)
        {
            byte[] payload = isTls ? FakeTlsPayload : FakeHttpPayload;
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

        private static string BuildFilterString(string dnsIpv4, ushort dnsPort, out string error)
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

            string filter = string.Format(
                "!impostor and !loopback and ip and (" +
                "(outbound and tcp and (tcp.DstPort == 80 or tcp.DstPort == 443) and tcp.Ack and tcp.PayloadLength > 0 and " +
                "(tcp.PayloadLength < 1200 or (tcp.PayloadLength >= 6 and tcp.Payload[0] == 0x16 and tcp.Payload[1] == 0x03 and tcp.Payload[5] == 0x01)) and {0}) or " +
                "(inbound and tcp and {1} and (((tcp.SrcPort == 80 or tcp.SrcPort == 443) and tcp.Syn and tcp.Ack) or " +
                "(tcp.SrcPort == 80 and tcp.Ack and tcp.PayloadLength > 0 and tcp.PayloadLength < 1200 and ip.Id >= 0 and ip.Id <= 15))) or " +
                "(outbound and udp and udp.DstPort == 53) or " +
                "(inbound and udp and udp.SrcPort == {2} and ip.SrcAddr == {3})" +
                ")",
                privateDstExclusion,
                privateSrcExclusion,
                dnsPort,
                canonicalDns);

            return filter;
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
            if (allowedDomains == null || allowedDomains.Count == 0 || string.IsNullOrEmpty(domain))
            {
                return true;
            }

            string normalized = domain.Trim().TrimEnd('.').ToLowerInvariant();
            if (allowedDomains.Contains(normalized))
            {
                return true;
            }

            int dot = normalized.IndexOf('.');
            while (dot >= 0 && dot + 1 < normalized.Length)
            {
                string parent = normalized.Substring(dot + 1);
                if (allowedDomains.Contains(parent))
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

        private static byte[] BuildFakeTlsClientHello(string hostname)
        {
            byte[] hostBytes = Encoding.ASCII.GetBytes(hostname);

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
            // 32-byte deterministic pseudo-random
            for (int i = 0; i < 32; i++)
            {
                body.Add((byte)((i * 37 + 0x5A) & 0xFF));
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
