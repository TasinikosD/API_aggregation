
using API_aggregation.DTOs;
using API_aggregation.Interfaces;
using API_aggregation.Services;
using Microsoft.Extensions.Logging;
using Moq;

namespace API_aggregation.Tests.Services
{
    public class PerformanceMonitoringServiceTests
    {
        private readonly Mock<IProviderStatisticsService> _statistics = new();
        private readonly Mock<ILogger<PerformanceMonitoringService>> _logger = new();

        private PerformanceMonitoringService CreateService()
        {
            return new PerformanceMonitoringService(_statistics.Object, _logger.Object);
        }

        private static ProviderPerformanceSample Sample(string provider, double responseTime, DateTimeOffset timestamp)
        {
            return new ProviderPerformanceSample
            {
                ProviderName = provider,
                ResponseTimeMs = responseTime,
                Timestamp = timestamp
            };
        }

        private void SetupSamples(DateTimeOffset now, double[] previousTimes, double[] currentTimes)
        {
            var samples = previousTimes.Select((time, i) => Sample(
                    "Open-Meteo",
                    time,
                    now.AddMinutes(-9 + i)))
                .Concat(currentTimes.Select((time, i) => Sample(
                    "Open-Meteo",
                    time,
                    now.AddMinutes(-4 + i))))
                .ToArray();

            _statistics.Setup(s => s.GetStatistics())
                .Returns(new[]
                {
                    new ProviderStatisticsDto
                    {
                        ProviderName = "Open-Meteo"
                    }
                });

            _statistics.Setup(s => s.GetPerformanceHistory("Open-Meteo",
                It.IsAny<DateTimeOffset>(),
                It.IsAny<DateTimeOffset>()))
                .Returns((string name, DateTimeOffset from, DateTimeOffset to) =>
                    samples.Where(x =>
                        x.Timestamp >= from &&
                        x.Timestamp <= to).ToArray());
        }

        private bool HasWarning()
        {
            return _logger.Invocations.Any(invocation => invocation.Method.Name == "Log" && invocation.Arguments[0] is LogLevel level && level == LogLevel.Warning && invocation.Arguments[2]?.ToString()?.Contains("Performance anomaly detected") == true);
        }

        [Fact]
        public void CheckPerformance_WhenIncreaseExceeds50Percent_LogsWarning()
        {
            var now = DateTimeOffset.Now;

            SetupSamples(now, new[] { 100.0, 100.0 }, new[] { 160.0, 160.0 });

            var service = CreateService();

            service.CheckPerformance(now);

            Assert.True(HasWarning());
        }

        [Fact]
        public void CheckPerformance_WhenIncreaseIsBelow50Percent_DoesNotLogWarning()
        {
            var now = DateTimeOffset.Now;

            SetupSamples(now, new[] { 100.0, 100.0 }, new[] { 140.0, 140.0 });

            var service = CreateService();

            service.CheckPerformance(now);

            Assert.False(HasWarning());
        }

        [Fact]
        public void CheckPerformance_WhenSamplesAreInsufficient_DoesNotLogWarning()
        {
            var now = DateTimeOffset.Now;

            SetupSamples(now, new[] { 100.0 }, new[] { 200.0, 200.0 });

            var service = CreateService();

            service.CheckPerformance(now);

            Assert.False(HasWarning());
        }

        [Fact]
        public void CheckPerformance_WhenPreviousAverageIsZero_DoesNotLogWarning()
        {
            var now = DateTimeOffset.Now;

            SetupSamples(now, new[] { 0.0, 0.0 }, new[] { 200.0, 200.0 });

            var service = CreateService();

            service.CheckPerformance(now);

            Assert.False(HasWarning());
        }

        [Fact]
        public void CheckPerformance_WhenIncreaseIsExactly50Percent_DoesNotLogWarning()
        {
            var now = DateTimeOffset.Now;

            SetupSamples(now, new[] { 100.0, 100.0 }, new[] { 150.0, 150.0 });

            var service = CreateService();

            service.CheckPerformance(now);

            Assert.False(HasWarning());
        }
    }
}
