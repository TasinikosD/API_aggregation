using API_aggregation.DTOs;
using API_aggregation.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace API_aggregation.Controllers
{
    [ApiController]
    [Route("api/travel")]
    public class TravelController : ControllerBase
    {

        [HttpGet]
        public async Task<ActionResult<ProviderResult>> GetTravelData([FromQuery] TravelRequest request, [FromServices] ITravelDataProvider provider, CancellationToken cancellationToken)
        {
            var result = await provider.GetDataAsync(request, cancellationToken);
            if(result == null)
            {
                return NotFound();
            }
            return new OkObjectResult(result);
        }
    }
}
