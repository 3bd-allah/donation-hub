namespace DonationHub.Api.ViewModels.Categories.Responses;


public sealed record CategoryForAdminViewModel(
    Guid Id,
    string NameAr, 
    string NameEn,
    string DescriptionAr, 
    string DescriptionEn);

