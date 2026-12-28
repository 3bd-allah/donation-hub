using DonationHub.Application.Features.Authentication.Register;
using FluentAssertions;
using System.Globalization;

namespace DonationHub.Application.Test.Localization;

public sealed class LocalizedValidationTests
{
    // One validator instance for both languages: the text must be chosen on each call, not in the constructor.
    private readonly RegisterOrchestratorValidator _validator = new(TestLocalizer.Create());

    [Fact]
    public void Validate_UsesTheCurrentCultureAndFillsPlaceholders()
    {
        PasswordError("en").Should().Be("Password must be at least 8 characters long.");
        PasswordError("ar").Should().Be("يجب ألا يقل طول كلمة المرور عن 8 أحرف.");
    }

    private string PasswordError(string culture)
    {
        var previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = new CultureInfo(culture);
        try
        {
            var command = new RegisterOrchestrator("test@gmail.com", "Test User", "Te1!", "Te1!");
            return _validator.Validate(command).Errors.Single().ErrorMessage;
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }
}
