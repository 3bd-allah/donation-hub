namespace DonationHub.Application.Features.Categories.Queries.GetAll;

public sealed record CategoryDto(
    Guid Id,
    string Name,
    string? Description,
    DateTimeOffset CreatedAt);

public sealed record CategoryForAdminDto(
    Guid Id,
    string NameAr,
    string NameEn,
    string DescriptionAr,
    string DescriptionEn,
    DateTimeOffset CreatedAt);
