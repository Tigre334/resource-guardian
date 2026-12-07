using System;

namespace ResourceGuardian.Models
{
    public class ProcessSnapshot
    {
        public int ProcessId { get; set; }
        public int ParentProcessId { get; set; }
        public string ProcessName { get; set; }
        public string CommandLine { get; set; }
        public string Role { get; set; } = "Unknown";
        public string ExtensionId { get; set; } = string.Empty;
        public string ParentRole { get; set; } = string.Empty;
        public bool IsVsCodeRelated { get; set; }
        public long WorkingSetBytes { get; set; }
        public long PrivateMemoryBytes { get; set; }
        public DateTime SampleTime { get; set; }
        public DateTime? StartTime { get; set; }
        public TimeSpan? TotalProcessorTime { get; set; }
        public long CpuSampleTimestamp { get; set; }
        public double? CpuUsage {  get; set; }
        public double WorkingSetMB
        {
            get
            {
                return WorkingSetBytes / (1024.0 * 1024.0);
            }
        }
        public double PrivateMemoryMB
        {
            get
            {
                return PrivateMemoryBytes / (1024.0 * 1024.0);
            }
        }
    }
}