using ArumBank.Application.Interfaces;
using ArumBank.Application.Options;
using ArumBank.Application.Strategies;
using ArumBank.Domain.Interfaces;
using ArumBank.Infrastructure.Caching;
using ArumBank.Infrastructure.Persistence;
using ArumBank.Infrastructure.Security;
using ArumBank.Infrastructure.Services;
using ArumBank.Infrastructure.Strategies;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using QuestPDF.Infrastructure;
using StackExchange.Redis;

namespace ArumBank.Infrastructure;

public static class InfrastructureServiceRegistration
{
    public static IServiceCollection AddArumInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        var connStr = config.GetConnectionString("BankingDb")
                      ?? throw new InvalidOperationException("ConnectionStrings:BankingDb is missing.");

        services.AddDbContext<BankingDbContext>(opt =>
            opt.UseSqlServer(connStr, sql => sql.EnableRetryOnFailure(maxRetryCount: 3)));

        services.AddSingleton<ISqlConnectionFactory, SqlConnectionFactory>();
        services.AddScoped(typeof(IRepository<>), typeof(EfRepository<>));
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        var redisCfg = config.GetSection(RedisSettings.SectionName).Get<RedisSettings>() ?? new RedisSettings();
        services.AddSingleton<IConnectionMultiplexer>(_ =>
        {
            var opts = ConfigurationOptions.Parse(redisCfg.ConnectionString);
            opts.AbortOnConnectFail = false;
            return ConnectionMultiplexer.Connect(opts);
        });
        services.AddSingleton<ICacheService, RedisCacheService>();

        services.AddScoped<ILookupService, LookupService>();

        // Phase 3: Auth, OTP, Email, Supabase Storage, Strategies
        services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddScoped<IEmailService, MailKitEmailService>();
        services.AddScoped<IOtpService, HybridOtpService>();
        services.AddHttpClient<IStorageService, SupabaseStorageService>();
        services.AddScoped<IDocumentService, DocumentService>();
        services.AddScoped<IAuthService, AuthService>();

        services.AddScoped<IAccountOnboardingStrategy, AsaanOnboardingStrategy>();
        services.AddScoped<IAccountOnboardingStrategy, CurrentOnboardingStrategy>();
        services.AddScoped<IAccountOnboardingStrategy, SavingOnboardingStrategy>();
        services.AddScoped<IAccountOnboardingStrategy, FreelancerOnboardingStrategy>();
        services.AddScoped<IAccountOnboardingStrategyFactory, AccountOnboardingStrategyFactory>();

        // Phase 4: Dashboard, Profile, Transactions, Payments, Loans, Cards/Cheques, Beneficiaries/Notifications
        services.AddScoped<IDashboardProfileProvider, AsaanProfileProvider>();
        services.AddScoped<IDashboardProfileProvider, CurrentProfileProvider>();
        services.AddScoped<IDashboardProfileProvider, SavingProfileProvider>();
        services.AddScoped<IDashboardProfileProvider, FreelancerProfileProvider>();
        services.AddScoped<IDashboardProfileProviderFactory, DashboardProfileProviderFactory>();

        services.AddScoped<IProfileService, ProfileService>();
        services.AddScoped<ITransactionService, TransactionService>();
        services.AddScoped<IPaymentsService, PaymentsService>();
        services.AddScoped<ILoanService, LoanService>();
        services.AddScoped<ICardChequeService, CardChequeService>();
        services.AddScoped<IBeneficiaryNotificationService, BeneficiaryNotificationService>();

        // Phase 5: QuestPDF E-Receipts & E-Statements
        services.AddScoped<IReceiptReportService, QuestPdfReceiptReportService>();

        return services;
    }
}
