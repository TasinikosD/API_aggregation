using API_aggregation.DTOs;

namespace API_aggregation.Interfaces
{
    public interface ITravelDataProvider
    {
        public string Name { get; }

        string Category { get; }

        TimeSpan CacheDuration { get; }

        TimeSpan FallbackDuration { get; }

        string GetCacheKey(TravelRequest request);

        Task<ProviderResult> GetDataAsync(TravelRequest request, CancellationToken cancellationToken);
    }
}
