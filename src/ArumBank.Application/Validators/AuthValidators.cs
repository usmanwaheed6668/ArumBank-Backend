using ArumBank.Application.DTOs.Auth;
using ArumBank.Application.Security;
using ArumBank.Domain.Enums;
using FluentValidation;

namespace ArumBank.Application.Validators;

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Username).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Password).NotEmpty().MaximumLength(200);
    }
}

public sealed class VerifyOtpRequestValidator : AbstractValidator<VerifyOtpRequest>
{
    public VerifyOtpRequestValidator()
    {
        RuleFor(x => x.CustomerId).GreaterThan(0);
        RuleFor(x => x.OtpCode).NotEmpty().Length(6).Matches(@"^\d{6}$")
            .WithMessage("OTP must be a 6-digit number.");
    }
}

public sealed class SignupRequestValidator : AbstractValidator<SignupRequest>
{
    public SignupRequestValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(150).Must(InputSanitizer.IsClean)
            .WithMessage("FullName contains disallowed characters.");
        RuleFor(x => x.FatherOrHusbandName).NotEmpty().MaximumLength(150).Must(InputSanitizer.IsClean);
        RuleFor(x => x.MotherMaidenName).NotEmpty().MaximumLength(150).Must(InputSanitizer.IsClean);
        RuleFor(x => x.PlaceOfBirth).NotEmpty().MaximumLength(100).Must(InputSanitizer.IsClean);
        RuleFor(x => x.Gender).NotEmpty().Must(g => g is "Male" or "Female" or "Other")
            .WithMessage("Gender must be Male, Female, or Other.");
        RuleFor(x => x.CNICNumber).NotEmpty().Matches(@"^\d{5}-\d{7}-\d$")
            .WithMessage("CNIC must be in XXXXX-XXXXXXX-X format.");
        RuleFor(x => x.CNICIssueDate).GreaterThan(x => x.DateOfBirth)
            .WithMessage("CNIC issue date must be after date of birth.");
        RuleFor(x => x.MobileNumber).NotEmpty().Matches(@"^\+923\d{9}$")
            .WithMessage("Mobile number must be in +923XXXXXXXXX format.");
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(150);

        RuleFor(x => x.CurrentStreetAddress).NotEmpty().MaximumLength(300).Must(InputSanitizer.IsClean);
        RuleFor(x => x.CurrentCityId).GreaterThan(0);
        When(x => !x.PermanentSameAsCurrent, () =>
        {
            RuleFor(x => x.PermanentStreetAddress).NotEmpty().MaximumLength(300).Must(InputSanitizer.IsClean);
            RuleFor(x => x.PermanentCityId).NotNull().GreaterThan(0);
        });

        RuleFor(x => x.Username).NotEmpty().MinimumLength(4).MaximumLength(80)
            .Matches(@"^[a-zA-Z0-9_.-]+$").WithMessage("Username can only contain letters, numbers, _, ., -");
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8).MaximumLength(100)
            .Matches(@"[A-Z]").WithMessage("Password must contain at least one uppercase letter.")
            .Matches(@"[a-z]").WithMessage("Password must contain at least one lowercase letter.")
            .Matches(@"\d").WithMessage("Password must contain at least one digit.")
            .Matches(@"[^a-zA-Z0-9]").WithMessage("Password must contain at least one special character.");

        RuleFor(x => x.AccountType).NotEmpty()
            .Must(t => AccountTypeNames.TryParse(t, out _))
            .WithMessage("AccountType must be Asaan Digital, Current, Saving, or Freelancer Digital.");
        RuleFor(x => x.InitialDeposit).GreaterThanOrEqualTo(0);
        RuleFor(x => x.AcceptTermsAndPrivacy).Equal(true)
            .WithMessage("You must accept Terms & Conditions and Privacy Policy.");
    }
}
