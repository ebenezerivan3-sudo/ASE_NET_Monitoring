using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
// using System.Management;  // removed to avoid missing-assembly errors on old toolchains
// using System.Windows.Forms; // not required here

namespace ASE_Net_Monitoring
{
    public class HealthResult
    {
        public string Name { get; set; } = "";
        public string Host { get; set; } = "";
        public bool PingOk { get; set; }
        public Dictionary<int, bool> PortStatus { get; set; } = new Dictionary<int, bool>();
        public DateTime Timestamp { get; set; } = DateTime.Now;

        public string TcpSummary()
        {
            if (PortStatus.Count == 0) return "N/A";
            return PortStatus.All(kv => kv.Value) ? "Pass" : "Fail";
        }

        public string Overall()
        {
            if (!PingOk && PortStatus.Count == 0) return "Unknown";
            if (!PingOk && PortStatus.Values.Any(v => v)) return "Partial";
            if (!PingOk && !PortStatus.Values.Any(v => v)) return "Fail";
            if (PingOk && PortStatus.Count == 0) return "Pass";
            if (PingOk && PortStatus.Values.All(v => v)) return "Pass";
            if (PingOk && PortStatus.Values.Any(v => v)) return "Partial";
            return "Fail";
        }
    }

    public static class NetUtils
    {
        public static async Task<bool> PingHost(string host, int timeoutMs = 1200)
        {
            try
            {
                using (var p = new Ping())
                {
                    var r = await p.SendPingAsync(host, timeoutMs);
                    return r.Status == IPStatus.Success;
                }
            }
            catch
            {
                return false;
            }
        }

        public static async Task<bool> CheckTcp(string host, int port, int timeoutMs = 1200)
        {
            try
            {
                using (var c = new TcpClient())
                {
                    var connectTask = c.ConnectAsync(host, port);
                    var delay = Task.Delay(timeoutMs);
                    var done = await Task.WhenAny(connectTask, delay);
                    return done != delay && c.Connected;
                }
            }
            catch
            {
                return false;
            }
        }

        public static async Task<HealthResult> CheckServer(ServerItem s)
        {
            var res = new HealthResult { Name = s.Name, Host = s.Host, Timestamp = DateTime.Now };
            res.PingOk = await PingHost(s.Host);
            foreach (var port in s.Ports)
                res.PortStatus[port] = await CheckTcp(s.Host, port);
            return res;
        }

        public static IEnumerable<string> SubnetHosts24(string ipv4)
        {
            if (string.IsNullOrWhiteSpace(ipv4) || ipv4.IndexOf('.') < 0) yield break;
            var parts = ipv4.Split('.');
            if (parts.Length != 4) yield break;

            var base3 = parts[0] + "." + parts[1] + "." + parts[2];
            for (int i = 1; i <= 254; i++)
                yield return base3 + "." + i;
        }

        public static async Task<List<string>> PingSweep24(string ipv4, int parallel = 64, int timeoutMs = 600)
        {
            var hosts = SubnetHosts24(ipv4).ToList();
            var good = new List<string>();
            var sem = new System.Threading.SemaphoreSlim(parallel);

            var tasks = hosts.Select(async h =>
            {
                await sem.WaitAsync();
                try
                {
                    if (await PingHost(h, timeoutMs))
                    {
                        lock (good) good.Add(h);
                    }
                }
                finally
                {
                    sem.Release();
                }
            }).ToArray();

            await Task.WhenAll(tasks);
            sem.Dispose();
            good.Sort(StringComparer.Ordinal);
            return good;
        }

        // Stubbed WMI metrics: removed System.Management dependency so your build succeeds on C# 7.3/.NET Framework
        public static void TrySampleVmMetrics(VMItem vm)
        {
            // If you later add the System.Management reference (NuGet package "System.Management" for .NET Core/5+),
            // you can re-implement WMI sampling here. For now, just mark metrics as unknown.
            vm.CpuPercent = null;
            vm.RamUsedMB = null;
            vm.RamTotalMB = null;
            vm.StorageUsedGB = null;
            vm.StorageTotalGB = null;
            vm.LastUpdated = null;
            Log.Warn("WMI metrics not available (System.Management not referenced). VM: " + vm.Name + " (" + vm.IP + ")");
        }
    }

    // ---- CSV health log + app log + report ----
    public static class CsvLogger
    {
        public static void Append(HealthResult r)
        {
            var dir = Path.GetDirectoryName(Paths.LogCsv) ?? Paths.BaseDir;
            Directory.CreateDirectory(dir);

            bool exists = File.Exists(Paths.LogCsv);
            using (var sw = new StreamWriter(Paths.LogCsv, true, Encoding.UTF8))
            {
                if (!exists)
                    sw.WriteLine("timestamp,name,host,ping_ok,overall,tcp_ports,ports");

                var ports = string.Join("|",
                    r.PortStatus.Select(kv => kv.Key + ":" + (kv.Value ? "up" : "down")));

                var tcpSum = (r.PortStatus.Count == 0) ? "N/A"
                            : (r.PortStatus.All(kv => kv.Value) ? "Pass" : "Fail");

                sw.WriteLine(string.Format("{0},{1},{2},{3},{4},{5},{6}",
                    r.Timestamp.ToString("o"),
                    r.Name,
                    r.Host,
                    r.PingOk,
                    r.Overall(),
                    tcpSum,
                    ports));
            }
        }
    }

    public static class Log
    {
        public static void Info(string msg) { Write("INFO", msg); }
        public static void Warn(string msg) { Write("WARN", msg); }
        public static void Error(string msg) { Write("ERROR", msg); }

        private static readonly object _lock = new object();

        private static void Write(string level, string msg)
        {
            try
            {
                var dir = Path.GetDirectoryName(Paths.AppLog) ?? Paths.BaseDir;
                Directory.CreateDirectory(dir);
                File.AppendAllText(Paths.AppLog,
                    DateTime.Now.ToString("o") + " [" + level + "] " + msg + Environment.NewLine);
            }
            catch
            {
                // swallow logging errors; nothing should crash because the log path is weird
            }
        }

        public static string ExportFailuresCsv(IEnumerable<string> lines)
        {
            Directory.CreateDirectory(Paths.ReportsDir);
            var path = Path.Combine(Paths.ReportsDir,
                "report_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".csv");
            File.WriteAllLines(path, lines);
            return path;
        }
    }
}

