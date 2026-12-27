using System.ComponentModel.DataAnnotations;
using System.Runtime.InteropServices;

namespace DonationHub.Infrastructure.Options;

public class ConnectionStringsOptions
{
    public const string ConnectionStringSettings = "ConnectionStrings";
    public const string SqlServerConnectionString = "DefaultConnection";
    public const string RedisConnectionString = "Redis";

    [Required]
    public string DefaultConnection { get; set; } = null!;
}

