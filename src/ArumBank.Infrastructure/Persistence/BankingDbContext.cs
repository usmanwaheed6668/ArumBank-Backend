using ArumBank.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ArumBank.Infrastructure.Persistence;

/// <summary>
/// Database-First EF Core DbContext mapped to the existing BankingSystem SQL Server schema.
/// Migrations are intentionally NOT used; schema changes are managed via SQL scripts.
/// </summary>
public sealed class BankingDbContext(DbContextOptions<BankingDbContext> options) : DbContext(options)
{
    public DbSet<AccountType> AccountTypes => Set<AccountType>();
    public DbSet<Province> Provinces => Set<Province>();
    public DbSet<City> Cities => Set<City>();
    public DbSet<Occupation> Occupations => Set<Occupation>();
    public DbSet<IncomeSource> IncomeSources => Set<IncomeSource>();
    public DbSet<BusinessCategory> BusinessCategories => Set<BusinessCategory>();
    public DbSet<AccountPurpose> AccountPurposes => Set<AccountPurpose>();
    public DbSet<FreelancePlatform> FreelancePlatforms => Set<FreelancePlatform>();
    public DbSet<TelecomOperator> TelecomOperators => Set<TelecomOperator>();
    public DbSet<CardType> CardTypes => Set<CardType>();
    public DbSet<Biller> Billers => Set<Biller>();
    public DbSet<LoanType> LoanTypes => Set<LoanType>();
    public DbSet<Charity> Charities => Set<Charity>();
    public DbSet<MutualFund> MutualFunds => Set<MutualFund>();

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<CustomerAddress> CustomerAddresses => Set<CustomerAddress>();
    public DbSet<UserLogin> UserLogins => Set<UserLogin>();
    public DbSet<VerificationCode> VerificationCodes => Set<VerificationCode>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<ConsentLog> ConsentLogs => Set<ConsentLog>();
    public DbSet<KycDocument> KycDocuments => Set<KycDocument>();
    public DbSet<CurrentAccountDetail> CurrentAccountDetails => Set<CurrentAccountDetail>();
    public DbSet<SavingAccountDetail> SavingAccountDetails => Set<SavingAccountDetail>();
    public DbSet<FreelancerAccountDetail> FreelancerAccountDetails => Set<FreelancerAccountDetail>();
    public DbSet<FreelancerProfileLink> FreelancerProfileLinks => Set<FreelancerProfileLink>();

    public DbSet<Beneficiary> Beneficiaries => Set<Beneficiary>();
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<EReceipt> EReceipts => Set<EReceipt>();
    public DbSet<ReportLog> ReportLogs => Set<ReportLog>();
    public DbSet<Card> Cards => Set<Card>();
    public DbSet<ChequeBook> ChequeBooks => Set<ChequeBook>();
    public DbSet<Cheque> Cheques => Set<Cheque>();
    public DbSet<Bill> Bills => Set<Bill>();
    public DbSet<BillPayment> BillPayments => Set<BillPayment>();
    public DbSet<MobileTopUp> MobileTopUps => Set<MobileTopUp>();
    public DbSet<LoanApplication> LoanApplications => Set<LoanApplication>();
    public DbSet<Loan> Loans => Set<Loan>();
    public DbSet<LoanInstallment> LoanInstallments => Set<LoanInstallment>();
    public DbSet<Donation> Donations => Set<Donation>();
    public DbSet<FundInvestment> FundInvestments => Set<FundInvestment>();
    public DbSet<LoginHistory> LoginHistories => Set<LoginHistory>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("dbo");

