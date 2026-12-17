using DonationHub.Application.Abstractions.Persistence;
using DonationHub.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace DonationHub.Infrastructure.Services;

public sealed class ReceiptNumberGenerator(AppDbContext context) : IReceiptNumberGenerator
{
    public async Task<string> NextAsync(DateTimeOffset utcNow, CancellationToken cancellationToken = default)
    {
        var value = new SqlParameter("@value", SqlDbType.BigInt) { Direction = ParameterDirection.Output };

        await context.Database.ExecuteSqlRawAsync(
            $"SET @value = NEXT VALUE FOR [dbo].[{AppDbContext.ReceiptNumberSequenceName}];",
            [value],
            cancellationToken);

        return Format(utcNow.Year, (long)value.Value);
    }

    public static string Format(int year, long sequence)
        => $"DN-{year}-{sequence:D6}";
}
