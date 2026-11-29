using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Security;
using System.Net.Sockets;
using System.Security;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.ServiceProcess;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace RobloxDPITurbo
{
    public sealed class DnsBenchmarkRow
    {
        public string ProviderName { get; set; }
        public string DnsIp { get; set; }
        public string Domain { get; set; }
        public bool Success { get; set; }
        public string ResolvedIp { get; set; }
        public int? DnsMs { get; set; }
        public int? PingMs { get; set; }
        public int? JitterMs { get; set; }
        public string StatusText { get; set; }
    }

    public sealed class RegionPingRow
    {
        public string RegionName { get; set; }
        public string TargetHost { get; set; }
        public string ResolvedIp { get; set; }
        public int? PingMs { get; set; }
        public int? JitterMs { get; set; }
        public bool Success { get; set; }
        public string StatusText { get; set; }
    }

    public sealed class AutoTuneResult
    {
        public bool Success { get; set; }
        public string BestDnsName { get; set; }
        public string BestDnsEndpoint { get; set; }
        public int? BestPingMs { get; set; }
        public int? BestJitterMs { get; set; }
        public string Summary { get; set; }
    }

    public sealed class DiagnosticCheckRow
    {
        public string CheckName { get; set; }
        public bool Passed { get; set; }
        public string Details { get; set; }
        public string Recommendation { get; set; }
    }

    public sealed class UpdateCheckResult
    {
        public string CurrentVersion { get; set; }
        public string LatestVersion { get; set; }
        public bool HasUpdate { get; set; }
        public string ReleaseUrl { get; set; }
        public string DownloadUrl { get; set; }
        public string ErrorMessage { get; set; }
    }

    public sealed class StrategyTestRow
    {
        public int TierNumber { get; set; }
        public DpiMode Mode { get; set; }
        public string ProfileName { get; set; }
        public string SpeedImpact { get; set; }
        public string DnsSummary { get; set; }
        public string DnsEndpoint { get; set; }
        public bool UseDohProxy { get; set; }
        public string DohEndpointUrl { get; set; }
        public bool BlockQuicInitial { get; set; }
        public int PassedCount { get; set; }
        public int TotalCount { get; set; }
        public int AvgHandshakeMs { get; set; }
        public bool Success { get; set; }
        public bool SelectedAsWinner { get; set; }
        public string Summary { get; set; }
    }

    public sealed class StrategyFinderResult
    {
        public bool Success { get; set; }
        public bool Cancelled { get; set; }
        public bool StoppedEarlyOnLightest { get; set; }
        public int RecommendedTierNumber { get; set; }
        public DpiMode RecommendedMode { get; set; }
        public string RecommendedProfileName { get; set; }
        public string RecommendedSpeedImpact { get; set; }
        public string RecommendedDnsEndpoint { get; set; }
        public bool RecommendedUseDohProxy { get; set; }
        public string RecommendedDohEndpointUrl { get; set; }
        public bool RecommendedBlockQuicInitial { get; set; }
        public string Details { get; set; }
        public List<StrategyTestRow> Rows { get; set; }
    }

    public sealed class RobloxServerInfo
    {
        public bool Found { get; set; }
        public string ServerIp { get; set; }
        public int Port { get; set; }
        public string RegionName { get; set; }
        public int? PingMs { get; set; }
        public bool IsEuropeanRegion { get; set; }
        public bool IsHighPingWarning { get; set; }
        public string PingAdvice { get; set; }
        public string StatusText { get; set; }
    }

    public sealed class RobloxServerHistoryEntry
    {
        public DateTime SeenAtLocal { get; set; }
        public string ServerIp { get; set; }
        public int Port { get; set; }
        public string RegionName { get; set; }
        public int? PingMs { get; set; }
        public bool IsEuropeanRegion { get; set; }
        public bool IsHighPingWarning { get; set; }
    }

    public sealed class LatencyTweaksStatus
    {
        public bool IsApplied { get; set; }
        public bool HasBackup { get; set; }
        public string Details { get; set; }
    }

    public static class NetworkTools
    {
        public const string CurrentVersion = "2.0.0";
        public const string BrandName = "VeloDPI";

        [System.Runtime.InteropServices.DllImport("dnsapi.dll", EntryPoint = "DnsFlushResolverCache")]
        private static extern uint DnsFlushResolverCacheNative();

        private const string AutoStartTaskName = "RobloxDPITurbo_AutoStart";
        private const string GitHubLatestReleaseApiUrl = "https://api.github.com/repos/SandlojDev/RobloxDPI-Turbo/releases/latest";
        private const string GitHubReleasesFallbackUrl = "https://github.com/SandlojDev/RobloxDPI-Turbo/releases";
        private const string DohCheckUrl = "https://1.1.1.1/dns-query?name=tr.rbxcdn.com&type=A";
        private const string LatencyBackupRegPath = @"Software\RobloxDPITurbo\LatencyBackup";
        private const string MultimediaSysProfileRegPath = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile";
        private const string TcpipInterfacesRegPath = @"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces";
        private static readonly object RngLock = new object();
        private static readonly Random Rng = new Random();
        private static readonly Regex PathSanitizeRegex = new Regex(@"[A-Za-z]:\\[^\s""'<>|\)]+", RegexOptions.Compiled);
        private static readonly Regex RobloxConnectRegex = new Regex(@"Connecting to (?:UDMUX server )?(\d+\.\d+\.\d+\.\d+):(\d+)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex RobloxDisconnectRegex = new Regex(@"Disconnect(?:ed|ing)?\s+from|Connection\s+lost|Destroying\s+NetworkClient|Replicator\s+destroyed", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private sealed class ProgressiveTierEntry
        {
            public readonly int TierNumber;
            public readonly DpiMode Mode;
            public readonly string ProfileName;
            public readonly string SpeedImpact;
            public readonly string DnsEndpoint;
            public readonly bool UseDohProxy;
            public readonly string DohEndpointUrl;
            public readonly bool BlockQuicInitial;

            public ProgressiveTierEntry(
                int tierNumber,
                DpiMode mode,
                string profileName,
                string speedImpact,
                string dnsEndpoint,
                bool useDohProxy,
                string dohEndpointUrl,
                bool blockQuicInitial)
            {
                TierNumber = tierNumber;
                Mode = mode;
                ProfileName = profileName;
                SpeedImpact = speedImpact;
                DnsEndpoint = dnsEndpoint;
                UseDohProxy = useDohProxy;
                DohEndpointUrl = dohEndpointUrl;
                BlockQuicInitial = blockQuicInitial;
            }
        }

        private sealed class DnsProviderEntry
        {
            public readonly string Name;
            public readonly string Ip;

            public DnsProviderEntry(string name, string ip)
            {
                Name = name;
                Ip = ip;
            }
        }

        private sealed class RegionTargetEntry
        {
            public readonly string RegionName;
            public readonly string TargetHost;

            public RegionTargetEntry(string regionName, string targetHost)
            {
                RegionName = regionName;
                TargetHost = targetHost;
            }
        }

        private static readonly DnsProviderEntry[] BenchmarkProviders = new DnsProviderEntry[]
        {
            new DnsProviderEntry("Cloudflare", "1.1.1.1"),
            new DnsProviderEntry("Quad9", "9.9.9.9"),
            new DnsProviderEntry("AdGuard", "94.140.14.140"),
            new DnsProviderEntry("AdGuard (Port 5353)", "94.140.14.140:5353"),
            new DnsProviderEntry("OpenDNS (Port 5353)", "208.67.222.222:5353"),
            new DnsProviderEntry("Google", "8.8.8.8"),
            new DnsProviderEntry("Yandex", "77.88.8.8")
        };

        private static readonly DnsProviderEntry[] AutoTuneProviders = new DnsProviderEntry[]
        {
            new DnsProviderEntry("Cloudflare", "1.1.1.1"),
            new DnsProviderEntry("Quad9", "9.9.9.9"),
            new DnsProviderEntry("AdGuard", "94.140.14.140"),
            new DnsProviderEntry("AdGuard (Port 5353)", "94.140.14.140:5353"),
            new DnsProviderEntry("OpenDNS (Port 5353)", "208.67.222.222:5353")
        };

        private static readonly RegionTargetEntry[] RegionTargets = new RegionTargetEntry[]
        {
            new RegionTargetEntry("İstanbul Roblox CDN", "tr.rbxcdn.com"),
            new RegionTargetEntry("Avrupa Merkez (Frankfurt)", "162.159.128.233"),
            new RegionTargetEntry("Avrupa Batı (Amsterdam)", "162.159.130.233"),
            new RegionTargetEntry("Avrupa Kuzey (Londra)", "162.159.129.233"),
            new RegionTargetEntry("Discord Gateway", "discord.com")
        };

        private static readonly string[] BenchmarkDomains = new string[]
        {
            "www.roblox.com",
            "tr.rbxcdn.com"
        };

        public static bool ParseDnsEndpoint(string dnsSpec, out IPAddress address, out int port)
        {
            address = null;
            port = 53;

            if (string.IsNullOrEmpty(dnsSpec))
            {
                return false;
            }

            string trimmed = dnsSpec.Trim();
            int colonIdx = trimmed.LastIndexOf(':');
            if (colonIdx > 0 && colonIdx == trimmed.IndexOf(':'))
            {
                string ipPart = trimmed.Substring(0, colonIdx).Trim();
                string portPart = trimmed.Substring(colonIdx + 1).Trim();
                int parsedPort;
                if (!int.TryParse(portPart, out parsedPort) || parsedPort < 1 || parsedPort > 65535)
                {
                    return false;
                }
                port = parsedPort;
                trimmed = ipPart;
            }

            IPAddress parsed;
            if (!IPAddress.TryParse(trimmed, out parsed) || parsed.AddressFamily != AddressFamily.InterNetwork)
            {
                return false;
            }

            address = parsed;
            return true;
        }

        public static string ExtractCleanDomainFromInput(string rawInput)
        {
            if (string.IsNullOrWhiteSpace(rawInput))
            {
                return null;
            }

            string s = rawInput.Trim();
            if (s.Length == 0)
            {
                return null;
            }

            int schemeIdx = s.IndexOf("://", StringComparison.Ordinal);
            if (schemeIdx >= 0)
            {
                if (schemeIdx == 0)
                {
                    return null;
                }

                bool validScheme = true;
                for (int i = 0; i < schemeIdx; i++)
                {
                    char sc = s[i];
                    bool okSchemeChar = (sc >= 'a' && sc <= 'z') ||
                                        (sc >= 'A' && sc <= 'Z') ||
                                        (i > 0 && ((sc >= '0' && sc <= '9') || sc == '+' || sc == '-' || sc == '.'));
                    if (!okSchemeChar)
                    {
                        validScheme = false;
                        break;
                    }
                }

                if (validScheme)
                {
                    s = s.Substring(schemeIdx + 3);
                }
                else
                {
                    int firstSep = s.IndexOfAny(new char[] { '/', '?', '#' });
                    if (firstSep < 0 || schemeIdx < firstSep)
                    {
                        return null;
                    }
                }
            }

            int pathIdx = s.IndexOfAny(new char[] { '/', '?', '#' });
            if (pathIdx >= 0)
            {
                s = s.Substring(0, pathIdx);
            }

            int atIdx = s.LastIndexOf('@');
            if (atIdx >= 0)
            {
                if (atIdx == 0 || s.IndexOf('@') != atIdx)
                {
                    return null;
                }
                s = s.Substring(atIdx + 1);
            }

            int colonIdx = s.IndexOf(':');
            if (colonIdx >= 0)
            {
                if (colonIdx == 0 || s.IndexOf(':', colonIdx + 1) >= 0)
                {
                    return null;
                }
                string portStr = s.Substring(colonIdx + 1);
                int portNum;
                if (!int.TryParse(portStr, out portNum) || portNum < 1 || portNum > 65535)
                {
                    return null;
                }
                s = s.Substring(0, colonIdx);
            }

            s = s.Trim().ToLowerInvariant();
            if (s.StartsWith("*.", StringComparison.Ordinal))
            {
                s = s.Substring(2);
            }

            if (s.IndexOf("..", StringComparison.Ordinal) >= 0)
            {
                return null;
            }

            s = s.TrimEnd('.');
            if (s.Length < 3 || s.Length > 253)
            {
                return null;
            }

            if (s.IndexOf('.') <= 0 || s.IndexOf(' ') >= 0)
            {
                return null;
            }

            string[] labels = s.Split('.');
            if (labels.Length < 2)
            {
                return null;
            }

            for (int i = 0; i < labels.Length; i++)
            {
                string label = labels[i];
                if (label.Length < 1 || label.Length > 63)
                {
                    return null;
                }
                if (label[0] == '-' || label[label.Length - 1] == '-')
                {
                    return null;
                }
                for (int c = 0; c < label.Length; c++)
                {
                    char ch = label[c];
                    bool isValidChar = (ch >= 'a' && ch <= 'z') ||
                                       (ch >= '0' && ch <= '9') ||
                                       ch == '-';
                    if (!isValidChar)
                    {
                        return null;
                    }
                }
            }

            if (Uri.CheckHostName(s) != UriHostNameType.Dns)
            {
                return null;
            }

            return s;
        }

        public static DnsBenchmarkRow MeasureHostViaDns(
            string providerName,
            string dnsIp,
            string domain,
            int dnsTimeoutMs = 1000,
            int pingTimeoutMs = 800)
        {
            DnsBenchmarkRow row = new DnsBenchmarkRow();
            row.ProviderName = providerName;
            row.DnsIp = dnsIp;
            row.Domain = domain;
            row.Success = false;
            row.ResolvedIp = "-";
            row.DnsMs = null;
            row.PingMs = null;
            row.JitterMs = null;
            row.StatusText = "Hata";

            if (string.IsNullOrEmpty(dnsIp) || string.IsNullOrEmpty(domain))
            {
                row.StatusText = "Geçersiz parametre";
                return row;
            }

            IPAddress dnsAddress;
            int dnsPort;
            if (!ParseDnsEndpoint(dnsIp, out dnsAddress, out dnsPort))
            {
                row.StatusText = "Geçersiz DNS IPv4";
                return row;
            }

            string resolvedIp;
            int dnsMs;
            string dnsError;
            if (!QueryDnsARecord(dnsAddress, dnsPort, domain.Trim(), dnsTimeoutMs, out resolvedIp, out dnsMs, out dnsError))
            {
                row.StatusText = string.IsNullOrEmpty(dnsError) ? "DNS Başarısız" : dnsError;
                return row;
            }

            if (IsBogonOrPrivateIpv4(resolvedIp) || IsKnownIspSinkholeIpv4(resolvedIp))
            {
                row.ResolvedIp = resolvedIp;
                row.DnsMs = dnsMs;
                row.Success = false;
                row.StatusText = "DNS Zehirli / Geçersiz IP";
                return row;
            }

            row.Success = true;
            row.ResolvedIp = resolvedIp;
            row.DnsMs = dnsMs;

            int? avgPingMs;
            int? jitterMs;
            string pingStatus;
            string pingError;
            if (MeasureIcmpPingAndJitter(resolvedIp, 3, pingTimeoutMs, out avgPingMs, out jitterMs, out pingStatus, out pingError))
            {
                row.PingMs = avgPingMs;
                row.JitterMs = jitterMs;
                row.StatusText = "Başarılı";
            }
            else if (!string.IsNullOrEmpty(pingError))
            {
                row.StatusText = string.Format("DNS OK (Ping: {0})", pingError);
            }
            else
            {
                row.StatusText = pingStatus;
            }

            return row;
        }

        public static List<DnsBenchmarkRow> RunFullBenchmark(Action<string> logger = null)
        {
            SafeLog(logger, "[DNS Test] Hız ve CDN gecikme testi başlatılıyor...");

            int total = BenchmarkProviders.Length * BenchmarkDomains.Length;
            DnsBenchmarkRow[] results = new DnsBenchmarkRow[total];
            Task[] tasks = new Task[total];

            int idx = 0;
            for (int p = 0; p < BenchmarkProviders.Length; p++)
            {
                DnsProviderEntry provider = BenchmarkProviders[p];
                for (int d = 0; d < BenchmarkDomains.Length; d++)
                {
                    string domain = BenchmarkDomains[d];
                    int slot = idx;
                    tasks[slot] = Task.Factory.StartNew(delegate
                    {
                        results[slot] = MeasureHostViaDns(provider.Name, provider.Ip, domain, 1000, 800);
                    });
                    idx++;
                }
            }

            Task.WaitAll(tasks);

            List<DnsBenchmarkRow> ordered = new List<DnsBenchmarkRow>(total);
            for (int i = 0; i < total; i++)
            {
                DnsBenchmarkRow r = results[i];
                if (r != null)
                {
                    ordered.Add(r);
                    SafeLog(logger, string.Format(
                        "[DNS Test] {0} ({1}) -> {2}: IP={3} | DNS={4} ms | Ping={5} ms | Jitter={6} ms | {7}",
                        r.ProviderName,
                        r.DnsIp,
                        r.Domain,
                        r.ResolvedIp,
                        r.DnsMs.HasValue ? r.DnsMs.Value.ToString() : "-",
                        r.PingMs.HasValue ? r.PingMs.Value.ToString() : "-",
                        r.JitterMs.HasValue ? r.JitterMs.Value.ToString() : "-",
                        r.StatusText));
                }
            }

            SafeLog(logger, "[DNS Test] Karşılaştırma tamamlandı.");
            return ordered;
        }

        public static List<RegionPingRow> RunRegionPingTest(string dnsEndpointSpec, Action<string> logger = null)
        {
            IPAddress dnsAddr;
            int dnsPort;
            if (!ParseDnsEndpoint(dnsEndpointSpec, out dnsAddr, out dnsPort))
            {
                dnsAddr = IPAddress.Parse("1.1.1.1");
                dnsPort = 53;
            }

            SafeLog(logger, string.Format("[Bölge Ping] Bölge gecikme ve jitter ölçümü başlatılıyor (DNS: {0}:{1})...", dnsAddr, dnsPort));

            int count = RegionTargets.Length;
            RegionPingRow[] rows = new RegionPingRow[count];
            Task[] tasks = new Task[count];

            for (int i = 0; i < count; i++)
            {
                int slot = i;
                RegionTargetEntry target = RegionTargets[i];
                tasks[slot] = Task.Factory.StartNew(delegate
                {
                    RegionPingRow row = new RegionPingRow();
                    row.RegionName = target.RegionName;
                    row.TargetHost = target.TargetHost;
                    row.ResolvedIp = "-";
                    row.PingMs = null;
                    row.JitterMs = null;
                    row.Success = false;
                    row.StatusText = "Hata";

                    string targetIp = null;
                    IPAddress directIp;
                    if (IPAddress.TryParse(target.TargetHost, out directIp) && directIp.AddressFamily == AddressFamily.InterNetwork)
                    {
                        targetIp = directIp.ToString();
                        row.ResolvedIp = targetIp;
                    }
                    else
                    {
                        string resolvedIp;
                        int dnsMs;
                        string dnsErr;
                        if (!QueryDnsARecord(dnsAddr, dnsPort, target.TargetHost, 1000, out resolvedIp, out dnsMs, out dnsErr))
                        {
                            row.StatusText = string.IsNullOrEmpty(dnsErr) ? "DNS Başarısız" : dnsErr;
                            rows[slot] = row;
                            return;
                        }
                        targetIp = resolvedIp;
                        row.ResolvedIp = targetIp;
                    }

                    int? avgPingMs;
                    int? jitterMs;
                    string pingStatus;
                    string pingError;
                    if (MeasureIcmpPingAndJitter(targetIp, 3, 800, out avgPingMs, out jitterMs, out pingStatus, out pingError))
                    {
                        row.PingMs = avgPingMs;
                        row.JitterMs = jitterMs;
                        row.Success = true;
                        row.StatusText = "Başarılı";
                    }
                    else
                    {
                        row.Success = false;
                        row.StatusText = !string.IsNullOrEmpty(pingError)
                            ? string.Format("Ping: {0}", pingError)
                            : pingStatus;
                    }

                    rows[slot] = row;
                });
            }

            Task.WaitAll(tasks);

            List<RegionPingRow> ordered = new List<RegionPingRow>(count);
            for (int i = 0; i < count; i++)
            {
                RegionPingRow r = rows[i];
                if (r != null)
                {
                    ordered.Add(r);
                    SafeLog(logger, string.Format(
                        "[Bölge Ping] {0} ({1} -> {2}): Ping={3} ms | Jitter={4} ms | {5}",
                        r.RegionName,
                        r.TargetHost,
                        r.ResolvedIp,
                        r.PingMs.HasValue ? r.PingMs.Value.ToString() : "-",
                        r.JitterMs.HasValue ? r.JitterMs.Value.ToString() : "-",
                        r.StatusText));
                }
            }

            SafeLog(logger, "[Bölge Ping] Ölçüm tamamlandı.");
            return ordered;
        }

        public static AutoTuneResult RunAutoTune(Action<string> logger = null)
        {
            SafeLog(logger, "[Oto-Optimize] En hızlı ve kararlı DNS sunucusu test ediliyor (tr.rbxcdn.com)...");

            int count = AutoTuneProviders.Length;
            DnsBenchmarkRow[] rows = new DnsBenchmarkRow[count];
            Task[] tasks = new Task[count];

            for (int i = 0; i < count; i++)
            {
                int slot = i;
                DnsProviderEntry provider = AutoTuneProviders[i];
                tasks[slot] = Task.Factory.StartNew(delegate
                {
                    rows[slot] = MeasureHostViaDns(provider.Name, provider.Ip, "tr.rbxcdn.com", 1000, 800);
                });
            }

            Task.WaitAll(tasks);

            // Collect clean reference first-octets & ping baseline from non-standard Port 5353 resolvers to detect ISP UDP-53 hijacking
            HashSet<byte> trustedFirstOctets = new HashSet<byte>();
            int minPort5353Ping = int.MaxValue;
            for (int i = 0; i < count; i++)
            {
                DnsBenchmarkRow refRow = rows[i];
                if (refRow != null &&
                    refRow.Success &&
                    !string.IsNullOrEmpty(refRow.DnsIp) &&
                    refRow.DnsIp.EndsWith(":5353", StringComparison.Ordinal))
                {
                    IPAddress refIp;
                    if (IPAddress.TryParse(refRow.ResolvedIp, out refIp) && refIp.AddressFamily == AddressFamily.InterNetwork)
                    {
                        trustedFirstOctets.Add(refIp.GetAddressBytes()[0]);
                    }
                    if (refRow.PingMs.HasValue && refRow.PingMs.Value < minPort5353Ping)
                    {
                        minPort5353Ping = refRow.PingMs.Value;
                    }
                }
            }

            DnsBenchmarkRow best = null;
            int bestScore = int.MaxValue;

            for (int i = 0; i < count; i++)
            {
                DnsBenchmarkRow r = rows[i];
                if (r == null)
                {
                    continue;
                }

                SafeLog(logger, string.Format(
                    "[Oto-Optimize] {0} ({1}): DNS={2} ms | Ping={3} ms | Jitter={4} ms | {5}",
                    r.ProviderName,
                    r.DnsIp,
                    r.DnsMs.HasValue ? r.DnsMs.Value.ToString() : "-",
                    r.PingMs.HasValue ? r.PingMs.Value.ToString() : "-",
                    r.JitterMs.HasValue ? r.JitterMs.Value.ToString() : "-",
                    r.StatusText));

                if (r.Success && r.DnsMs.HasValue && r.PingMs.HasValue)
                {
                    int jitter = r.JitterMs.HasValue ? r.JitterMs.Value : 0;
                    int score = r.DnsMs.Value + r.PingMs.Value + jitter;

                    // Penalize suspiciously local Port-53 responses that disagree with Port-5353 CDN prefixes
                    if (trustedFirstOctets.Count > 0 &&
                        !string.IsNullOrEmpty(r.DnsIp) &&
                        !r.DnsIp.EndsWith(":5353", StringComparison.Ordinal))
                    {
                        IPAddress candIp;
                        if (IPAddress.TryParse(r.ResolvedIp, out candIp) && candIp.AddressFamily == AddressFamily.InterNetwork)
                        {
                            byte firstOct = candIp.GetAddressBytes()[0];
                            if (!trustedFirstOctets.Contains(firstOct) &&
                                r.PingMs.Value <= 4 &&
                                minPort5353Ping != int.MaxValue &&
                                minPort5353Ping >= 12)
                            {
                                score += 500;
                            }
                        }
                    }

                    if (score < bestScore)
                    {
                        bestScore = score;
                        best = r;
                    }
                }
            }

            // Fallback: if ICMP ping is blocked on the network, select lowest DNS latency
            if (best == null)
            {
                int bestDns = int.MaxValue;
                for (int i = 0; i < count; i++)
                {
                    DnsBenchmarkRow r = rows[i];
                    if (r != null && r.Success && r.DnsMs.HasValue && r.DnsMs.Value < bestDns)
                    {
                        bestDns = r.DnsMs.Value;
                        best = r;
                    }
                }
            }

            AutoTuneResult result = new AutoTuneResult();
            if (best != null)
            {
                result.Success = true;
                result.BestDnsName = best.ProviderName;
                result.BestDnsEndpoint = best.DnsIp;
                result.BestPingMs = best.PingMs;
                result.BestJitterMs = best.JitterMs;

                if (best.PingMs.HasValue)
                {
                    result.Summary = string.Format(
                        "En iyi DNS: {0} ({1}) — Ping: {2} ms, Jitter: {3} ms, DNS: {4} ms",
                        best.ProviderName,
                        best.DnsIp,
                        best.PingMs.Value,
                        best.JitterMs.HasValue ? best.JitterMs.Value : 0,
                        best.DnsMs.HasValue ? best.DnsMs.Value : 0);
                }
                else
                {
                    result.Summary = string.Format(
                        "En iyi DNS: {0} ({1}) — DNS: {2} ms (ICMP ping yanıtı yok)",
                        best.ProviderName,
                        best.DnsIp,
                        best.DnsMs.HasValue ? best.DnsMs.Value : 0);
                }

                SafeLog(logger, "[Oto-Optimize] " + result.Summary);
            }
            else
            {
                result.Success = false;
                result.BestDnsName = null;
                result.BestDnsEndpoint = null;
                result.BestPingMs = null;
                result.BestJitterMs = null;
                result.Summary = "Hiçbir DNS sunucusundan yanıt alınamadı. Ağ bağlantınızı kontrol edin.";
                SafeLog(logger, "[Oto-Optimize] " + result.Summary);
            }

            return result;
        }

        public static List<DiagnosticCheckRow> RunDiagnostics(Action<string> logger = null)
        {
            SafeLog(logger, "[Tanı] Bağlantı ve sistem tanısı başlatılıyor...");

            DiagnosticCheckRow[] checks = new DiagnosticCheckRow[4];
            Task tWinDivert = Task.Factory.StartNew(delegate { checks[0] = CheckWinDivertReadiness(); });
            Task tConflicts = Task.Factory.StartNew(delegate { checks[1] = CheckConflictingSoftware(); });
            Task tHttps = Task.Factory.StartNew(delegate { checks[2] = CheckLiveHttpsTargets(); });
            Task tDoh = Task.Factory.StartNew(delegate { checks[3] = CheckDoHReachability(); });

            Task.WaitAll(tWinDivert, tConflicts, tHttps, tDoh);

            List<DiagnosticCheckRow> ordered = new List<DiagnosticCheckRow>(4);
            for (int i = 0; i < checks.Length; i++)
            {
                DiagnosticCheckRow row = checks[i];
                if (row != null)
                {
                    ordered.Add(row);
                    SafeLog(logger, string.Format(
                        "[Tanı] {0}: {1} — {2}",
                        row.CheckName,
                        row.Passed ? "GEÇTİ" : "SORUN",
                        row.Details));
                }
            }

            SafeLog(logger, "[Tanı] Bağlantı tanısı tamamlandı.");
            return ordered;
        }

        public static UpdateCheckResult CheckGitHubUpdate()
        {
            UpdateCheckResult result = new UpdateCheckResult();
            result.CurrentVersion = CurrentVersion;
            result.LatestVersion = null;
            result.HasUpdate = false;
            result.ReleaseUrl = GitHubReleasesFallbackUrl;
            result.DownloadUrl = null;
            result.ErrorMessage = null;

            int statusCode;
            string body;
            int elapsedMs;
            string httpErr;
            bool ok = TryHttpRequest(
                GitHubLatestReleaseApiUrl,
                "GET",
                "application/vnd.github+json",
                5000,
                true,
                out statusCode,
                out body,
                out elapsedMs,
                out httpErr);

            if (!ok || statusCode != 200 || string.IsNullOrEmpty(body))
            {
                if (statusCode == 404)
                {
                    result.ErrorMessage = "Henüz yayınlanmış sürüm bulunamadı (Sürümünüz güncel).";
                }
                else if (statusCode == 403)
                {
                    result.ErrorMessage = "GitHub API istek sınırına ulaşıldı. Daha sonra tekrar deneyin.";
                }
                else
                {
                    result.ErrorMessage = !string.IsNullOrEmpty(httpErr)
                        ? SanitizePathText(httpErr)
                        : "GitHub sürüm kontrolü başarısız.";
                }
                return result;
            }

            Match tagMatch = Regex.Match(body, "\"tag_name\"\\s*:\\s*\"([^\"]+)\"", RegexOptions.IgnoreCase);
            if (!tagMatch.Success)
            {
                result.ErrorMessage = "GitHub sürüm etiketi okunamadı.";
                return result;
            }

            string latestClean = NormalizeVersionString(tagMatch.Groups[1].Value);
            result.LatestVersion = latestClean;
            result.HasUpdate = CompareVersionStrings(latestClean, CurrentVersion) > 0;

            Match releaseUrlMatch = Regex.Match(
                body,
                "\"html_url\"\\s*:\\s*\"(https://github\\.com/[^\"/]+/[^\"/]+/releases/[^\"]+)\"",
                RegexOptions.IgnoreCase);
            if (releaseUrlMatch.Success)
            {
                result.ReleaseUrl = releaseUrlMatch.Groups[1].Value;
            }

            Match zipAssetMatch = Regex.Match(
                body,
                "\"browser_download_url\"\\s*:\\s*\"([^\"]+\\.zip)\"",
                RegexOptions.IgnoreCase);
            if (zipAssetMatch.Success)
            {
                result.DownloadUrl = zipAssetMatch.Groups[1].Value;
            }
            else
            {
                Match anyAssetMatch = Regex.Match(
                    body,
                    "\"browser_download_url\"\\s*:\\s*\"([^\"]+)\"",
                    RegexOptions.IgnoreCase);
                result.DownloadUrl = anyAssetMatch.Success ? anyAssetMatch.Groups[1].Value : result.ReleaseUrl;
            }

            return result;
        }

        public static StrategyFinderResult RunStrategyFinder(string dnsEndpointSpec, string blacklistPath, Action<string> logger = null)
        {
            return RunProgressiveStrategyFinder(dnsEndpointSpec, blacklistPath, true, null, null, logger);
        }

        public static StrategyFinderResult RunProgressiveStrategyFinder(
            string dnsEndpointSpec,
            string blacklistPath,
            bool stopOnFirstPass,
            Func<bool> shouldCancel,
            Action<StrategyTestRow, int, int> onTierCompleted,
            Action<string> logger = null)
        {
            IPAddress userDnsAddr;
            int userDnsPort;
            string userDnsSpec;
            if (ParseDnsEndpoint(dnsEndpointSpec, out userDnsAddr, out userDnsPort))
            {
                userDnsSpec = userDnsPort == 53
                    ? userDnsAddr.ToString()
                    : string.Format("{0}:{1}", userDnsAddr, userDnsPort);
            }
            else
            {
                userDnsSpec = "1.1.1.1";
            }

            // Quick DNS sanity pre-check: if user's UDP 53 DNS is blocked/poisoned by ISP, pick a clean Port 5353 DNS for light tiers too
            string lightTierDns = ResolveCleanLightTierDns(userDnsSpec, logger);

            ProgressiveTierEntry[] tiers = new ProgressiveTierEntry[]
            {
                new ProgressiveTierEntry(
                    1,
                    DpiMode.FilteredRobloxDiscord,
                    "Kademe 1: Seçili Siteler (Liste Modu)",
                    "%0 Hız Etkisi (En Hafif)",
                    lightTierDns,
                    false,
                    null,
                    true),
                new ProgressiveTierEntry(
                    2,
                    DpiMode.PureFragmentation,
                    "Kademe 2: Hafif & Hızlı (%0 Kayıp)",
                    "%0 Hız Etkisi (Çok Hafif)",
                    lightTierDns,
                    false,
                    null,
                    true),
                new ProgressiveTierEntry(
                    3,
                    DpiMode.ZeroStutterAutoTtl,
                    "Kademe 3: Akıllı Dengeli (Önerilen)",
                    "Sıfır Takılma (Dengeli)",
                    lightTierDns,
                    false,
                    null,
                    true),
                new ProgressiveTierEntry(
                    4,
                    DpiMode.ZeroStutterAutoTtl,
                    "Kademe 4: Akıllı Dengeli + Alternatif DNS (5353)",
                    "Dengeli (Port 5353)",
                    "208.67.222.222:5353",
                    false,
                    null,
                    true),
                new ProgressiveTierEntry(
                    5,
                    DpiMode.SuperonlineBadSeq,
                    "Kademe 5: Tam Güç (Katı ISS + 5353 DNS)",
                    "Tam Güç (Katı ISS)",
                    "94.140.14.140:5353",
                    false,
                    null,
                    true),
                new ProgressiveTierEntry(
                    6,
                    DpiMode.SuperonlineBadSeq,
                    "Kademe 6: Maksimum Kalkan (Tam Güç + Şifreli DoH)",
                    "Maksimum Kalkan (DoH)",
                    "1.1.1.1",
                    true,
                    "https://1.1.1.1/dns-query",
                    true)
            };

            SafeLog(logger, string.Format(
                "[Sihirbaz] Kademeli en hafif ayar taraması başlatılıyor (Hafif Kademe DNS: {0}, Erken Durdurma: {1})...",
                lightTierDns,
                stopOnFirstPass ? "Açık" : "Kapalı"));

            StrategyFinderResult finalResult = new StrategyFinderResult();
            finalResult.Success = false;
            finalResult.Cancelled = false;
            finalResult.StoppedEarlyOnLightest = false;
            finalResult.RecommendedTierNumber = 3;
            finalResult.RecommendedMode = DpiMode.ZeroStutterAutoTtl;
            finalResult.RecommendedProfileName = tiers[2].ProfileName;
            finalResult.RecommendedSpeedImpact = tiers[2].SpeedImpact;
            finalResult.RecommendedDnsEndpoint = userDnsSpec;
            finalResult.RecommendedUseDohProxy = false;
            finalResult.RecommendedDohEndpointUrl = null;
            finalResult.RecommendedBlockQuicInitial = true;
            finalResult.Rows = new List<StrategyTestRow>(tiers.Length);

            StrategyTestRow bestRow = null;
            string excludePath = ResolveFilePathInAppOrCwd(Path.Combine("lists", "exclude_whitelist.txt"));
            string tempProbeListPath = EnsureCompleteProbeBlacklistPath(blacklistPath);
            int prevDnsRefreshTimeout = ServicePointManager.DnsRefreshTimeout;

            try
            {
                for (int i = 0; i < tiers.Length; i++)
                {
                    if (shouldCancel != null && shouldCancel())
                    {
                        finalResult.Cancelled = true;
                        SafeLog(logger, "[Sihirbaz] Tarama kullanıcı tarafından iptal edildi.");
                        break;
                    }

                    FlushDnsCacheFast();

                    ProgressiveTierEntry tier = tiers[i];
                    StrategyTestRow row = new StrategyTestRow();
                    row.TierNumber = tier.TierNumber;
                    row.Mode = tier.Mode;
                    row.ProfileName = tier.ProfileName;
                    row.SpeedImpact = tier.SpeedImpact;
                    row.DnsEndpoint = tier.DnsEndpoint;
                    row.UseDohProxy = tier.UseDohProxy;
                    row.DohEndpointUrl = tier.DohEndpointUrl;
                    row.BlockQuicInitial = tier.BlockQuicInitial;
                    row.DnsSummary = tier.UseDohProxy ? "DoH HTTPS (1.1.1.1)" : tier.DnsEndpoint;
                    row.PassedCount = 0;
                    row.TotalCount = 4;
                    row.AvgHandshakeMs = 0;
                    row.Success = false;
                    row.SelectedAsWinner = false;
                    row.Summary = "Test edilemedi";

                    SafeLog(logger, string.Format(
                        "[Sihirbaz] Test ediliyor ({0}/{1}): {2} [{3} | DNS: {4}]...",
                        i + 1,
                        tiers.Length,
                        tier.ProfileName,
                        tier.SpeedImpact,
                        row.DnsSummary));

                    DpiEngine tempEngine = new DpiEngine();
                    tempEngine.SuppressVerbosePacketLogs = true;
                    bool started = false;
                    try
                    {
                        IPAddress tierDnsAddr;
                        int tierDnsPort;
                        if (!ParseDnsEndpoint(tier.DnsEndpoint, out tierDnsAddr, out tierDnsPort))
                        {
                            tierDnsAddr = IPAddress.Parse("1.1.1.1");
                            tierDnsPort = 53;
                        }

                        DpiEngineConfig cfg = new DpiEngineConfig();
                        cfg.Mode = tier.Mode;
                        cfg.DnsIpv4 = tierDnsAddr.ToString();
                        cfg.DnsPort = (ushort)tierDnsPort;
                        cfg.BlacklistFilePath = !string.IsNullOrEmpty(tempProbeListPath) ? tempProbeListPath : blacklistPath;
                        cfg.PrewarmDnsOnStart = false;
                        cfg.BlockIpv6Dns = true;
                        cfg.EnableDiscordRtcFix = true;
                        cfg.SplitAtMidSni = true;
                        cfg.RandomizeSniSplit = true;
                        cfg.EnableDohFailover = true;
                        cfg.BlockQuicInitial = tier.BlockQuicInitial;
                        cfg.UseDohProxy = tier.UseDohProxy;
                        cfg.DohEndpointUrl = tier.DohEndpointUrl;
                        cfg.DynamicFakeTls = true;
                        cfg.EnableWhitelist = true;
                        cfg.ExcludeListFilePath = excludePath;
                        cfg.EnableDiscordMultiDesync = true;

                        string startErr;
                        started = tempEngine.Start(cfg, out startErr);
                        if (!started)
                        {
                            row.Summary = SanitizePathText(string.IsNullOrEmpty(startErr) ? "DPI motoru başlatılamadı." : startErr);
                            SafeLog(logger, string.Format("[Sihirbaz] {0} -> Başlatılamadı: {1}", tier.ProfileName, row.Summary));
                        }
                        else
                        {
                            // Flush OS DNS cache AFTER WinDivert is actively capturing so probes never get stale ISP-poisoned IPs
                            FlushDnsCacheFast();
                            Thread.Sleep(220);

                            int probeTimeout = tier.UseDohProxy ? 4500 : 3500;
                            int passedCount;
                            int totalCount;
                            int avgMs;
                            string probeDetails;
                            ProbeLiveHttpsTargets(probeTimeout, true, out passedCount, out totalCount, out avgMs, out probeDetails);

                            row.PassedCount = passedCount;
                            row.TotalCount = totalCount;
                            row.AvgHandshakeMs = avgMs;
                            row.Success = totalCount > 0 && passedCount == totalCount;
                            row.Summary = string.Format("{0}/{1} hedef ({2} ms) — {3}", passedCount, totalCount, avgMs, probeDetails);

                            SafeLog(logger, string.Format("[Sihirbaz] {0} -> {1}", tier.ProfileName, row.Summary));
                        }
                    }
                    catch (Exception ex)
                    {
                        row.Summary = SanitizePathText(ex.Message);
                        SafeLog(logger, string.Format("[Sihirbaz] {0} -> Hata: {1}", tier.ProfileName, row.Summary));
                    }
                    finally
                    {
                        if (started)
                        {
                            try { tempEngine.Stop(); } catch { }
                        }
                        try { tempEngine.Dispose(); } catch { }
                        if (started && (shouldCancel == null || !shouldCancel()))
                        {
                            Thread.Sleep(150);
                        }
                    }

                    if (row.PassedCount > 0 && IsBetterStrategyCandidate(row, bestRow))
                    {
                        bestRow = row;
                    }

                    bool stopEarly = false;
                    if (row.Success && stopOnFirstPass)
                    {
                        row.SelectedAsWinner = true;
                        bestRow = row;
                        finalResult.StoppedEarlyOnLightest = true;
                        stopEarly = true;
                    }

                    finalResult.Rows.Add(row);
                    SafeTierCallback(onTierCompleted, row, i + 1, tiers.Length);

                    if (stopEarly)
                    {
                        SafeLog(logger, string.Format("[Sihirbaz] En hafif tam çalışan kademe bulundu: {0}. Tarama erken tamamlandı.", row.ProfileName));
                        break;
                    }
                }
            }
            finally
            {
                if (!string.IsNullOrEmpty(tempProbeListPath) &&
                    !string.Equals(tempProbeListPath, blacklistPath, StringComparison.OrdinalIgnoreCase))
                {
                    try { File.Delete(tempProbeListPath); } catch { }
                }
                try
                {
                    ServicePointManager.DnsRefreshTimeout = prevDnsRefreshTimeout;
                }
                catch
                {
                }
            }

            if (finalResult.Cancelled)
            {
                finalResult.Success = false;
                finalResult.StoppedEarlyOnLightest = false;
                for (int r = 0; r < finalResult.Rows.Count; r++)
                {
                    finalResult.Rows[r].SelectedAsWinner = false;
                }
                finalResult.Details = finalResult.Rows.Count > 0
                    ? string.Format("Tarama kullanıcı tarafından durduruldu ({0}/{1} kademe test edildi).", finalResult.Rows.Count, tiers.Length)
                    : "Tarama kullanıcı tarafından durduruldu.";
            }
            else if (bestRow != null)
            {
                for (int r = 0; r < finalResult.Rows.Count; r++)
                {
                    finalResult.Rows[r].SelectedAsWinner = false;
                }
                bestRow.SelectedAsWinner = true;

                finalResult.Success = bestRow.Success;
                finalResult.RecommendedTierNumber = bestRow.TierNumber;
                finalResult.RecommendedMode = bestRow.Mode;
                finalResult.RecommendedProfileName = bestRow.ProfileName;
                finalResult.RecommendedSpeedImpact = bestRow.SpeedImpact;
                finalResult.RecommendedDnsEndpoint = bestRow.DnsEndpoint;
                finalResult.RecommendedUseDohProxy = bestRow.UseDohProxy;
                finalResult.RecommendedDohEndpointUrl = bestRow.DohEndpointUrl;
                finalResult.RecommendedBlockQuicInitial = bestRow.BlockQuicInitial;
                finalResult.Details = bestRow.Success
                    ? string.Format(
                        "Önerilen: {0} | {1} | DNS: {2} ({3}/{4} hedef, ort. {5} ms)",
                        bestRow.ProfileName,
                        bestRow.SpeedImpact,
                        bestRow.DnsSummary,
                        bestRow.PassedCount,
                        bestRow.TotalCount,
                        bestRow.AvgHandshakeMs)
                    : string.Format(
                        "Kısmi erişim ({0}/{1} hedef) — En iyi sonuç: {2} | DNS: {3}. Antivirüs/ağ kısıtlaması olabilir.",
                        bestRow.PassedCount,
                        bestRow.TotalCount,
                        bestRow.ProfileName,
                        bestRow.DnsSummary);
            }
            else
            {
                finalResult.Success = false;
                string firstReason = finalResult.Rows.Count > 0 ? finalResult.Rows[0].Summary : "Hiçbir kademe hedefe ulaşamadı.";
                finalResult.Details = string.Format("Çalışan bir bypass kademesi bulunamadı ({0}).", firstReason);
            }

            SafeLog(logger, "[Sihirbaz] " + finalResult.Details);
            return finalResult;
        }

        private static bool IsBetterStrategyCandidate(StrategyTestRow candidate, StrategyTestRow currentBest)
        {
            if (candidate == null || candidate.PassedCount <= 0)
            {
                return false;
            }
            if (currentBest == null)
            {
                return true;
            }
            if (candidate.PassedCount != currentBest.PassedCount)
            {
                return candidate.PassedCount > currentBest.PassedCount;
            }

            if (candidate.Success && currentBest.Success)
            {
                if (candidate.TierNumber < currentBest.TierNumber)
                {
                    return currentBest.AvgHandshakeMs + 250 >= candidate.AvgHandshakeMs;
                }
                if (candidate.TierNumber > currentBest.TierNumber)
                {
                    return candidate.AvgHandshakeMs + 250 < currentBest.AvgHandshakeMs;
                }
                return candidate.AvgHandshakeMs < currentBest.AvgHandshakeMs;
            }

            if (candidate.TierNumber != currentBest.TierNumber)
            {
                return candidate.TierNumber < currentBest.TierNumber;
            }

            return candidate.AvgHandshakeMs < currentBest.AvgHandshakeMs;
        }

        private static void SafeTierCallback(
            Action<StrategyTestRow, int, int> callback,
            StrategyTestRow row,
            int completedIndex,
            int totalCount)
        {
            if (callback != null && row != null)
            {
                try
                {
                    callback(row, completedIndex, totalCount);
                }
                catch
                {
                }
            }
        }

        public static RobloxServerInfo GetLatestRobloxServer()
        {
            RobloxServerInfo info = new RobloxServerInfo();
            info.Found = false;
            info.ServerIp = "-";
            info.Port = 0;
            info.RegionName = "-";
            info.PingMs = null;
            info.IsEuropeanRegion = false;
            info.IsHighPingWarning = false;
            info.PingAdvice = string.Empty;
            info.StatusText = "Roblox oyun sunucusu bulunamadı.";

            try
            {
                string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if (string.IsNullOrEmpty(localAppData))
                {
                    info.StatusText = "Roblox günlük dizinine ulaşılamadı.";
                    return info;
                }

                string logsDir = Path.Combine(localAppData, "Roblox", "logs");
                if (!Directory.Exists(logsDir))
                {
                    info.StatusText = "Roblox günlük klasörü henüz oluşturulmamış (Roblox kapalı olabilir).";
                    return info;
                }

                DirectoryInfo dirInfo = new DirectoryInfo(logsDir);
                FileInfo[] files = dirInfo.GetFiles("*.log");
                if (files == null || files.Length == 0)
                {
                    info.StatusText = "Aktif Roblox oturum günlüğü bulunamadı.";
                    return info;
                }

                Array.Sort(files, delegate(FileInfo a, FileInfo b)
                {
                    return b.LastWriteTimeUtc.CompareTo(a.LastWriteTimeUtc);
                });

                DateTime utcNow = DateTime.UtcNow;
                Match selectedMatch = null;
                bool sawDisconnectedSession = false;
                int inspected = 0;

                for (int i = 0; i < files.Length && inspected < 4; i++)
                {
                    FileInfo candidate = files[i];
                    if (candidate == null)
                    {
                        continue;
                    }
                    if ((utcNow - candidate.LastWriteTimeUtc).TotalHours > 4.0)
                    {
                        break;
                    }
                    inspected++;

                    string tailText = ReadFileTailUtf8(candidate.FullName, 65536);
                    if (string.IsNullOrEmpty(tailText))
                    {
                        continue;
                    }

                    MatchCollection matches = RobloxConnectRegex.Matches(tailText);
                    if (matches.Count == 0)
                    {
                        continue;
                    }

                    Match lastInFile = matches[matches.Count - 1];
                    int afterIdx = lastInFile.Index + lastInFile.Length;
                    if (afterIdx < tailText.Length && RobloxDisconnectRegex.IsMatch(tailText.Substring(afterIdx)))
                    {
                        sawDisconnectedSession = true;
                        continue;
                    }

                    selectedMatch = lastInFile;
                    break;
                }

                if (selectedMatch == null)
                {
                    info.StatusText = sawDisconnectedSession
                        ? "Oyun sunucusu bağlantısı sonlandı (lobide bekleniyor)."
                        : "Aktif bir Roblox oyun sunucusu bağlantısı algılanmadı.";
                    return info;
                }

                string ipStr = selectedMatch.Groups[1].Value;
                string portStr = selectedMatch.Groups[2].Value;

                IPAddress parsedIp;
                int parsedPort;
                if (!IPAddress.TryParse(ipStr, out parsedIp) ||
                    parsedIp.AddressFamily != AddressFamily.InterNetwork ||
                    !int.TryParse(portStr, out parsedPort))
                {
                    info.StatusText = "Oyun sunucusu adresi ayrıştırılamadı.";
                    return info;
                }

                string canonicalIp = parsedIp.ToString();
                bool isEuropean;
                string region = MapRobloxServerRegion(parsedIp, out isEuropean);

                info.Found = true;
                info.ServerIp = canonicalIp;
                info.Port = parsedPort;
                info.RegionName = region;
                info.IsEuropeanRegion = isEuropean;

                try
                {
                    using (Ping ping = new Ping())
                    {
                        PingReply reply = ping.Send(canonicalIp, 800);
                        if (reply != null && reply.Status == IPStatus.Success)
                        {
                            info.PingMs = (int)reply.RoundtripTime;
                        }
                    }
                }
                catch
                {
                    info.PingMs = null;
                }

                bool highPing = (info.PingMs.HasValue && info.PingMs.Value >= 110) ||
                                (!isEuropean && info.PingMs.HasValue && info.PingMs.Value >= 95);
                info.IsHighPingWarning = highPing;
                info.PingAdvice = highPing
                    ? string.Format(
                        "Uzak veya yüksek pingli sunucu ({0} • {1} ms). Daha düşük ping için farklı bir sunucuya bağlanmayı deneyebilirsiniz.",
                        region,
                        info.PingMs.Value)
                    : string.Empty;

                info.StatusText = info.PingMs.HasValue
                    ? string.Format("{0}:{1} — {2} ({3} ms)", canonicalIp, parsedPort, region, info.PingMs.Value)
                    : string.Format("{0}:{1} — {2} (ICMP kapalı)", canonicalIp, parsedPort, region);

                return info;
            }
            catch
            {
                info.Found = false;
                info.IsEuropeanRegion = false;
                info.IsHighPingWarning = false;
                info.PingAdvice = string.Empty;
                info.StatusText = "Roblox sunucu bilgisi okunamadı.";
                return info;
            }
        }

        public static string GetActiveNetworkFingerprint()
        {
            try
            {
                NetworkInterface[] nics = NetworkInterface.GetAllNetworkInterfaces();
                if (nics == null || nics.Length == 0)
                {
                    return "DEFAULT";
                }

                for (int i = 0; i < nics.Length; i++)
                {
                    NetworkInterface nic = nics[i];
                    if (IsVirtualOrTunnelNic(nic))
                    {
                        continue;
                    }

                    IPInterfaceProperties ipProps = null;
                    try
                    {
                        ipProps = nic.GetIPProperties();
                    }
                    catch
                    {
                        ipProps = null;
                    }

                    if (ipProps == null || ipProps.GatewayAddresses == null)
                    {
                        continue;
                    }

                    string gatewayIp = null;
                    GatewayIPAddressInformationCollection gws = ipProps.GatewayAddresses;
                    for (int g = 0; g < gws.Count; g++)
                    {
                        GatewayIPAddressInformation gw = gws[g];
                        if (gw != null &&
                            gw.Address != null &&
                            gw.Address.AddressFamily == AddressFamily.InterNetwork &&
                            !IPAddress.Any.Equals(gw.Address))
                        {
                            gatewayIp = gw.Address.ToString();
                            break;
                        }
                    }

                    if (string.IsNullOrEmpty(gatewayIp))
                    {
                        continue;
                    }

                    PhysicalAddress mac = nic.GetPhysicalAddress();
                    string macText = mac != null ? mac.ToString() : string.Empty;
                    string rawMaterial = gatewayIp + "|" + macText + "|" + nic.NetworkInterfaceType;

                    using (SHA256 sha = SHA256.Create())
                    {
                        byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(rawMaterial));
                        StringBuilder hex = new StringBuilder(12);
                        for (int b = 0; b < 6 && b < hash.Length; b++)
                        {
                            hex.Append(hash[b].ToString("X2", CultureInfo.InvariantCulture));
                        }
                        string fingerprint = hex.ToString();
                        return fingerprint.Length == 12 ? fingerprint : "DEFAULT";
                    }
                }
            }
            catch
            {
            }

            return "DEFAULT";
        }

        public static bool MeasureHostPingStats(
            string hostOrIp,
            int count,
            int timeoutMs,
            out int? avgPingMs,
            out int? jitterMs,
            out double packetLossPercent)
        {
            avgPingMs = null;
            jitterMs = null;
            packetLossPercent = 100.0;

            if (count < 1)
            {
                count = 1;
            }
            else if (count > 6)
            {
                count = 6;
            }

            if (timeoutMs < 1)
            {
                timeoutMs = 800;
            }

            if (string.IsNullOrWhiteSpace(hostOrIp))
            {
                return false;
            }

            try
            {
                IPAddress targetIp = ResolveIpv4Address(hostOrIp.Trim());
                if (targetIp == null)
                {
                    return false;
                }

                int successCount = 0;
                long sumRtt = 0;
                int minRtt = int.MaxValue;
                int maxRtt = int.MinValue;

                using (Ping ping = new Ping())
                {
                    for (int i = 0; i < count; i++)
                    {
                        try
                        {
                            PingReply reply = ping.Send(targetIp, timeoutMs);
                            if (reply != null && reply.Status == IPStatus.Success)
                            {
                                int rtt = (int)reply.RoundtripTime;
                                sumRtt += rtt;
                                if (rtt < minRtt)
                                {
                                    minRtt = rtt;
                                }
                                if (rtt > maxRtt)
                                {
                                    maxRtt = rtt;
                                }
                                successCount++;
                            }
                        }
                        catch
                        {
                        }
                    }
                }

                packetLossPercent = Math.Round(((count - successCount) * 100.0) / count, 1, MidpointRounding.AwayFromZero);

                if (successCount > 0)
                {
                    avgPingMs = (int)Math.Round((double)sumRtt / successCount, MidpointRounding.AwayFromZero);
                    jitterMs = successCount == 1 ? 0 : (maxRtt - minRtt);
                    return true;
                }

                avgPingMs = null;
                jitterMs = null;
                packetLossPercent = 100.0;
                return false;
            }
            catch
            {
                avgPingMs = null;
                jitterMs = null;
                packetLossPercent = 100.0;
                return false;
            }
        }

        public static string RunStartupHealthCleanup()
        {
            bool cleanedGoodbyeDpi = false;
            bool backupCleaned = false;

            try
            {
                Process[] procs = Process.GetProcessesByName("goodbyedpi");
                if (procs != null)
                {
                    for (int i = 0; i < procs.Length; i++)
                    {
                        Process proc = procs[i];
                        if (proc == null)
                        {
                            continue;
                        }

                        try
                        {
                            if (!proc.HasExited)
                            {
                                proc.Kill();
                                proc.WaitForExit(1500);
                                cleanedGoodbyeDpi = true;
                            }
                        }
                        catch
                        {
                        }
                        finally
                        {
                            try { proc.Dispose(); } catch { }
                        }
                    }
                }
            }
            catch
            {
            }

            try
            {
                ServiceController[] services = ServiceController.GetServices();
                if (services != null)
                {
                    for (int i = 0; i < services.Length; i++)
                    {
                        ServiceController sc = services[i];
                        if (sc == null)
                        {
                            continue;
                        }

                        try
                        {
                            if (string.Equals(sc.ServiceName, "GoodbyeDPI", StringComparison.OrdinalIgnoreCase))
                            {
                                ServiceControllerStatus status = sc.Status;
                                if (status == ServiceControllerStatus.Running ||
                                    status == ServiceControllerStatus.StartPending ||
                                    status == ServiceControllerStatus.Paused)
                                {
                                    if (sc.CanStop)
                                    {
                                        sc.Stop();
                                        sc.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromMilliseconds(2500));
                                        cleanedGoodbyeDpi = true;
                                    }
                                }
                            }
                        }
                        catch
                        {
                        }
                        finally
                        {
                            try { sc.Dispose(); } catch { }
                        }
                    }
                }
            }
            catch
            {
            }

            try
            {
                using (RegistryKey backupKey = Registry.CurrentUser.OpenSubKey(LatencyBackupRegPath, false))
                {
                    if (backupKey != null)
                    {
                        bool corrupted = false;
                        try
                        {
                            backupKey.GetValueNames();
                            object savedObj = backupKey.GetValue("BackupSaved");
                            if (savedObj != null)
                            {
                                int savedVal = Convert.ToInt32(savedObj);
                                if (savedVal != 0 && savedVal != 1)
                                {
                                    corrupted = true;
                                }
                            }

                            string[] subKeys = backupKey.GetSubKeyNames();
                            if (subKeys != null)
                            {
                                for (int s = 0; s < subKeys.Length; s++)
                                {
                                    using (RegistryKey sub = backupKey.OpenSubKey(subKeys[s], false))
                                    {
                                        if (sub != null)
                                        {
                                            sub.GetValueNames();
                                        }
                                    }
                                }
                            }
                        }
                        catch
                        {
                            corrupted = true;
                        }

                        if (corrupted)
                        {
                            try
                            {
                                Registry.CurrentUser.DeleteSubKeyTree(LatencyBackupRegPath, false);
                                backupCleaned = true;
                            }
                            catch
                            {
                            }
                        }
                    }
                }
            }
            catch
            {
                try
                {
                    Registry.CurrentUser.DeleteSubKeyTree(LatencyBackupRegPath, false);
                    backupCleaned = true;
                }
                catch
                {
                }
            }

            if (cleanedGoodbyeDpi && backupCleaned)
            {
                return "Başlangıç kontrolü: çakışan GoodbyeDPI ve bozuk gecikme yedeği temizlendi.";
            }
            if (cleanedGoodbyeDpi)
            {
                return "Başlangıç kontrolü: çakışan GoodbyeDPI temizlendi.";
            }
            if (backupCleaned)
            {
                return "Başlangıç kontrolü: bozuk gecikme yedeği temizlendi.";
            }
            return "Başlangıç sağlık kontrolü temiz (çakışan süreç yok).";
        }

        private static IPAddress ResolveIpv4Address(string hostOrIp)
        {
            IPAddress parsed;
            if (IPAddress.TryParse(hostOrIp, out parsed))
            {
                return parsed.AddressFamily == AddressFamily.InterNetwork ? parsed : null;
            }

            IPAddress[] addresses = Dns.GetHostAddresses(hostOrIp);
            if (addresses != null)
            {
                for (int i = 0; i < addresses.Length; i++)
                {
                    if (addresses[i] != null && addresses[i].AddressFamily == AddressFamily.InterNetwork)
                    {
                        return addresses[i];
                    }
                }
            }

            return null;
        }

        public static string GetWindowsDefenderGuideText()
        {
            return
                "Windows Güvenliği (Defender) veya antivirüs yazılımı WinDivert64.sys sürücüsünü engellerse:\r\n" +
                "1. Başlat > Windows Güvenliği > Virüs ve tehdit koruması bölümünü açın.\r\n" +
                "2. 'Virüs ve tehdit koruması ayarları' altından 'Ayarları yönet'e tıklayın.\r\n" +
                "3. 'Dışlamalar' (Exclusions) bölümünde 'Dışlama ekle veya kaldır' > 'Bir dışlama ekle' > 'Klasör' seçin.\r\n" +
                "4. Uygulamanın bulunduğu klasörü seçip onaylayın (WinDivert.dll ve WinDivert64.sys bu klasördedir).";
        }

        public static bool OpenWindowsDefenderSettings(out string error)
        {
            error = null;
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = "ms-settings:windowsdefender";
                psi.UseShellExecute = true;
                Process.Start(psi);
                return true;
            }
            catch (Exception ex)
            {
                error = SanitizePathText(ex.Message);
                return false;
            }
        }

        public static LatencyTweaksStatus GetWindowsLatencyTweaksStatus()
        {
            LatencyTweaksStatus status = new LatencyTweaksStatus();
            status.IsApplied = false;
            status.HasBackup = false;
            status.Details = "Varsayılan Windows ağ ayarları etkin.";

            try
            {
                using (RegistryKey backupKey = Registry.CurrentUser.OpenSubKey(LatencyBackupRegPath, false))
                {
                    if (backupKey != null)
                    {
                        object savedVal = backupKey.GetValue("BackupSaved");
                        if (savedVal != null && Convert.ToInt32(savedVal) == 1)
                        {
                            status.HasBackup = true;
                        }
                    }
                }

                bool throttlingDisabled = false;
                using (RegistryKey mmKey = Registry.LocalMachine.OpenSubKey(MultimediaSysProfileRegPath, false))
                {
                    if (mmKey != null)
                    {
                        object nti = mmKey.GetValue("NetworkThrottlingIndex");
                        if (nti != null && Convert.ToInt32(nti) == -1)
                        {
                            throttlingDisabled = true;
                        }
                    }
                }

                List<string> nicGuids = GetActivePhysicalIpv4NicGuids();
                int optimizedNicCount = 0;
                for (int i = 0; i < nicGuids.Count; i++)
                {
                    using (RegistryKey nicKey = Registry.LocalMachine.OpenSubKey(TcpipInterfacesRegPath + "\\" + nicGuids[i], false))
                    {
                        if (nicKey == null)
                        {
                            continue;
                        }
                        object ackFreq = nicKey.GetValue("TcpAckFrequency");
                        object noDelay = nicKey.GetValue("TCPNoDelay");
                        if (ackFreq != null && noDelay != null &&
                            Convert.ToInt32(ackFreq) == 1 && Convert.ToInt32(noDelay) == 1)
                        {
                            optimizedNicCount++;
                        }
                    }
                }

                if (throttlingDisabled && (nicGuids.Count == 0 || optimizedNicCount > 0))
                {
                    status.IsApplied = true;
                    status.Details = string.Format(
                        "Aktif (NetworkThrottlingIndex=-1, {0}/{1} bağdaştırıcı optimize{2}).",
                        optimizedNicCount,
                        nicGuids.Count,
                        status.HasBackup ? ", yedek mevcut" : string.Empty);
                }
                else if (throttlingDisabled || optimizedNicCount > 0)
                {
                    status.IsApplied = false;
                    status.Details = string.Format(
                        "Kısmi durum (Throttling={0}, {1}/{2} bağdaştırıcı optimize).",
                        throttlingDisabled ? "-1" : "varsayılan",
                        optimizedNicCount,
                        nicGuids.Count);
                }
                else
                {
                    status.IsApplied = false;
                    status.Details = status.HasBackup
                        ? "Varsayılan ayarlar etkin (eski yedek mevcut)."
                        : "Varsayılan Windows ağ ayarları etkin.";
                }
            }
            catch
            {
                status.Details = "Kayıt defteri durumu okunamadı.";
            }

            return status;
        }

        public static bool ApplyWindowsLatencyTweaks(bool enable, out string message)
        {
            message = null;

            try
            {
                if (enable)
                {
                    return ApplyLatencyTweaksInternal(out message);
                }
                return RestoreLatencyTweaksInternal(out message);
            }
            catch (UnauthorizedAccessException)
            {
                message = "Sistem kayıt defterine (HKLM) yazma izni reddedildi. Lütfen uygulamayı Yönetici olarak çalıştırın.";
                return false;
            }
            catch (SecurityException)
            {
                message = "Sistem kayıt defterine erişim güvenlik ilkesi tarafından reddedildi. Lütfen Yönetici olarak çalıştırın.";
                return false;
            }
            catch (Exception ex)
            {
                message = "Ağ ince ayarı uygulanamadı: " + SanitizePathText(ex.Message);
                return false;
            }
        }

        public static bool FlushDnsCacheFast()
        {
            try
            {
                ServicePointManager.DnsRefreshTimeout = 0;
                uint result = DnsFlushResolverCacheNative();
                return result != 0;
            }
            catch
            {
                return false;
            }
        }

        public static bool FlushDnsCache(Action<string> logger = null)
        {
            if (FlushDnsCacheFast())
            {
                SafeLog(logger, "[DNS] Windows DNS önbelleği temizlendi (DnsFlushResolverCache).");
                return true;
            }

            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = "ipconfig.exe";
                psi.Arguments = "/flushdns";
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;

                using (Process proc = Process.Start(psi))
                {
                    if (proc == null)
                    {
                        SafeLog(logger, "[DNS] ipconfig.exe başlatılamadı.");
                        return false;
                    }

                    string stdout = proc.StandardOutput.ReadToEnd();
                    string stderr = proc.StandardError.ReadToEnd();
                    proc.WaitForExit(5000);

                    if (proc.ExitCode == 0)
                    {
                        SafeLog(logger, "[DNS] Windows DNS önbelleği temizlendi (ipconfig /flushdns).");
                        return true;
                    }

                    string msg = !string.IsNullOrEmpty(stderr) ? stderr.Trim() : stdout.Trim();
                    SafeLog(logger, string.Format("[DNS] Önbellek temizleme başarısız (kod {0}): {1}", proc.ExitCode, msg));
                    return false;
                }
            }
            catch (Exception ex)
            {
                SafeLog(logger, "[DNS] Önbellek temizleme hatası: " + ex.Message);
                return false;
            }
        }

        public static Task PrewarmRobloxDnsAsync(string dnsServerIp, Action<string> logger = null)
        {
            return PrewarmRobloxDnsAsync(dnsServerIp, false, logger);
        }

        public static Task PrewarmRobloxDnsAsync(string dnsServerIp, bool useDohProxy, Action<string> logger = null)
        {
            string targetDns = string.IsNullOrEmpty(dnsServerIp) ? "1.1.1.1" : dnsServerIp.Trim();

            return Task.Factory.StartNew(delegate
            {
                IPAddress dnsAddr;
                int dnsPort;
                if (!ParseDnsEndpoint(targetDns, out dnsAddr, out dnsPort))
                {
                    dnsAddr = IPAddress.Parse("1.1.1.1");
                    dnsPort = 53;
                    targetDns = "1.1.1.1";
                }

                List<string> domains = BuildRobloxPrewarmDomainList();
                int warmed = 0;
                SafeLog(logger, string.Format(
                    "[DNS Isıtma] {0} Roblox/CDN alan adı ({1}) ısıtılıyor...",
                    domains.Count,
                    useDohProxy ? "Şifreli DoH" : targetDns));

                int workerCount = useDohProxy ? 6 : domains.Count;
                if (workerCount > domains.Count)
                {
                    workerCount = domains.Count;
                }

                int nextIdx = -1;
                Task[] tasks = new Task[workerCount];
                for (int w = 0; w < workerCount; w++)
                {
                    tasks[w] = Task.Factory.StartNew(delegate
                    {
                        while (true)
                        {
                            int idx = Interlocked.Increment(ref nextIdx);
                            if (idx >= domains.Count)
                            {
                                break;
                            }

                            string domain = domains[idx];
                            if (useDohProxy)
                            {
                                // Resolve via OS resolver -> intercepted by WinDivert DoH proxy, warming both _dohCache and dnscache without plaintext UDP 53 leaks
                                try
                                {
                                    IAsyncResult ar = Dns.BeginGetHostAddresses(domain, null, null);
                                    if (ar.AsyncWaitHandle.WaitOne(1400))
                                    {
                                        IPAddress[] addrs = Dns.EndGetHostAddresses(ar);
                                        if (addrs != null && addrs.Length > 0)
                                        {
                                            Interlocked.Increment(ref warmed);
                                        }
                                    }
                                }
                                catch
                                {
                                }
                            }
                            else
                            {
                                string ip;
                                int ms;
                                string err;
                                if (QueryDnsARecord(dnsAddr, dnsPort, domain, 600, out ip, out ms, out err) && !IsBogonOrPrivateIpv4(ip))
                                {
                                    Interlocked.Increment(ref warmed);
                                }

                                // Also touch system resolver briefly so OS dnscache stores the redirected entry
                                try
                                {
                                    IAsyncResult ar = Dns.BeginGetHostAddresses(domain, null, null);
                                    if (ar.AsyncWaitHandle.WaitOne(500))
                                    {
                                        Dns.EndGetHostAddresses(ar);
                                    }
                                }
                                catch
                                {
                                }
                            }
                        }
                    });
                }

                Task.WaitAll(tasks);
                SafeLog(logger, string.Format("[DNS Isıtma] Tamamlandı ({0}/{1} alan adı hazır).", warmed, domains.Count));
            });
        }

        public static bool IsAutoStartEnabled()
        {
            try
            {
                string stdout;
                string stderr;
                int exitCode = RunProcessCapture("schtasks.exe", string.Format("/Query /TN \"{0}\"", AutoStartTaskName), 4000, out stdout, out stderr);
                return exitCode == 0;
            }
            catch
            {
                return false;
            }
        }

        public static bool SetAutoStart(bool enable, string exePath, out string error)
        {
            error = null;

            try
            {
                if (!enable)
                {
                    string delOut;
                    string delErr;
                    int delCode = RunProcessCapture(
                        "schtasks.exe",
                        string.Format("/Delete /TN \"{0}\" /F", AutoStartTaskName),
                        5000,
                        out delOut,
                        out delErr);

                    if (delCode == 0 || !IsAutoStartEnabled())
                    {
                        return true;
                    }

                    error = !string.IsNullOrEmpty(delErr) ? delErr.Trim() : delOut.Trim();
                    if (string.IsNullOrEmpty(error))
                    {
                        error = string.Format("Zamanlanmış görev silinemedi (kod {0}).", delCode);
                    }
                    return false;
                }

                if (string.IsNullOrEmpty(exePath) || !File.Exists(exePath))
                {
                    error = "Uygulama yürütülebilir dosya yolu geçersiz veya bulunamadı.";
                    return false;
                }

                string workDir = Path.GetDirectoryName(exePath) ?? string.Empty;
                string xmlContent =
                    "<?xml version=\"1.0\" encoding=\"UTF-16\"?>\r\n" +
                    "<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">\r\n" +
                    "  <RegistrationInfo>\r\n" +
                    "    <Description>VeloDPI otomatik baslatma gorevi</Description>\r\n" +
                    "  </RegistrationInfo>\r\n" +
                    "  <Triggers>\r\n" +
                    "    <LogonTrigger>\r\n" +
                    "      <Enabled>true</Enabled>\r\n" +
                    "      <Delay>PT3S</Delay>\r\n" +
                    "    </LogonTrigger>\r\n" +
                    "  </Triggers>\r\n" +
                    "  <Principals>\r\n" +
                    "    <Principal id=\"Author\">\r\n" +
                    "      <LogonType>InteractiveToken</LogonType>\r\n" +
                    "      <RunLevel>HighestAvailable</RunLevel>\r\n" +
                    "    </Principal>\r\n" +
                    "  </Principals>\r\n" +
                    "  <Settings>\r\n" +
                    "    <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>\r\n" +
                    "    <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>\r\n" +
                    "    <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>\r\n" +
                    "    <AllowHardTerminate>true</AllowHardTerminate>\r\n" +
                    "    <StartWhenAvailable>true</StartWhenAvailable>\r\n" +
                    "    <RunOnlyIfNetworkAvailable>false</RunOnlyIfNetworkAvailable>\r\n" +
                    "    <AllowStartOnDemand>true</AllowStartOnDemand>\r\n" +
                    "    <Enabled>true</Enabled>\r\n" +
                    "    <Hidden>false</Hidden>\r\n" +
                    "    <RunOnlyIfIdle>false</RunOnlyIfIdle>\r\n" +
                    "    <WakeToRun>false</WakeToRun>\r\n" +
                    "    <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>\r\n" +
                    "    <Priority>5</Priority>\r\n" +
                    "  </Settings>\r\n" +
                    "  <Actions Context=\"Author\">\r\n" +
                    "    <Exec>\r\n" +
                    "      <Command>" + SecurityElement.Escape(exePath) + "</Command>\r\n" +
                    "      <Arguments>--autostart</Arguments>\r\n" +
                    "      <WorkingDirectory>" + SecurityElement.Escape(workDir) + "</WorkingDirectory>\r\n" +
                    "    </Exec>\r\n" +
                    "  </Actions>\r\n" +
                    "</Task>\r\n";

                string tempXmlPath = Path.Combine(Path.GetTempPath(), "VeloDPI_AutoStart_" + Guid.NewGuid().ToString("N") + ".xml");
                string stdout = string.Empty;
                string stderr = string.Empty;
                int exitCode = -1;
                try
                {
                    File.WriteAllText(tempXmlPath, xmlContent, Encoding.Unicode);
                    string xmlArgs = string.Format("/Create /TN \"{0}\" /XML \"{1}\" /F", AutoStartTaskName, tempXmlPath);
                    exitCode = RunProcessCapture("schtasks.exe", xmlArgs, 6000, out stdout, out stderr);
                }
                finally
                {
                    try { if (File.Exists(tempXmlPath)) File.Delete(tempXmlPath); } catch { }
                }

                if (exitCode == 0)
                {
                    return true;
                }

                // Fallback to CLI parameters if XML import is rejected by system policy
                string taskRun = "\"" + exePath + "\" --autostart";
                string escapedTaskRun = taskRun.Replace("\"", "\\\"");
                string args = string.Format(
                    "/Create /TN \"{0}\" /TR \"{1}\" /SC ONLOGON /RL HIGHEST /F",
                    AutoStartTaskName,
                    escapedTaskRun);
                exitCode = RunProcessCapture("schtasks.exe", args, 6000, out stdout, out stderr);
                if (exitCode == 0)
                {
                    return true;
                }

                error = !string.IsNullOrEmpty(stderr) ? stderr.Trim() : stdout.Trim();
                if (string.IsNullOrEmpty(error))
                {
                    error = string.Format("Otomatik başlatma görevi oluşturulamadı (kod {0}).", exitCode);
                }
                return false;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private static List<string> BuildRobloxPrewarmDomainList()
        {
            List<string> domains = new List<string>(25);
            domains.Add("www.roblox.com");
            domains.Add("tr.rbxcdn.com");
            domains.Add("assetdelivery.roblox.com");
            domains.Add("apis.roblox.com");
            domains.Add("games.roblox.com");
            domains.Add("gamejoin.roblox.com");
            domains.Add("ecsv2.roblox.com");
            domains.Add("metrics.roblox.com");
            domains.Add("thumbnails.roblox.com");

            for (int i = 0; i <= 7; i++)
            {
                domains.Add(string.Format("c{0}.rbxcdn.com", i));
                domains.Add(string.Format("t{0}.rbxcdn.com", i));
            }
            return domains;
        }

        private static bool QueryDnsARecord(
            IPAddress dnsServer,
            int dnsPort,
            string domain,
            int timeoutMs,
            out string resolvedIp,
            out int latencyMs,
            out string error)
        {
            resolvedIp = null;
            latencyMs = 0;
            error = null;

            byte tx0;
            byte tx1;
            byte[] queryPacket = BuildDnsQueryPacket(domain, out tx0, out tx1);
            if (queryPacket == null)
            {
                error = "Geçersiz alan adı";
                return false;
            }

            ushort registeredPort = 0;
            bool portRegistered = false;
            try
            {
                using (UdpClient udp = new UdpClient(AddressFamily.InterNetwork))
                {
                    udp.Client.Bind(new IPEndPoint(IPAddress.Any, 0));
                    registeredPort = (ushort)((IPEndPoint)udp.Client.LocalEndPoint).Port;
                    DpiEngine.SetBypassDnsSourcePort(registeredPort, true);
                    portRegistered = true;

                    udp.Client.SendTimeout = timeoutMs;
                    udp.Client.ReceiveTimeout = timeoutMs;
                    IPEndPoint targetEp = new IPEndPoint(dnsServer, dnsPort);

                    Stopwatch sw = Stopwatch.StartNew();
                    udp.Send(queryPacket, queryPacket.Length, targetEp);

                    IPEndPoint remoteEp = new IPEndPoint(IPAddress.Any, 0);
                    byte[] resp = udp.Receive(ref remoteEp);
                    sw.Stop();
                    latencyMs = (int)sw.ElapsedMilliseconds;

                    if (resp == null || resp.Length < 12)
                    {
                        error = "Kısa DNS yanıtı";
                        return false;
                    }

                    if (resp[0] != tx0 || resp[1] != tx1)
                    {
                        error = "Geçersiz DNS işlem kimliği";
                        return false;
                    }

                    int rcode = resp[3] & 0x0F;
                    if (rcode != 0)
                    {
                        error = string.Format("DNS Hatası (RCODE {0})", rcode);
                        return false;
                    }

                    int qdCount = (resp[4] << 8) | resp[5];
                    int anCount = (resp[6] << 8) | resp[7];
                    if (anCount == 0)
                    {
                        error = "A kaydı yok";
                        return false;
                    }

                    int pos = 12;
                    for (int q = 0; q < qdCount; q++)
                    {
                        pos = SkipDnsName(resp, pos);
                        if (pos < 0 || pos + 4 > resp.Length)
                        {
                            error = "Bozuk DNS soru bölümü";
                            return false;
                        }
                        pos += 4;
                    }

                    for (int a = 0; a < anCount; a++)
                    {
                        pos = SkipDnsName(resp, pos);
                        if (pos < 0 || pos + 10 > resp.Length)
                        {
                            break;
                        }

                        int rtype = (resp[pos] << 8) | resp[pos + 1];
                        int rdlen = (resp[pos + 8] << 8) | resp[pos + 9];
                        pos += 10;

                        if (pos + rdlen > resp.Length)
                        {
                            break;
                        }

                        if (rtype == 1 && rdlen == 4)
                        {
                            resolvedIp = string.Format("{0}.{1}.{2}.{3}", resp[pos], resp[pos + 1], resp[pos + 2], resp[pos + 3]);
                            return true;
                        }

                        pos += rdlen;
                    }

                    error = "IPv4 A kaydı bulunamadı";
                    return false;
                }
            }
            catch (SocketException sex)
            {
                if (sex.SocketErrorCode == SocketError.TimedOut)
                {
                    error = "Zaman aşımı";
                }
                else
                {
                    error = sex.Message;
                }
                return false;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
            finally
            {
                if (portRegistered)
                {
                    DpiEngine.SetBypassDnsSourcePort(registeredPort, false);
                }
            }
        }

        private static byte[] BuildDnsQueryPacket(string domain, out byte tx0, out byte tx1)
        {
            lock (RngLock)
            {
                tx0 = (byte)Rng.Next(1, 255);
                tx1 = (byte)Rng.Next(1, 255);
            }

            string clean = domain.Trim().TrimEnd('.');
            if (string.IsNullOrEmpty(clean))
            {
                return null;
            }

            string[] labels = clean.Split('.');
            List<byte> pkt = new List<byte>(64);

            pkt.Add(tx0);
            pkt.Add(tx1);
            pkt.Add(0x01); // RD = 1
            pkt.Add(0x00);
            pkt.Add(0x00); pkt.Add(0x01); // QDCOUNT = 1
            pkt.Add(0x00); pkt.Add(0x00); // ANCOUNT = 0
            pkt.Add(0x00); pkt.Add(0x00); // NSCOUNT = 0
            pkt.Add(0x00); pkt.Add(0x00); // ARCOUNT = 0

            for (int i = 0; i < labels.Length; i++)
            {
                string label = labels[i];
                if (string.IsNullOrEmpty(label) || label.Length > 63)
                {
                    return null;
                }
                byte[] bytes = Encoding.ASCII.GetBytes(label);
                if (bytes.Length > 63)
                {
                    return null;
                }
                pkt.Add((byte)bytes.Length);
                pkt.AddRange(bytes);
            }

            pkt.Add(0x00); // End of QNAME
            pkt.Add(0x00); pkt.Add(0x01); // QTYPE = A (1)
            pkt.Add(0x00); pkt.Add(0x01); // QCLASS = IN (1)
            return pkt.ToArray();
        }

        private static int SkipDnsName(byte[] buf, int pos)
        {
            int steps = 0;
            while (pos < buf.Length && steps < 64)
            {
                steps++;
                byte len = buf[pos];
                if (len == 0)
                {
                    return pos + 1;
                }
                if ((len & 0xC0) == 0xC0)
                {
                    if (pos + 2 > buf.Length)
                    {
                        return -1;
                    }
                    return pos + 2;
                }
                if ((len & 0xC0) != 0)
                {
                    return -1;
                }
                pos += 1 + len;
            }
            return -1;
        }

        private static int RunProcessCapture(string fileName, string arguments, int timeoutMs, out string stdout, out string stderr)
        {
            stdout = string.Empty;
            stderr = string.Empty;

            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = fileName;
            psi.Arguments = arguments;
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;

            using (Process proc = Process.Start(psi))
            using (ManualResetEventSlim outDone = new ManualResetEventSlim(false))
            using (ManualResetEventSlim errDone = new ManualResetEventSlim(false))
            {
                if (proc == null)
                {
                    return -1;
                }

                StringBuilder outSb = new StringBuilder();
                StringBuilder errSb = new StringBuilder();

                proc.OutputDataReceived += delegate(object sender, DataReceivedEventArgs e)
                {
                    if (e.Data == null)
                    {
                        outDone.Set();
                    }
                    else
                    {
                        outSb.AppendLine(e.Data);
                    }
                };
                proc.ErrorDataReceived += delegate(object sender, DataReceivedEventArgs e)
                {
                    if (e.Data == null)
                    {
                        errDone.Set();
                    }
                    else
                    {
                        errSb.AppendLine(e.Data);
                    }
                };

                proc.BeginOutputReadLine();
                proc.BeginErrorReadLine();

                if (!proc.WaitForExit(timeoutMs))
                {
                    try { proc.Kill(); } catch { }
                    return -1;
                }

                outDone.Wait(500);
                errDone.Wait(500);

                stdout = outSb.ToString();
                stderr = errSb.ToString();
                return proc.ExitCode;
            }
        }

        private static bool MeasureIcmpPingAndJitter(
            string targetIp,
            int pingCount,
            int pingTimeoutMs,
            out int? avgPingMs,
            out int? jitterMs,
            out string failStatus,
            out string errorMessage)
        {
            avgPingMs = null;
            jitterMs = null;
            failStatus = "Ping Zaman Aşımı";
            errorMessage = null;

            if (pingCount < 1)
            {
                pingCount = 1;
            }

            try
            {
                int successCount = 0;
                long sumRtt = 0;
                int minRtt = int.MaxValue;
                int maxRtt = int.MinValue;
                IPStatus lastNonSuccess = IPStatus.Unknown;

                using (Ping ping = new Ping())
                {
                    for (int i = 0; i < pingCount; i++)
                    {
                        PingReply reply = ping.Send(targetIp, pingTimeoutMs);
                        if (reply != null && reply.Status == IPStatus.Success)
                        {
                            int rtt = (int)reply.RoundtripTime;
                            sumRtt += rtt;
                            if (rtt < minRtt)
                            {
                                minRtt = rtt;
                            }
                            if (rtt > maxRtt)
                            {
                                maxRtt = rtt;
                            }
                            successCount++;
                        }
                        else if (reply != null)
                        {
                            lastNonSuccess = reply.Status;
                        }
                    }
                }

                if (successCount > 0)
                {
                    avgPingMs = (int)Math.Round((double)sumRtt / successCount, MidpointRounding.AwayFromZero);
                    jitterMs = successCount == 1 ? 0 : (maxRtt - minRtt);
                    failStatus = null;
                    return true;
                }

                failStatus = lastNonSuccess != IPStatus.Unknown
                    ? string.Format("Ping: {0}", lastNonSuccess)
                    : "Ping Zaman Aşımı";
                return false;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
                failStatus = string.Format("Ping hatası: {0}", ex.Message);
                return false;
            }
        }

        private static DiagnosticCheckRow CheckWinDivertReadiness()
        {
            DiagnosticCheckRow row = new DiagnosticCheckRow();
            row.CheckName = "WinDivert Sürücü ve Filtre";

            bool hasDll = ResolveFilePathInAppOrCwd("WinDivert.dll") != null;
            bool hasSys = ResolveFilePathInAppOrCwd("WinDivert64.sys") != null;

            string filterErr;
            bool filterOk = DpiEngine.TestFilterCompilation("1.1.1.1", out filterErr);

            if (hasDll && hasSys && filterOk)
            {
                row.Passed = true;
                row.Details = "WinDivert.dll ve WinDivert64.sys mevcut; filtre derlemesi başarılı.";
                row.Recommendation = "Sürücü bileşenleri çalışmaya hazır.";
                return row;
            }

            List<string> issues = new List<string>(3);
            if (!hasDll)
            {
                issues.Add("WinDivert.dll eksik");
            }
            if (!hasSys)
            {
                issues.Add("WinDivert64.sys eksik");
            }
            if (!filterOk)
            {
                issues.Add(string.IsNullOrEmpty(filterErr) ? "Filtre derlenemedi" : filterErr);
            }

            row.Passed = false;
            row.Details = string.Join(" | ", issues.ToArray());
            row.Recommendation = "WinDivert.dll ve WinDivert64.sys dosyalarının uygulama klasöründe olduğundan ve antivirüs tarafından engellenmediğinden emin olun.";
            return row;
        }

        private static string ResolveFilePathInAppOrCwd(string relativePath)
        {
            if (string.IsNullOrEmpty(relativePath))
            {
                return null;
            }

            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                if (!string.IsNullOrEmpty(baseDir))
                {
                    string candidate = Path.Combine(baseDir, relativePath);
                    if (File.Exists(candidate))
                    {
                        return candidate;
                    }
                }
            }
            catch
            {
            }

            try
            {
                string cwd = Directory.GetCurrentDirectory();
                if (!string.IsNullOrEmpty(cwd))
                {
                    string candidate = Path.Combine(cwd, relativePath);
                    if (File.Exists(candidate))
                    {
                        return candidate;
                    }
                }
            }
            catch
            {
            }

            return null;
        }

        private static DiagnosticCheckRow CheckConflictingSoftware()
        {
            DiagnosticCheckRow row = new DiagnosticCheckRow();
            row.CheckName = "Çakışan Yazılım / Servis";

            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            List<string> conflicts = new List<string>();
            bool hasKaspersky = false;

            try
            {
                Process[] procs = Process.GetProcesses();
                for (int i = 0; i < procs.Length; i++)
                {
                    Process p = procs[i];
                    try
                    {
                        string pname = p.ProcessName;
                        if (string.IsNullOrEmpty(pname))
                        {
                            continue;
                        }

                        if (string.Equals(pname, "goodbyedpi", StringComparison.OrdinalIgnoreCase))
                        {
                            if (seen.Add("GoodbyeDPI"))
                            {
                                conflicts.Add("GoodbyeDPI (goodbyedpi.exe)");
                            }
                        }
                        else if (string.Equals(pname, "winws", StringComparison.OrdinalIgnoreCase))
                        {
                            if (seen.Add("winws"))
                            {
                                conflicts.Add("Zapret (winws.exe)");
                            }
                        }
                        else if (string.Equals(pname, "warp-svc", StringComparison.OrdinalIgnoreCase) ||
                                 string.Equals(pname, "Cloudflare WARP", StringComparison.OrdinalIgnoreCase))
                        {
                            if (seen.Add("Cloudflare WARP"))
                            {
                                conflicts.Add("Cloudflare WARP (warp-svc)");
                            }
                        }
                        else if (string.Equals(pname, "avp", StringComparison.OrdinalIgnoreCase) ||
                                 string.Equals(pname, "avpui", StringComparison.OrdinalIgnoreCase))
                        {
                            hasKaspersky = true;
                            if (seen.Add("Kaspersky"))
                            {
                                conflicts.Add("Kaspersky (avp)");
                            }
                        }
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

            try
            {
                ServiceController[] services = ServiceController.GetServices();
                for (int i = 0; i < services.Length; i++)
                {
                    ServiceController sc = services[i];
                    try
                    {
                        ServiceControllerStatus st = sc.Status;
                        bool active = st == ServiceControllerStatus.Running ||
                                      st == ServiceControllerStatus.StartPending ||
                                      st == ServiceControllerStatus.Paused;
                        if (!active)
                        {
                            continue;
                        }

                        string sname = sc.ServiceName == null ? string.Empty : sc.ServiceName;
                        string dname = sc.DisplayName == null ? string.Empty : sc.DisplayName;

                        if (string.Equals(sname, "GoodbyeDPI", StringComparison.OrdinalIgnoreCase))
                        {
                            if (seen.Add("GoodbyeDPI"))
                            {
                                conflicts.Add("GoodbyeDPI Servisi");
                            }
                        }
                        else if (string.Equals(sname, "CloudflareWARP", StringComparison.OrdinalIgnoreCase) ||
                                 string.Equals(sname, "warp-svc", StringComparison.OrdinalIgnoreCase) ||
                                 dname.IndexOf("Cloudflare WARP", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            if (seen.Add("Cloudflare WARP"))
                            {
                                conflicts.Add("Cloudflare WARP Servisi");
                            }
                        }
                        else if (sname.StartsWith("AVP", StringComparison.OrdinalIgnoreCase) ||
                                 dname.IndexOf("Kaspersky", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            hasKaspersky = true;
                            if (seen.Add("Kaspersky"))
                            {
                                conflicts.Add("Kaspersky Servisi");
                            }
                        }
                        else if (sname.IndexOf("winws", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                 sname.IndexOf("zapret", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            if (seen.Add("winws"))
                            {
                                conflicts.Add("Zapret (winws) Servisi");
                            }
                        }
                    }
                    catch
                    {
                    }
                    finally
                    {
                        sc.Dispose();
                    }
                }
            }
            catch
            {
            }

            if (conflicts.Count == 0)
            {
                row.Passed = true;
                row.Details = "Çakışan DPI aracı (GoodbyeDPI/winws), WARP veya Kaspersky engeli algılanmadı.";
                row.Recommendation = "Ek işlem gerekmiyor.";
            }
            else
            {
                row.Passed = false;
                row.Details = "Algılanan çakışmalar: " + string.Join(", ", conflicts.ToArray());
                row.Recommendation = hasKaspersky
                    ? "Kaspersky kullanıyorsanız WinDivert64.sys dosyasını güvenilir/istisna listesine ekleyin; diğer DPI veya WARP servislerini kapatın."
                    : "Çakışan DPI araçlarını (GoodbyeDPI/winws) veya Cloudflare WARP servisini durdurup motoru yeniden başlatın.";
            }

            return row;
        }

        private static DiagnosticCheckRow CheckLiveHttpsTargets()
        {
            DiagnosticCheckRow row = new DiagnosticCheckRow();
            row.CheckName = "Canlı HTTPS / TLS Erişimi";

            int passedCount;
            int totalCount;
            int avgMs;
            string details;
            ProbeLiveHttpsTargets(4000, true, out passedCount, out totalCount, out avgMs, out details);

            bool allPassed = passedCount == totalCount;
            row.Passed = allPassed;
            row.Details = details;
            row.Recommendation = allPassed
                ? "Roblox, CDN ve Discord hedeflerine TLS bağlantısı sağlıklı."
                : "Erişim engeli veya zaman aşımı var. DPI motorunu başlatın ve Cloudflare veya Port 5353 (AdGuard/OpenDNS) DNS seçin.";
            return row;
        }

        private static void ProbeLiveHttpsTargets(
            int timeoutMs,
            bool forceFreshConnections,
            out int passedCount,
            out int totalCount,
            out int avgElapsedMs,
            out string detailsSummary)
        {
            string[] hosts = new string[]
            {
                "www.roblox.com",
                "apis.roblox.com",
                "tr.rbxcdn.com",
                "discord.com"
            };

            totalCount = hosts.Length;
            bool[] passedFlags = new bool[hosts.Length];
            int[] elapsedArr = new int[hosts.Length];
            string[] summaries = new string[hosts.Length];
            Task[] tasks = new Task[hosts.Length];

            for (int i = 0; i < hosts.Length; i++)
            {
                int slot = i;
                string host = hosts[slot];
                tasks[slot] = Task.Factory.StartNew(delegate
                {
                    int statusCode;
                    int elapsedMs;
                    string err;
                    bool reachable = ProbeDirectTlsHttpsTarget(host, timeoutMs, out statusCode, out elapsedMs, out err);

                    passedFlags[slot] = reachable;
                    elapsedArr[slot] = elapsedMs;
                    if (reachable)
                    {
                        summaries[slot] = string.Format("{0}: OK (HTTP {1}, {2} ms)", host, statusCode, elapsedMs);
                    }
                    else
                    {
                        summaries[slot] = string.Format("{0}: BAŞARISIZ ({1})", host, string.IsNullOrEmpty(err) ? "Erişim yok" : err);
                    }
                });
            }

            Task.WaitAll(tasks);

            int passed = 0;
            long sumElapsed = 0;
            for (int i = 0; i < passedFlags.Length; i++)
            {
                if (passedFlags[i])
                {
                    passed++;
                    sumElapsed += elapsedArr[i];
                }
            }

            passedCount = passed;
            avgElapsedMs = passed > 0 ? (int)Math.Round((double)sumElapsed / passed, MidpointRounding.AwayFromZero) : 0;
            detailsSummary = string.Join(" | ", summaries);
        }

        private static bool ProbeDirectTlsHttpsTarget(
            string host,
            int timeoutMs,
            out int statusCode,
            out int elapsedMs,
            out string errorMessage)
        {
            statusCode = 0;
            elapsedMs = 0;
            errorMessage = null;

            Stopwatch sw = Stopwatch.StartNew();
            try
            {
                // 1) Fresh IPv4 DNS resolution through active WinDivert/OS resolver (no HttpWebRequest/ServicePoint stale cache)
                int dnsTimeout = Math.Min(1600, Math.Max(800, timeoutMs / 2));
                IPAddress targetIp = ResolveFreshIpv4WithTimeout(host, dnsTimeout);
                if (targetIp == null)
                {
                    sw.Stop();
                    elapsedMs = (int)sw.ElapsedMilliseconds;
                    errorMessage = "DNS çözümlenemedi";
                    return false;
                }

                string ipText = targetIp.ToString();
                if (IsBogonOrPrivateIpv4(ipText) || IsKnownIspSinkholeIpv4(ipText))
                {
                    sw.Stop();
                    elapsedMs = (int)sw.ElapsedMilliseconds;
                    errorMessage = "DNS Zehirli (" + ipText + ")";
                    return false;
                }

                int remainingMs = timeoutMs - (int)sw.ElapsedMilliseconds;
                if (remainingMs < 700)
                {
                    remainingMs = 700;
                }

                using (TcpClient tcp = new TcpClient(AddressFamily.InterNetwork))
                {
                    tcp.NoDelay = true;
                    IAsyncResult connAr = tcp.BeginConnect(targetIp, 443, null, null);
                    if (!connAr.AsyncWaitHandle.WaitOne(remainingMs))
                    {
                        try { tcp.Close(); } catch { }
                        sw.Stop();
                        elapsedMs = (int)sw.ElapsedMilliseconds;
                        errorMessage = "TCP Zaman aşımı";
                        return false;
                    }
                    tcp.EndConnect(connAr);

                    int tlsTimeout = Math.Max(800, timeoutMs - (int)sw.ElapsedMilliseconds);
                    using (SslStream ssl = new SslStream(tcp.GetStream(), false))
                    {
                        ssl.ReadTimeout = tlsTimeout;
                        ssl.WriteTimeout = tlsTimeout;
                        ssl.AuthenticateAsClient(host, null, SslProtocols.Tls12, false);

                        byte[] reqBytes = Encoding.ASCII.GetBytes(
                            "HEAD / HTTP/1.1\r\n" +
                            "Host: " + host + "\r\n" +
                            "User-Agent: " + BrandName + "/" + CurrentVersion + "\r\n" +
                            "Connection: close\r\n\r\n");
                        ssl.Write(reqBytes, 0, reqBytes.Length);
                        ssl.Flush();

                        byte[] respBuf = new byte[512];
                        int bytesRead = ssl.Read(respBuf, 0, respBuf.Length);
                        sw.Stop();
                        elapsedMs = (int)sw.ElapsedMilliseconds;

                        if (bytesRead <= 0)
                        {
                            errorMessage = "Bağlantı sıfırlandı (DPI/Engel)";
                            return false;
                        }

                        string headerText = Encoding.ASCII.GetString(respBuf, 0, bytesRead);
                        int lineEnd = headerText.IndexOf('\n');
                        string statusLine = lineEnd > 0 ? headerText.Substring(0, lineEnd).Trim() : headerText.Trim();
                        string[] parts = statusLine.Split(' ');
                        if (parts.Length >= 2 && parts[0].StartsWith("HTTP/", StringComparison.OrdinalIgnoreCase))
                        {
                            int parsedCode;
                            if (int.TryParse(parts[1], out parsedCode))
                            {
                                statusCode = parsedCode;
                            }
                        }

                        if (statusCode == 451)
                        {
                            errorMessage = "HTTP 451 (Engelli)";
                            return false;
                        }

                        if (statusCode >= 300 && statusCode < 400 &&
                            headerText.IndexOf("location: http://", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            errorMessage = "ISS Yönlendirme Engeli";
                            return false;
                        }

                        if (statusCode >= 200 && statusCode < 500)
                        {
                            return true;
                        }

                        errorMessage = statusCode > 0 ? ("HTTP " + statusCode) : "Geçersiz HTTP yanıtı";
                        return false;
                    }
                }
            }
            catch (AuthenticationException)
            {
                sw.Stop();
                elapsedMs = (int)sw.ElapsedMilliseconds;
                errorMessage = "TLS/SSL sertifika hatası";
                return false;
            }
            catch (IOException)
            {
                sw.Stop();
                elapsedMs = (int)sw.ElapsedMilliseconds;
                errorMessage = "Bağlantı sıfırlandı (DPI/Engel)";
                return false;
            }
            catch (SocketException sex)
            {
                sw.Stop();
                elapsedMs = (int)sw.ElapsedMilliseconds;
                errorMessage = sex.SocketErrorCode == SocketError.TimedOut
                    ? "Zaman aşımı"
                    : "Bağlantı reddedildi/sıfırlandı";
                return false;
            }
            catch (Exception ex)
            {
                sw.Stop();
                elapsedMs = (int)sw.ElapsedMilliseconds;
                errorMessage = SanitizePathText(ex.Message);
                return false;
            }
        }

        private static IPAddress ResolveFreshIpv4WithTimeout(string host, int timeoutMs)
        {
            try
            {
                IAsyncResult ar = Dns.BeginGetHostAddresses(host, null, null);
                if (!ar.AsyncWaitHandle.WaitOne(timeoutMs))
                {
                    return null;
                }
                IPAddress[] addrs = Dns.EndGetHostAddresses(ar);
                if (addrs != null)
                {
                    for (int i = 0; i < addrs.Length; i++)
                    {
                        if (addrs[i] != null && addrs[i].AddressFamily == AddressFamily.InterNetwork)
                        {
                            return addrs[i];
                        }
                    }
                }
            }
            catch
            {
            }
            return null;
        }

        internal static bool IsKnownIspSinkholeIpv4(string ipStr)
        {
            if (string.IsNullOrEmpty(ipStr))
            {
                return false;
            }
            // Known Turkish ISP BTK DNS sinkhole IPs
            return string.Equals(ipStr, "195.175.254.2", StringComparison.Ordinal) ||
                   string.Equals(ipStr, "195.175.254.3", StringComparison.Ordinal);
        }

        private static string ResolveCleanLightTierDns(string userDnsSpec, Action<string> logger)
        {
            IPAddress addr;
            int port;
            if (ParseDnsEndpoint(userDnsSpec, out addr, out port))
            {
                string ip;
                int ms;
                string err;
                if (QueryDnsARecord(addr, port, "discord.com", 700, out ip, out ms, out err) &&
                    !IsBogonOrPrivateIpv4(ip) &&
                    !IsKnownIspSinkholeIpv4(ip))
                {
                    return userDnsSpec;
                }
            }

            string[] fallbacks = new string[] { "94.140.14.140:5353", "208.67.222.222:5353" };
            for (int i = 0; i < fallbacks.Length; i++)
            {
                IPAddress fbAddr;
                int fbPort;
                if (ParseDnsEndpoint(fallbacks[i], out fbAddr, out fbPort))
                {
                    string ip;
                    int ms;
                    string err;
                    if (QueryDnsARecord(fbAddr, fbPort, "discord.com", 800, out ip, out ms, out err) &&
                        !IsBogonOrPrivateIpv4(ip) &&
                        !IsKnownIspSinkholeIpv4(ip))
                    {
                        SafeLog(logger, string.Format(
                            "[Sihirbaz] Seçili DNS ({0}) engelli/yavaş -> Hafif kademeler için temiz Port 5353 DNS ({1}) kullanılacak.",
                            userDnsSpec,
                            fallbacks[i]));
                        return fallbacks[i];
                    }
                }
            }

            return userDnsSpec;
        }

        private static DiagnosticCheckRow CheckDoHReachability()
        {
            DiagnosticCheckRow row = new DiagnosticCheckRow();
            row.CheckName = "Şifreli DoH (1.1.1.1) Erişimi";

            int statusCode;
            string body;
            int elapsedMs;
            string err;
            bool ok = TryHttpRequest(
                DohCheckUrl,
                "GET",
                "application/dns-json",
                4000,
                true,
                out statusCode,
                out body,
                out elapsedMs,
                out err);

            if (ok && statusCode == 200 && !string.IsNullOrEmpty(body))
            {
                Match statusMatch = Regex.Match(body, "\"Status\"\\s*:\\s*(\\d+)", RegexOptions.IgnoreCase);
                Match ipMatch = Regex.Match(body, "\"data\"\\s*:\\s*\"(\\d{1,3}(?:\\.\\d{1,3}){3})\"", RegexOptions.IgnoreCase);

                if (statusMatch.Success && statusMatch.Groups[1].Value == "0")
                {
                    row.Passed = true;
                    string resolvedInfo = ipMatch.Success ? ipMatch.Groups[1].Value : "Yanıt alındı";
                    row.Details = string.Format("1.1.1.1 DoH aktif ({0} ms) — tr.rbxcdn.com -> {1}", elapsedMs, resolvedInfo);
                    row.Recommendation = "Şifreli DoH sorguları sorunsuz çalışıyor.";
                    return row;
                }

                row.Passed = false;
                row.Details = string.Format("DoH beklenmeyen yanıt döndürdü (HTTP {0}, {1} ms).", statusCode, elapsedMs);
                row.Recommendation = "Ağınızda DoH engeli olabilir; DPI motorunu ve Port 5353 DNS seçeneğini deneyin.";
                return row;
            }

            row.Passed = false;
            row.Details = string.Format("1.1.1.1 DoH erişilemedi ({0}).", string.IsNullOrEmpty(err) ? "Bilinmeyen hata" : err);
            row.Recommendation = "İnternet bağlantınızı veya güvenlik duvarınızı kontrol edin; DNS olarak AdGuard/OpenDNS (Port 5353) deneyin.";
            return row;
        }

        private static void EnsureTls12()
        {
            try
            {
                if (((int)ServicePointManager.SecurityProtocol & 3072) == 0)
                {
                    ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
                }
            }
            catch
            {
                try
                {
                    ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
                }
                catch
                {
                }
            }
        }

        private static bool TryHttpRequest(
            string url,
            string method,
            string acceptHeader,
            int timeoutMs,
            bool readBody,
            out int statusCode,
            out string responseBody,
            out int elapsedMs,
            out string errorMessage,
            bool forceFreshConnection = false)
        {
            statusCode = 0;
            responseBody = null;
            elapsedMs = 0;
            errorMessage = null;

            EnsureTls12();
            Stopwatch sw = Stopwatch.StartNew();

            try
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                req.Method = method;
                req.Timeout = timeoutMs;
                req.ReadWriteTimeout = timeoutMs;
                req.AllowAutoRedirect = true;
                req.KeepAlive = false;
                if (forceFreshConnection)
                {
                    req.ConnectionGroupName = Guid.NewGuid().ToString("N");
                }
                req.UserAgent = BrandName + "/" + CurrentVersion;
                if (!string.IsNullOrEmpty(acceptHeader))
                {
                    req.Accept = acceptHeader;
                }

                IAsyncResult ar = req.BeginGetResponse(null, null);
                if (!ar.AsyncWaitHandle.WaitOne(timeoutMs))
                {
                    try { req.Abort(); } catch { }
                    sw.Stop();
                    elapsedMs = (int)sw.ElapsedMilliseconds;
                    errorMessage = "Zaman aşımı";
                    return false;
                }

                using (HttpWebResponse resp = (HttpWebResponse)req.EndGetResponse(ar))
                {
                    statusCode = (int)resp.StatusCode;
                    if (readBody)
                    {
                        using (Stream stream = resp.GetResponseStream())
                        {
                            if (stream != null)
                            {
                                using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                                {
                                    responseBody = reader.ReadToEnd();
                                }
                            }
                        }
                    }
                    sw.Stop();
                    elapsedMs = (int)sw.ElapsedMilliseconds;
                    return true;
                }
            }
            catch (WebException wex)
            {
                sw.Stop();
                elapsedMs = (int)sw.ElapsedMilliseconds;

                if (wex.Response != null)
                {
                    using (HttpWebResponse errResp = wex.Response as HttpWebResponse)
                    {
                        if (errResp != null)
                        {
                            statusCode = (int)errResp.StatusCode;
                        }
                    }
                    errorMessage = statusCode > 0 ? string.Format("HTTP {0}", statusCode) : wex.Message;
                }
                else
                {
                    errorMessage = DescribeWebExceptionStatus(wex);
                }
                return false;
            }
            catch (Exception ex)
            {
                sw.Stop();
                elapsedMs = (int)sw.ElapsedMilliseconds;
                errorMessage = ex.Message;
                return false;
            }
        }

        private static string DescribeWebExceptionStatus(WebException wex)
        {
            if (wex.Status == WebExceptionStatus.Timeout || wex.Status == WebExceptionStatus.RequestCanceled)
            {
                return "Zaman aşımı";
            }
            if (wex.Status == WebExceptionStatus.NameResolutionFailure)
            {
                return "DNS çözümlenemedi";
            }
            if (wex.Status == WebExceptionStatus.TrustFailure || wex.Status == WebExceptionStatus.SecureChannelFailure)
            {
                return "TLS/SSL el sıkışma hatası";
            }
            if (wex.Status == WebExceptionStatus.ConnectFailure)
            {
                return "Sunucuya bağlanılamadı";
            }
            if (wex.Status == WebExceptionStatus.ConnectionClosed ||
                wex.Status == WebExceptionStatus.ReceiveFailure ||
                wex.Status == WebExceptionStatus.SendFailure)
            {
                return "Bağlantı sıfırlandı (DPI/Engel)";
            }
            return wex.Message;
        }

        private static string NormalizeVersionString(string rawVersion)
        {
            if (string.IsNullOrEmpty(rawVersion))
            {
                return string.Empty;
            }

            string trimmed = rawVersion.Trim();
            if (trimmed.Length > 0 && (trimmed[0] == 'v' || trimmed[0] == 'V'))
            {
                trimmed = trimmed.Substring(1).Trim();
            }
            return trimmed;
        }

        private static int CompareVersionStrings(string candidate, string current)
        {
            int[] cParts;
            bool cPre;
            int[] curParts;
            bool curPre;

            if (!TryParseVersionParts(candidate, out cParts, out cPre) ||
                !TryParseVersionParts(current, out curParts, out curPre))
            {
                string left = candidate == null ? string.Empty : candidate;
                string right = current == null ? string.Empty : current;
                return string.Compare(left, right, StringComparison.OrdinalIgnoreCase);
            }

            int maxLen = cParts.Length > curParts.Length ? cParts.Length : curParts.Length;
            for (int i = 0; i < maxLen; i++)
            {
                int a = i < cParts.Length ? cParts[i] : 0;
                int b = i < curParts.Length ? curParts[i] : 0;
                if (a != b)
                {
                    return a > b ? 1 : -1;
                }
            }

            if (cPre != curPre)
            {
                return cPre ? -1 : 1;
            }
            return 0;
        }

        private static bool TryParseVersionParts(string version, out int[] parts, out bool isPreRelease)
        {
            parts = null;
            isPreRelease = false;

            string norm = NormalizeVersionString(version);
            if (string.IsNullOrEmpty(norm))
            {
                return false;
            }

            int plusIdx = norm.IndexOf('+');
            if (plusIdx >= 0)
            {
                norm = norm.Substring(0, plusIdx);
            }

            int dashIdx = norm.IndexOf('-');
            if (dashIdx >= 0)
            {
                isPreRelease = true;
                norm = norm.Substring(0, dashIdx);
            }

            string[] tokens = norm.Split('.');
            if (tokens.Length == 0)
            {
                return false;
            }

            parts = new int[tokens.Length];
            for (int i = 0; i < tokens.Length; i++)
            {
                int num;
                if (!int.TryParse(tokens[i], out num) || num < 0)
                {
                    return false;
                }
                parts[i] = num;
            }

            return true;
        }

        private static string ReadFileTailUtf8(string filePath, int maxBytes)
        {
            using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                long len = fs.Length;
                if (len <= 0)
                {
                    return string.Empty;
                }

                long start = len > maxBytes ? len - maxBytes : 0;
                int toRead = (int)(len - start);
                fs.Seek(start, SeekOrigin.Begin);

                byte[] buf = new byte[toRead];
                int offset = 0;
                while (offset < toRead)
                {
                    int read = fs.Read(buf, offset, toRead - offset);
                    if (read <= 0)
                    {
                        break;
                    }
                    offset += read;
                }

                return offset > 0 ? Encoding.UTF8.GetString(buf, 0, offset) : string.Empty;
            }
        }

        private static string MapRobloxServerRegion(IPAddress ip)
        {
            bool isEuropean;
            return MapRobloxServerRegion(ip, out isEuropean);
        }

        private static string MapRobloxServerRegion(IPAddress ip, out bool isEuropean)
        {
            isEuropean = false;
            if (ip == null)
            {
                return "Roblox Oyun Sunucusu";
            }

            byte[] b = ip.GetAddressBytes();
            if (b.Length == 4 && b[0] == 128 && b[1] == 116)
            {
                byte sub = b[2];
                if (sub == 5 || sub == 44 || sub == 123)
                {
                    isEuropean = true;
                    return "Frankfurt (DE)";
                }
                if (sub == 21 || sub == 121)
                {
                    isEuropean = true;
                    return "Amsterdam (NL)";
                }
                if (sub == 33 || sub == 119)
                {
                    isEuropean = true;
                    return "Londra (UK)";
                }
                if (sub == 31 || sub == 124)
                {
                    isEuropean = true;
                    return "Varşova (PL)";
                }
                if (sub == 4 || sub == 122)
                {
                    isEuropean = true;
                    return "Paris (FR)";
                }
                if (IsUsNorthAmericaRobloxSubnet(sub))
                {
                    isEuropean = false;
                    return "Kuzey Amerika (US)";
                }
                if (sub == 50 || sub == 54 || sub == 98 || sub == 105 || sub == 120)
                {
                    isEuropean = false;
                    return "Asya (SG/JP)";
                }
                isEuropean = false;
                return "Roblox Global Sunucu";
            }

            return "Roblox Oyun Sunucusu";
        }

        private static bool IsUsNorthAmericaRobloxSubnet(byte sub)
        {
            switch (sub)
            {
                case 1:
                case 11:
                case 13:
                case 22:
                case 23:
                case 32:
                case 45:
                case 48:
                case 51:
                case 53:
                case 55:
                case 56:
                case 63:
                case 67:
                case 74:
                case 80:
                case 86:
                case 95:
                case 97:
                case 99:
                case 102:
                case 104:
                case 115:
                case 116:
                case 117:
                    return true;
                default:
                    return false;
            }
        }

        public static bool QuickCheckHttpsConnectivity(int timeoutMs = 2500)
        {
            string[] probeUrls = new string[]
            {
                "https://www.roblox.com",
                "https://discord.com"
            };

            for (int i = 0; i < probeUrls.Length; i++)
            {
                int statusCode;
                string body;
                int elapsedMs;
                string err;
                bool ok = TryHttpRequest(probeUrls[i], "HEAD", null, timeoutMs, false, out statusCode, out body, out elapsedMs, out err, true);
                if (ok || (statusCode >= 200 && statusCode < 500 && statusCode != 451))
                {
                    return true;
                }
            }
            return false;
        }

        internal static bool IsBogonOrPrivateIpv4(string ipStr)
        {
            if (string.IsNullOrEmpty(ipStr))
            {
                return true;
            }

            IPAddress addr;
            if (!IPAddress.TryParse(ipStr, out addr) || addr.AddressFamily != AddressFamily.InterNetwork)
            {
                return true;
            }

            byte[] b = addr.GetAddressBytes();
            if (b.Length != 4)
            {
                return true;
            }

            // 0.0.0.0/8, 10.0.0.0/8, 127.0.0.0/8, >=224.0.0.0 (Multicast/Reserved)
            if (b[0] == 0 || b[0] == 10 || b[0] == 127 || b[0] >= 224)
            {
                return true;
            }
            // 100.64.0.0/10 (Carrier-Grade NAT / ISP internal sinkhole)
            if (b[0] == 100 && b[1] >= 64 && b[1] <= 127)
            {
                return true;
            }
            // 169.254.0.0/16 (Link-local)
            if (b[0] == 169 && b[1] == 254)
            {
                return true;
            }
            // 172.16.0.0/12
            if (b[0] == 172 && b[1] >= 16 && b[1] <= 31)
            {
                return true;
            }
            // 192.168.0.0/16, 192.0.0.0/24, 192.0.2.0/24
            if (b[0] == 192 && (b[1] == 168 || (b[1] == 0 && (b[2] == 0 || b[2] == 2))))
            {
                return true;
            }
            // 198.18.0.0/15, 198.51.100.0/24
            if (b[0] == 198 && (b[1] == 18 || b[1] == 19 || (b[1] == 51 && b[2] == 100)))
            {
                return true;
            }
            // 203.0.113.0/24
            if (b[0] == 203 && b[1] == 0 && b[2] == 113)
            {
                return true;
            }

            return false;
        }

        private static string EnsureCompleteProbeBlacklistPath(string blacklistPath)
        {
            string resolved = blacklistPath;
            if (string.IsNullOrEmpty(resolved) || !File.Exists(resolved))
            {
                resolved = ResolveFilePathInAppOrCwd(Path.Combine("lists", "roblox_discord_only.txt"));
            }

            HashSet<string> existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (!string.IsNullOrEmpty(resolved) && File.Exists(resolved))
            {
                try
                {
                    string[] lines = File.ReadAllLines(resolved, Encoding.UTF8);
                    for (int i = 0; i < lines.Length; i++)
                    {
                        string t = lines[i] != null ? lines[i].Trim() : string.Empty;
                        if (t.Length > 0 && t[0] != '#')
                        {
                            existing.Add(t);
                        }
                    }
                }
                catch
                {
                }
            }

            string[] requiredProbeRoots = new string[] { "roblox.com", "rbxcdn.com", "discord.com" };
            bool allPresent = true;
            for (int i = 0; i < requiredProbeRoots.Length; i++)
            {
                if (!existing.Contains(requiredProbeRoots[i]))
                {
                    allPresent = false;
                    existing.Add(requiredProbeRoots[i]);
                }
            }

            if (allPresent && !string.IsNullOrEmpty(resolved) && File.Exists(resolved))
            {
                return resolved;
            }

            try
            {
                string tempFile = Path.Combine(Path.GetTempPath(), "VeloDPI_ProbeList_" + Guid.NewGuid().ToString("N") + ".txt");
                List<string> merged = new List<string>(existing);
                File.WriteAllLines(tempFile, merged.ToArray(), new UTF8Encoding(false));
                return tempFile;
            }
            catch
            {
                return resolved;
            }
        }

        private static string SanitizePathText(string text)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf(":\\", StringComparison.Ordinal) < 0)
            {
                return text;
            }

            return PathSanitizeRegex.Replace(
                text,
                delegate(Match m)
                {
                    try
                    {
                        string name = Path.GetFileName(m.Value);
                        return string.IsNullOrEmpty(name) ? "[yol]" : name;
                    }
                    catch
                    {
                        return "[yol]";
                    }
                });
        }

        private static bool IsVirtualOrTunnelNic(NetworkInterface nic)
        {
            if (nic == null ||
                nic.OperationalStatus != OperationalStatus.Up ||
                nic.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                nic.NetworkInterfaceType == NetworkInterfaceType.Tunnel ||
                !nic.Supports(NetworkInterfaceComponent.IPv4))
            {
                return true;
            }

            string desc = nic.Description == null ? string.Empty : nic.Description;
            string name = nic.Name == null ? string.Empty : nic.Name;
            return IsVirtualNicText(desc) || IsVirtualNicText(name);
        }

        private static bool IsVirtualNicText(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }

            return text.IndexOf("Loopback", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   text.IndexOf("WAN Miniport", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   text.IndexOf("Hyper-V", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   text.IndexOf("VMware", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   text.IndexOf("VirtualBox", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   text.IndexOf("Virtual", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   text.IndexOf("vEthernet", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   text.IndexOf("Teredo", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   text.IndexOf("6to4", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   text.IndexOf("ISATAP", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static List<string> GetActivePhysicalIpv4NicGuids()
        {
            List<string> guids = new List<string>();
            try
            {
                NetworkInterface[] nics = NetworkInterface.GetAllNetworkInterfaces();
                for (int i = 0; i < nics.Length; i++)
                {
                    NetworkInterface nic = nics[i];
                    if (IsVirtualOrTunnelNic(nic) || string.IsNullOrEmpty(nic.Id))
                    {
                        continue;
                    }

                    bool hasRoutableIpv4 = false;
                    IPInterfaceProperties ipProps = nic.GetIPProperties();
                    if (ipProps != null && ipProps.UnicastAddresses != null)
                    {
                        UnicastIPAddressInformationCollection addrs = ipProps.UnicastAddresses;
                        for (int a = 0; a < addrs.Count; a++)
                        {
                            IPAddress addr = addrs[a].Address;
                            if (addr != null && addr.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(addr))
                            {
                                byte[] bytes = addr.GetAddressBytes();
                                if (!(bytes[0] == 169 && bytes[1] == 254))
                                {
                                    hasRoutableIpv4 = true;
                                    break;
                                }
                            }
                        }
                    }

                    if (!hasRoutableIpv4)
                    {
                        continue;
                    }

                    using (RegistryKey regNic = Registry.LocalMachine.OpenSubKey(TcpipInterfacesRegPath + "\\" + nic.Id, false))
                    {
                        if (regNic != null)
                        {
                            guids.Add(nic.Id);
                        }
                    }
                }
            }
            catch
            {
            }

            return guids;
        }

        private static bool ApplyLatencyTweaksInternal(out string message)
        {
            using (RegistryKey mmKey = Registry.LocalMachine.OpenSubKey(MultimediaSysProfileRegPath, true))
            {
                if (mmKey == null)
                {
                    message = "Multimedya sistem profili kayıt defteri anahtarı bulunamadı.";
                    return false;
                }

                using (RegistryKey backupRoot = Registry.CurrentUser.CreateSubKey(LatencyBackupRegPath))
                {
                    if (backupRoot == null)
                    {
                        message = "Yedek kayıt defteri anahtarı oluşturulamadı.";
                        return false;
                    }

                    object alreadySaved = backupRoot.GetValue("BackupSaved");
                    bool hasRootBackup = alreadySaved != null && Convert.ToInt32(alreadySaved) == 1;
                    if (!hasRootBackup)
                    {
                        BackupRegistryDword(mmKey, backupRoot, "NetworkThrottlingIndex");
                    }

                    mmKey.SetValue("NetworkThrottlingIndex", unchecked((int)0xFFFFFFFF), RegistryValueKind.DWord);

                    List<string> nicGuids = GetActivePhysicalIpv4NicGuids();
                    int updatedNics = 0;
                    using (RegistryKey ifacesBackup = backupRoot.CreateSubKey("Interfaces"))
                    {
                        for (int i = 0; i < nicGuids.Count; i++)
                        {
                            string guid = nicGuids[i];
                            using (RegistryKey nicKey = Registry.LocalMachine.OpenSubKey(TcpipInterfacesRegPath + "\\" + guid, true))
                            {
                                if (nicKey == null)
                                {
                                    continue;
                                }

                                if (ifacesBackup != null)
                                {
                                    using (RegistryKey nicBackup = ifacesBackup.CreateSubKey(guid))
                                    {
                                        if (nicBackup != null)
                                        {
                                            object nicSaved = nicBackup.GetValue("BackupSaved");
                                            if (nicSaved == null || Convert.ToInt32(nicSaved) != 1)
                                            {
                                                BackupRegistryDword(nicKey, nicBackup, "TcpAckFrequency");
                                                BackupRegistryDword(nicKey, nicBackup, "TCPNoDelay");
                                                nicBackup.SetValue("BackupSaved", 1, RegistryValueKind.DWord);
                                            }
                                        }
                                    }
                                }

                                nicKey.SetValue("TcpAckFrequency", 1, RegistryValueKind.DWord);
                                nicKey.SetValue("TCPNoDelay", 1, RegistryValueKind.DWord);
                                updatedNics++;
                            }
                        }
                    }

                    backupRoot.SetValue("BackupSaved", 1, RegistryValueKind.DWord);
                    message = string.Format(
                        "Windows ağ gecikme ince ayarı uygulandı ({0} etkin bağdaştırıcı optimize edildi, orijinal değerler yedeklendi).",
                        updatedNics);
                    return true;
                }
            }
        }

        private static bool RestoreLatencyTweaksInternal(out string message)
        {
            using (RegistryKey mmKey = Registry.LocalMachine.OpenSubKey(MultimediaSysProfileRegPath, true))
            {
                if (mmKey == null)
                {
                    message = "Multimedya sistem profili kayıt defteri anahtarı bulunamadı.";
                    return false;
                }

                using (RegistryKey backupRoot = Registry.CurrentUser.OpenSubKey(LatencyBackupRegPath, false))
                {
                    if (backupRoot != null)
                    {
                        RestoreRegistryDword(mmKey, backupRoot, "NetworkThrottlingIndex");

                        int restoredNics = 0;
                        using (RegistryKey ifacesBackup = backupRoot.OpenSubKey("Interfaces", false))
                        {
                            if (ifacesBackup != null)
                            {
                                string[] nicGuids = ifacesBackup.GetSubKeyNames();
                                for (int i = 0; i < nicGuids.Length; i++)
                                {
                                    string guid = nicGuids[i];
                                    using (RegistryKey nicBackup = ifacesBackup.OpenSubKey(guid, false))
                                    using (RegistryKey nicKey = Registry.LocalMachine.OpenSubKey(TcpipInterfacesRegPath + "\\" + guid, true))
                                    {
                                        if (nicBackup != null && nicKey != null)
                                        {
                                            RestoreRegistryDword(nicKey, nicBackup, "TcpAckFrequency");
                                            RestoreRegistryDword(nicKey, nicBackup, "TCPNoDelay");
                                            restoredNics++;
                                        }
                                    }
                                }
                            }
                        }

                        try
                        {
                            Registry.CurrentUser.DeleteSubKeyTree(LatencyBackupRegPath, false);
                        }
                        catch
                        {
                        }

                        message = string.Format(
                            "Orijinal Windows ağ ayarları yedekten geri yüklendi ({0} bağdaştırıcı).",
                            restoredNics);
                        return true;
                    }
                }

                // Fallback when no backup exists: reset tweaked values to Windows defaults
                bool changed = false;
                object curNti = mmKey.GetValue("NetworkThrottlingIndex");
                if (curNti != null && Convert.ToInt32(curNti) == -1)
                {
                    mmKey.SetValue("NetworkThrottlingIndex", 10, RegistryValueKind.DWord);
                    changed = true;
                }

                List<string> activeNics = GetActivePhysicalIpv4NicGuids();
                for (int i = 0; i < activeNics.Count; i++)
                {
                    using (RegistryKey nicKey = Registry.LocalMachine.OpenSubKey(TcpipInterfacesRegPath + "\\" + activeNics[i], true))
                    {
                        if (nicKey == null)
                        {
                            continue;
                        }
                        if (nicKey.GetValue("TcpAckFrequency") != null)
                        {
                            nicKey.DeleteValue("TcpAckFrequency", false);
                            changed = true;
                        }
                        if (nicKey.GetValue("TCPNoDelay") != null)
                        {
                            nicKey.DeleteValue("TCPNoDelay", false);
                            changed = true;
                        }
                    }
                }

                message = changed
                    ? "Windows ağ ayarları varsayılan değerlere döndürüldü."
                    : "Ağ ayarları zaten varsayılan durumda.";
                return true;
            }
        }

        private static void BackupRegistryDword(RegistryKey sourceKey, RegistryKey backupKey, string valueName)
        {
            object existing = sourceKey.GetValue(valueName);
            if (existing != null)
            {
                backupKey.SetValue(valueName + "_Existed", 1, RegistryValueKind.DWord);
                backupKey.SetValue(valueName + "_Value", Convert.ToInt32(existing), RegistryValueKind.DWord);
            }
            else
            {
                backupKey.SetValue(valueName + "_Existed", 0, RegistryValueKind.DWord);
            }
        }

        private static void RestoreRegistryDword(RegistryKey targetKey, RegistryKey backupKey, string valueName)
        {
            object existedObj = backupKey.GetValue(valueName + "_Existed");
            if (existedObj == null)
            {
                return;
            }

            if (Convert.ToInt32(existedObj) == 1)
            {
                object origObj = backupKey.GetValue(valueName + "_Value");
                if (origObj != null)
                {
                    targetKey.SetValue(valueName, Convert.ToInt32(origObj), RegistryValueKind.DWord);
                }
            }
            else
            {
                targetKey.DeleteValue(valueName, false);
            }
        }

        private static void SafeLog(Action<string> logger, string message)
        {
            if (logger != null && !string.IsNullOrEmpty(message))
            {
                try
                {
                    logger(message);
                }
                catch
                {
                }
            }
        }
    }
}
