using API_aggregation.DTOs;

namespace API_aggregation.Interfaces
{
    public interface ITravelDataProvider
    {
        public string Name { get; }
        Task<ProviderResult> GetDataAsync(TravelRequest request, CancellationToken cancellationToken);
    }
}
