namespace PharmaCare.Application.Common.Models;

/// <summary>
/// Pagination parameters shared by all list endpoints. Values are clamped to safe bounds.
/// </summary>
public abstract record PaginationQuery
{
    public const int MaxPageSize = 100;

    private readonly int page = 1;
    private readonly int pageSize = 12;

    public int Page
    {
        get => page;
        init => page = value < 1 ? 1 : value;
    }

    public int PageSize
    {
        get => pageSize;
        init => pageSize = value switch
        {
            < 1 => 1,
            > MaxPageSize => MaxPageSize,
            _ => value,
        };
    }
}
