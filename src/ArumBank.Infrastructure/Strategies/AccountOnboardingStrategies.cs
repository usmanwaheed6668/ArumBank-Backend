using ArumBank.Application.DTOs.Auth;
using ArumBank.Application.Security;
using ArumBank.Application.Strategies;
using ArumBank.Domain.Entities;
using ArumBank.Domain.Enums;
using ArumBank.Domain.Exceptions;
using ArumBank.Infrastructure.Persistence;

namespace ArumBank.Infrastructure.Strategies;

public sealed class AsaanOnboardingStrategy : IAccountOnboardingStrategy
{
    public AccountTypeKind Kind => AccountTypeKind.AsaanDigital;

    public void Validate(SignupRequest request, IReadOnlyList<KycFileUpload> files, AccountType accountType)
    {
        if (request.InitialDeposit < accountType.MinInitialDeposit)
            throw new BusinessRuleException($"Minimum initial deposit for Asaan Digital is PKR {accountType.MinInitialDeposit:N2}.");
        if (accountType.MaxBalanceLimit.HasValue && request.InitialDeposit > accountType.MaxBalanceLimit.Value)
            throw new BusinessRuleException($"Asaan Digital initial deposit cannot exceed PKR {accountType.MaxBalanceLimit.Value:N2}.");
    }

    public Task PersistDetailsAsync(SignupRequest request, Account account, CancellationToken ct = default) =>
        Task.CompletedTask; // Asaan Digital has no separate detail table by design
}

public sealed class CurrentOnboardingStrategy(BankingDbContext db) : IAccountOnboardingStrategy
{
    public AccountTypeKind Kind => AccountTypeKind.Current;

    public void Validate(SignupRequest request, IReadOnlyList<KycFileUpload> files, AccountType accountType)
    {
        if (request.InitialDeposit < accountType.MinInitialDeposit)
            throw new BusinessRuleException($"Minimum initial deposit for Current Account is PKR {accountType.MinInitialDeposit:N2}.");
        if (request.OccupationId is null or <= 0 || request.IncomeSourceId is null or <= 0 ||
            request.BusinessCategoryId is null or <= 0 || request.PurposeId is null or <= 0 ||
            string.IsNullOrWhiteSpace(request.BusinessName) || string.IsNullOrWhiteSpace(request.MonthlyIncomeRange))
        {
            throw new BusinessRuleException("Current Account requires OccupationId, IncomeSourceId, BusinessName, BusinessCategoryId, MonthlyIncomeRange, and PurposeId.");
        }

        if (!files.Any(f => f.DocumentType.Equals("BusinessProof", StringComparison.OrdinalIgnoreCase)))
            throw new BusinessRuleException("Current Account signup requires a 'BusinessProof' KYC document.");
    }

    public async Task PersistDetailsAsync(SignupRequest request, Account account, CancellationToken ct = default)
    {
        var cleanBusinessName = InputSanitizer.Clean(request.BusinessName, 150)
                                ?? throw new BusinessRuleException("BusinessName is invalid.");
        var cleanIncome = InputSanitizer.Clean(request.MonthlyIncomeRange, 100)
                          ?? throw new BusinessRuleException("MonthlyIncomeRange is invalid.");

        db.CurrentAccountDetails.Add(new CurrentAccountDetail(
            account.AccountId,
            request.OccupationId!.Value,
            request.IncomeSourceId!.Value,
            cleanBusinessName,
            request.BusinessCategoryId!.Value,
            cleanIncome,
            request.PurposeId!.Value));
        await db.SaveChangesAsync(ct);
    }
}

public sealed class SavingOnboardingStrategy(BankingDbContext db) : IAccountOnboardingStrategy
{
    private static readonly HashSet<string> ValidCategories = new(StringComparer.OrdinalIgnoreCase)
    {
        "Student", "Salaried", "Businessman", "Teacher", "Other"
    };

    public AccountTypeKind Kind => AccountTypeKind.Saving;

    public void Validate(SignupRequest request, IReadOnlyList<KycFileUpload> files, AccountType accountType)
    {
        if (request.InitialDeposit < accountType.MinInitialDeposit)
            throw new BusinessRuleException($"Minimum initial deposit for Saving Account is PKR {accountType.MinInitialDeposit:N2}.");
        if (string.IsNullOrWhiteSpace(request.CustomerCategory) || !ValidCategories.Contains(request.CustomerCategory))
            throw new BusinessRuleException("Saving Account requires CustomerCategory (Student, Salaried, Businessman, Teacher, or Other).");
        if (request.OccupationId is null or <= 0 || request.IncomeSourceId is null or <= 0 || string.IsNullOrWhiteSpace(request.MonthlyIncomeRange))
            throw new BusinessRuleException("Saving Account requires OccupationId, IncomeSourceId, and MonthlyIncomeRange.");

        var cat = request.CustomerCategory.Trim();
        if (cat.Equals("Salaried", StringComparison.OrdinalIgnoreCase) || cat.Equals("Teacher", StringComparison.OrdinalIgnoreCase))
        {
            if (!files.Any(f => f.DocumentType.Equals("SalarySlip", StringComparison.OrdinalIgnoreCase) ||
                                f.DocumentType.Equals("JobLetter", StringComparison.OrdinalIgnoreCase)))
                throw new BusinessRuleException($"{cat} Saving Account requires a SalarySlip or JobLetter document.");
        }
        else if (cat.Equals("Businessman", StringComparison.OrdinalIgnoreCase))
        {
            if (!files.Any(f => f.DocumentType.Equals("BusinessProof", StringComparison.OrdinalIgnoreCase)))
                throw new BusinessRuleException("Businessman Saving Account requires a BusinessProof document.");
        }
        else if (cat.Equals("Student", StringComparison.OrdinalIgnoreCase))
        {
            if (!files.Any(f => f.DocumentType.Equals("StudentDeclaration", StringComparison.OrdinalIgnoreCase)))
                throw new BusinessRuleException("Student Saving Account requires a StudentDeclaration document.");
        }
    }

