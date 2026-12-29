using System.ComponentModel.DataAnnotations;

namespace DonationHub.Api.Cors;

public class CorsOptions : IValidatableObject
{
    public const string CorsSection = "Cors";

    [Required]
    [MinLength(1, ErrorMessage = "Cors:AllowedOrigins must contain at least one origin.")]
    public string[] AllowedOrigins { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
        AllowedOrigins
            .Where(origin => !IsValidOrigin(origin))
            .Select(origin => new ValidationResult(
                $"Cors:AllowedOrigins has an invalid origin '{origin}'. Use scheme://host[:port] with no wildcard, path, trailing slash or default port.",
                [nameof(AllowedOrigins)]));

    // Origins are matched as exact strings, so 'https://app.com/' would silently never match.
    private static bool IsValidOrigin(string origin) =>
        Uri.TryCreate(origin, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
        && !origin.Contains('*')
        && string.Equals(uri.GetLeftPart(UriPartial.Authority), origin, StringComparison.OrdinalIgnoreCase);
}
