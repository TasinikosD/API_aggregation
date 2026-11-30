using API_aggregation.DTOs;

namespace API_aggregation.Interfaces
{
    public interface ITravelAggregationService
    {
        Task<TravelResponse> GetAggregatedDataAsync(TravelRequest request, CancellationToken cancellationToken);
    }
}
