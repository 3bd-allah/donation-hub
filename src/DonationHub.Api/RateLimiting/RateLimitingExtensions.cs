using DonationHub.Application.Resources;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Threading.RateLimiting;

namespace DonationHub.Api.RateLimiting;

public static class RateLimitingExtensions
{
    public static IServiceCollection AddApiRateLimiting(this IServiceCollection services)
    {
        services.AddOptions<RateLimitOptions>()
            .BindConfiguration(RateLimitOptions.RateLimitSection)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddRateLimiter();

        services.AddOptions<RateLimiterOptions>()
            .Configure<IOptions<RateLimitOptions>>((options, limits) =>
            {
                var rateLimitOptions = limits.Value;

                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.OnRejected = WriteRejectionAsync;

                // Global
                options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                {
                    return RateLimitPartition.GetFixedWindowLimiter(
                        context.Connection.RemoteIpAddress?.ToString() ?? "unknow",
                        _ =>
                        {
                            return new FixedWindowRateLimiterOptions()
                            {
                                PermitLimit = rateLimitOptions.Global,
                                Window = TimeSpan.FromMinutes(1)
                            };
                        });
                });

                // Authentication
                options.AddPolicy(RateLimitingPolicyNames.Authentication, context =>
                {
                    return RateLimitPartition.GetSlidingWindowLimiter(
                        context.Connection.RemoteIpAddress?.ToString() ?? "anonymus",
                        _ =>
                        {
                            return new SlidingWindowRateLimiterOptions()
                            {
                                PermitLimit = rateLimitOptions.AuthMaxRequests,
                                Window = TimeSpan.FromMinutes(1),
                                SegmentsPerWindow = 6
                            };
                        });
                });

                // Donations
                options.AddPolicy(RateLimitingPolicyNames.Donations, context =>
                {
                    var userId = context.User.FindFirstValue(JwtRegisteredClaimNames.Sub);
                    return RateLimitPartition.GetFixedWindowLimiter(
                        userId ?? "anonymus",
                        _ =>
                        {
                            return new FixedWindowRateLimiterOptions()
                            {
                                PermitLimit = rateLimitOptions.DonationsMaxRequests,
                                Window = TimeSpan.FromMinutes(1),
                                QueueLimit = 5,
                                QueueProcessingOrder = QueueProcessingOrder.OldestFirst
                            };
                        });
                });
            });

        return services;
    }

    private static async ValueTask WriteRejectionAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var httpContext = context.HttpContext;

        // The sliding window limiter gives no RetryAfter, so fall back to the full window.
        var wait = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter)
            ? retryAfter
            : TimeSpan.FromMinutes(1);

        httpContext.Response.Headers.RetryAfter =
            ((int)Math.Ceiling(wait.TotalSeconds)).ToString(NumberFormatInfo.InvariantInfo);

        var localizer = httpContext.RequestServices
            .GetRequiredService<IStringLocalizer<SharedResource>>();

        var problem = new ProblemDetails
        {
            Type = "https://datatracker.ietf.org/doc/html/rfc6585#section-4",
            Title = localizer[MessageKeys.Common.RateLimited],
            Status = StatusCodes.Status429TooManyRequests,
            Detail = localizer[MessageKeys.Common.RateLimitedDetail],
            Instance = httpContext.Request.Path
        };
        problem.Extensions["traceId"] = httpContext.TraceIdentifier;
        problem.Extensions["code"] = "Common.RateLimited";

        await httpContext.Response.WriteAsJsonAsync(
            problem,
            options: null,
            contentType: "application/problem+json",
            cancellationToken);
    }
}
