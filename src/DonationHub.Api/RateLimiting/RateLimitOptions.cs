using System.ComponentModel.DataAnnotations;

namespace DonationHub.Api.RateLimiting;

public class RateLimitOptions
{
    public const string RateLimitSection = "RateLimit";

    [Required]
    public int Global { get; set; }

    [Required]
    public int AuthMaxRequests { get; set; }

    [Required]  
    public int DonationsMaxRequests { get; set; }
}
