using ResourceGuardian.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using System.Text;
using System.Threading.Tasks;

namespace ResourceGuardian.Services
{
    internal class ProcessMetadataService
    {
        public Dictionary<int, ProcessMetadata> GetMetadata()
        {
            var result = new Dictionary<int, ProcessMetadata>();

            const string query = "SELECT ProcessId, ParentProcessId, " +
                                 "Name, CommandLine FROM Win32_Process";

            using (var searcher = new ManagementObjectSearcher(query))
            {
                using (var processes = searcher.Get())
                {
                    foreach (ManagementObject process in processes)
                    {
                        using (process)
                        {
                            var metadata = new ProcessMetadata
                            {
                                ProcessId = Convert.ToInt32(process["ProcessId"]),
                                ParentProcessId = Convert.ToInt32(process["ParentProcessId"]),
                                ProcessName = process["Name"] as string ?? string.Empty,
                                CommandLine = process["CommandLine"] as string ?? string.Empty
                            };

                            result[metadata.ProcessId] = metadata;
                        }
                    }
                }
            }
            return result;
        }
    }
}
