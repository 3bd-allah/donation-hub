using DonationHub.Application.Abstractions.Persistence;
using System.ComponentModel.DataAnnotations;

namespace DonationHub.Application.Options;

public sealed class CacheOptions : IValidatableObject
{
    public const string CacheSection = "Cache";

    [Required(ErrorMessage = "{0} is required")]
    [Range(1, 1440, ErrorMessage = "{0} should be between {1} and {2} minutes")]
    public int? AbsoluteMinutes { get; set; }

    [Required(ErrorMessage = "{0} is required")]
    [Range(1, 86400, ErrorMessage = "{0} should be between {1} and {2} seconds")]
    public int? SlidingSeconds { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (AbsoluteMinutes is { } absolute && SlidingSeconds is { } sliding && sliding >= absolute * 60)
            yield return new ValidationResult(
                $"{nameof(SlidingSeconds)} should be less than {nameof(AbsoluteMinutes)}",
                [nameof(SlidingSeconds), nameof(AbsoluteMinutes)]);
    }

    public CacheEntrySettings ToSettings() =>
        new(TimeSpan.FromMinutes(AbsoluteMinutes!.Value), TimeSpan.FromSeconds(SlidingSeconds!.Value));
}
