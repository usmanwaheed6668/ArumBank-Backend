using ArumBank.Application.DTOs.Banking;
using ArumBank.Application.Security;
using FluentValidation;

namespace ArumBank.Application.Validators;

public sealed class UpdateContactValidator : AbstractValidator<UpdateContactRequest>
{
    public UpdateContactValidator()
    {
        RuleFor(x => x.MobileNumber).NotEmpty().Matches(@"^\+923\d{9}$")
            .WithMessage("MobileNumber must be in +923XXXXXXXXX format.");
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(150);
    }
}

public sealed class TransferValidator : AbstractValidator<TransferRequest>
{
    public TransferValidator()
    {
        RuleFor(x => x).Must(x => x.ToAccountId.HasValue || !string.IsNullOrWhiteSpace(x.ToAccountNumber))
            .WithMessage("Provide either ToAccountId or ToAccountNumber.");
        RuleFor(x => x.Amount).GreaterThan(0);
        RuleFor(x => x.Description).MaximumLength(300).Must(InputSanitizer.IsClean);
    }
}

public sealed class DepositWithdrawValidator : AbstractValidator<DepositWithdrawRequest>
{
    public DepositWithdrawValidator()
    {
        RuleFor(x => x.Amount).GreaterThan(0);
        RuleFor(x => x.Description).MaximumLength(300).Must(InputSanitizer.IsClean);
        RuleFor(x => x.CountryCode).NotEmpty().Length(2).Matches(@"^[A-Z]{2}$");
    }
}

public sealed class CreateBeneficiaryValidator : AbstractValidator<CreateBeneficiaryRequest>
{
    public CreateBeneficiaryValidator()
    {
        RuleFor(x => x.Nickname).NotEmpty().MaximumLength(100).Must(InputSanitizer.IsClean);
        RuleFor(x => x.BankName).NotEmpty().MaximumLength(100).Must(InputSanitizer.IsClean);
        RuleFor(x => x.AccountNumberOrIBAN).NotEmpty().MaximumLength(34);
        RuleFor(x => x.AccountTitle).NotEmpty().MaximumLength(150).Must(InputSanitizer.IsClean);
    }
}

public sealed class ApplyLoanValidator : AbstractValidator<ApplyLoanRequest>
{
    public ApplyLoanValidator()
    {
        RuleFor(x => x.LoanTypeId).GreaterThan(0);
        RuleFor(x => x.RequestedAmount).GreaterThan(0);
        RuleFor(x => x.TenureMonths).GreaterThan(0);
        RuleFor(x => x.Purpose).MaximumLength(255).Must(InputSanitizer.IsClean);
    }
}
