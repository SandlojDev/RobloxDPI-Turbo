using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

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
        public string StatusText { get; set; }
    }

    public static class NetworkTools
    {
        private const string AutoStartTaskName = "RobloxDPITurbo_AutoStart";
        private static readonly object RngLock = new object();
        private static readonly Random Rng = new Random();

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

        private static readonly DnsProviderEntry[] BenchmarkProviders = new DnsProviderEntry[]
        {
            new DnsProviderEntry("Cloudflare", "1.1.1.1"),
            new DnsProviderEntry("Quad9", "9.9.9.9"),
            new DnsProviderEntry("AdGuard", "94.140.14.140"),
            new DnsProviderEntry("AdGuard (Port 5353)", "94.140.14.140:5353"),
            new DnsProviderEntry("Google", "8.8.8.8"),
            new DnsProviderEntry("Yandex", "77.88.8.8")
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

            row.Success = true;
            row.ResolvedIp = resolvedIp;
            row.DnsMs = dnsMs;

            try
            {
                using (Ping ping = new Ping())
                {
                    PingReply reply = ping.Send(resolvedIp, pingTimeoutMs);
                    if (reply != null && reply.Status == IPStatus.Success)
                    {
                        row.PingMs = (int)reply.RoundtripTime;
                        row.StatusText = "Başarılı";
                    }
                    else
                    {
                        row.StatusText = reply != null
                            ? string.Format("Ping: {0}", reply.Status)
                            : "Ping Zaman Aşımı";
                    }
                }
            }
            catch (Exception ex)
            {
                row.StatusText = string.Format("DNS OK (Ping: {0})", ex.Message);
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
                        "[DNS Test] {0} ({1}) -> {2}: IP={3} | DNS={4} ms | Ping={5} ms | {6}",
                        r.ProviderName,
                        r.DnsIp,
                        r.Domain,
                        r.ResolvedIp,
                        r.DnsMs.HasValue ? r.DnsMs.Value.ToString() : "-",
                        r.PingMs.HasValue ? r.PingMs.Value.ToString() : "-",
                        r.StatusText));
                }
            }

            SafeLog(logger, "[DNS Test] Karşılaştırma tamamlandı.");
            return ordered;
        }

        public static bool FlushDnsCache(Action<string> logger = null)
        {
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
                SafeLog(logger, string.Format("[DNS Isıtma] {0} Roblox/CDN alan adı ({1}) ısıtılıyor...", domains.Count, targetDns));

                List<Task> tasks = new List<Task>(domains.Count);
                for (int i = 0; i < domains.Count; i++)
                {
                    string domain = domains[i];
                    tasks.Add(Task.Factory.StartNew(delegate
                    {
                        string ip;
                        int ms;
                        string err;
                        if (QueryDnsARecord(dnsAddr, dnsPort, domain, 600, out ip, out ms, out err))
                        {
                            Interlocked.Increment(ref warmed);
                        }

                        // Also touch system resolver briefly so OS dnscache stores the entry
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
                    }));
                }

                Task.WaitAll(tasks.ToArray());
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

                string taskRun = "\"" + exePath + "\" --autostart";
                string escapedTaskRun = taskRun.Replace("\"", "\\\"");
                string args = string.Format(
                    "/Create /TN \"{0}\" /TR \"{1}\" /SC ONLOGON /RL HIGHEST /F",
                    AutoStartTaskName,
                    escapedTaskRun);

                string stdout;
                string stderr;
                int exitCode = RunProcessCapture("schtasks.exe", args, 6000, out stdout, out stderr);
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
