namespace PharmaCare.Domain.Exceptions;

/// <summary>
/// Base class for errors caused by violating a business rule.
/// </summary>
public abstract class DomainException(string message) : Exception(message);

/// <summary>
/// The requested resource does not exist.
/// </summary>
public sealed class NotFoundException(string name, object key)
    : DomainException($"{name} '{key}' was not found.");

/// <summary>
/// The request conflicts with the current state of the resource.
/// </summary>
public sealed class ConflictException(string message) : DomainException(message);

/// <summary>
/// The request is well formed but violates a business rule.
/// </summary>
public sealed class BusinessRuleException(string message) : DomainException(message);

/// <summary>
/// The caller is authenticated but not allowed to perform the operation.
/// </summary>
public sealed class ForbiddenException(string message) : DomainException(message);
