using System;
using System.Collections.Generic;
using System.Linq;
using ResourceGuardian.Models;

namespace ResourceGuardian.Services
{
    public class VsCodeDetectionService
    {
        private readonly ExtensionDetectionService _extensionService = new ExtensionDetectionService();
        public void Detect(List<ProcessSnapshot> processes)
        {
            var processMap = processes.ToDictionary(p => p.ProcessId);

            var vsCodeIds = new HashSet<int>(processes
                .Where(p => IsCodeProcess(p))
                .Select(p => p.ProcessId));

            // Phase 1: VS Code関連プロセスの識別
            foreach (var process in processes)
            {
                process.IsVsCodeRelated = IsRelated(process, processMap, vsCodeIds);
            }

            // Phase 2: 個別プロセスの役割判定
            foreach (var process in processes)
            {
                process.ExtensionId = string.Empty;
                process.ParentRole = string.Empty;

                if (!process.IsVsCodeRelated)
                {
                    process.Role = "Other";
                    continue;
                }

                process.ExtensionId =
                    _extensionService.DetectExtensionId(
                        process.CommandLine);

                process.Role =
                    DetectRole(process, vsCodeIds);
            }

            // Phase 3: 親子関係による補足判定
            foreach (var process in processes)
            {
                if (!process.IsVsCodeRelated)
                {
                    continue;
                }

                ProcessSnapshot parent;

                if (processMap.TryGetValue(
                    process.ParentProcessId, out parent))
                {
                    RefineRole(process, parent);
                }
            }

            // 最終的な親Roleを反映
            foreach (var process in processes)
            {
                ProcessSnapshot parent;

                if (processMap.TryGetValue(
                    process.ParentProcessId, out parent))
                {
                    process.ParentRole = parent.Role;
                }
            }
        }

        private bool IsCodeProcess(ProcessSnapshot process)
        {
            return string.Equals(
                process.ProcessName,
                "Code",
                StringComparison.OrdinalIgnoreCase);
        }

        private bool IsRelated(ProcessSnapshot process, Dictionary<int, ProcessSnapshot> processMap, HashSet<int> vsCodeIds)
        {
            var visited = new HashSet<int>();

            var current = process;

            while (current != null)
            {
                if (!visited.Add(current.ProcessId))
                {
                    return false;
                }

                if (vsCodeIds.Contains(current.ProcessId))
                {
                    return true;
                }

                ProcessSnapshot parent;

                if (!processMap.TryGetValue(current.ParentProcessId, out parent))
                {
                    return false;
                }

                current = parent;
            }

            return false;
        }

        private string DetectRole(
            ProcessSnapshot process,
            HashSet<int> vsCodeIds)
        {
            string commandLine =
                (process.CommandLine ?? "")
                    .ToLowerInvariant();

            string name =
                (process.ProcessName ?? "")
                    .ToLowerInvariant();

            // Language Server
            if (name == "rust-analyzer" ||
                name == "clangd" ||
                name == "cpptools" ||
                name == "pyright-langserver" ||
                name == "pylance" ||
                name == "gopls")
            {
                return "Language Server";
            }

            // Copilot関連
            if (name == "copilot-runtime")
            {
                return "Copilot Runtime";
            }

            // Terminal
            if (name == "powershell" ||
                name == "pwsh" ||
                name == "cmd" ||
                name == "bash")
            {
                return "Terminal";
            }

            if (IsCodeProcess(process))
            {
                if (commandLine.Contains("--type=renderer"))
                {
                    return "Renderer";
                }

                if (commandLine.Contains("--type=gpu-process"))
                {
                    return "GPU Process";
                }

                if (commandLine.Contains("extensionhost") ||
                    commandLine.Contains("extension-host"))
                {
                    return "Extension Host";
                }

                if (commandLine.Contains("filewatcher") ||
                    commandLine.Contains("file-watcher"))
                {
                    return "File Watcher";
                }

                if (commandLine.Contains("ptyhost") ||
                    commandLine.Contains("pty-host"))
                {
                    return "Terminal Host";
                }

                if (commandLine.Contains(
                    "network.mojom.networkservice"))
                {
                    return "Network Service";
                }

                if (commandLine.Contains(
                    "storage.mojom.storageservice"))
                {
                    return "Storage Service";
                }

                if (commandLine.Contains("--type=utility"))
                {
                    return "Utility Process";
                }

                if (!string.IsNullOrEmpty(process.ExtensionId))
                {
                    return "Extension Process";
                }

                // 親がCodeではなく、起動引数も取得済み
                if (!vsCodeIds.Contains(process.ParentProcessId) &&
                    process.ParentProcessId > 0 &&
                    !string.IsNullOrWhiteSpace(commandLine) &&
                    !commandLine.Contains("--type="))
                {
                    return "Main Process";
                }

                return "VS Code Process";
            }

            // Extensionのパスが含まれるプロセス
            if (!string.IsNullOrEmpty(process.ExtensionId))
            {
                return "Extension Process";
            }

            return "Child Process";
        }


        private void RefineRole(
            ProcessSnapshot process,
            ProcessSnapshot parent)
        {
            // 詳細な役割が判明している場合は変更しない
            if (process.Role != "Child Process" &&
                process.Role != "VS Code Process")
            {
                return;
            }

            if (parent.Role == "Extension Host")
            {
                process.Role = "Extension Child";
            }
            else if (parent.Role == "Terminal Host" ||
                     parent.Role == "Terminal")
            {
                parent.Role = "Terminal Child";
            }
        }
    }
}