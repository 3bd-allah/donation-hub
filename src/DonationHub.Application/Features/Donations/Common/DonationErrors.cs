using DonationHub.Application.Shared.ResultPattern;

namespace DonationHub.Application.Features.Donations.Common;

public sealed class DonationErrors
{
    public static Error NotFound =>
        new("Donation.NotFound", "Donation ID not found.", ErrorType.NotFound);

    public static Error AmountOutOfRange =>
        new("Donation.AmountOutOfRange", "Donation amount is out of range.", ErrorType.UnprocessableEntity);

    public static Error InvalidState =>
        new("Donation.InvalidState", "Donation is not pending and cannot change.", ErrorType.Conflict);
}
