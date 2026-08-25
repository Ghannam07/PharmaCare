using Microsoft.EntityFrameworkCore;
using PharmaCare.Application.Common.Interfaces;
using PharmaCare.Application.Common.Models;
using PharmaCare.Domain.Entities;
using PharmaCare.Domain.Exceptions;

namespace PharmaCare.Application.Features.Support;

public sealed record CreateContactMessageRequest(
    string FirstName,
    string LastName,
    string Email,
    string Subject,
    string Message);

public sealed record ContactMessageDto(
    Guid Id,
    string FirstName,
    string LastName,
    string Email,
    string Subject,
    string Message,
    bool IsHandled,
    DateTimeOffset ReceivedAtUtc);

public sealed record ContactMessageQuery : PaginationQuery
{
    public bool? IsHandled { get; init; }
}

public interface IContactService
{
    Task<ContactMessageDto> SubmitAsync(CreateContactMessageRequest request, CancellationToken cancellationToken = default);

    Task<PagedResult<ContactMessageDto>> GetAllAsync(ContactMessageQuery query, CancellationToken cancellationToken = default);

    Task<ContactMessageDto> MarkHandledAsync(Guid id, CancellationToken cancellationToken = default);
}

public sealed class ContactService(IApplicationDbContext context) : IContactService
{
    public async Task<ContactMessageDto> SubmitAsync(
        CreateContactMessageRequest request,
        CancellationToken cancellationToken = default)
    {
        var message = new ContactMessage
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = request.Email.Trim(),
            Subject = request.Subject.Trim(),
            Message = request.Message.Trim(),
        };

        context.ContactMessages.Add(message);
        await context.SaveChangesAsync(cancellationToken);

        return ToDto(message);
    }

    public async Task<PagedResult<ContactMessageDto>> GetAllAsync(
        ContactMessageQuery query,
        CancellationToken cancellationToken = default)
    {
        var messages = context.ContactMessages.AsNoTracking();

        if (query.IsHandled is { } isHandled)
        {
            messages = messages.Where(message => message.IsHandled == isHandled);
        }

        return await messages
            .OrderByDescending(message => message.CreatedAtUtc)
            .Select(message => new ContactMessageDto(
                message.Id,
                message.FirstName,
                message.LastName,
                message.Email,
                message.Subject,
                message.Message,
                message.IsHandled,
                message.CreatedAtUtc))
            .ToPagedResultAsync(query.Page, query.PageSize, cancellationToken);
    }

    public async Task<ContactMessageDto> MarkHandledAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var message = await context.ContactMessages.FirstOrDefaultAsync(entity => entity.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(ContactMessage), id);

        message.IsHandled = true;
        await context.SaveChangesAsync(cancellationToken);

        return ToDto(message);
    }

    private static ContactMessageDto ToDto(ContactMessage message) => new(
        message.Id,
        message.FirstName,
        message.LastName,
        message.Email,
        message.Subject,
        message.Message,
        message.IsHandled,
        message.CreatedAtUtc);
}
