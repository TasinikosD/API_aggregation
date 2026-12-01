using API_aggregation.DTOs;
using API_aggregation.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using System.Diagnostics;

namespace API_aggregation.Services
{
    public class TravelAggregationService : ITravelAggregationService
    {
        private readonly IEnumerable<ITravelDataProvider> _providers;
        private readonly ILogger<TravelAggregationService> _logger;
        private readonly IMemoryCache _cache;
        private readonly IProviderStatisticsService _statistics;

        public TravelAggregationService(IEnumerable<ITravelDataProvider> providers, ILogger<TravelAggregationService> logger, IMemoryCache cache, IProviderStatisticsService statistics)
        {
            _providers = providers;
            _logger = logger;
            _cache = cache;
            _statistics = statistics;
        }

        public async Task<TravelResponse> GetAggregatedDataAsync(TravelRequest request, CancellationToken cancellationToken)
        {
            var filteredProviders = _providers;

            if (!string.IsNullOrWhiteSpace(request.Category))
            {
                filteredProviders = filteredProviders.Where(provider =>
                    string.Equals(
                        provider.Category,
                        request.Category,
                        StringComparison.OrdinalIgnoreCase));
            }

            var tasks = filteredProviders.Select(provider =>
                ExecuteProviderAsync(provider, request, cancellationToken));

            var results = await Task.WhenAll(tasks);

            bool descending = string.Equals(
                request.SortDirection,
                "Desc",
                StringComparison.OrdinalIgnoreCase);

            if (string.Equals(request.SortBy, "Category", StringComparison.OrdinalIgnoreCase))
            {
                results = descending ? results.OrderByDescending(x => x.Category, StringComparer.OrdinalIgnoreCase).ToArray() : results.OrderBy(x => x.Category, StringComparer.OrdinalIgnoreCase).ToArray();
            }
            else if (string.Equals(request.SortBy, "ProviderName", StringComparison.OrdinalIgnoreCase))
            {
                results = descending ? results.OrderByDescending(x => x.ProviderName, StringComparer.OrdinalIgnoreCase).ToArray() : results.OrderBy(x => x.ProviderName, StringComparer.OrdinalIgnoreCase).ToArray();
            }

            return new TravelResponse
            {
                Results = results,
                TotalProviders = results.Length,
                SuccessfulProviders = results.Count(x => x.IsSuccess),
                FailedProviders = results.Count(x => !x.IsSuccess),
                Timestamp = DateTimeOffset.Now
            };      
        }

        private async Task<ProviderResult> ExecuteProviderAsync(ITravelDataProvider provider, TravelRequest request, CancellationToken cancellationToken)
        {
            var cacheKey = provider.GetCacheKey(request);
            var fallbackKey = $"{cacheKey}:Fallback";

            _logger.LogInformation(
                "Checking cache for {Provider}. Key: {CacheKey}",
                provider.Name,
                cacheKey);

            if (_cache.TryGetValue<ProviderResult>(cacheKey, out var cachedResult)
                && cachedResult != null)
            {
                _logger.LogInformation("CACHE HIT: {Provider}", provider.Name);

                return new ProviderResult
                {
                    ProviderName = cachedResult.ProviderName,
                    Category = cachedResult.Category,
                    IsSuccess = true,
                    Data = cachedResult.Data,
                    IsCached = true,
                    IsFallback = false,
                    FetchedAt = cachedResult.FetchedAt
                };
            }

            _logger.LogInformation("CACHE MISS: {Provider}", provider.Name);

            var stopwatch = Stopwatch.StartNew();

            try
            {
                var result = await provider.GetDataAsync(request, cancellationToken);
                stopwatch.Stop();

                _statistics.RecordRequest(
                    provider.Name,
                    result.IsSuccess,
                    stopwatch.Elapsed.TotalMilliseconds);

                if (result.IsSuccess)
                {
                    result.IsCached = false;
                    result.IsFallback = false;
                    result.FetchedAt = DateTimeOffset.Now;

                    _cache.Set(cacheKey, result, provider.CacheDuration);
                    _cache.Set(fallbackKey, result, provider.FallbackDuration);

                    _logger.LogInformation(
                        "CACHE STORED: {Provider}. Duration: {Duration}",
                        provider.Name,
                        provider.CacheDuration);

                    return result;
                }

                _logger.LogWarning(
                    "Provider {ProviderName} returned unsuccessful result.",
                    provider.Name);
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                stopwatch.Stop();
                throw;
            }
            catch (Exception ex)
            {
                stopwatch.Stop();

                _statistics.RecordRequest(
                    provider.Name,
                    false,
                    stopwatch.Elapsed.TotalMilliseconds);

                _logger.LogError(
                    ex,
                    "Provider {ProviderName} failed.",
                    provider.Name);
            }

            if (_cache.TryGetValue<ProviderResult>(fallbackKey, out var fallbackResult)
                && fallbackResult != null)
            {
                _logger.LogWarning(
                    "Using fallback data for provider {ProviderName}.",
                    provider.Name);

                return new ProviderResult
                {
                    ProviderName = fallbackResult.ProviderName,
                    Category = fallbackResult.Category,
                    IsSuccess = true,
                    Data = fallbackResult.Data,
                    IsCached = true,
                    IsFallback = true,
                    FetchedAt = fallbackResult.FetchedAt,
                    ErrorMessage = "Using previously cached data."
                };
            }

            return new ProviderResult
            {
                ProviderName = provider.Name,
                Category = provider.Category,
                IsSuccess = false,
                Data = null,
                IsCached = false,
                IsFallback = false,
                ErrorMessage = "Unable to retrieve provider data."
            };
        }
    }
}