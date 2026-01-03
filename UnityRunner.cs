using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml.Serialization;

// --- LOGICA DE SCANNER E EXECUÇÃO ---

namespace UHubSlim
{
    public class UnityRunner
    {
        public event Action<string> OnLog;

        // Tenta ler a versão do arquivo ProjectSettings/ProjectVersion.txt
        public string DetectProjectVersion(string projectPath)
        {
            string versionFile = Path.Combine(projectPath, "ProjectSettings", "ProjectVersion.txt");
            if (File.Exists(versionFile))
            {
                string content = File.ReadAllText(versionFile);
                // Procura por "m_EditorVersion: 2022.3.1f1"
                var match = Regex.Match(content, @"m_EditorVersion:\s*(.*)");
                if (match.Success) return match.Groups[1].Value.Trim();
            }
            return "Unknown";
        }

        public async Task CreateAndOpenAsync(string unityExe, string projectPath)
        {
            string args = $"-createProject \"{projectPath}\" -quit -batchmode -nographics";

            OnLog?.Invoke($"Generating files at {projectPath}...");
            await RunProcessAsync(unityExe, args);

            // Salva no histórico
            string version = FileVersionInfo.GetVersionInfo(unityExe).ProductVersion ?? "Unknown";
            DataManager.RegisterProject(Path.GetFileName(projectPath), projectPath, version);

            OpenProject(unityExe, projectPath);
        }

        public void OpenProject(string unityExe, string projectPath)
        {
            OnLog?.Invoke("Launching Editor...");
            Process.Start(new ProcessStartInfo
            {
                FileName = unityExe,
                Arguments = $"-projectPath \"{projectPath}\"",
                UseShellExecute = false
            });
        }

        private Task RunProcessAsync(string exe, string args)
        {
            var tcs = new TaskCompletionSource<bool>();
            ProcessStartInfo psi = new ProcessStartInfo { FileName = exe, Arguments = args, UseShellExecute = false, CreateNoWindow = true };
            var p = new Process { StartInfo = psi, EnableRaisingEvents = true };
            p.Exited += (s, e) => tcs.SetResult(true);
            p.Start();
            return tcs.Task;
        }
    }

}