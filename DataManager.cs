using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Serialization;

namespace UHubSlim
{
    public class ProjectInfo
    {
        public string Name { get; set; }
        public string FullPath { get; set; }
        public string UnityVersion { get; set; }
        public DateTime LastModified { get; set; }
    }

    public class AppData
    {
        public List<string> InstalledVersions { get; set; } = new List<string>();
        public List<ProjectInfo> KnownProjects { get; set; } = new List<ProjectInfo>();
        public string DefaultProjectFolder { get; set; } = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
    }

    public static class DataManager
    {
        private static string FilePath = "data.xml";
        public static AppData Data { get; private set; }

        public static void Load()
        {
            if (File.Exists(FilePath))
            {
                try
                {
                    XmlSerializer xs = new XmlSerializer(typeof(AppData));
                    using (var fs = new FileStream(FilePath, FileMode.Open))
                        Data = (AppData)xs.Deserialize(fs);
                }
                catch { Data = new AppData(); }
            }
            else { Data = new AppData(); }
        }

        public static void Save()
        {
            try {
                XmlSerializer xs = new XmlSerializer(typeof(AppData));
                using (var fs = new FileStream(FilePath, FileMode.Create))
                    xs.Serialize(fs, Data);
            } catch { /* Fail silently */ }
        }

        public static Icon LoadEmbeddedIcon()
        {
            var asm = Assembly.GetExecutingAssembly();
            const string resName = "UHubSlim.icon.ico";
            Stream s = asm.GetManifestResourceStream(resName);
            if (s == null) return null; // Safe fail
            return new Icon(s);
        }
    }
}