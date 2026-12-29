using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using FrameworkCorsOptions = Microsoft.AspNetCore.Cors.Infrastructure.CorsOptions;

namespace DonationHub.Api.Cors;

public static class CorsExtension
{
    public static IServiceCollection AddApiCors(this IServiceCollection services)
    {
        services.AddOptions<CorsOptions>()
            .BindConfiguration(CorsOptions.CorsSection)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddCors();

        services.AddOptions<FrameworkCorsOptions>()
            .Configure<IOptions<CorsOptions>>((options, corsOptions) =>
            {
                options.AddPolicy(CorsPolicyNames.Frontend, policy =>
                {
                    // No AllowCredentials: tokens travel in the Authorization header, not in cookies.
                    policy.WithOrigins(corsOptions.Value.AllowedOrigins)
                        .WithMethods(HttpMethods.Get, HttpMethods.Post, HttpMethods.Put, HttpMethods.Delete)
                        .WithHeaders(HeaderNames.Authorization, HeaderNames.ContentType, HeaderNames.AcceptLanguage)
                        // Browsers hide these from JavaScript unless exposed: 429 wait time and the URL of a created resource.
                        .WithExposedHeaders(HeaderNames.RetryAfter, HeaderNames.Location);
                });
            });

        return services;
    }
}
