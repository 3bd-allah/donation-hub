using Asp.Versioning;
using DonationHub.Api.Exceptions;
using DonationHub.Api.Infrastructure;
using DonationHub.Api.Localization;
using DonationHub.Api.RateLimiting;
using DonationHub.Application;
using DonationHub.Application.Abstractions.Authentication;
using DonationHub.Application.Resources;
using DonationHub.Infrastructure;
using DonationHub.Infrastructure.Persistence;
using DonationHub.Infrastructure.Persistence.Seed;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Microsoft.OpenApi;
using Scalar.AspNetCore;
using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Threading.RateLimiting;

namespace DonationHub.Api;
public class Program
{
    public static async Task Main(string[] args)
    {

        var builder = WebApplication.CreateBuilder(args);

        // Add services to the container.
        builder.Services.AddControllers()
            .AddDataAnnotationsLocalization(options =>
                options.DataAnnotationLocalizerProvider = (_, factory) => factory.Create(typeof(SharedResource)));

        builder.Services.AddApiLocalization();

        // Problem Details
        builder.Services.AddProblemDetails(options =>
        {
            options.CustomizeProblemDetails = context =>
            {
                context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier;

                if (context.ProblemDetails is HttpValidationProblemDetails or ValidationProblemDetails)
                {
                    context.ProblemDetails.Title = context.HttpContext.RequestServices
                        .GetRequiredService<IStringLocalizer<SharedResource>>()[MessageKeys.Common.ValidationFailed];
                }
            };
        });

        builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

        builder.Services.AddScoped<ICurrentUser, CurrentUser>();
        builder.Services.AddApplicationServices();
        builder.Services.AddInfrastructureServices(builder.Configuration);


        // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
        builder.Services.AddOpenApi( options =>
        {
            options.AddDocumentTransformer((document, context, cancellationToken) =>
            {
                document.Components = new OpenApiComponents();

                document.Components.SecuritySchemes ??=
                    new Dictionary<string, IOpenApiSecurityScheme>();

                document.Components.SecuritySchemes["Bearer"] =
                    new OpenApiSecurityScheme
                    {
                        Type = SecuritySchemeType.Http,
                        Scheme = "bearer",
                        BearerFormat = "JWT",
                        Description = "Enter your JWT access token."
                    };

                return Task.CompletedTask;
            });

            options.AddOperationTransformer((operation, context, cancellationToken) =>
            {
                var hasAuthorize = context.Description.ActionDescriptor
                    .EndpointMetadata
                    .OfType<IAuthorizeData>()
                    .Any();

                var hasAllowAnonymous = context.Description.ActionDescriptor
                    .EndpointMetadata
                    .OfType<IAllowAnonymous>()
                    .Any();

                if (hasAuthorize && !hasAllowAnonymous)
                {
                    operation.Security ??= [];

                    operation.Security.Add(new OpenApiSecurityRequirement
                    {
                        [new OpenApiSecuritySchemeReference("Bearer", context.Document)] = []
                    });
                }

                return Task.CompletedTask;
            });
        });

        builder.Services.AddApiVersioning(options =>
        {
            options.DefaultApiVersion = ApiVersion.Default;

            options.ReportApiVersions = true;

            options.ApiVersionReader = new UrlSegmentApiVersionReader();

            options.AssumeDefaultVersionWhenUnspecified = true;
        })
            .AddApiExplorer(options =>
            {
                options.GroupNameFormat = "'v'VVV";
                options.SubstituteApiVersionInUrl = true;
            })
            .AddOpenApi();

        builder.Services.AddOptions<RateLimitOptions>()
            .BindConfiguration(RateLimitOptions.RateLimitSection)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            
            var rateLimitOptions = builder.Configuration
                                    .GetSection(RateLimitOptions.RateLimitSection)
                                    .Get<RateLimitOptions>()!;

            options.OnRejected = async (context, cancellationToken) =>
            {
                var httpContext = context.HttpContext;

                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    httpContext.Response.Headers.RetryAfter =
                        ((int)retryAfter.TotalSeconds).ToString(NumberFormatInfo.InvariantInfo);
                }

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

                httpContext.Response.ContentType = "application/problem+json";
                await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
            };

            // Global
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>( context =>
            {
                return RateLimitPartition.GetTokenBucketLimiter(
                   context.Connection.RemoteIpAddress?.ToString() ?? "unknow",
                   _ =>
                   {
                       return new TokenBucketRateLimiterOptions()
                       {
                           TokenLimit = rateLimitOptions.Global,
                           TokensPerPeriod = 10,
                           ReplenishmentPeriod = TimeSpan.FromMinutes(1),
                           AutoReplenishment = true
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
                            QueueLimit =5,
                            QueueProcessingOrder = QueueProcessingOrder.OldestFirst
                        };
                    });
            });

        });

        var app = builder.Build();

        // First, so everything after it sees the request culture, including the exception handler.
        app.UseRequestLocalization();

        app.UseExceptionHandler();
        // Configure the HTTP request pipeline.
        if (app.Environment.IsDevelopment())
        {
            app.UseDeveloperExceptionPage(); // for development debuging 
            await using (var scope = app.Services.CreateAsyncScope())
            {
                var dbContext = scope.ServiceProvider
                    .GetRequiredService<AppDbContext>();

                // Ensure Identity tables exist.
                await dbContext.Database.MigrateAsync();

                var seeder = scope.ServiceProvider
                    .GetRequiredService<DatabaseSeeder>();

                await seeder.SeedAsync();
            }

            app.MapOpenApi().WithDocumentPerVersion();
            app.MapScalarApiReference(options =>
            {
                options.AddPreferredSecuritySchemes("Bearer");
            });
        }
        app.UseHttpsRedirection();
        app.UseRouting();


        app.UseAuthentication();
        app.UseRateLimiter();
        app.UseAuthorization();


        app.MapControllers();

        app.Run();
    }
}
