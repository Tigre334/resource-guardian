using System;
using System.Collections.Generic;
using System.Diagnostics;
using ResourceGuardian.Models;

namespace ResourceGuardian.Services
{
    public class CpuCalculator
    {
        private class CpuSample
        {
            public DateTime StartTime { get; set; }
            public TimeSpan TotalProcessorTime { get; set; }
            public long Timestamp { get; set; }
        }

        private Dictionary<int, CpuSample> _previousSamples =
            new Dictionary<int, CpuSample>();

        private readonly int _processorCount =
            Environment.ProcessorCount;

        public void Calculate(List<ProcessSnapshot> processes)
        {
            var currentSamples =
                new Dictionary<int, CpuSample>();

            foreach (var process in processes)
            {
                process.CpuUsage = null;

                // CPU情報を取得できなかった場合
                if (!process.StartTime.HasValue ||
                    !process.TotalProcessorTime.HasValue)
                {
                    continue;
                }

                var current = new CpuSample
                {
                    StartTime = process.StartTime.Value,
                    TotalProcessorTime =
                        process.TotalProcessorTime.Value,
                    Timestamp = process.CpuSampleTimestamp
                };

                CpuSample previous;

                if (_previousSamples.TryGetValue(
                    process.ProcessId, out previous))
                {
                    // PID再利用対策
                    if (previous.StartTime == current.StartTime)
                    {
                        process.CpuUsage =
                            CalculateUsage(previous, current);
                    }
                }

                currentSamples[process.ProcessId] = current;
            }

            // 今回の計測値を次回計測用に保存
            _previousSamples = currentSamples;
        }

        private double? CalculateUsage(
            CpuSample previous,
            CpuSample current)
        {
            double elapsedSeconds =
                (current.Timestamp - previous.Timestamp)
                / (double)Stopwatch.Frequency;

            double cpuSeconds =
                (current.TotalProcessorTime -
                 previous.TotalProcessorTime).TotalSeconds;

            if (elapsedSeconds <= 0 || cpuSeconds < 0)
            {
                return null;
            }

            double usage =
                cpuSeconds /
                (elapsedSeconds * _processorCount) * 100.0;

            return Math.Min(100.0, usage);
        }
    }
}
