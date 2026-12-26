using DonationHub.Application.Abstractions.Persistence;
using DonationHub.Application.Features.Campaigns.Common;
using DonationHub.Application.Features.Donations.Commands.MarkSucceeded;
using DonationHub.Application.Features.Donations.Common;
using DonationHub.Domain.Entities;
using DonationHub.Domain.Enums;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace DonationHub.Application.Test.Features.Donations.MarkSucceeded;

public class MarkDonationSucceededCommandHandlerTests
{
    private const string Receipt = "DN-2026-000042";

    private readonly Mock<IBaseRepository<Donation>> _donationRepository = new();
    private readonly Mock<ICampaignRepository> _campaignRepository = new();
    private readonly Mock<IReceiptNumberGenerator> _receiptGenerator = new();
    private readonly Mock<ILogger<MarkDonationSucceededCommandHandler>> _logger = new();

    private readonly DateTimeOffset _now = new(2026, 11, 23, 12, 0, 0, TimeSpan.Zero);
    private readonly FakeTimeProvider _timeProvider;

    public MarkDonationSucceededCommandHandlerTests()
    {
        _timeProvider = new FakeTimeProvider(_now);
        _receiptGenerator
            .Setup(x => x.NextAsync(It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Receipt);
    }

    private MarkDonationSucceededCommandHandler CreateHandler()
        => new(
            _donationRepository.Object,
            _campaignRepository.Object,
            _receiptGenerator.Object,
            _timeProvider,
            _logger.Object,
            Mock.Of<ICacheEvictions>());

    private void SetupDonation(Donation donation)
        => _donationRepository
            .Setup(x => x.GetByIdAsync(donation.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(donation);

    private void SetupAtomicIncrement(Campaign campaign)
    {
        var raised = campaign.RaisedAmount.Amount;
        var sync = new object();

        _campaignRepository
            .Setup(x => x.IncreaseRaisedAmountAsync(campaign.Id, It.IsAny<decimal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid _, decimal amount, CancellationToken _) =>
            {
                lock (sync)
                {
                    raised += amount;
                    DonationTestData.SetRaisedAmount(campaign, raised);
                }
                return 1;
            });

        _campaignRepository
            .Setup(x => x.GetByIdAsync(campaign.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(campaign);
    }

    private void VerifyLogged(LogLevel level, Times times)
        => _logger.Verify(x => x.Log(
                level,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((_, _) => true),
                It.IsAny<Exception?>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            times);

    [Fact]
    public async Task Handle_WhenDonationDoesNotExist_ReturnsDonationNotFound()
    {
        // Arrange
        _donationRepository
            .Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Donation?)null);

        // Act
        var result = await CreateHandler().Handle(new MarkDonationSucceededCommand(Guid.NewGuid()), CancellationToken.None);

        // Assert
        result.Errors.Should().ContainSingle().Which.Should().Be(DonationErrors.NotFound);
        _campaignRepository.Verify(
            x => x.IncreaseRaisedAmountAsync(It.IsAny<Guid>(), It.IsAny<decimal>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_WhenDonationAlreadySucceeded_ReturnsInvalidState_AndDoesNotRaiseAmountTwice()
    {
        // Arrange
        var campaign = DonationTestData.CreateCampaign(_now);
        var donation = DonationTestData.CreateDonation(campaign, Guid.NewGuid(), 25m, _now);
        donation.MarkSucceeded("DN-2026-000001", _now);
        SetupDonation(donation);

        // Act
        var result = await CreateHandler().Handle(new MarkDonationSucceededCommand(donation.Id), CancellationToken.None);

        // Assert
        result.Errors.Should().ContainSingle().Which.Should().Be(DonationErrors.InvalidState);
        donation.ReceiptNumber.Should().Be("DN-2026-000001");
        _receiptGenerator.Verify(x => x.NextAsync(It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()), Times.Never);
        _campaignRepository.Verify(
            x => x.IncreaseRaisedAmountAsync(It.IsAny<Guid>(), It.IsAny<decimal>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_WhenDonationFailed_ReturnsInvalidState()
    {
        // Arrange
        var campaign = DonationTestData.CreateCampaign(_now);
        var donation = DonationTestData.CreateDonation(campaign, Guid.NewGuid(), 25m, _now);
        donation.MarkFailed("expired", _now);
        SetupDonation(donation);

        // Act
        var result = await CreateHandler().Handle(new MarkDonationSucceededCommand(donation.Id), CancellationToken.None);

        // Assert
        result.Errors.Should().ContainSingle().Which.Should().Be(DonationErrors.InvalidState);
        donation.Status.Should().Be(DonationStatus.Failed);
    }

    [Fact]
    public async Task Handle_WhenPending_SetsStatusReceiptNumberAndRaisedAmount()
    {
        // Arrange
        var campaign = DonationTestData.CreateCampaign(_now, goalAmount: 1000m);
        var donation = DonationTestData.CreateDonation(campaign, Guid.NewGuid(), 25m, _now);
        SetupDonation(donation);
        SetupAtomicIncrement(campaign);
        _timeProvider.Advance(TimeSpan.FromMinutes(5));

        // Act
        var result = await CreateHandler().Handle(new MarkDonationSucceededCommand(donation.Id), CancellationToken.None);

        // Assert
        result.Success.Should().BeTrue();

        donation.Status.Should().Be(DonationStatus.Succeeded);
        donation.ReceiptNumber.Should().Be(Receipt);
        donation.CompletedAt.Should().Be(_now.AddMinutes(5));

        _campaignRepository.Verify(
            x => x.IncreaseRaisedAmountAsync(campaign.Id, 25m, It.IsAny<CancellationToken>()),
            Times.Once);
        campaign.RaisedAmount.Amount.Should().Be(25m);
        campaign.Status.Should().Be(CampaignStatus.Active);
    }

    [Fact]
    public async Task Handle_WhenDonationReachesTheGoal_CompletesTheCampaign()
    {
        // Arrange
        var campaign = DonationTestData.CreateCampaign(_now, goalAmount: 100m);
        DonationTestData.SetRaisedAmount(campaign, 80m);
        var donation = DonationTestData.CreateDonation(campaign, Guid.NewGuid(), 20m, _now);
        SetupDonation(donation);
        SetupAtomicIncrement(campaign);

        // Act
        var result = await CreateHandler().Handle(new MarkDonationSucceededCommand(donation.Id), CancellationToken.None);

        // Assert
        result.Success.Should().BeTrue();
        campaign.RaisedAmount.Amount.Should().Be(100m);
        campaign.Status.Should().Be(CampaignStatus.Completed);
    }

    [Fact]
    public async Task Handle_WhenPaymentArrivesAfterCampaignEnded_AcceptsMoney_AndLogsWarning()
    {
        // Arrange
        var campaign = DonationTestData.CreateCampaign(_now, goalAmount: 1000m, endDate: _now.AddDays(1));
        var donation = DonationTestData.CreateDonation(campaign, Guid.NewGuid(), 50m, _now);
        SetupDonation(donation);
        SetupAtomicIncrement(campaign);
        _timeProvider.Advance(TimeSpan.FromDays(2));

        // Act
        var result = await CreateHandler().Handle(new MarkDonationSucceededCommand(donation.Id), CancellationToken.None);

        // Assert
        result.Success.Should().BeTrue();
        donation.Status.Should().Be(DonationStatus.Succeeded);
        campaign.RaisedAmount.Amount.Should().Be(50m);
        VerifyLogged(LogLevel.Warning, Times.Once());
    }

    [Fact]
    public async Task Handle_WhenPaymentArrivesAfterCampaignExpired_KeepsExpiredStatus()
    {
        // Arrange
        var campaign = DonationTestData.CreateCampaign(_now, goalAmount: 100m);
        var donation = DonationTestData.CreateDonation(campaign, Guid.NewGuid(), 100m, _now);
        campaign.UpdateStatus(CampaignStatus.Expired);
        SetupDonation(donation);
        SetupAtomicIncrement(campaign);

        // Act
        var result = await CreateHandler().Handle(new MarkDonationSucceededCommand(donation.Id), CancellationToken.None);

        // Assert
        result.Success.Should().BeTrue();
        campaign.RaisedAmount.Amount.Should().Be(100m);
        campaign.Status.Should().Be(CampaignStatus.Expired);
        VerifyLogged(LogLevel.Warning, Times.Once());
    }

    [Fact]
    public async Task Handle_WhenCampaignRowIsMissing_ReturnsCampaignNotFound()
    {
        // Arrange
        var campaign = DonationTestData.CreateCampaign(_now);
        var donation = DonationTestData.CreateDonation(campaign, Guid.NewGuid(), 25m, _now);
        SetupDonation(donation);
        _campaignRepository
            .Setup(x => x.IncreaseRaisedAmountAsync(It.IsAny<Guid>(), It.IsAny<decimal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        // Act
        var result = await CreateHandler().Handle(new MarkDonationSucceededCommand(donation.Id), CancellationToken.None);

        // Assert
        result.Success.Should().BeFalse();
        result.Errors.Should().ContainSingle().Which.Should().Be(CampaignErrors.NotFound);
    }

    [Fact]
    public async Task Handle_TwoConcurrentSuccessFlows_AreBothCounted_WithDifferentReceipts()
    {
        // Arrange
        var campaign = DonationTestData.CreateCampaign(_now, goalAmount: 1000m);
        var first = DonationTestData.CreateDonation(campaign, Guid.NewGuid(), 10m, _now);
        var second = DonationTestData.CreateDonation(campaign, Guid.NewGuid(), 15m, _now);
        SetupDonation(first);
        SetupDonation(second);
        SetupAtomicIncrement(campaign);

        long sequence = 41;
        _receiptGenerator
            .Setup(x => x.NextAsync(It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => $"DN-2026-{Interlocked.Increment(ref sequence):D6}");

        // Act
        var results = await Task.WhenAll(
            Task.Run(() => CreateHandler().Handle(new MarkDonationSucceededCommand(first.Id), CancellationToken.None)),
            Task.Run(() => CreateHandler().Handle(new MarkDonationSucceededCommand(second.Id), CancellationToken.None)));

        // Assert
        results.Should().OnlyContain(r => r.Success);
        campaign.RaisedAmount.Amount.Should().Be(25m);
        first.ReceiptNumber.Should().NotBe(second.ReceiptNumber);
        new[] { first.ReceiptNumber, second.ReceiptNumber }
            .Should().BeEquivalentTo(["DN-2026-000042", "DN-2026-000043"]);
        _campaignRepository.Verify(
            x => x.IncreaseRaisedAmountAsync(campaign.Id, It.IsAny<decimal>(), It.IsAny<CancellationToken>()),
            Times.Exactly(2));
        _campaignRepository.Verify(x => x.Update(It.IsAny<Campaign>()), Times.Never);
    }
}
