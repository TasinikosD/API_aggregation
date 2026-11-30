using API_aggregation.DTOs;
using API_aggregation.Interfaces;

namespace API_aggregation.Services
{
    public class TravelAggregationService : ITravelAggregationService
    {
        private readonly IEnumerable<ITravelDataProvider> _providers;

        public TravelAggregationService(IEnumerable<ITravelDataProvider> providers)
        {
            _providers = providers;
        }

        public async Task<TravelResponse> GetAggregatedDataAsync(TravelRequest request, CancellationToken cancellationToken)
        {
            var tasks = _providers.Select(provider => provider.GetDataAsync(request, cancellationToken));

            var results = await Task.WhenAll(tasks);

            var TravelResponse

            throw new NotImplementedException();
        }
    }
}
