using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.ComponentModel;
using ResourceGuardian.Models;

namespace ResourceGuardian.Services
{
    public class ProcessMonitorService
    {
        private readonly ProcessMetadataService _metadataService = new ProcessMetadataService();
        private readonly VsCodeDetectionService _detectionService = new VsCodeDetectionService();
        private readonly CpuCalculator _cpuCalculator = new CpuCalculator();
        private Dictionary<int, ProcessMetadata> _metadataCache = new Dictionary<int, ProcessMetadata>();
        private readonly TimeSpan _metadataRefreshInterval = TimeSpan.FromSeconds(10);
        private readonly Stopwatch _metadataStopwatch = new Stopwatch();
        public List<ProcessSnapshot> GetProcesses()
        {
            var snapshots = new List<ProcessSnapshot>();
            var processes = Process.GetProcesses();
            var metadataMap = GetMetadata();

            foreach (var process in processes)
            {
                using (process)
                {
                    try
                    {
                        var snapshot = new ProcessSnapshot
                        {
                            ProcessId = process.Id,
                            ProcessName = process.ProcessName,
                            WorkingSetBytes = process.WorkingSet64,
                            PrivateMemoryBytes = process.PrivateMemorySize64,
                            SampleTime = DateTime.Now
                        };

                        ProcessMetadata metadata;

                        if (metadataMap.TryGetValue(process.Id, out metadata))
                        {
                            snapshot.ParentProcessId = metadata.ParentProcessId;
                            snapshot.CommandLine = metadata.CommandLine;
                        }
                        else
                        {
                            snapshot.ParentProcessId = -1;
                            snapshot.CommandLine = string.Empty;
                        }

                        ReadCpuInformation(process, snapshot);

                        snapshots.Add(snapshot);
                    }
                    catch (Win32Exception)
                    {
                        // アクセス権限などにより取得できない
                    }
                    catch (InvalidOperationException)
                    {
                        // 取得中にプロセスが終了した
                    }
                    catch (NotSupportedException)
                    {
                        // 情報取得がサポートされていない
                    }
                }
            }

            _cpuCalculator.Calculate(snapshots);

            _detectionService.Detect(snapshots);

            return snapshots;
        }

        private Dictionary<int, ProcessMetadata> GetMetadata()
        {
            if (!_metadataStopwatch.IsRunning ||
                _metadataStopwatch.Elapsed >= _metadataRefreshInterval)
            {
                _metadataCache = _metadataService.GetMetadata();
                
                _metadataStopwatch.Restart();

                Debug.WriteLine(
                    $"Metadata refreshed: {_metadataCache.Count}");
            }

            return _metadataCache;
        }

        private void ReadCpuInformation(
            Process process, ProcessSnapshot snapshot)
        {
            try
            {
                snapshot.StartTime = process.StartTime;

                snapshot.TotalProcessorTime =
                    process.TotalProcessorTime;

                snapshot.CpuSampleTimestamp =
                    Stopwatch.GetTimestamp();
            }
            catch (Win32Exception)
            {
                snapshot.TotalProcessorTime = null;
            }
            catch (InvalidOperationException)
            {
                snapshot.TotalProcessorTime = null;
            }
            catch (NotSupportedException)
            {
                snapshot.TotalProcessorTime = null;
            }
        }
    }
}