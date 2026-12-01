using API_aggregation.DTOs;
using API_aggregation.Interfaces;
using System.Net.Http.Headers;
using System.Text.Json;

namespace API_aggregation.Providers
{
    public class CountryProvider : ITravelDataProvider
    {

        private readonly HttpClient _httpClient;

        public CountryProvider(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public string Name => "REST Countries";
        public string Category => "Country";
        public TimeSpan CacheDuration => TimeSpan.FromHours(24);
        public TimeSpan FallbackDuration => TimeSpan.FromDays(7);

        public async Task<ProviderResult> GetDataAsync(TravelRequest request, CancellationToken cancellationToken)
        {

            var url = FormattableString.Invariant($"https://api.restcountries.com/countries/v5/codes.alpha_2/{request.CountryCode}");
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
            return FormattableString.Invariant($"Country:{request.CountryCode}");
        }
    }
}
