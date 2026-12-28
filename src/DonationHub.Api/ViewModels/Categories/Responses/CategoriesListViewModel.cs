namespace DonationHub.Api.ViewModels.Categories.Responses;

public sealed record CategoryViewModel(
    Guid Id,
    string Name,
    string? Description);
