
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace UHubSlim
{
    // --- MODELO DE DADOS ---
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

    // --- GERENCIADOR DE DADOS ---
    public static class DataManager
    {
        private static string FilePath = "data.xml";
        public static AppData Data { get; private set; }

        public static void Load()
        {
            if (File.Exists(FilePath))
            {
                XmlSerializer xs = new XmlSerializer(typeof(AppData));
                using (var fs = new FileStream(FilePath, FileMode.Open)) 
                    Data = (AppData)xs.Deserialize(fs);
            }
            else
            {
                Data = new AppData();
            }
        }

        public static void Save()
        {
            XmlSerializer xs = new XmlSerializer(typeof(AppData));

            using (var fs = new FileStream(FilePath, FileMode.Create))
                xs.Serialize(fs, Data);
        }

        public static void RegisterProject(string name, string path, string version)
        {
            var existing = Data.KnownProjects.FirstOrDefault(p => p.FullPath == path);
            if (existing != null) Data.KnownProjects.Remove(existing);

            Data.KnownProjects.Add(new ProjectInfo
            {
                Name = name,
                FullPath = path,
                UnityVersion = version,
                LastModified = DateTime.Now
            });


            Save();
        }
    }
}