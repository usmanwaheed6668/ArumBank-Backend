namespace ArumBank.Domain.Abstractions;

/// <summary>Marker interface for entities tracking creation and update timestamps.</summary>
public interface IAuditable
{
    DateTime CreatedAt { get; }
    DateTime? UpdatedAt { get; }
}

/// <summary>Marker interface for entities using SQL Server ROWVERSION optimistic concurrency.</summary>
public interface IConcurrencyAware
{
    byte[] RowVer { get; }
}

/// <summary>Abstract base class for domain entities.</summary>
public abstract class BaseEntity
{
    public virtual int Id => 0;
}
