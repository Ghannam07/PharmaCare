using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaCare.Application.Features.Coupons;
using PharmaCare.Domain.Constants;

namespace PharmaCare.Api.Controllers;

[ApiVersion("1.0")]
public sealed class CouponsController(ICouponService couponService) : ApiControllerBase
{
    /// <summary>Checks whether a coupon applies to a subtotal, without redeeming it.</summary>
    [HttpGet("preview")]
    [Authorize]
    [ProducesResponseType(typeof(CouponPreviewDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<CouponPreviewDto>> Preview(
        [FromQuery] string code,
        [FromQuery] decimal subtotal,
        CancellationToken cancellationToken) =>
        Ok(await couponService.PreviewAsync(code, subtotal, cancellationToken));

    [HttpGet]
    [Authorize(Policy = Policies.ManageStore)]
    [ProducesResponseType(typeof(IReadOnlyList<CouponDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CouponDto>>> GetAll(CancellationToken cancellationToken) =>
        Ok(await couponService.GetAllAsync(cancellationToken));

    [HttpPost]
    [Authorize(Policy = Policies.ManageStore)]
    [ProducesResponseType(typeof(CouponDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<CouponDto>> Create(
        UpsertCouponRequest request,
        CancellationToken cancellationToken)
    {
        var coupon = await couponService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetAll), new { version = "1.0" }, coupon);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = Policies.ManageStore)]
    [ProducesResponseType(typeof(CouponDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<CouponDto>> Update(
        Guid id,
        UpsertCouponRequest request,
        CancellationToken cancellationToken) =>
        Ok(await couponService.UpdateAsync(id, request, cancellationToken));

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = Policies.ManageStore)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await couponService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
