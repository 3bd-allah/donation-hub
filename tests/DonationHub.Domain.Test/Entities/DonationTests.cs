using DonationHub.Domain.Entities;
using DonationHub.Domain.Enums;
using DonationHub.Domain.Exceptions;
using DonationHub.Domain.ValueObjects;
using FluentAssertions;
using Microsoft.Extensions.Time.Testing;

namespace DonationHub.Domain.Test.Entities;

public class DonationTests
{
    private const decimal MinAmount = 1.00m;
    private const decimal MaxAmount = 10_000.00m;
    private const string ReceiptNumber = "DN-2026-000042";

    private static readonly DateTimeOffset Now =
        new(2026, 11, 23, 12, 0, 0, TimeSpan.Zero);

    private readonly FakeTimeProvider _timeProvider = new(Now);

    private static readonly Guid DonorUserId = Guid.NewGuid();

    private static Campaign CreateCampaign(
        decimal goalAmount = 1000m,
        DateTimeOffset? endDate = null,
        string currency = "USD")
    {
        return Campaign.Create(
            titleAr: "حملة تبرعات",
            titleEn: "Donation Campaign",
            descriptionAr: "وصف الحملة",
            descriptionEn: "Campaign description",
            goalAmount: new Money(goalAmount, currency),
            endDate: endDate ?? Now.AddDays(10),
            categoryId: Guid.NewGuid(),
            bannerFileName: null,
            createdByUserId: Guid.NewGuid(),
            utcNow: Now);
    }

    private Donation CreateDonation(
        Campaign? campaign = null,
        decimal amount = 25m,
        string currency = "USD")
    {
        return Donation.Create(
            campaign ?? CreateCampaign(),
            DonorUserId,
            new Money(amount, currency),
            MinAmount,
            MaxAmount,
            _timeProvider.GetUtcNow());
    }

    private static DomainException GetDomainException(Action action)
        => action.Should().Throw<DomainException>().Which;

    [Fact]
    public void Create_ShouldStartAsPending_WithNoReceipt()
    {
        // Arrange
        var campaign = CreateCampaign();

        // Act
        var donation = CreateDonation(campaign, amount: 25m);

        // Assert
        donation.Status.Should().Be(DonationStatus.Pending);
        donation.CampaignId.Should().Be(campaign.Id);
        donation.DonorUserId.Should().Be(DonorUserId);
        donation.Amount.Amount.Should().Be(25m);
        donation.CreatedAt.Should().Be(Now);
        donation.CompletedAt.Should().BeNull();
        donation.ReceiptNumber.Should().BeNull();
    }

    [Fact]
    public void Create_ShouldNotChangeCampaignRaisedAmount()
    {
        var campaign = CreateCampaign();

        CreateDonation(campaign, amount: 500m);

        campaign.RaisedAmount.Amount.Should().Be(0m);
    }

    [Theory]
    [InlineData(0.99)]
    [InlineData(0)]
    [InlineData(10000.01)]
    [InlineData(50000)]
    public void Create_ShouldThrowAmountOutOfRange_WhenAmountIsOutsideRange(decimal amount)
    {
        // Act
        Action act = () => CreateDonation(amount: amount);

        // Assert
        var exception = GetDomainException(act);
        exception.Code.Should().Be("Donation.AmountOutOfRange");
        exception.ExceptionType.Should().Be(ExceptionType.UnprocessableEntity);
    }

    [Theory]
    [InlineData(1.00)]
    [InlineData(10000.00)]
    public void Create_ShouldAcceptBoundaryAmounts(decimal amount)
    {
        // Act
        var donation = CreateDonation(amount: amount);

        // Assert
        donation.Amount.Amount.Should().Be(amount);
    }

    [Theory]
    [InlineData(1, 1, 10000, true)]
    [InlineData(10000, 1, 10000, true)]
    [InlineData(0.99, 1, 10000, false)]
    [InlineData(10000.01, 1, 10000, false)]
    public void IsAmountInRange_ShouldTreatBoundsAsInclusive(decimal amount, decimal min, decimal max, bool expected)
    {
        Donation.IsAmountInRange(amount, min, max).Should().Be(expected);
    }

    [Theory]
    [InlineData(CampaignStatus.Completed)]
    [InlineData(CampaignStatus.Expired)]
    public void Create_ShouldThrowCampaignNotActive_WhenCampaignIsInFinalState(CampaignStatus status)
    {
        // Arrange
        var campaign = CreateCampaign();
        campaign.UpdateStatus(status);

        // Act
        Action act = () => CreateDonation(campaign);

        // Assert
        var exception = GetDomainException(act);
        exception.Code.Should().Be("Campaign.NotActive");
        exception.ExceptionType.Should().Be(ExceptionType.Conflict);
    }

