using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Serialization;

namespace ASE_Net_Monitoring
{
    public class ServerItem
    {
        public string Name { get; set; } = "";
        public string Host { get; set; } = "";
        public List<int> Ports { get; set; } = new List<int>();
        public List<VMItem> VMs { get; set; } = new List<VMItem>();
    }

    public class VMItem
    {
        public string Name { get; set; } = "";
        public string IP { get; set; } = "";
        public bool? Active { get; set; }

        // Plain strings; can be null at runtime in C# 7.3
        public string ServerName { get; set; }
        public string Domain { get; set; }
        public string Username { get; set; }
        public string Password { get; set; }

        public int? CpuPercent { get; set; }
        public int? RamUsedMB { get; set; }
        public int? RamTotalMB { get; set; }
        public double? StorageUsedGB { get; set; }
        public double? StorageTotalGB { get; set; }
        public DateTime? LastUpdated { get; set; }
    }

    public class AppTile
    {
        public string Name { get; set; } = "";
        public string Path { get; set; } = "";
        public string Args { get; set; } // optional
    }

    public class NetworkBridge
    {
        public string Name { get; set; } = "";
        public List<string> Members { get; set; } = new List<string>();
        public string Notes { get; set; } = "";
    }

    public class NetworkVlan
    {
        public string Name { get; set; } = "";
        public int Tag { get; set; }
        public string ParentBridge { get; set; } = "";
        public string Notes { get; set; } = "";
    }

    public class NetworkBond
    {
        public string Name { get; set; } = "";
        public List<string> Members { get; set; } = new List<string>();
        public string Mode { get; set; } = "active-backup";
        public string Notes { get; set; } = "";
    }

    public class NetSimConfig
    {
        public List<NetworkBridge> Bridges { get; set; } = new List<NetworkBridge>();
        public List<NetworkVlan> Vlans { get; set; } = new List<NetworkVlan>();
        public List<NetworkBond> Bonds { get; set; } = new List<NetworkBond>();
    }

    public static class Paths
    {
        public static string BaseDir { get { return AppDomain.CurrentDomain.BaseDirectory; } }
        public static string ServersJson { get { return Path.Combine(BaseDir, "config", "servers.json"); } }
        public static string AppsJson { get { return Path.Combine(BaseDir, "config", "apps.json"); } }
        public static string NetJson { get { return Path.Combine(BaseDir, "config", "networks.json"); } }
        public static string LogCsv { get { return Path.Combine(BaseDir, "logs", "health_log.csv"); } }
        public static string AppLog { get { return Path.Combine(BaseDir, "logs", "app.log"); } }
        public static string ReportsDir { get { return Path.Combine(BaseDir, "logs", "reports"); } }
    }

    // ------------- Simple XML (de)serialization helpers -------------
    internal static class XmlFile
    {
        public static T Load<T>(string path) where T : new()
        {
            try
            {
                if (!File.Exists(path)) return new T();
                using (var fs = File.OpenRead(path))
                {
                    var ser = new XmlSerializer(typeof(T));
                    var obj = ser.Deserialize(fs);
                    return obj is T ? (T)obj : new T();
                }
            }
            catch
            {
                return new T();
            }
        }

        public static void Save<T>(T obj, string path)
        {
            try
            {
                var dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                using (var fs = File.Create(path))
                {
                    var ser = new XmlSerializer(typeof(T));
                    ser.Serialize(fs, obj);
                }
            }
            catch
            {
                // swallow; your log code elsewhere can complain if you care
            }
        }
    }

    // ------------- Stores (use XML instead of JSON) -------------
    public static class ServersStore
    {
        public static List<ServerItem> Load()
        {
            return XmlFile.Load<List<ServerItem>>(Paths.ServersJson);
        }

        public static void Save(List<ServerItem> items)
        {
            XmlFile.Save(items, Paths.ServersJson);
        }
    }

    public static class AppsStore
    {
        public static List<AppTile> Load()
        {
            return XmlFile.Load<List<AppTile>>(Paths.AppsJson);
        }
    }

    public static class NetSimStore
    {
        public static NetSimConfig Load()
        {
            return XmlFile.Load<NetSimConfig>(Paths.NetJson);
        }

        public static void Save(NetSimConfig cfg)
        {
            XmlFile.Save(cfg, Paths.NetJson);
        }
    }
}


