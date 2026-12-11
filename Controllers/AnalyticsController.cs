using GestaoVital.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GestaoVital.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/analises")]
public sealed class AnalyticsController(IInventoryAnalyticsService analytics) : ControllerBase
{
    [HttpGet("estoque")]
    public async Task<IActionResult> Inventory(CancellationToken cancellationToken)
    {
        var unit = User.FindFirst("unit")?.Value ?? "Unidade central";
        return Ok(await analytics.AnalyzeAsync(unit, cancellationToken));
    }
}
