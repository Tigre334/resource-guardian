using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ResourceGuardian.Models;

namespace ResourceGuardian.Services
{
    public class ProcessTreeBuilder
    {
        public List<ProcessTreeNode> Build(
            IEnumerable<ProcessSnapshot> processes)
        {
            // Phase 1: ノードの生成
            var nodeMap = 
                new Dictionary<int, ProcessTreeNode>();

            foreach (var process in processes)
            {
                nodeMap[process.ProcessId] =
                    new ProcessTreeNode(process);
            }

            var roots = new List<ProcessTreeNode>();

            // Phase 2: 親子関係の構築
            foreach (var node in nodeMap.Values)
            {
                ProcessTreeNode parent;

                int parentId =
                    node.Process.ParentProcessId;

                if (nodeMap.TryGetValue(
                        parentId, out parent) &&
                    CanAttach(node, parent, nodeMap))
                {
                    parent.Children.Add(node);
                }
                else
                {
                    roots.Add(node);
                }
            }

            // Phase 3: 階層集計
            foreach (var root in roots)
            {
                CalculateTotals(root);
            }

            // メモリ使用量の大きい順に並べる
            return roots
                .OrderByDescending(
                    n => n.TotalPrivateMemoryMB)
                .ToList();
        }

        private bool CanAttach(
            ProcessTreeNode node,
            ProcessTreeNode parent,
            Dictionary<int, ProcessTreeNode> nodeMap)
        {
            var visited = new HashSet<int>();

            visited.Add(node.Process.ProcessId);

            var current = parent;

            while (current != null)
            {
                // 参照循環の検出
                if (!visited.Add(
                    current.Process.ProcessId))
                {
                    return false;
                }

                ProcessTreeNode next;

                if (!nodeMap.TryGetValue(
                    current.Process.ParentProcessId,
                    out next))
                {
                    break;
                }

                current = next;
            }

            // 親プロセスが子より後に起動している場合、
            // PIDが再利用された可能性がある
            if (node.Process.StartTime.HasValue &&
                parent.Process.StartTime.HasValue)
            {
                if (parent.Process.StartTime.Value >
                    node.Process.StartTime.Value)
                {
                    return false;
                }
            }

            return true;
        }

        private void CalculateTotals(
            ProcessTreeNode node)
        {
            // 自身の使用量で初期化
            node.TotalWorkingSetMB =
                node.Process.WorkingSetMB;

            node.TotalPrivateMemoryMB =
                node.Process.PrivateMemoryMB;

            node.TotalCpuUsage =
                node.Process.CpuUsage;

            node.TotalProcessCount = 1;

            // 子ノードの集計結果を加算
            foreach (var child in node.Children)
            {
                CalculateTotals(child);

                node.TotalWorkingSetMB +=
                    child.TotalWorkingSetMB;

                node.TotalPrivateMemoryMB +=
                    child.TotalPrivateMemoryMB;

                node.TotalProcessCount +=
                    child.TotalProcessCount;

                if (child.TotalCpuUsage.HasValue)
                {
                    node.TotalCpuUsage =
                        (node.TotalCpuUsage ?? 0.0) +
                        child.TotalCpuUsage.Value;
                }
            }

            // 子ノードもメモリ使用量順にソート
            node.Children = SortChildren(node.Children);
        }

        private List<ProcessTreeNode> SortChildren(
            List<ProcessTreeNode> children)
        {
            return children
                .OrderByDescending(
                    n => n.TotalPrivateMemoryMB)
                .ToList();
        }
    }
}
