using DonationHub.Domain.Constants;
using System.ComponentModel.DataAnnotations;

namespace DonationHub.Infrastructure.Options;

// Development only. The passwords come from user-secrets.
public sealed class SeedTestUsersOptions
{
    public const string SeedTestUsersSection = "SeedTestUsers";

    [Required, EmailAddress(ErrorMessage = "SeedTestUsers:DonorEmail must be a valid email address.")]
    public string DonorEmail { get; set; } = string.Empty;

    [Required(ErrorMessage = "SeedTestUsers:DonorPassword must be configured.")]
    [MinLength(WebApplicationConstants.PasswordMinimumLength)]
    public string DonorPassword { get; set; } = string.Empty;

    [Required, EmailAddress(ErrorMessage = "SeedTestUsers:CampaignManagerEmail must be a valid email address.")]
    public string CampaignManagerEmail { get; set; } = string.Empty;

    [Required(ErrorMessage = "SeedTestUsers:CampaignManagerPassword must be configured.")]
    [MinLength(WebApplicationConstants.PasswordMinimumLength)]
    public string CampaignManagerPassword { get; set; } = string.Empty;
}
