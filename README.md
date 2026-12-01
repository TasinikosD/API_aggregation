# Aggregation API

An ASP.NET Core Web API built with .NET 10 for an API aggregation technical assessment. Aggregation combines weather, country information and exchange rates into a single authenticated endpoint, with parallel execution, caching, fault tolerance and performance monitoring.

## Features

- Three external API integrations through a common provider interface.
- Concurrent asynchronous execution using `Task.WhenAll`.
- Category filtering and case-insensitive sorting by category or provider name.
- Input validation, partial success responses and cached fallback data.
- HTTP resilience with retries, timeouts and circuit breaking.
- Thread-safe in-memory provider statistics and background anomaly detection.
- JWT bearer authentication and interactive Swagger UI.
- 28 unit tests using xUnit and Moq (all passed in the latest local test run).

## External APIs

| Provider | Category | Data | Authentication |
| --- | --- | --- | --- |
| [Open-Meteo](https://open-meteo.com/) | Weather | Current weather by coordinates | None for the endpoint used |
| [REST Countries](https://restcountries.com/) | Country | Country information by alpha-2 code | Bearer API key |
| [Frankfurter](https://frankfurter.dev/) | Currency | Exchange rates by base currency | None |

Each provider implements `ITravelDataProvider` and defines its name, category, cache key, expiration periods and asynchronous data retrieval. The aggregation service consumes the registered providers through dependency injection and coordinates execution, caching and error handling. The HTTP clients use the standard .NET HTTP resilience handler.

## Getting started

### Prerequisites

- .NET 10 SDK
- Internet access for the external APIs and NuGet restore
- A REST Countries API key for successful country information requests

### Clone and build

```bash
git clone https://github.com/TasinikosD/API_aggregation.git
cd API_aggregation
dotnet restore
dotnet build
```

### Configure the external API key

Set `ExternalApis:RestCountries:ApiKey` using an environment variable. In PowerShell:

```powershell
$env:ExternalApis__RestCountries__ApiKey = "YOUR_API_KEY"
```

Alternatively, configure this value locally in `API_aggregation/appsettings.Development.json` without committing the real key. If the key is missing or invalid, the country provider may fail; the remaining providers can still return data.

### Run the application

```bash
dotnet dev-certs https --trust
dotnet run --project API_aggregation/API_aggregation.csproj --launch-profile https
```

Open [Swagger UI](https://localhost:7071/swagger/index.html). In Visual Studio, open `API_aggregation.slnx`, select the API as the startup project and run the HTTPS profile; Swagger is configured to open automatically.

## Authentication

The development configuration includes demonstration credentials for local assessment:

| Field | Value |
| --- | --- |
| Username | `demo` |
| Password | `demo123!@#` |
| Token lifetime | 60 minutes |

Call `POST /api/auth/login` with `Content-Type: application/json`:

```json
{
  "username": "demo",
  "password": "demo123!@#"
}
```

The response contains `accessToken`, `tokenType` and `expiresAt`. In Swagger, click **Authorize** and paste the access token without the `Bearer` prefix. Other HTTP clients should send `Authorization: Bearer <accessToken>`.

JWTs use HMAC-SHA256 with issuer, audience, signature and lifetime validation. The public demo signing key and credentials are **not production secrets** and must not be used in a deployed application. Production configuration must supply a private signing key and secure authentication credentials.

## API endpoints

| Method | Route | Authentication |
| --- | --- | --- |
| POST | `/api/auth/login` | Anonymous |
| GET | `/api/travel` | JWT |
| GET | `/api/travel/statistics` | JWT |

### Aggregated travel information

```http
GET /api/travel?latitude=37.98&longitude=23.73&countryCode=GR&baseCurrency=EUR
```

| Parameter | Required | Values |
| --- | --- | --- |
| `latitude` | Yes | -90 to 90 |
| `longitude` | Yes | -180 to 180 |
| `countryCode` | Yes | Two-letter country code (e.g. GR) |
| `baseCurrency` | Yes | Three-letter currency code (e.g. EUR) |
| `category` | No | Weather, Country, Currency |
| `sortBy` | No | Category, ProviderName |
| `sortDirection` | No | Asc, Desc; ascending when omitted and sorting is requested |

Example with filtering and sorting:

```http
GET /api/travel?latitude=37.98&longitude=23.73&countryCode=GR&baseCurrency=EUR&category=Weather
GET /api/travel?latitude=37.98&longitude=23.73&countryCode=GR&baseCurrency=EUR&sortBy=ProviderName&sortDirection=Asc
```

The unified response contains `results`, `totalProviders`, `successfulProviders`, `failedProviders` and `timestamp`. Each provider result contains `providerName`, `category`, `isSuccess`, `data`, `errorMessage`, `isCached`, `isFallback` and `fetchedAt`. The response envelope is consistent across providers; the nested data retains the upstream JSON structure.

HTTP 200 is returned when at least one selected provider succeeds, including a usable fallback. HTTP 502 is returned when no provider succeeds. Invalid validated query parameters return HTTP 400, and missing or invalid authentication returns HTTP 401.

## Caching and resilience

| Provider | Fresh cache lifetime | Fallback lifetime |
| --- | --- | --- |
| Open-Meteo | 5 minutes | 30 minutes |
| REST Countries | 24 hours | 7 days |
| Frankfurter | 30 minutes | 24 hours |

Both expiration periods are measured from the successful fetch. Fresh cached results avoid external calls. After fresh data expires, a new provider execution is attempted. If it fails, previously fetched data can be returned within the fallback lifetime, explicitly marked as cached and fallback data. Without usable cached data, the provider is reported as failed without preventing other providers from completing.

The HTTP resilience pipeline allows two retries (up to three attempts), a one-second base retry delay, a five-second attempt timeout, a twenty-second total timeout and standard circuit-breaker behavior. Cancellation tokens are propagated to external calls.

## Provider statistics

`GET /api/travel/statistics` returns per-provider request counts, successful and failed counts, average response time in milliseconds, latency buckets and last request timestamp.

| Bucket | Response time |
| --- | --- |
| Fast | Below 100 ms |
| Average | 100–200 ms inclusive |
| Slow | Above 200 ms |

Statistics are measured per logical provider execution, including retry time, rather than per individual HTTP attempt. Fresh cache hits and caller-cancelled executions are excluded. A failed provider execution that returns fallback data remains a failed execution in the statistics, even though its aggregated result is successful. Counters are stored in memory using a concurrent dictionary and per-provider locking.

## Background performance monitoring

The hosted `PerformanceMonitoringService` checks provider performance every minute. It compares the average latency of the latest five minutes with the immediately preceding five-minute window. A warning is logged when the increase exceeds 50%, provided each window contains at least two samples and the baseline is positive. Monitoring observes incoming provider executions; it does not generate synthetic external requests. Cached requests therefore do not create new latency samples.

## Tests

```bash
dotnet test API_aggregation.slnx
```

| Test suite | Tests |
| --- | ---: |
| Travel aggregation | 10 |
| Provider statistics | 7 |
| Performance monitoring | 5 |
| Authentication controller | 3 |
| Token service | 3 |
| **Total** | **28** |

Tests cover aggregation, filtering, sorting, partial failures, exceptions, fallback, caching, cancellation, concurrent statistics updates, latency buckets, monitoring thresholds, login credentials and JWT generation/validation. They use mocks and in-memory configuration and do not require external API access.

## Design trade-offs and limitations

- In-memory cache, metrics and history reset when the application restarts and are not shared across instances.
- A single configured demo account is used instead of a database or identity provider.
- Monitoring warnings can recur while the same anomaly persists; no alert deduplication is implemented.
- Provider payloads retain their original JSON schema rather than mapping all external data into domain-specific models.
- Unit tests cover the application logic; HTTP middleware and live external API behavior are exercised separately through manual API requests.
- Production deployment would require secure secret management, proper identity management, distributed storage where needed and additional integration tests.

## Technology stack

C#, .NET 10, ASP.NET Core Web API, `IHttpClientFactory`, Microsoft.Extensions.Http.Resilience / Polly, `IMemoryCache`, JWT Bearer Authentication, Swashbuckle / OpenAPI, xUnit and Moq.
