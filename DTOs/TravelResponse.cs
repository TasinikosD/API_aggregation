using System.ComponentModel.DataAnnotations;

namespace API_aggregation.DTOs
{
    public class TravelResponse
    {
        public IEnumerable<ProviderResult> Results { get; set; }

        public int TotalProviders { get; set; }

        public int SuccessfulProviders { get; set; }

        public int FailedProviders { get; set; }

        public DateTimeOffset Timestamp { get; set; }
    }
}
