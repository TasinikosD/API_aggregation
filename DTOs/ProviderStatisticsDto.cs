
namespace API_aggregation.DTOs
{
    public class ProviderStatisticsDto
    {
        public string ProviderName { get; set; }

        public long TotalRequests { get; set; }

        public long SuccessfulRequests { get; set; }

        public long FailedRequests { get; set; }

        public double AverageResponseTime { get; set; }

        public long FastRequests { get; set; }

        public long AverageRequests { get; set; }

        public long SlowRequests { get; set; }

        public DateTimeOffset LastRequestAt { get; set; }
    }
}
