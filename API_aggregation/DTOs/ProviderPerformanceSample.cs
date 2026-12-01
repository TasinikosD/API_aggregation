namespace API_aggregation.DTOs
{
    public class ProviderPerformanceSample
    {
        public string ProviderName { get; set; }

        public double ResponseTimeMs { get; set; }

        public DateTimeOffset Timestamp { get; set; }
    }
}
