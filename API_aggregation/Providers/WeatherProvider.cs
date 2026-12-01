using API_aggregation.DTOs;
using API_aggregation.Interfaces;
using System.Text.Json;

namespace API_aggregation.Providers
{
    public class WeatherProvider : ITravelDataProvider
    {

        private readonly HttpClient _httpClient;

        public WeatherProvider(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public string Name => "Open-Meteo";
        public string Category => "Weather";
        public TimeSpan CacheDuration => TimeSpan.FromMinutes(5);
        public TimeSpan FallbackDuration => TimeSpan.FromMinutes(30);

        public async Task<ProviderResult> GetDataAsync(TravelRequest request, CancellationToken cancellationToken)
        {

            var url = FormattableString.Invariant($"https://api.open-meteo.com/v1/forecast?latitude={request.Latitude}&longitude={request.Longitude}&current_weather=true");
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
            return FormattableString.Invariant($"Weather:{request.Latitude}:{request.Longitude}");
        }
    }
}
