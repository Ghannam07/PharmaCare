using PharmaCare.Application.Common.Interfaces;

namespace PharmaCare.Infrastructure.Services;

public sealed class DateTimeProvider : IDateTimeProvider
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
