using ArumBank.Application.DTOs.Auth;
using ArumBank.Domain.Entities;
using ArumBank.Domain.Enums;

namespace ArumBank.Application.Strategies;

/// <summary>Polymorphic onboarding strategy per account type (Strategy + Factory pattern).</summary>
public interface IAccountOnboardingStrategy
{
    AccountTypeKind Kind { get; }
    void Validate(SignupRequest request, IReadOnlyList<KycFileUpload> files, AccountType accountType);
    Task PersistDetailsAsync(SignupRequest request, Account account, CancellationToken ct = default);
}

public interface IAccountOnboardingStrategyFactory
{
    IAccountOnboardingStrategy Resolve(string accountTypeName);
}
