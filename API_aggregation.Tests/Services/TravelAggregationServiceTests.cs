using API_aggregation.DTOs;
using API_aggregation.Interfaces;
using API_aggregation.Services;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace API_aggregation.Tests.Services
{
    public class TravelAggregationServiceTests
    {
        private readonly Mock<IProviderStatisticsService> _statistics = new();

        private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());

        private TravelAggregationService CreateService(params Mock<ITravelDataProvider>[] providers)
        {
            return new TravelAggregationService(
                providers.Select(p => p.Object),
                NullLogger<TravelAggregationService>.Instance,
                _cache,
                _statistics.Object);
        }

        private Mock<ITravelDataProvider> CreateProvider(string name, string category, string cacheKey, ProviderResult result)
        {
            var provider = new Mock<ITravelDataProvider>();

            provider.SetupGet(p => p.Name).Returns(name);
            provider.SetupGet(p => p.Category).Returns(category);
            provider.SetupGet(p => p.CacheDuration).Returns(TimeSpan.FromMinutes(5));
            provider.SetupGet(p => p.FallbackDuration).Returns(TimeSpan.FromMinutes(30));

            provider.Setup(p => p.GetCacheKey(It.IsAny<TravelRequest>())).Returns(cacheKey);

            provider.Setup(p => p.GetDataAsync(It.IsAny<TravelRequest>(), It.IsAny<CancellationToken>())).ReturnsAsync(result);

            return provider;
        }

        private TravelRequest CreateRequest()
        {
            return new TravelRequest
            {
                Latitude = 37.98,
                Longitude = 23.73,
                CountryCode = "GR",
                BaseCurrency = "EUR"
            };
        }

        [Fact]
        public async Task GetAggregatedData_ReturnsAllProviders()
        {
            var weather = CreateProvider("Open-Meteo", "Weather", "Weather:GR",
                new ProviderResult
                {
                    ProviderName = "Open-Meteo",
                    Category = "Weather",
                    IsSuccess = true
                });

            var country = CreateProvider("REST Countries", "Country", "Country:GR",
                new ProviderResult
                {
                    ProviderName = "REST Countries",
                    Category = "Country",
                    IsSuccess = true
                });

            var currency = CreateProvider("Frankfurter", "Currency", "Currency:EUR",
                new ProviderResult
                {
                    ProviderName = "Frankfurter",
                    Category = "Currency",
                    IsSuccess = true
                });

            var service = CreateService(
                weather, country, currency);

            var result = await service.GetAggregatedDataAsync(
                CreateRequest(), CancellationToken.None);

            Assert.Equal(3, result.TotalProviders);
            Assert.Equal(3, result.SuccessfulProviders);
            Assert.Equal(0, result.FailedProviders);

            weather.Verify(p => p.GetDataAsync(It.IsAny<TravelRequest>(), It.IsAny<CancellationToken>()), Times.Once);

            country.Verify(p => p.GetDataAsync(It.IsAny<TravelRequest>(), It.IsAny<CancellationToken>()), Times.Once);

            currency.Verify(p => p.GetDataAsync(It.IsAny<TravelRequest>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task GetAggregatedData_HandlesProviderFailure()
        {
            var weather = CreateProvider("Open-Meteo", "Weather", "Weather:GR",
                new ProviderResult
                {
                    ProviderName = "Open-Meteo",
                    Category = "Weather",
                    IsSuccess = false,
                    ErrorMessage = "API unavailable"
                });

            var country = CreateProvider("REST Countries", "Country", "Country:GR",
                new ProviderResult
                {
                    ProviderName = "REST Countries",
                    Category = "Country",
                    IsSuccess = true
                });

            var service = CreateService(weather, country);

            var result = await service.GetAggregatedDataAsync(
                CreateRequest(), CancellationToken.None);

            Assert.Equal(2, result.TotalProviders);
            Assert.Equal(1, result.SuccessfulProviders);
            Assert.Equal(1, result.FailedProviders);

            Assert.Contains(result.Results, x => x.ProviderName == "Open-Meteo" && !x.IsSuccess);

            Assert.Contains(result.Results, x => x.ProviderName == "REST Countries" && x.IsSuccess);

            _statistics.Verify(s => s.RecordRequest("Open-Meteo", false, It.IsAny<double>()), Times.Once);
        }

        [Fact]
        public async Task GetAggregatedData_FiltersByCategory()
        {
            var weather = CreateProvider("Open-Meteo", "Weather", "Weather:GR",
                new ProviderResult
                {
                    ProviderName = "Open-Meteo",
                    Category = "Weather",
                    IsSuccess = true
                });

            var country = CreateProvider("REST Countries", "Country", "Country:GR",
                new ProviderResult
                {
                    ProviderName = "REST Countries",
                    Category = "Country",
                    IsSuccess = true
                });

            var service = CreateService(weather, country);

            var request = CreateRequest();
            request.Category = "Weather";

            var result = await service.GetAggregatedDataAsync(
                request, CancellationToken.None);

            Assert.Single(result.Results);
            Assert.Equal("Open-Meteo", result.Results.First().ProviderName);

            weather.Verify(p => p.GetDataAsync(It.IsAny<TravelRequest>(), It.IsAny<CancellationToken>()), Times.Once);

            country.Verify(p => p.GetDataAsync(It.IsAny<TravelRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task GetAggregatedData_SortsByProviderName()
        {
            var weather = CreateProvider("Open-Meteo", "Weather", "Weather:GR",
                new ProviderResult
                {
                    ProviderName = "Open-Meteo",
                    Category = "Weather",
                    IsSuccess = true
                });

            var country = CreateProvider("REST Countries", "Country", "Country:GR",
                new ProviderResult
                {
                    ProviderName = "REST Countries",
                    Category = "Country",
                    IsSuccess = true
                });

            var currency = CreateProvider("Frankfurter", "Currency", "Currency:EUR",
                new ProviderResult
                {
                    ProviderName = "Frankfurter",
                    Category = "Currency",
                    IsSuccess = true
                });

            var service = CreateService(weather, country, currency);

            var request = CreateRequest();
            request.SortBy = "ProviderName";
            request.SortDirection = "Asc";

            var result = await service.GetAggregatedDataAsync(request, CancellationToken.None);

            var names = result.Results.Select(x => x.ProviderName).ToArray();

            Assert.Equal(new[] { "Frankfurter", "Open-Meteo", "REST Countries" }, names);
        }

        [Fact]
        public async Task GetAggregatedData_SortsDescendingByCategory()
        {
            var weather = CreateProvider("Open-Meteo", "Weather", "Weather:GR",
                new ProviderResult
                {
                    ProviderName = "Open-Meteo",
                    Category = "Weather",
                    IsSuccess = true
                });

            var country = CreateProvider("REST Countries", "Country", "Country:GR",
                new ProviderResult
                {
                    ProviderName = "REST Countries",
                    Category = "Country",
                    IsSuccess = true
                });

            var currency = CreateProvider("Frankfurter", "Currency", "Currency:EUR",
                new ProviderResult
                {
                    ProviderName = "Frankfurter",
                    Category = "Currency",
                    IsSuccess = true
                });

            var service = CreateService(
                weather, country, currency);

            var request = CreateRequest();
            request.SortBy = "Category";
            request.SortDirection = "Desc";

            var result = await service.GetAggregatedDataAsync(
                request, CancellationToken.None);


            var categories = result.Results.Select(x => x.Category).ToArray();

            Assert.Equal(new[] { "Weather", "Currency", "Country" }, categories);
        }


        [Fact]
        public async Task GetAggregatedData_WhenCacheExists_DoesNotCallProvider()
        {
            var weather = CreateProvider("Open-Meteo", "Weather", "Weather:GR",
                new ProviderResult
                {
                    ProviderName = "Open-Meteo",
                    Category = "Weather",
                    IsSuccess = true
                });

            _cache.Set(
                "Weather:GR",
                new ProviderResult
                {
                    ProviderName = "Open-Meteo",
                    Category = "Weather",
                    IsSuccess = true
                },
                TimeSpan.FromMinutes(5));

            var service = CreateService(weather);

            var result = await service.GetAggregatedDataAsync(
                CreateRequest(), CancellationToken.None);

            Assert.Single(result.Results);
            Assert.True(result.Results.First().IsCached);
            Assert.False(result.Results.First().IsFallback);

            weather.Verify(p => p.GetDataAsync(It.IsAny<TravelRequest>(), It.IsAny<CancellationToken>()), Times.Never);

            _statistics.Verify(s => s.RecordRequest(It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<double>()), Times.Never);
        }


        [Fact]
        public async Task GetAggregatedData_WhenProviderFails_UsesFallback()
        {
            var weather = CreateProvider("Open-Meteo", "Weather", "Weather:GR",
                new ProviderResult
                {
                    ProviderName = "Open-Meteo",
                    Category = "Weather",
                    IsSuccess = false,
                    ErrorMessage = "API unavailable"
                });

            _cache.Set(
                "Weather:GR:Fallback",
                new ProviderResult
                {
                    ProviderName = "Open-Meteo",
                    Category = "Weather",
                    IsSuccess = true
                },
                TimeSpan.FromMinutes(30));

            var service = CreateService(weather);

            var result = await service.GetAggregatedDataAsync(
                CreateRequest(), CancellationToken.None);

            var providerResult = result.Results.Single();

            Assert.True(providerResult.IsSuccess);
            Assert.True(providerResult.IsCached);
            Assert.True(providerResult.IsFallback);

            Assert.Equal("Using previously cached data.", providerResult.ErrorMessage);

            Assert.Equal(1, result.SuccessfulProviders);
            Assert.Equal(0, result.FailedProviders);

            _statistics.Verify(s => s.RecordRequest(
                "Open-Meteo",
                false,
                It.IsAny<double>()), Times.Once);
        }


        [Fact]
        public async Task GetAggregatedData_WhenProviderThrowsException_ReturnsFailedResult()
        {
            var weather = CreateProvider("Open-Meteo", "Weather", "Weather:GR",
                new ProviderResult
                {
                    ProviderName = "Open-Meteo",
                    Category = "Weather",
                    IsSuccess = true
                });

            weather.Setup(p => p.GetDataAsync(It.IsAny<TravelRequest>(), It.IsAny<CancellationToken>())).ThrowsAsync(new HttpRequestException("Connection failed"));

            var service = CreateService(weather);

            var result = await service.GetAggregatedDataAsync(
                CreateRequest(), CancellationToken.None);

            var providerResult = result.Results.Single();

            Assert.False(providerResult.IsSuccess);
            Assert.False(providerResult.IsCached);
            Assert.False(providerResult.IsFallback);

            Assert.Equal(1, result.TotalProviders);
            Assert.Equal(0, result.SuccessfulProviders);
            Assert.Equal(1, result.FailedProviders);

            _statistics.Verify(s => s.RecordRequest(
                "Open-Meteo",
                false,
                It.IsAny<double>()), Times.Once);
        }


        [Fact]
        public async Task GetAggregatedData_WhenCancelled_PropagatesCancellation()
        {
            using var cts = new CancellationTokenSource();

            var weather = CreateProvider("Open-Meteo", "Weather", "Weather:GR",
                new ProviderResult
                {
                    ProviderName = "Open-Meteo",
                    Category = "Weather",
                    IsSuccess = true
                });

            weather.Setup(p => p.GetDataAsync(It.IsAny<TravelRequest>(), It.IsAny<CancellationToken>())).ThrowsAsync(new OperationCanceledException());

            var service = CreateService(weather);

            cts.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.GetAggregatedDataAsync(CreateRequest(), cts.Token));

            _statistics.Verify(s => s.RecordRequest(It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<double>()), Times.Never);
        }

        [Fact]
        public async Task GetAggregatedData_WhenCategoryDoesNotExist_ReturnsEmptyResults()
        {
            var weather = CreateProvider("Open-Meteo", "Weather", "Weather:GR",
                new ProviderResult
                {
                    ProviderName = "Open-Meteo",
                    Category = "Weather",
                    IsSuccess = true
                });

            var service = CreateService(weather);

            var request = CreateRequest();
            request.Category = "Flights";

            var result = await service.GetAggregatedDataAsync(request, CancellationToken.None);

            Assert.Empty(result.Results);
            Assert.Equal(0, result.TotalProviders);
            Assert.Equal(0, result.SuccessfulProviders);
            Assert.Equal(0, result.FailedProviders);

            weather.Verify(p => p.GetDataAsync(It.IsAny<TravelRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        }

    }
}
