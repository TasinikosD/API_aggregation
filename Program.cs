using API_aggregation.Interfaces;
using API_aggregation.Providers;
using System.Net.Http.Headers;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddMemoryCache();
builder.Services.AddProblemDetails();
builder.Services.AddHttpClient<ITravelDataProvider, WeatherProvider>("WeatherClient");

var apiKey = builder.Configuration["ExternalApis:RestCountries:ApiKey"];

builder.Services.AddHttpClient<ITravelDataProvider, CountryProvider>(
    "CountryClient", client =>
    {
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", apiKey);
    });

builder.Services.AddHttpClient<ITravelDataProvider, CurrencyProvider>("CurrencyClient");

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