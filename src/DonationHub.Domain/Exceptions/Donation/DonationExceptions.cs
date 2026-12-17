namespace DonationHub.Domain.Exceptions.Donation;

public static class DonationExceptions
{
    public static DomainException AmountOutOfRange(decimal min, decimal max)
        => new(
            "Donation.AmountOutOfRange",
            $"Donation amount must be between {min} and {max}.",
            ExceptionType.UnprocessableEntity);

    public static DomainException InvalidState
        => new(
            "Donation.InvalidState",
            "Donation is in a final state and cannot change.",
            ExceptionType.Conflict);

    public static DomainException InvalidReceiptNumber
        => new(
            "Donation.InvalidReceiptNumber",
            "Receipt number is required.",
            ExceptionType.UnprocessableEntity);

    public static DomainException CampaignMismatch
        => new(
            "Donation.CampaignMismatch",
            "Donation does not belong to this campaign.",
            ExceptionType.Conflict);
}
