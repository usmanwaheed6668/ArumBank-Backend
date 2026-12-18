namespace ArumBank.Domain.Enums;

public enum AccountTypeKind
{
    AsaanDigital = 1,
    Current = 2,
    Saving = 3,
    FreelancerDigital = 4
}

public static class AccountTypeNames
{
    public const string AsaanDigital = "Asaan Digital";
    public const string Current = "Current";
    public const string Saving = "Saving";
    public const string FreelancerDigital = "Freelancer Digital";

    public static bool TryParse(string? value, out AccountTypeKind kind)
    {
        kind = value?.Trim() switch
        {
            AsaanDigital => AccountTypeKind.AsaanDigital,
            Current => AccountTypeKind.Current,
            Saving => AccountTypeKind.Saving,
            FreelancerDigital => AccountTypeKind.FreelancerDigital,
            _ => default
        };
        return kind != default;
    }

    public static string ToDbName(this AccountTypeKind kind) => kind switch
    {
        AccountTypeKind.AsaanDigital => AsaanDigital,
        AccountTypeKind.Current => Current,
        AccountTypeKind.Saving => Saving,
        AccountTypeKind.FreelancerDigital => FreelancerDigital,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
    };
}
