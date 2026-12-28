using DonationHub.Application.Abstractions.Authorization;
using DonationHub.Application.Abstractions.Persistence;
using DonationHub.Application.Features.Donations.Common;
using DonationHub.Application.Features.Donations.Queries.GetById;
using DonationHub.Domain.Entities;
using DonationHub.Domain.Enums;
using FluentAssertions;
using Moq;
using System.Linq.Expressions;

namespace DonationHub.Application.Test.Features.Donations.GetById;

public class GetDonationByIdQueryHandlerTests
{
    private readonly Mock<IBaseRepository<Donation>> _donationRepository = new();
    private readonly Mock<IBaseRepository<Campaign>> _campaignRepository = new();
    private readonly Mock<IDonationAuthorizationService> _authorization = new();

    private readonly DateTimeOffset _now = new(2026, 11, 23, 12, 0, 0, TimeSpan.Zero);
    private readonly Guid _ownerId = Guid.NewGuid();

    private GetDonationByIdQueryHandler CreateHandler()
        => new(_donationRepository.Object, _campaignRepository.Object, _authorization.Object);

    private Donation SetupExistingDonation()
    {
        var campaign = DonationTestData.CreateCampaign(_now);
        var donation = DonationTestData.CreateDonation(campaign, _ownerId, 25m, _now);

        _donationRepository
            .Setup(x => x.GetByIdAsync(donation.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(donation);

        _campaignRepository
            .Setup(x => x.FirstOrDefaultAsync(
                It.IsAny<Expression<Func<Campaign, bool>>>(),
                It.IsAny<Expression<Func<Campaign, string>>>(),
                It.IsAny<CancellationToken>(),
                It.IsAny<bool>(),
                It.IsAny<bool>()))
            .ReturnsAsync("Donation Campaign");

        return donation;
    }

    [Fact]
    public async Task Handle_WhenOwnerAsksForOwnDonation_ReturnsIt()
    {
        // Arrange
        var donation = SetupExistingDonation();
        _authorization.Setup(x => x.CanAccessAsync(donation)).ReturnsAsync(true);

        // Act
        var result = await CreateHandler().Handle(new GetDonationByIdQuery(donation.Id, PreferredLanguage.en), CancellationToken.None);

        // Assert
        result.Success.Should().BeTrue();
        result.Data.Id.Should().Be(donation.Id);
        result.Data.DonorUserId.Should().Be(_ownerId);
        result.Data.Amount.Should().Be(25m);
        result.Data.Status.Should().Be(DonationStatus.Pending);
        result.Data.CampaignTitle.Should().Be("Donation Campaign");
    }

    [Fact]
    public async Task Handle_WhenAnotherUserAsksForTheDonation_ReturnsDonationNotFound()
    {
        // Arrange
        var donation = SetupExistingDonation();
        _authorization.Setup(x => x.CanAccessAsync(donation)).ReturnsAsync(false);

        // Act
        var result = await CreateHandler().Handle(new GetDonationByIdQuery(donation.Id, PreferredLanguage.en), CancellationToken.None);

        // Assert
        result.Success.Should().BeFalse();
        result.Errors.Should().ContainSingle().Which.Should().Be(DonationErrors.NotFound);
    }

    [Fact]
    public async Task Handle_WhenDonationDoesNotExist_ReturnsTheSameNotFound()
    {
        // Arrange
        _donationRepository
            .Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Donation?)null);

        // Act
        var result = await CreateHandler().Handle(new GetDonationByIdQuery(Guid.NewGuid(), PreferredLanguage.en), CancellationToken.None);

        // Assert
        result.Errors.Should().ContainSingle().Which.Should().Be(DonationErrors.NotFound);
        _authorization.Verify(x => x.CanAccessAsync(It.IsAny<Donation>()), Times.Never);
    }
}
