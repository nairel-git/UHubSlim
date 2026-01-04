using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace UHubSlim
{
    public class UnityRunner
    {
        public event Action<string> OnLog;

        public async Task RunUnityAsync(string exePath, string args)
        {
            OnLog?.Invoke($"Starting: {args}");
            
            await Task.Run(() => {
                try {
                    ProcessStartInfo psi = new ProcessStartInfo {
                        FileName = exePath,
                        Arguments = args + " -logfile -", // Pipe output to stdout
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true
                    };

                    using (Process p = Process.Start(psi)) {
                        // Simple async read of output
                        p.OutputDataReceived += (s, e) => { if(e.Data != null) OnLog?.Invoke(e.Data); };
                        p.BeginOutputReadLine();
                        p.WaitForExit();
                    }
                } catch (Exception ex) {
                    OnLog?.Invoke($"Error: {ex.Message}");
                }
            });

            OnLog?.Invoke("Process Finished.");
        }

        public string DetectProjectVersion(string projectPath)
        {
            try {
                string versionFile = Path.Combine(projectPath, "ProjectSettings", "ProjectVersion.txt");
                if (File.Exists(versionFile)) {
                    string content = File.ReadAllText(versionFile);
                    // Standard Unity format: m_EditorVersion: 2022.3.10f1
                    string[] lines = content.Split('\n');
                    foreach (var line in lines) {
                        if (line.Contains("m_EditorVersion:")) 
                            return line.Split(':')[1].Trim();
                    }
                }
            } catch { }
            return "Unknown";
        }

        /// <summary>
        /// Reads the internal FileVersion from the Unity.exe.
        /// Reliable even if the folder name is weird.
        /// </summary>
        public string GetEditorVersion(string exePath)
        {
            if (!File.Exists(exePath)) return "Missing";
            try {
                var info = FileVersionInfo.GetVersionInfo(exePath);
                // Unity often puts the full version in ProductVersion, e.g., "2022.3.10f1"
                // Sometimes strictly numeric like 2022.3.10.1234
                if (!string.IsNullOrEmpty(info.ProductVersion)) return info.ProductVersion;
                return info.FileVersion; 
            } catch { return "Unknown"; }
        }

        /// <summary>
        /// Finds the best matching installed editor for the project version.
        /// </summary>
        public string FindBestEditor(List<string> installedPaths, string targetVersion)
        {
            if (installedPaths == null || installedPaths.Count == 0) return null;

            // 1. Try Exact Match using FileVersionInfo
            foreach (var path in installedPaths)
            {
                string installedVer = GetEditorVersion(path);
                // Check if target "2022.3.10f1" is contained in installed version data
                if (installedVer.Equals(targetVersion, StringComparison.OrdinalIgnoreCase) || 
                    installedVer.Contains(targetVersion))
                {
                    return path;
                }
            }

            // 2. Fallback: Check for fuzzy match (e.g. "2022.3.10" matches "2022.3.10f1")
            foreach (var path in installedPaths)
            {
                string installedVer = GetEditorVersion(path);
                // Remove the 'f1', 'p2' suffixes for comparison
                string cleanTarget = targetVersion.Split(new[] { 'f', 'p', 'b' }, StringSplitOptions.None)[0];
                if (installedVer.Contains(cleanTarget))
                {
                    return path;
                }
            }
            
            // 3. Last Resort: Check path string itself (User's original logic, but as backup)
            return installedPaths.FirstOrDefault(p => p.Contains(targetVersion));
        }
    }
}