    public async Task PersistDetailsAsync(SignupRequest request, Account account, CancellationToken ct = default)
    {
        var cleanIncome = InputSanitizer.Clean(request.MonthlyIncomeRange, 100)
                          ?? throw new BusinessRuleException("MonthlyIncomeRange is invalid.");

        db.SavingAccountDetails.Add(new SavingAccountDetail(
            account.AccountId,
            request.CustomerCategory!.Trim(),
            request.OccupationId!.Value,
            request.IncomeSourceId!.Value,
            cleanIncome));
        await db.SaveChangesAsync(ct);
    }
}

public sealed class FreelancerOnboardingStrategy(BankingDbContext db) : IAccountOnboardingStrategy
{
    public AccountTypeKind Kind => AccountTypeKind.FreelancerDigital;

    public void Validate(SignupRequest request, IReadOnlyList<KycFileUpload> files, AccountType accountType)
    {
        if (request.InitialDeposit < accountType.MinInitialDeposit)
            throw new BusinessRuleException($"Minimum initial deposit for Freelancer Digital is PKR {accountType.MinInitialDeposit:N2}.");
        if (request.PrimaryPlatformId is null or <= 0 ||
            string.IsNullOrWhiteSpace(request.NatureOfWork) ||
            string.IsNullOrWhiteSpace(request.SourceOfFunds) ||
            string.IsNullOrWhiteSpace(request.ExpectedMonthlyInflow))
        {
            throw new BusinessRuleException("Freelancer Digital requires PrimaryPlatformId, NatureOfWork, SourceOfFunds, and ExpectedMonthlyInflow.");
        }
        if (!request.FreelancerSelfDeclarationAccepted)
            throw new BusinessRuleException("Freelancer Digital requires FreelancerSelfDeclarationAccepted = true.");
        if (!files.Any(f => f.DocumentType.Equals("FreelanceContract", StringComparison.OrdinalIgnoreCase)))
            throw new BusinessRuleException("Freelancer Digital requires a 'FreelanceContract' KYC document.");
    }

    public async Task PersistDetailsAsync(SignupRequest request, Account account, CancellationToken ct = default)
    {
        var work = InputSanitizer.Clean(request.NatureOfWork, 150) ?? throw new BusinessRuleException("NatureOfWork is invalid.");
        var funds = InputSanitizer.Clean(request.SourceOfFunds, 150) ?? throw new BusinessRuleException("SourceOfFunds is invalid.");
        var inflow = InputSanitizer.Clean(request.ExpectedMonthlyInflow, 100) ?? throw new BusinessRuleException("ExpectedMonthlyInflow is invalid.");

        db.FreelancerAccountDetails.Add(new FreelancerAccountDetail(
            account.AccountId, request.PrimaryPlatformId!.Value, work, funds, inflow, true));

        if (request.ProfileLinks is { Count: > 0 })
        {
            foreach (var link in request.ProfileLinks)
            {
                if (!Uri.TryCreate(link.ProfileUrl, UriKind.Absolute, out var uri) ||
                    (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                    throw new BusinessRuleException($"Invalid profile URL '{link.ProfileUrl}'.");

                db.FreelancerProfileLinks.Add(new FreelancerProfileLink(account.AccountId, link.PlatformId, link.ProfileUrl.Trim()));
            }
        }

        await db.SaveChangesAsync(ct);
    }
}

public sealed class AccountOnboardingStrategyFactory(IEnumerable<IAccountOnboardingStrategy> strategies)
    : IAccountOnboardingStrategyFactory
{
    private readonly Dictionary<AccountTypeKind, IAccountOnboardingStrategy> _map =
        strategies.ToDictionary(s => s.Kind);

    public IAccountOnboardingStrategy Resolve(string accountTypeName)
    {
        if (!AccountTypeNames.TryParse(accountTypeName, out var kind) || !_map.TryGetValue(kind, out var strategy))
            throw new BusinessRuleException($"Unsupported account type '{accountTypeName}'.");
        return strategy;
    }
}