    [Fact]
    public void Create_ShouldThrowCampaignNotActive_WhenEndDateHasPassed()
    {
        // Arrange
        var campaign = CreateCampaign(endDate: Now.AddDays(1));
        _timeProvider.Advance(TimeSpan.FromDays(2));

        // Act
        Action act = () => CreateDonation(campaign);

        // Assert
        var exception = GetDomainException(act);
        exception.Code.Should().Be("Campaign.NotActive");
    }

    [Fact]
    public void Create_ShouldThrowCampaignNotActive_WhenNowEqualsEndDate()
    {
        // Arrange
        var campaign = CreateCampaign(endDate: Now.AddDays(1));
        _timeProvider.Advance(TimeSpan.FromDays(1));

        // Act
        Action act = () => CreateDonation(campaign);

        // Assert
        GetDomainException(act).Code.Should().Be("Campaign.NotActive");
    }

    [Fact]
    public void Create_ShouldThrow_WhenCurrencyDiffersFromCampaign()
    {
        // Arrange
        var campaign = CreateCampaign(currency: "USD");

        // Act
        Action act = () => CreateDonation(campaign, currency: "EGP");

        // Assert
        GetDomainException(act).Code.Should().Be("Money.InvalidCurrency");
    }

    [Fact]
    public void MarkSucceeded_ShouldSetStatusCompletedAtAndReceiptNumber()
    {
        // Arrange
        var donation = CreateDonation();
        var completedAt = Now.AddMinutes(5);

        // Act
        donation.MarkSucceeded(ReceiptNumber, completedAt);

        // Assert
        donation.Status.Should().Be(DonationStatus.Succeeded);
        donation.CompletedAt.Should().Be(completedAt);
        donation.ReceiptNumber.Should().Be(ReceiptNumber);
        donation.CanChangeStatus().Should().BeFalse();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void MarkSucceeded_ShouldThrow_WhenReceiptNumberIsEmpty(string receiptNumber)
    {
        // Arrange
        var donation = CreateDonation();

        // Act
        Action act = () => donation.MarkSucceeded(receiptNumber, Now);

        // Assert
        GetDomainException(act).Code.Should().Be("Donation.InvalidReceiptNumber");
        donation.Status.Should().Be(DonationStatus.Pending);
    }

    [Fact]
    public void MarkFailed_ShouldSetStatusAndReason_WhenPending()
    {
        // Arrange
        var donation = CreateDonation();

        // Act
        donation.MarkFailed("Payment timeout", Now);

        // Assert
        donation.Status.Should().Be(DonationStatus.Failed);
        donation.FailureReason.Should().Be("Payment timeout");
        donation.ReceiptNumber.Should().BeNull();
    }

    [Fact]
    public void MarkSucceeded_ShouldThrowInvalidState_WhenAlreadySucceeded()
    {
        // Arrange
        var donation = CreateDonation();
        donation.MarkSucceeded(ReceiptNumber, Now);

        // Act
        Action act = () => donation.MarkSucceeded("DN-2026-000043", Now);

        // Assert
        var exception = GetDomainException(act);
        exception.Code.Should().Be("Donation.InvalidState");
        exception.ExceptionType.Should().Be(ExceptionType.Conflict);
        donation.ReceiptNumber.Should().Be(ReceiptNumber);
    }

    [Fact]
    public void MarkSucceeded_ShouldThrowInvalidState_WhenFailed()
    {
        // Arrange
        var donation = CreateDonation();
        donation.MarkFailed("Payment failed", Now);

        // Act
        Action act = () => donation.MarkSucceeded(ReceiptNumber, Now);

        // Assert
        GetDomainException(act).Code.Should().Be("Donation.InvalidState");
        donation.Status.Should().Be(DonationStatus.Failed);
    }

    [Fact]
    public void MarkFailed_ShouldThrowInvalidState_WhenSucceeded()
    {
        // Arrange
        var donation = CreateDonation();
        donation.MarkSucceeded(ReceiptNumber, Now);

        // Act
        Action act = () => donation.MarkFailed("too late", Now);

        // Assert
        GetDomainException(act).Code.Should().Be("Donation.InvalidState");
        donation.Status.Should().Be(DonationStatus.Succeeded);
    }

    [Fact]
    public void MarkFailed_ShouldThrowInvalidState_WhenAlreadyFailed()
    {
        // Arrange
        var donation = CreateDonation();
        donation.MarkFailed("first", Now);

        // Act
        Action act = () => donation.MarkFailed("second", Now);

        // Assert
        GetDomainException(act).Code.Should().Be("Donation.InvalidState");
        donation.FailureReason.Should().Be("first");
    }
}
