using DonationHub.Application.Features.Donations.Commands.Create;
using DonationHub.Application.Test.Localization;
using FluentAssertions;

namespace DonationHub.Application.Test.Features.Donations.Create;

public class CreateDonationCommandValidatorTests
{
    private readonly CreateDonationCommandValidator _validator = new(TestLocalizer.Create());

    [Fact]
    public async Task Validate_WhenCampaignIdIsEmpty_Fails()
    {
        var result = await _validator.ValidateAsync(new CreateDonationCommand(Guid.Empty, 25m));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateDonationCommand.CampaignId));
    }

    [Fact]
    public async Task Validate_WhenAmountHasMoreThanTwoDecimals_Fails()
    {
        var result = await _validator.ValidateAsync(new CreateDonationCommand(Guid.NewGuid(), 10.555m));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateDonationCommand.Amount));
    }

    [Theory]
    [InlineData(25.00)]
    [InlineData(0.5)]
    [InlineData(50000)]
    public async Task Validate_DoesNotCheckTheAllowedRange(decimal amount)
    {
        var result = await _validator.ValidateAsync(new CreateDonationCommand(Guid.NewGuid(), amount));

        result.IsValid.Should().BeTrue();
    }
}
