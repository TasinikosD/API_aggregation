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

        public async Task<ProviderResult> GetDataAsync(TravelRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var url = $"https://api.frankfurter.dev/v2/rates?base={request.BaseCurrency}";
                using HttpResponseMessage response = await _httpClient.GetAsync(url, cancellationToken);
                response.EnsureSuccessStatusCode();
                string responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

                var jsonElement = JsonSerializer.Deserialize<JsonElement>(responseBody);

                var providerResult = new ProviderResult
                {
                    ProviderName = Name,
                    Category = "Currency",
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
                    Category = "Currency",
                    IsSuccess = false,
                    Data = null,
                    ErrorMessage = "Unable to retrieve currency data."
                };

                return providerResult;
            }
        }

    }
}
