using ArumBank.Domain.Abstractions;

namespace ArumBank.Domain.Entities;

public sealed class AccountType : BaseEntity
{
    public int AccountTypeId { get; private set; }
    public string TypeName { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public decimal DailyTransactionLimit { get; private set; }
    public decimal MonthlyTransactionLimit { get; private set; }
    public decimal MinInitialDeposit { get; private set; }
    public decimal? MaxBalanceLimit { get; private set; }
    public bool AllowsChequeBook { get; private set; }
    public bool AllowsLoan { get; private set; }
    public bool IsActive { get; private set; }
    public override int Id => AccountTypeId;
}

public sealed class Province : BaseEntity
{
    public int ProvinceId { get; private set; }
    public string ProvinceName { get; private set; } = string.Empty;
    public override int Id => ProvinceId;
}

public sealed class City : BaseEntity
{
    public int CityId { get; private set; }
    public int ProvinceId { get; private set; }
    public string CityName { get; private set; } = string.Empty;
    public override int Id => CityId;
}

public sealed class Occupation : BaseEntity
{
    public int OccupationId { get; private set; }
    public string OccupationName { get; private set; } = string.Empty;
    public override int Id => OccupationId;
}

public sealed class IncomeSource : BaseEntity
{
    public int IncomeSourceId { get; private set; }
    public string SourceName { get; private set; } = string.Empty;
    public override int Id => IncomeSourceId;
}

public sealed class BusinessCategory : BaseEntity
{
    public int BusinessCategoryId { get; private set; }
    public string CategoryName { get; private set; } = string.Empty;
    public override int Id => BusinessCategoryId;
}

public sealed class AccountPurpose : BaseEntity
{
    public int PurposeId { get; private set; }
    public string PurposeName { get; private set; } = string.Empty;
    public override int Id => PurposeId;
}

public sealed class FreelancePlatform : BaseEntity
{
    public int PlatformId { get; private set; }
    public string PlatformName { get; private set; } = string.Empty;
    public override int Id => PlatformId;
}

public sealed class TelecomOperator : BaseEntity
{
    public int OperatorId { get; private set; }
    public string OperatorName { get; private set; } = string.Empty;
    public bool IsActive { get; private set; }
    public override int Id => OperatorId;
}

public sealed class CardType : BaseEntity
{
    public int CardTypeId { get; private set; }
    public string TypeName { get; private set; } = string.Empty;
    public decimal DefaultDailySpendLimit { get; private set; }
    public decimal AnnualFee { get; private set; }
    public bool IsVirtual { get; private set; }
    public override int Id => CardTypeId;
}

public sealed class Biller : BaseEntity
{
    public int BillerId { get; private set; }
    public string BillerName { get; private set; } = string.Empty;
    public string Category { get; private set; } = string.Empty;
    public bool IsActive { get; private set; }
    public override int Id => BillerId;
}

public sealed class LoanType : BaseEntity
{
    public int LoanTypeId { get; private set; }
    public string TypeName { get; private set; } = string.Empty;
    public decimal InterestRate { get; private set; }
    public decimal MinAmount { get; private set; }
    public decimal MaxAmount { get; private set; }
    public int MaxTenureMonths { get; private set; }
    public bool IsActive { get; private set; }
    public override int Id => LoanTypeId;
}

public sealed class Charity : BaseEntity
{
    public int CharityId { get; private set; }
    public string CharityName { get; private set; } = string.Empty;
    public string Category { get; private set; } = string.Empty;
    public bool IsActive { get; private set; }
    public override int Id => CharityId;
}

public sealed class MutualFund : BaseEntity
{
    public int FundId { get; private set; }
    public string FundName { get; private set; } = string.Empty;
    public string RiskLevel { get; private set; } = string.Empty;
    public decimal CurrentNAV { get; private set; }
    public bool IsActive { get; private set; }
    public override int Id => FundId;
}
