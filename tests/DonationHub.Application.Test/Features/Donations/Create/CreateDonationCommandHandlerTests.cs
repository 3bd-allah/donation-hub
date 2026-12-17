using DonationHub.Application.Abstractions.Authentication;
using DonationHub.Application.Abstractions.Persistence;
using DonationHub.Application.Behaviors;
using DonationHub.Application.Features.Campaigns.Common;
using DonationHub.Application.Features.Donations.Commands.Create;
using DonationHub.Application.Features.Donations.Common;
using DonationHub.Application.Options;
using DonationHub.Application.Shared.ResultPattern;
using DonationHub.Domain.Entities;
using DonationHub.Domain.Enums;
using FluentAssertions;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace DonationHub.Application.Test.Features.Donations.Create;

public class CreateDonationCommandHandlerTests
{
    private readonly Mock<IBaseRepository<Campaign>> _campaignRepository = new();
    private readonly Mock<IBaseRepository<Donation>> _donationRepository = new();
    private readonly Mock<ICurrentUser> _currentUser = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<ITransactionContext> _transactionContext = new();

    private readonly DateTimeOffset _now = new(2026, 11, 23, 12, 0, 0, TimeSpan.Zero);
    private readonly FakeTimeProvider _timeProvider;
    private readonly Guid _donorId = Guid.NewGuid();

    public CreateDonationCommandHandlerTests()
    {
        _timeProvider = new FakeTimeProvider(_now);
        _currentUser.Setup(x => x.UserId).Returns(_donorId);
        _transactionContext.SetupProperty(x => x.HasTransactionContext, false);
        _unitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
    }

    private CreateDonationCommandHandler CreateHandler()
        => new(
            _campaignRepository.Object,
            _donationRepository.Object,
            _currentUser.Object,
            Microsoft.Extensions.Options.Options.Create(new DonationOptions
            {
                MinAmount = DonationTestData.MinAmount,
                MaxAmount = DonationTestData.MaxAmount,
                PendingTimeoutMinutes = 30,
                DefaultCurrency = "USD"
            }),
            _timeProvider);

    private void SetupCampaign(Campaign? campaign)
        => _campaignRepository
            .Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(campaign);

    private Task<RequestResponse<Guid>> RunThroughSaveBehavior(CreateDonationCommand command)
    {
        var behavior = new SaveChangesBehavior<CreateDonationCommand, RequestResponse<Guid>>(
            _unitOfWork.Object,
            _transactionContext.Object);

        var handler = CreateHandler();
        return behavior.Handle(command, ct => handler.Handle(command, ct), CancellationToken.None);
    }

    [Fact]
    public async Task Handle_WhenCampaignDoesNotExist_ReturnsCampaignNotFound()
    {
        // Arrange
        SetupCampaign(null);
        var command = new CreateDonationCommand(Guid.NewGuid(), 25m);

        // Act
        var result = await RunThroughSaveBehavior(command);

        // Assert
        result.Success.Should().BeFalse();
        result.Errors.Should().ContainSingle().Which.Should().Be(CampaignErrors.NotFound);
        _donationRepository.Verify(x => x.Add(It.IsAny<Donation>()), Times.Never);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(CampaignStatus.Completed)]
    [InlineData(CampaignStatus.Expired)]
    public async Task Handle_WhenCampaignIsNotActive_ReturnsCampaignNotActive(CampaignStatus status)
    {
        // Arrange
        var campaign = DonationTestData.CreateCampaign(_now);
        campaign.UpdateStatus(status);
        SetupCampaign(campaign);

        // Act
        var result = await RunThroughSaveBehavior(new CreateDonationCommand(campaign.Id, 25m));

        // Assert
        result.Errors.Should().ContainSingle().Which.Should().Be(CampaignErrors.NotActive);
        _donationRepository.Verify(x => x.Add(It.IsAny<Donation>()), Times.Never);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenCampaignEndDateHasPassed_ReturnsCampaignNotActive()
    {
        // Arrange
        var campaign = DonationTestData.CreateCampaign(_now, endDate: _now.AddDays(1));
        SetupCampaign(campaign);
        _timeProvider.Advance(TimeSpan.FromDays(2));

        // Act
        var result = await RunThroughSaveBehavior(new CreateDonationCommand(campaign.Id, 25m));

        // Assert
        result.Errors.Should().ContainSingle().Which.Should().Be(CampaignErrors.NotActive);
        _donationRepository.Verify(x => x.Add(It.IsAny<Donation>()), Times.Never);
    }

    [Theory]
    [InlineData(0.99)]
    [InlineData(10000.01)]
    public async Task Handle_WhenAmountIsOutOfRange_ReturnsAmountOutOfRange(decimal amount)
    {
        // Arrange
        var campaign = DonationTestData.CreateCampaign(_now);
        SetupCampaign(campaign);

        // Act
        var result = await RunThroughSaveBehavior(new CreateDonationCommand(campaign.Id, amount));

        // Assert
        result.Errors.Should().ContainSingle().Which.Should().Be(DonationErrors.AmountOutOfRange);
        _donationRepository.Verify(x => x.Add(It.IsAny<Donation>()), Times.Never);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(1.00)]
    [InlineData(25.00)]
    [InlineData(10000.00)]
    public async Task Handle_WhenValid_AddsPendingDonation_AndSavesOnce(decimal amount)
    {
        // Arrange
        var campaign = DonationTestData.CreateCampaign(_now);
        SetupCampaign(campaign);

        Donation? added = null;
        _donationRepository
            .Setup(x => x.Add(It.IsAny<Donation>()))
            .Callback<Donation>(d => added = d);

        // Act
        var result = await RunThroughSaveBehavior(new CreateDonationCommand(campaign.Id, amount));

        // Assert
        result.Success.Should().BeTrue();

        added.Should().NotBeNull();
        added!.Status.Should().Be(DonationStatus.Pending);
        added.CampaignId.Should().Be(campaign.Id);
        added.DonorUserId.Should().Be(_donorId);
        added.Amount.Amount.Should().Be(amount);

        result.Data.Should().Be(added.Id);
        added.CreatedAt.Should().Be(_now);

        _donationRepository.Verify(x => x.Add(It.IsAny<Donation>()), Times.Once);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);

        campaign.RaisedAmount.Amount.Should().Be(0m);
    }
}
