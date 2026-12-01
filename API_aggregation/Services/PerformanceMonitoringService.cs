using API_aggregation.Interfaces;

namespace API_aggregation.Services
{
    public class PerformanceMonitoringService : BackgroundService
    {
        private readonly IProviderStatisticsService _statistics;
        private readonly ILogger<PerformanceMonitoringService> _logger;

        private static readonly TimeSpan CheckInterval = TimeSpan.FromMinutes(1);

        private static readonly TimeSpan MonitoringWindow = TimeSpan.FromMinutes(5);

        public PerformanceMonitoringService(IProviderStatisticsService statistics, ILogger<PerformanceMonitoringService> logger)
        {
            _statistics = statistics;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Performance Monitoring Service started.");

            using var timer = new PeriodicTimer(CheckInterval);

            try
            {
                while (await timer.WaitForNextTickAsync(stoppingToken))
                {
                    CheckPerformance(DateTimeOffset.Now);
                }
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                _logger.LogInformation("Performance Monitoring Service stopped.");
            }
        }

        internal void CheckPerformance(DateTimeOffset now)
        {
            var currentWindowStart = now - MonitoringWindow;
            var previousWindowStart = currentWindowStart - MonitoringWindow;

            var providers = _statistics.GetStatistics();

            foreach (var provider in providers)
            {
                var previousSamples = _statistics.GetPerformanceHistory(provider.ProviderName, previousWindowStart, currentWindowStart);

                var currentSamples = _statistics.GetPerformanceHistory(provider.ProviderName, currentWindowStart, now);

                if (previousSamples.Count() < 2 || currentSamples.Count() < 2)
                {
                    continue;
                }

                var previousAverage = previousSamples.Average(x => x.ResponseTimeMs);

                var currentAverage = currentSamples.Average(x => x.ResponseTimeMs);

                if (previousAverage <= 0)
                    continue;

                var percentageIncrease = ((currentAverage - previousAverage) / previousAverage) * 100;

                if (percentageIncrease > 50)
                {
                    _logger.LogWarning("Performance anomaly detected for {Provider}. " + "Previous average: {PreviousAverage} ms, " + "Current average: {CurrentAverage} ms, " + "Increase: {PercentageIncrease}%.", provider.ProviderName, previousAverage, currentAverage, percentageIncrease);
                }
            }
        }
    }
}
