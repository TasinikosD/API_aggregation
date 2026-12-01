using API_aggregation.DTOs;
using API_aggregation.Interfaces;
using System.Collections.Concurrent;

namespace API_aggregation.Services
{
    public class ProviderStatisticsService : IProviderStatisticsService
    {
        private readonly ConcurrentDictionary<string, StatisticsEntry> _statistics = new();

        public void RecordRequest(string providerName, bool isSuccess, double responseTimeMs)
        {
            var entry = _statistics.GetOrAdd(providerName, _ => new StatisticsEntry());

            lock (entry.SyncRoot)
            {
                entry.TotalRequests++;

                if (isSuccess)
                    entry.SuccessfulRequests++;
                else
                    entry.FailedRequests++;

                entry.TotalResponseTime += responseTimeMs;
                entry.LastRequestAt = DateTimeOffset.Now;

                entry.PerformanceHistory.Enqueue(new ProviderPerformanceSample
                {
                    ProviderName = providerName,
                    ResponseTimeMs = responseTimeMs,
                    Timestamp = entry.LastRequestAt
                });

                var cutoff = DateTimeOffset.Now.AddMinutes(-10);

                while (entry.PerformanceHistory.TryPeek(out var oldest)
                       && oldest.Timestamp < cutoff)
                {
                    entry.PerformanceHistory.TryDequeue(out _);
                }

                if (responseTimeMs < 100)
                    entry.FastRequests++;
                else if (responseTimeMs <= 200)
                    entry.AverageRequests++;
                else
                    entry.SlowRequests++;
            }
        }

        public IEnumerable<ProviderStatisticsDto> GetStatistics()
        {
            return _statistics.Select(item =>
            {
                var entry = item.Value;

                lock (entry.SyncRoot)
                {
                    return new ProviderStatisticsDto
                    {
                        ProviderName = item.Key,
                        TotalRequests = entry.TotalRequests,
                        SuccessfulRequests = entry.SuccessfulRequests,
                        FailedRequests = entry.FailedRequests,
                        AverageResponseTime = entry.TotalRequests > 0 ? entry.TotalResponseTime / entry.TotalRequests : 0,
                        FastRequests = entry.FastRequests,
                        AverageRequests = entry.AverageRequests,
                        SlowRequests = entry.SlowRequests,
                        LastRequestAt = entry.LastRequestAt
                    };
                }
            }).ToArray();
        }


        public IEnumerable<ProviderPerformanceSample> GetPerformanceHistory(string providerName, DateTimeOffset from, DateTimeOffset to)
        {
            if (!_statistics.TryGetValue(providerName, out var entry))
                return Enumerable.Empty<ProviderPerformanceSample>();

            lock (entry.SyncRoot)
            {
                return entry.PerformanceHistory.Where(x => x.Timestamp >= from && x.Timestamp <= to).ToArray();
            }
        }



        private class StatisticsEntry
        {
            public object SyncRoot { get; } = new();

            public ConcurrentQueue<ProviderPerformanceSample> PerformanceHistory { get; } = new();

            public long TotalRequests;

            public long SuccessfulRequests;

            public long FailedRequests;

            public double TotalResponseTime;

            public long FastRequests;

            public long AverageRequests;

            public long SlowRequests;

            public DateTimeOffset LastRequestAt;
        }

    }
}
