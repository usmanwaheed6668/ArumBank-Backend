using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using ArumBank.API.Extensions;
using ArumBank.Application.DTOs.Auth;
using ArumBank.Application.Interfaces;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ArumBank.API.Controllers;

[ApiController]
[Route("api/v1/auth")]
[EnableRateLimiting(RateLimitPolicies.Auth)]
public sealed class AuthController(
    IAuthService authService,
    ICurrentUserService currentUser,
    IValidator<LoginRequest> loginValidator,
    IValidator<SignupRequest> signupValidator,
    IValidator<VerifyOtpRequest> otpValidator) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthTokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<AuthTokenResponse>> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        await loginValidator.ValidateAndThrowAsync(request, ct);
        var result = await authService.LoginAsync(request, currentUser.IpAddress, currentUser.UserAgent, ct);
        return Ok(result);
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthTokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthTokenResponse>> Refresh([FromBody] RefreshTokenRequest request, CancellationToken ct)
    {
        var result = await authService.RefreshAsync(request, currentUser.IpAddress, currentUser.UserAgent, ct);
        return Ok(result);
    }

    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout([FromBody] LogoutRequest? request, CancellationToken ct)
    {
        DateTime? exp = null;
        var expClaim = User.FindFirstValue(JwtRegisteredClaimNames.Exp);
        if (long.TryParse(expClaim, out var seconds))
            exp = DateTimeOffset.FromUnixTimeSeconds(seconds).UtcDateTime;

        await authService.LogoutAsync(currentUser.CustomerId, currentUser.JwtId, exp, request?.RefreshToken, currentUser.IpAddress, ct);
        return NoContent();
    }

    [HttpPost("signup")]
    [AllowAnonymous]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(25 * 1024 * 1024)]
    [ProducesResponseType(typeof(SignupResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<SignupResponse>> Signup([FromForm] SignupFormModel form, CancellationToken ct)
    {
        var req = form.ToSignupRequest();
        await signupValidator.ValidateAndThrowAsync(req, ct);

        var uploads = new List<KycFileUpload>();
        try
        {
            void AddFile(IFormFile? file, string docType)
            {
                if (file is null || file.Length == 0) return;
                uploads.Add(new KycFileUpload(docType, file.FileName, file.ContentType, file.Length, file.OpenReadStream()));
            }

            AddFile(form.CnicFront, "CNIC_Front");
            AddFile(form.CnicBack, "CNIC_Back");
            AddFile(form.Selfie, "Selfie");
            AddFile(form.Signature, "Signature");
            AddFile(form.BusinessProof, "BusinessProof");
            AddFile(form.SalarySlip, "SalarySlip");
            AddFile(form.JobLetter, "JobLetter");
            AddFile(form.StudentDeclaration, "StudentDeclaration");
            AddFile(form.FreelanceContract, "FreelanceContract");

            var resp = await authService.SignupAsync(req, uploads, currentUser.IpAddress, ct);
            return Created($"/api/v1/auth/verify-otp", resp);
        }
        finally
        {
            foreach (var u in uploads) await u.Content.DisposeAsync();
        }
    }

    [HttpPost("verify-otp")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthTokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<AuthTokenResponse>> VerifyOtp([FromBody] VerifyOtpRequest request, CancellationToken ct)
    {
        await otpValidator.ValidateAndThrowAsync(request, ct);
        var result = await authService.VerifyOtpAsync(request, currentUser.IpAddress, currentUser.UserAgent, ct);
        return Ok(result);
    }

    [HttpPost("resend-otp")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(OtpSendResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<OtpSendResult>> ResendOtp([FromBody] ResendOtpRequest request, CancellationToken ct) =>
        Ok(await authService.ResendOtpAsync(request, ct));
}

public sealed class SignupFormModel
{
    public string FullName { get; set; } = string.Empty;
    public string FatherOrHusbandName { get; set; } = string.Empty;
    public string MotherMaidenName { get; set; } = string.Empty;
    public DateOnly DateOfBirth { get; set; }
    public string PlaceOfBirth { get; set; } = string.Empty;
    public string Gender { get; set; } = string.Empty;
    public string CNICNumber { get; set; } = string.Empty;
    public DateOnly CNICIssueDate { get; set; }
    public string MobileNumber { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    public string CurrentStreetAddress { get; set; } = string.Empty;
    public int CurrentCityId { get; set; }
    public string? CurrentPostalCode { get; set; }
    public bool PermanentSameAsCurrent { get; set; } = true;
    public string? PermanentStreetAddress { get; set; }
    public int? PermanentCityId { get; set; }
    public string? PermanentPostalCode { get; set; }

    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string AccountType { get; set; } = string.Empty;
    public decimal InitialDeposit { get; set; }

    public int? OccupationId { get; set; }
    public int? IncomeSourceId { get; set; }
    public string? BusinessName { get; set; }
    public int? BusinessCategoryId { get; set; }
    public string? MonthlyIncomeRange { get; set; }
    public int? PurposeId { get; set; }
    public string? CustomerCategory { get; set; }

    public int? PrimaryPlatformId { get; set; }
    public string? NatureOfWork { get; set; }
    public string? SourceOfFunds { get; set; }
    public string? ExpectedMonthlyInflow { get; set; }
    public int? ProfileLinkPlatformId { get; set; }
    public string? ProfileLinkUrl { get; set; }

    public bool AcceptTermsAndPrivacy { get; set; } = true;
    public bool FreelancerSelfDeclarationAccepted { get; set; }

    // Multipart KYC files
    public IFormFile? CnicFront { get; set; }
    public IFormFile? CnicBack { get; set; }
    public IFormFile? Selfie { get; set; }
    public IFormFile? Signature { get; set; }
    public IFormFile? BusinessProof { get; set; }
    public IFormFile? SalarySlip { get; set; }
    public IFormFile? JobLetter { get; set; }
    public IFormFile? StudentDeclaration { get; set; }
    public IFormFile? FreelanceContract { get; set; }

    public SignupRequest ToSignupRequest()
    {
        List<FreelancerLinkInput>? links = null;
        if (ProfileLinkPlatformId.HasValue && !string.IsNullOrWhiteSpace(ProfileLinkUrl))
            links = [new FreelancerLinkInput(ProfileLinkPlatformId.Value, ProfileLinkUrl)];

        return new SignupRequest
        {
            FullName = FullName,
            FatherOrHusbandName = FatherOrHusbandName,
            MotherMaidenName = MotherMaidenName,
            DateOfBirth = DateOfBirth,
            PlaceOfBirth = PlaceOfBirth,
            Gender = Gender,
            CNICNumber = CNICNumber,
            CNICIssueDate = CNICIssueDate,
            MobileNumber = MobileNumber,
            Email = Email,
            CurrentStreetAddress = CurrentStreetAddress,
            CurrentCityId = CurrentCityId,
            CurrentPostalCode = CurrentPostalCode,
            PermanentSameAsCurrent = PermanentSameAsCurrent,
            PermanentStreetAddress = PermanentStreetAddress,
            PermanentCityId = PermanentCityId,
            PermanentPostalCode = PermanentPostalCode,
            Username = Username,
            Password = Password,
            AccountType = AccountType,
            InitialDeposit = InitialDeposit,
            OccupationId = OccupationId,
            IncomeSourceId = IncomeSourceId,
            BusinessName = BusinessName,
            BusinessCategoryId = BusinessCategoryId,
            MonthlyIncomeRange = MonthlyIncomeRange,
            PurposeId = PurposeId,
            CustomerCategory = CustomerCategory,
            PrimaryPlatformId = PrimaryPlatformId,
            NatureOfWork = NatureOfWork,
            SourceOfFunds = SourceOfFunds,
            ExpectedMonthlyInflow = ExpectedMonthlyInflow,
            ProfileLinks = links,
            AcceptTermsAndPrivacy = AcceptTermsAndPrivacy,
            FreelancerSelfDeclarationAccepted = FreelancerSelfDeclarationAccepted
        };
    }
}
