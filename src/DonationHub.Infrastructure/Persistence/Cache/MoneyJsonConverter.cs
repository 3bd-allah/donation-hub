using DonationHub.Domain.ValueObjects;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DonationHub.Infrastructure.Persistence.Cache;

internal sealed class MoneyJsonConverter : JsonConverter<Money>
{
    public override Money Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var document = JsonDocument.ParseValue(ref reader);
        var root = document.RootElement;

        return new Money(
            root.GetProperty(nameof(Money.Amount)).GetDecimal(),
            root.GetProperty(nameof(Money.Currency)).GetString()!);
    }

    public override void Write(Utf8JsonWriter writer, Money value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        writer.WriteNumber(nameof(Money.Amount), value.Amount);
        writer.WriteString(nameof(Money.Currency), value.Currency.ToString());
        writer.WriteEndObject();
    }
}
