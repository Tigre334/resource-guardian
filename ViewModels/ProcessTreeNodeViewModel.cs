using ResourceGuardian.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ResourceGuardian.ViewModels
{
    public class ProcessTreeNodeViewModel: BaseViewModel
    {
        private readonly ProcessTreeNode _node;

        private bool _isExpanded;

        public ProcessTreeNodeViewModel(
            ProcessTreeNode node)
        {
            _node = node;

            Children =
                new ObservableCollection
                    <ProcessTreeNodeViewModel>();
        }

        public ObservableCollection
            <ProcessTreeNodeViewModel> Children
        {
            get;
            private set;
        }

        public int ProcessId
        {
            get { return _node.Process.ProcessId; }
        }

        public DateTime? StartTime
        {
            get { return _node.Process.StartTime; }
        }

        public string ProcessName
        {
            get { return _node.Process.ProcessName; }
        }

        public string Role
        {
            get { return _node.Process.Role; }
        }

        public string ExtensionId
        {
            get { return _node.Process.ExtensionId; }
        }

        public double WorkingSetMB
        {
            get { return _node.Process.WorkingSetMB; }
        }

        public double PrivateMemoryMB
        {
            get { return _node.Process.PrivateMemoryMB; }
        }

        public double? CpuUsage
        {
            get { return _node.Process.CpuUsage; }
        }

        public double TotalWorkingSetMB
        {
            get { return _node.TotalWorkingSetMB; }
        }

        public double TotalPrivateMemoryMB
        {
            get { return _node.TotalPrivateMemoryMB; }
        }

        public double? TotalCpuUsage
        {
            get { return _node.TotalCpuUsage; }
        }

        public int TotalProcessCount
        {
            get { return _node.TotalProcessCount; }
        }

        public bool IsExpanded
        {
            get { return _isExpanded; }
            set
            {
                SetProperty(ref _isExpanded, value);
            }
        }

        public string DisplayName
        {
            get
            {
                return string.Format(
                    "{0} ({1})",
                    ProcessName,
                    ProcessId);
            }
        }

        public string MemoryDisplay
        {
            get
            {
                return string.Format(
                    "{0:F1} / {1:F1} MB",
                    PrivateMemoryMB,
                    TotalPrivateMemoryMB);
            }
        }

        public string CpuDisplay
        {
            get
            {
                string own = CpuUsage.HasValue
                    ? CpuUsage.Value.ToString("F2") 
                    : "--";

                string total = TotalCpuUsage.HasValue
                    ? TotalCpuUsage.Value.ToString("F2")
                    : "--";

                return own + " / " + total + " %";
            }
        }
    }
}
