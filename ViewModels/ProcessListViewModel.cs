using System;
using System.Threading.Tasks;
using System.Windows.Threading;
using System.Diagnostics;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using ResourceGuardian.Models;
using ResourceGuardian.Services;
using ResourceGuardian.Helpers;
using System.Security.Cryptography;

namespace ResourceGuardian.ViewModels
{
    public class ProcessListViewModel : BaseViewModel, IDisposable
    {
        private readonly ProcessMonitorService _monitorService;
        private readonly DispatcherTimer _monitorTimer;
        private List<ProcessSnapshot> _allProcesses = new List<ProcessSnapshot>();
        private readonly ProcessTreeBuilder _treeBuilder = new ProcessTreeBuilder();

        private int _processCount;
        private int _refreshIntervalSeconds = 1;
        private bool _showVsCodeOnly = true;
        private bool _isMonitoring;
        private bool _isRefreshing;
        private bool _isDisposed;
        private bool _isTreeViewActive;
        private double _totalWorkingSetMB;
        private double _totalPrivatememoryMB;
        private double? _totalCpuUsage;
        private double _lastRefreshDurationMs;
        private string _monitorStatus = "Stopped";
        private DateTime? _lastUpdated;

        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }

            _isDisposed = true;

            StopMonitoring();

            _monitorTimer.Tick -= OnMonitorTick;
        }

        public ObservableCollection<ProcessTreeNodeViewModel> TreeRoots
        {
            get; private set;
        }

        public int ProcessCount
        {
            get { return _processCount; }
            set { SetProperty(ref _processCount, value); }
        }

        public int RefreshIntervalSeconds
        {
            get { return _refreshIntervalSeconds; }
            set
            {
                if (value < 1)
                {
                    return;
                }

                if (SetProperty(ref _refreshIntervalSeconds, value))
                {
                    _monitorTimer.Interval =
                        TimeSpan.FromSeconds(value);
                }
            }
        }

        public bool ShowVsCodeOnly
        {
            get { return _showVsCodeOnly; }

            set
            {
                if (SetProperty(ref _showVsCodeOnly, value))
                {
                    ApplyFilter();
                }
            }
        }

        public bool IsMonitoring
        {
            get { return _isMonitoring; }
            private set
            {
                SetProperty(ref _isMonitoring, value);
            }
        }

        public bool IsRefreshing
        {
            get { return _isRefreshing; }
            private set
            {
                SetProperty(ref _isRefreshing, value);
            }
        }

        public bool IsTreeViewActive
        {
            get { return _isTreeViewActive; }
            set
            {
                if (SetProperty(ref _isTreeViewActive, value))
                {
                    if (value)
                    {
                        ApplyFilter();
                    }
                }
            }
        }

        public double TotalWorkingSetMB
        {
            get { return _totalWorkingSetMB; }
            set
            {
                SetProperty(ref _totalWorkingSetMB, value);
            }
        }

        public double TotalPrivateMemoryMB
        {
            get { return _totalPrivatememoryMB; }
            set
            {
                SetProperty(ref _totalPrivatememoryMB, value);
            }
        }

        public double? TotalCpuUsage
        {
            get { return _totalCpuUsage; }
            set
            {
                SetProperty(ref _totalCpuUsage, value);
            }
        }

        public double LastRefreshDurationMs
        {
            get { return _lastRefreshDurationMs; }
            private set
            {
                SetProperty(ref _lastRefreshDurationMs, value);
            }
        }

        public string MonitorStatus
        {
            get { return _monitorStatus; }
            private set
            {
                SetProperty(ref _monitorStatus, value);
            }
        }

        public  DateTime? LastUpdated
        {
            get { return _lastUpdated; }
            private set
            {
                SetProperty(ref _lastUpdated, value);
            }
        }

        public ObservableCollection<ProcessSnapshot> Processes
        {
            get;
        }
        public RelayCommand RefreshCommand { get; }
        public RelayCommand StartMonitoringCommand { get; }
        public RelayCommand StopMonitoringCommand { get; }
        public ProcessListViewModel()
        {
            _monitorService = new ProcessMonitorService();

            Processes = new ObservableCollection<ProcessSnapshot>();

            TreeRoots =
                new ObservableCollection<ProcessTreeNodeViewModel>();

            _monitorTimer = new DispatcherTimer();

            _monitorTimer.Interval =
                TimeSpan.FromSeconds(_refreshIntervalSeconds);

            _monitorTimer.Tick += OnMonitorTick;

            RefreshCommand = new RelayCommand(
                async () => await RefreshAsync());

            StartMonitoringCommand =
                new RelayCommand(StartMonitoring);

            StopMonitoringCommand =
                new RelayCommand(StopMonitoring);
        }
        public async Task RefreshAsync()
        {
            // 終了済み、または実行中の場合は処理しない
            if (_isDisposed || IsRefreshing)
            {
                return;
            }

            IsRefreshing = true;

            var stopwatch = Stopwatch.StartNew();

            try
            {
                // Worker Threadで実行
                var snapshots = await Task.Run(
                    () => _monitorService.GetProcesses());

                // 終了処理中であればGUIを更新しない
                if (_isDisposed)
                {
                    return;
                }

                // UI Threadに戻ってから実行
                _allProcesses = snapshots;

                ApplyFilter();

                LastUpdated = DateTime.Now;

                MonitorStatus = IsMonitoring
                    ? "Monitoring"
                    : "Stopped";
            }
            catch (Exception ex)
            {
                if (!_isDisposed)
                {
                    MonitorStatus = "Error: " + ex.Message;
                }

                Debug.WriteLine(ex);
            }
            finally
            {
                stopwatch.Stop();

                if (!_isDisposed)
                {
                    LastRefreshDurationMs =
                        stopwatch.Elapsed.TotalMilliseconds;

                    IsRefreshing = false;
                }
            }
        }

        private void StartMonitoring()
        {
            if (IsMonitoring || _isDisposed)
            {
                return;
            }

            IsMonitoring = true;

            MonitorStatus = "Monitoring";

            _monitorTimer.Start();
        }

        private void StopMonitoring()
        {
            _monitorTimer.Stop();

            IsMonitoring = false;

            MonitorStatus = "Stopped";
        }

        private async void OnMonitorTick(
            object sender,
            EventArgs e)
        {
            await RefreshAsync();
        }

        private void ApplyFilter()
        {
            var filtered = _allProcesses
                .Where(p => !ShowVsCodeOnly ||
                            p.IsVsCodeRelated)
                .OrderByDescending(p => p.WorkingSetBytes)
                .ToList();

            Processes.Clear();

            foreach (var process in filtered)
            {
                Processes.Add(process);
            }

            ProcessCount = Processes.Count;

            TotalWorkingSetMB = filtered.Sum(p => p.WorkingSetMB);

            TotalPrivateMemoryMB = filtered.Sum(p => p.PrivateMemoryMB);

            if (filtered.Any(p => p.CpuUsage.HasValue))
            {
                TotalCpuUsage =
                    filtered.Sum(p => p.CpuUsage ?? 0.0);
            }
            else
            {
                TotalCpuUsage = null;
            }

            if (IsTreeViewActive)
            {
                UpdateTree(filtered);
            }
        }


        private string GetNodeKey(
            int processId,
            DateTime? startTime)
        {
            return processId.ToString() + ":" +
                (startTime.HasValue
                    ? startTime.Value.Ticks.ToString()
                    : "unknown");
        }

        private void SaveExpandedStates(
            IEnumerable<ProcessTreeNodeViewModel> nodes,
            Dictionary<string, bool> states)
        {
            foreach (var node in nodes)
            {
                string key = GetNodeKey(
                    node.ProcessId,
                    node.StartTime);

                states[key] = node.IsExpanded;

                SaveExpandedStates(
                    node.Children,
                    states);
            }
        }

        private ProcessTreeNodeViewModel CreateTreeViewModel(
            ProcessTreeNode node,
            Dictionary<string, bool> expandedStates,
            int depth)
        {
            var viewModel =
                new ProcessTreeNodeViewModel(node);

            string key = GetNodeKey(
                viewModel.ProcessId,
                viewModel.StartTime);

            bool isExpanded;

            if (expandedStates.TryGetValue(
                key, out isExpanded))
            {
                // 以前の展開状態を復元
                viewModel.IsExpanded = isExpanded;
            }
            else
            {
                // 新規ノードはルートのみ展開
                viewModel.IsExpanded = depth == 0;
            }

            foreach (var child in node.Children)
            {
                viewModel.Children.Add(
                    CreateTreeViewModel(
                        child,
                        expandedStates,
                        depth + 1));
            }

            return viewModel;
        }

        private void UpdateTree(
            List<ProcessSnapshot> processes)
        {
            // 現在の展開状態を保存
            var expandedStates = new Dictionary<string, bool>();

            SaveExpandedStates(
                TreeRoots,
                expandedStates);

            // Modelのツリーを構築
            var roots = _treeBuilder.Build(processes);

            // ViewModelへの変換
            var newRoots = new List<ProcessTreeNodeViewModel>();

            foreach (var root in roots)
            {
                newRoots.Add(
                    CreateTreeViewModel(
                        root,
                        expandedStates,
                        0));
            }

            // GUI表示を更新
            TreeRoots.Clear();

            foreach (var root in newRoots)
            {
                TreeRoots.Add(root);
            }
        }
    }
}