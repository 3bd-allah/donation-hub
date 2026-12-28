using DonationHub.Application.Resources;
using DonationHub.Application.Shared.ResultPattern;
using DonationHub.Domain.Exceptions;
using FluentAssertions;
using Microsoft.Extensions.Localization;
using System.Globalization;
using System.Reflection;

namespace DonationHub.Application.Test.Localization;

public sealed class SharedResourceTests
{
    private readonly IStringLocalizer<SharedResource> _localizer = TestLocalizer.Create();

    public static TheoryData<string> Keys() =>
        [.. MessageKeyConstants().Concat(ErrorCodes()).Concat(DomainExceptionCodes()).Distinct()];

    [Theory]
    [MemberData(nameof(Keys))]
    public void EveryKey_HasEnglishAndArabicText(string key)
    {
        var english = Text(key, "en");
        var arabic = Text(key, "ar");

        english.ResourceNotFound.Should().BeFalse();
        arabic.Value.Should().NotBe(english.Value).And.MatchRegex(@"\p{IsArabic}");
    }

    [Fact]
    public void Text_WhenCultureIsNotSupported_FallsBackToEnglish()
    {
        Text("Campaign.NotFound", "fr").Value.Should().Be("Campaign not found.");
    }

    private LocalizedString Text(string key, string culture)
    {
        var previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = new CultureInfo(culture);
        try
        {
            return _localizer[key];
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    private static IEnumerable<string> MessageKeyConstants() =>
        typeof(MessageKeys).GetNestedTypes()
            .SelectMany(type => type.GetFields())
            .Select(field => (string)field.GetRawConstantValue()!);

    private static IEnumerable<string> ErrorCodes() =>
        StaticProperties<Error>(typeof(Error).Assembly).Select(error => error.Code);

    private static IEnumerable<string> DomainExceptionCodes() =>
        StaticProperties<DomainException>(typeof(DomainException).Assembly)
            .Select(exception => exception.Code)
            // Created by methods with parameters, so reflection over properties does not find them.
            .Concat(["Campaign.EndDate", "Category.Validation", "Donation.AmountOutOfRange", "Money.InvalidCurrency"]);

    private static IEnumerable<T> StaticProperties<T>(Assembly assembly) =>
        assembly.GetTypes()
            .SelectMany(type => type.GetProperties(BindingFlags.Public | BindingFlags.Static))
            .Where(property => property.PropertyType == typeof(T))
            .Select(property => (T)property.GetValue(null)!);
}
