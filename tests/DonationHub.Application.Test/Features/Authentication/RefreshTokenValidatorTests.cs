using DonationHub.Application.Features.Authentication.Logout;
using DonationHub.Application.Features.RefreshTokens.Orchestrators.Refresh;
using DonationHub.Application.Test.Localization;
using FluentAssertions;

namespace DonationHub.Application.Test.Features.Authentication;

public sealed class RefreshTokenValidatorTests
{
    private readonly RotateRefreshTokenOrchestratorValidator _refreshValidator = new(TestLocalizer.Create());
    private readonly LogoutOrchestratorValidator _logoutValidator = new(TestLocalizer.Create());

    [Fact]
    public void Validate_WhenTokenIsBase64_Succeeds()
    {
        var token = Convert.ToBase64String(new byte[64]);

        _refreshValidator.Validate(new RotateRefreshTokenOrchestrator(token)).IsValid.Should().BeTrue();
        _logoutValidator.Validate(new LogoutOrchestrator(token)).IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("%%%")]
    [InlineData("abc")]
    public void Validate_WhenTokenIsMissingOrNotBase64_FailsWithOneError(string? token)
    {
        _refreshValidator.Validate(new RotateRefreshTokenOrchestrator(token!)).Errors.Should().ContainSingle();
        _logoutValidator.Validate(new LogoutOrchestrator(token!)).Errors.Should().ContainSingle();
    }
}
