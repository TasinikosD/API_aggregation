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

        public async Task<ProviderResult> GetDataAsync(TravelRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var url = FormattableString.Invariant($"https://api.open-meteo.com/v1/forecast?latitude={request.Latitude}&longitude={request.Longitude}&current_weather=true");
                using HttpResponseMessage response = await _httpClient.GetAsync(url, cancellationToken);
                response.EnsureSuccessStatusCode();
                string responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

                var jsonElement = JsonSerializer.Deserialize<JsonElement>(responseBody);

                var providerResult = new ProviderResult
                {
                    ProviderName = Name,
                    Category = "Weather",
                    IsSuccess = true,
                    Data = jsonElement,
                    ErrorMessage = null
                };

                return providerResult;
            }
            catch (HttpRequestException)
            {
                var providerResult = new ProviderResult
                {
                    ProviderName = Name,
                    Category = "Weather",
                    IsSuccess = false,
                    Data = null,
                    ErrorMessage = "Unable to retrieve weather data."
                };

                return providerResult;
            }
        }
    }
}
