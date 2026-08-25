using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaCare.Application.Features.HealthTools;

namespace PharmaCare.Api.Controllers;

/// <summary>Health calculators offered on the site.</summary>
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/health-tools")]
public sealed class HealthToolsController(IHealthToolsService healthToolsService) : ApiControllerBase
{
    /// <summary>Calculates BMI, its category and the Devine ideal body weight.</summary>
    [HttpPost("bmi")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(BmiResultDto), StatusCodes.Status200OK)]
    public ActionResult<BmiResultDto> CalculateBmi(BmiRequest request) =>
        Ok(healthToolsService.CalculateBmi(request));
}