        // Lookups
        modelBuilder.Entity<AccountType>(e =>
        {
            e.ToTable("AccountType").HasKey(x => x.AccountTypeId);
            e.Property(x => x.DailyTransactionLimit).HasPrecision(18, 2);
            e.Property(x => x.MonthlyTransactionLimit).HasPrecision(18, 2);
            e.Property(x => x.MinInitialDeposit).HasPrecision(18, 2);
            e.Property(x => x.MaxBalanceLimit).HasPrecision(18, 2);
        });
        modelBuilder.Entity<Province>().ToTable("Province").HasKey(x => x.ProvinceId);
        modelBuilder.Entity<City>().ToTable("City").HasKey(x => x.CityId);
        modelBuilder.Entity<Occupation>().ToTable("Occupation").HasKey(x => x.OccupationId);
        modelBuilder.Entity<IncomeSource>().ToTable("IncomeSource").HasKey(x => x.IncomeSourceId);
        modelBuilder.Entity<BusinessCategory>().ToTable("BusinessCategory").HasKey(x => x.BusinessCategoryId);
        modelBuilder.Entity<AccountPurpose>().ToTable("AccountPurpose").HasKey(x => x.PurposeId);
        modelBuilder.Entity<FreelancePlatform>().ToTable("FreelancePlatform").HasKey(x => x.PlatformId);
        modelBuilder.Entity<TelecomOperator>().ToTable("TelecomOperator").HasKey(x => x.OperatorId);
        modelBuilder.Entity<CardType>(e =>
        {
            e.ToTable("CardType").HasKey(x => x.CardTypeId);
            e.Property(x => x.DefaultDailySpendLimit).HasPrecision(18, 2);
            e.Property(x => x.AnnualFee).HasPrecision(18, 2);
        });
        modelBuilder.Entity<Biller>().ToTable("Biller").HasKey(x => x.BillerId);
        modelBuilder.Entity<LoanType>(e =>
        {
            e.ToTable("LoanType").HasKey(x => x.LoanTypeId);
            e.Property(x => x.InterestRate).HasPrecision(5, 2);
            e.Property(x => x.MinAmount).HasPrecision(18, 2);
            e.Property(x => x.MaxAmount).HasPrecision(18, 2);
        });
        modelBuilder.Entity<Charity>().ToTable("Charity").HasKey(x => x.CharityId);
        modelBuilder.Entity<MutualFund>(e =>
        {
            e.ToTable("MutualFund").HasKey(x => x.FundId);
            e.Property(x => x.CurrentNAV).HasPrecision(18, 4);
        });

        // Customer, Security, Account
        modelBuilder.Entity<Customer>(e =>
        {
            e.ToTable("Customer", tb => tb.UseSqlOutputClause(false)).HasKey(x => x.CustomerId);
            e.Property(x => x.CNICNumber).IsFixedLength().HasMaxLength(15);
        });
        modelBuilder.Entity<CustomerAddress>().ToTable("CustomerAddress").HasKey(x => x.AddressId);
        modelBuilder.Entity<UserLogin>().ToTable("UserLogin").HasKey(x => x.LoginId);
        modelBuilder.Entity<VerificationCode>().ToTable("VerificationCode").HasKey(x => x.OtpId);
        modelBuilder.Entity<RefreshToken>().ToTable("RefreshToken").HasKey(x => x.RefreshTokenId);

        modelBuilder.Entity<Account>(e =>
        {
            e.ToTable("Account", tb => tb.UseSqlOutputClause(false)).HasKey(x => x.AccountId);
            e.Property(x => x.Balance).HasPrecision(18, 2);
            e.Property(x => x.InitialDeposit).HasPrecision(18, 2);
            e.Property(x => x.Currency).IsFixedLength().HasMaxLength(3);
            e.Property(x => x.RowVer).IsRowVersion().IsConcurrencyToken();
        });

        modelBuilder.Entity<ConsentLog>().ToTable("ConsentLog").HasKey(x => x.ConsentId);
        modelBuilder.Entity<KycDocument>().ToTable("KYCDocument").HasKey(x => x.DocumentId);
        modelBuilder.Entity<CurrentAccountDetail>().ToTable("CurrentAccountDetail").HasKey(x => x.AccountId);
        modelBuilder.Entity<SavingAccountDetail>().ToTable("SavingAccountDetail").HasKey(x => x.AccountId);
        modelBuilder.Entity<FreelancerAccountDetail>().ToTable("FreelancerAccountDetail").HasKey(x => x.AccountId);
        modelBuilder.Entity<FreelancerProfileLink>().ToTable("FreelancerProfileLink").HasKey(x => x.ProfileLinkId);

