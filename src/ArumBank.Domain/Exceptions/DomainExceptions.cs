namespace ArumBank.Domain.Exceptions;

/// <summary>Base class for all business-rule violations raised by the Domain/Application layers.</summary>
public abstract class DomainException : Exception
{
    protected DomainException(string message, int statusCode, string code) : base(message)
    {
        StatusCode = statusCode;
        Code = code;
    }

    public int StatusCode { get; }
    public string Code { get; }
}

public sealed class NotFoundException(string message) : DomainException(message, 404, "not_found");
public sealed class ConflictException(string message) : DomainException(message, 409, "conflict");
public sealed class ForbiddenException(string message) : DomainException(message, 403, "forbidden");
public sealed class BusinessRuleException(string message) : DomainException(message, 422, "business_rule_violation");
