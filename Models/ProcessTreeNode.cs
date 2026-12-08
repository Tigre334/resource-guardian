using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ResourceGuardian.Models
{
    public class ProcessTreeNode
    {
        public ProcessSnapshot Process {  get; private set; }

        public List<ProcessTreeNode> Children { get; set; }

        // 子孫を含むメモリ使用量
        public double TotalWorkingSetMB { get; set; }
        public double TotalPrivateMemoryMB { get; set; }

        // 子孫を含むCPU使用率
        public double? TotalCpuUsage {  get; set; }

        // 自信を含むプロセス数
        public int TotalProcessCount { get; set; }

        public ProcessTreeNode(ProcessSnapshot process)
        {
            Process = process;

            Children = new List<ProcessTreeNode>();
        }
    }
}
