using DonationHub.Domain.Entities;
using DonationHub.Domain.ValueObjects;

namespace DonationHub.Application.Test.Features.Donations;

internal static class DonationTestData
{
    public const decimal MinAmount = 1.00m;
    public const decimal MaxAmount = 10_000.00m;

    public static Campaign CreateCampaign(
        DateTimeOffset now,
        decimal goalAmount = 1000m,
        DateTimeOffset? endDate = null,
        Guid? createdByUserId = null)
        => Campaign.Create(
            titleAr: "حملة تبرعات",
            titleEn: "Donation Campaign",
            descriptionAr: "وصف الحملة",
            descriptionEn: "Campaign description",
            goalAmount: new Money(goalAmount, "USD"),
            endDate: endDate ?? now.AddDays(30),
            categoryId: Guid.NewGuid(),
            bannerFileName: null,
            createdByUserId: createdByUserId ?? Guid.NewGuid(),
            utcNow: now);

    public static Donation CreateDonation(Campaign campaign, Guid donorUserId, decimal amount, DateTimeOffset now)
        => Donation.Create(campaign, donorUserId, new Money(amount, "USD"), MinAmount, MaxAmount, now);

    public static void SetRaisedAmount(Campaign campaign, decimal raisedAmount)
        => typeof(Campaign).GetProperty(nameof(Campaign.RaisedAmount))!
            .SetValue(campaign, new Money(raisedAmount, "USD"));
}
