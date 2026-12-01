using API_aggregation.DTOs;

namespace API_aggregation.Interfaces
{
    public interface IProviderStatisticsService
    {

        void RecordRequest(string providerName, bool isSuccess, double responseTimeMs);

        IEnumerable<ProviderPerformanceSample> GetPerformanceHistory(string providerName, DateTimeOffset from, DateTimeOffset to);

        IEnumerable<ProviderStatisticsDto> GetStatistics();

    }
}
