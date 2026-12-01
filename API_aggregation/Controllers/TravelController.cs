using API_aggregation.DTOs;
using API_aggregation.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API_aggregation.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/travel")]
    public class TravelController : ControllerBase
    {

        [HttpGet]
        public async Task<ActionResult<TravelResponse>> GetTravelData([FromQuery] TravelRequest request, [FromServices] ITravelAggregationService aggregationService, CancellationToken cancellationToken)
        {
            var result = await aggregationService.GetAggregatedDataAsync(request, cancellationToken);
            if(result.SuccessfulProviders > 0)
            {
                return Ok(result);
            }
            return StatusCode(502, result);
        }
    }
}
