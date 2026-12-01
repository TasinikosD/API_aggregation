using System.ComponentModel.DataAnnotations;

namespace API_aggregation.DTOs
{
    public class ProviderResult
    {
        [Required]
        public string ProviderName { get; set; }

        [Required]
        public string Category { get; set; }

        public bool IsSuccess { get; set; }

        public object? Data { get; set; }

        public string? ErrorMessage { get; set; }

        public bool IsCached { get; set; }

        public bool IsFallback { get; set; }

        public DateTimeOffset? FetchedAt { get; set; }
    }
}
