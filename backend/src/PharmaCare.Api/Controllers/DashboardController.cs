using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaCare.Application.Features.Admin;
using PharmaCare.Domain.Constants;

namespace PharmaCare.Api.Controllers;

/// <summary>Figures behind the admin dashboard cards.</summary>
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/admin/dashboard")]
[Authorize(Policy = Policies.ManageStore)]
public sealed class DashboardController(IDashboardService dashboardService) : ApiControllerBase
{
    [HttpGet("stats")]
    [ProducesResponseType(typeof(DashboardStatsDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<DashboardStatsDto>> GetStats(CancellationToken cancellationToken) =>
        Ok(await dashboardService.GetStatsAsync(cancellationToken));
}