        // Operations
        modelBuilder.Entity<Beneficiary>().ToTable("Beneficiary").HasKey(x => x.BeneficiaryId);
        modelBuilder.Entity<Transaction>(e =>
        {
            e.ToTable("Transaction", tb => tb.UseSqlOutputClause(false)).HasKey(x => x.TransactionId);
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.Property(x => x.BalanceBefore).HasPrecision(18, 2);
            e.Property(x => x.BalanceAfter).HasPrecision(18, 2);
            e.Property(x => x.CountryCode).IsFixedLength().HasMaxLength(2);
        });
        modelBuilder.Entity<EReceipt>().ToTable("EReceipt").HasKey(x => x.ReceiptId);
        modelBuilder.Entity<ReportLog>().ToTable("ReportLog").HasKey(x => x.ReportId);
        modelBuilder.Entity<Card>(e =>
        {
            e.ToTable("Card", tb => tb.UseSqlOutputClause(false)).HasKey(x => x.CardId);
            e.Property(x => x.DailySpendLimit).HasPrecision(18, 2);
        });
        modelBuilder.Entity<ChequeBook>().ToTable("ChequeBook").HasKey(x => x.ChequeBookId);
        modelBuilder.Entity<Cheque>(e =>
        {
            e.ToTable("Cheque").HasKey(x => x.ChequeId);
            e.Property(x => x.Amount).HasPrecision(18, 2);
        });
        modelBuilder.Entity<Bill>(e =>
        {
            e.ToTable("Bill").HasKey(x => x.BillId);
            e.Property(x => x.AmountDue).HasPrecision(18, 2);
            e.Property(x => x.BillingMonth).IsFixedLength().HasMaxLength(7);
        });
        modelBuilder.Entity<BillPayment>(e =>
        {
            e.ToTable("BillPayment", tb => tb.UseSqlOutputClause(false)).HasKey(x => x.BillPaymentId);
            e.Property(x => x.PaidAmount).HasPrecision(18, 2);
        });
        modelBuilder.Entity<MobileTopUp>(e =>
        {
            e.ToTable("MobileTopUp").HasKey(x => x.TopUpId);
            e.Property(x => x.Amount).HasPrecision(18, 2);
        });
        modelBuilder.Entity<LoanApplication>(e =>
        {
            e.ToTable("LoanApplication", tb => tb.UseSqlOutputClause(false)).HasKey(x => x.ApplicationId);
            e.Property(x => x.RequestedAmount).HasPrecision(18, 2);
        });
        modelBuilder.Entity<Loan>(e =>
        {
            e.ToTable("Loan").HasKey(x => x.LoanId);
            e.Property(x => x.PrincipalAmount).HasPrecision(18, 2);
            e.Property(x => x.InterestRate).HasPrecision(5, 2);
            e.Property(x => x.TotalPayable).HasPrecision(18, 2);
            e.Property(x => x.RemainingBalance).HasPrecision(18, 2);
        });
        modelBuilder.Entity<LoanInstallment>(e =>
        {
            e.ToTable("LoanInstallment").HasKey(x => x.InstallmentId);
            e.Property(x => x.AmountDue).HasPrecision(18, 2);
            e.Property(x => x.PaidAmount).HasPrecision(18, 2);
        });
        modelBuilder.Entity<Donation>(e =>
        {
            e.ToTable("Donation").HasKey(x => x.DonationId);
            e.Property(x => x.Amount).HasPrecision(18, 2);
        });
        modelBuilder.Entity<FundInvestment>(e =>
        {
            e.ToTable("FundInvestment").HasKey(x => x.InvestmentId);
            e.Property(x => x.UnitsPurchased).HasPrecision(18, 4);
            e.Property(x => x.UnitPriceAtPurchase).HasPrecision(18, 4);
            e.Property(x => x.TotalAmount).HasPrecision(18, 2);
        });
        modelBuilder.Entity<LoginHistory>().ToTable("LoginHistory", tb => tb.UseSqlOutputClause(false)).HasKey(x => x.LoginHistoryId);
        modelBuilder.Entity<Notification>().ToTable("Notification").HasKey(x => x.NotificationId);
        modelBuilder.Entity<AuditLog>().ToTable("AuditLog").HasKey(x => x.AuditId);
    }
}
