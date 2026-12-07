using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ResourceGuardian.Models
{
    internal class ProcessMetadata
    {
        public int ProcessId { get; set; }
        public int ParentProcessId {  get; set; }
        public string ProcessName { get; set; }
        public string CommandLine { get; set; }
    }
}
