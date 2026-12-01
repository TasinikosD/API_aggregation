using API_aggregation.Interfaces;
using API_aggregation.Providers;
using System.Net.Http.Headers;
using API_aggregation.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddMemoryCache();
builder.Services.AddProblemDetails();

builder.Services.AddHostedService<PerformanceMonitoringService>();

builder.Services.AddSingleton<IProviderStatisticsService, ProviderStatisticsService>();

builder.Services.ConfigureHttpClientDefaults(http =>
{
    http.AddStandardResilienceHandler(options =>
    {
        options.Retry.MaxRetryAttempts = 2;
        options.Retry.Delay = TimeSpan.FromSeconds(1);
        options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(5);
        options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(20);
    });
});

builder.Services.AddHttpClient<ITravelDataProvider, WeatherProvider>("WeatherClient");

var apiKey = builder.Configuration["ExternalApis:RestCountries:ApiKey"];

builder.Services.AddHttpClient<ITravelDataProvider, CountryProvider>(
    "CountryClient", client =>
    {
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", apiKey);
    });

builder.Services.AddHttpClient<ITravelDataProvider, CurrencyProvider>("CurrencyClient");

builder.Services.AddScoped<ITravelAggregationService, TravelAggregationService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler();
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthorization();

app.MapControllers();

app.Run();