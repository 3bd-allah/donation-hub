using System.ComponentModel.DataAnnotations;

namespace DonationHub.Api.RateLimiting;

public class RateLimitOptions
{
    public const string RateLimitSection = "RateLimit";

    [Range(1, 10000, ErrorMessage = "{0} should be between {1} and {2} requests per minute")]
    public int Global { get; set; }

    [Range(1, 10000, ErrorMessage = "{0} should be between {1} and {2} requests per minute")]
    public int AuthMaxRequests { get; set; }

    [Range(1, 10000, ErrorMessage = "{0} should be between {1} and {2} requests per minute")]
    public int DonationsMaxRequests { get; set; }
}
