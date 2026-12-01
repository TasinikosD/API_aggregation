using API_aggregation.DTOs;
using API_aggregation.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API_aggregation.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/travel/statistics")]
    public class StatisticsController : ControllerBase
    {
        private readonly IProviderStatisticsService _statisticsService;

        public StatisticsController(
            IProviderStatisticsService statisticsService)
        {
            _statisticsService = statisticsService;
        }

        [HttpGet]
        public ActionResult<IEnumerable<ProviderStatisticsDto>> GetStatistics()
        {
            var statistics = _statisticsService.GetStatistics();

            return Ok(statistics);
        }
    }
}
