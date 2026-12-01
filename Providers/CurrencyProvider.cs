using API_aggregation.DTOs;
using API_aggregation.Interfaces;
using System.Text.Json;

namespace API_aggregation.Providers
{
    public class CurrencyProvider : ITravelDataProvider
    {

        private readonly HttpClient _httpClient;

        public CurrencyProvider(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public string Name => "Frankfurter";
        public string Category => "Currency";
        public TimeSpan CacheDuration => TimeSpan.FromMinutes(30);
        public TimeSpan FallbackDuration => TimeSpan.FromHours(24);

        public async Task<ProviderResult> GetDataAsync(TravelRequest request, CancellationToken cancellationToken)
        {

            var url = $"https://api.frankfurter.dev/v2/rates?base={request.BaseCurrency}";
            using HttpResponseMessage response = await _httpClient.GetAsync(url, cancellationToken);
            response.EnsureSuccessStatusCode();
            string responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

            var jsonElement = JsonSerializer.Deserialize<JsonElement>(responseBody);

            var providerResult = new ProviderResult
            {
                ProviderName = Name,
                Category = Category,
                IsSuccess = true,
                Data = jsonElement,
                ErrorMessage = null
            };

            return providerResult;

        }

        public string GetCacheKey(TravelRequest request)
        {
            return FormattableString.Invariant($"Currency:{request.BaseCurrency}");
        }
    }
}
