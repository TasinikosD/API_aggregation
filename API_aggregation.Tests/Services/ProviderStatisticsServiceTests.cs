using API_aggregation.Services;

namespace API_aggregation.Tests.Services
{
    public class ProviderStatisticsServiceTests
    {
        private readonly ProviderStatisticsService _service;

        public ProviderStatisticsServiceTests()
        {
            _service = new ProviderStatisticsService();
        }

        [Fact]
        public void GetStatistics_WhenNoRequests_ReturnsEmptyCollection()
        {
            var result = _service.GetStatistics();

            Assert.Empty(result);
        }

        [Fact]
        public void RecordRequest_WhenSuccessful_IncrementsSuccessfulRequests()
        {
            string providerName = "Open-Meteo";

            _service.RecordRequest(providerName, true, 80);

            var result = _service.GetStatistics().Single();

            Assert.Equal(providerName, result.ProviderName);
            Assert.Equal(1, result.TotalRequests);
            Assert.Equal(1, result.SuccessfulRequests);
            Assert.Equal(0, result.FailedRequests);
            Assert.Equal(80, result.AverageResponseTime);
            Assert.Equal(1, result.FastRequests);
        }


        [Fact]
        public void RecordRequest_WhenFailed_IncrementsFailedRequests()
        {
            _service.RecordRequest("Open-Meteo", false, 250);

            var result = _service.GetStatistics().Single();

            Assert.Equal(1, result.TotalRequests);
            Assert.Equal(0, result.SuccessfulRequests);
            Assert.Equal(1, result.FailedRequests);
            Assert.Equal(1, result.SlowRequests);
        }

        [Fact]
        public void RecordRequest_CalculatesCorrectAverageResponseTime()
        {
            // Act
            _service.RecordRequest("Open-Meteo", true, 80);
            _service.RecordRequest("Open-Meteo", true, 120);
            _service.RecordRequest("Open-Meteo", true, 200);

            var result = _service.GetStatistics().Single();

            // Assert
            Assert.Equal(400.0 / 3, result.AverageResponseTime, 5);
        }

        [Fact]
        public void RecordRequest_CategorizesResponseTimesCorrectly()
        {
            _service.RecordRequest("Open-Meteo", true, 50);
            _service.RecordRequest("Open-Meteo", true, 100);
            _service.RecordRequest("Open-Meteo", true, 200);
            _service.RecordRequest("Open-Meteo", true, 201);

            var result = _service.GetStatistics().Single();

            Assert.Equal(1, result.FastRequests);
            Assert.Equal(2, result.AverageRequests);
            Assert.Equal(1, result.SlowRequests);
        }

        [Fact]
        public void RecordRequest_MultipleProviders_MaintainsSeparateStatistics()
        {
            _service.RecordRequest("Open-Meteo", true, 80);
            _service.RecordRequest("Frankfurter", true, 150);
            _service.RecordRequest("Frankfurter", false, 250);

            var results = _service.GetStatistics().ToDictionary(x => x.ProviderName);

            Assert.Equal(1, results["Open-Meteo"].TotalRequests);
            Assert.Equal(2, results["Frankfurter"].TotalRequests);
            Assert.Equal(1, results["Frankfurter"].SuccessfulRequests);
            Assert.Equal(1, results["Frankfurter"].FailedRequests);
        }


        [Fact]
        public void RecordRequest_WhenCalledConcurrently_MaintainsCorrectStatistics()
        {
            const int totalRequests = 10000;

            Parallel.For(0, totalRequests, i =>
            {
                _service.RecordRequest(
                    "Open-Meteo",
                    true,
                    50);
            });

            var result = _service.GetStatistics().Single();

            Assert.Equal(totalRequests, result.TotalRequests);
            Assert.Equal(totalRequests, result.SuccessfulRequests);
            Assert.Equal(0, result.FailedRequests);

            Assert.Equal(totalRequests, result.FastRequests);
            Assert.Equal(0, result.AverageRequests);
            Assert.Equal(0, result.SlowRequests);

            Assert.Equal(50, result.AverageResponseTime);
        }


    }
}
