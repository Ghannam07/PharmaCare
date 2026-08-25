using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PharmaCare.Application.Common.Models;
using PharmaCare.Application.Features.Support;
using PharmaCare.Domain.Constants;

namespace PharmaCare.Api.Controllers;

/// <summary>Backs the "Contact us" form and its back-office inbox.</summary>
[ApiVersion("1.0")]
public sealed class ContactController(IContactService contactService) : ApiControllerBase
{
    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Authentication)]
    [ProducesResponseType(typeof(ContactMessageDto), StatusCodes.Status202Accepted)]
    public async Task<ActionResult<ContactMessageDto>> Submit(
        CreateContactMessageRequest request,
        CancellationToken cancellationToken) =>
        Accepted(await contactService.SubmitAsync(request, cancellationToken));

    [HttpGet]
    [Authorize(Policy = Policies.ManageStore)]
    [ProducesResponseType(typeof(PagedResult<ContactMessageDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<ContactMessageDto>>> GetAll(
        [FromQuery] ContactMessageQuery query,
        CancellationToken cancellationToken) =>
        Ok(await contactService.GetAllAsync(query, cancellationToken));

    [HttpPost("{id:guid}/handled")]
    [Authorize(Policy = Policies.ManageStore)]
    [ProducesResponseType(typeof(ContactMessageDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ContactMessageDto>> MarkHandled(Guid id, CancellationToken cancellationToken) =>
        Ok(await contactService.MarkHandledAsync(id, cancellationToken));
}
