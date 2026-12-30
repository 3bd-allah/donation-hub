using Asp.Versioning;
using DonationHub.Api.Cors;
using DonationHub.Api.Exceptions;
using DonationHub.Api.Filters;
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

namespace DonationHub.Api;
public class Program
{
    public static async Task Main(string[] args)
    {

        var builder = WebApplication.CreateBuilder(args);

        // Add services to the container.
        builder.Services.AddControllers(options => options.Filters.Add<ProblemDetailsResultFilter>())
            .AddDataAnnotationsLocalization(options =>
                options.DataAnnotationLocalizerProvider = (_, factory) => factory.Create(typeof(SharedResource)));

        builder.Services.AddApiLocalization();

        // Problem Details
        builder.Services.AddProblemDetails(options =>
        {
            options.CustomizeProblemDetails = context =>
            {
                var problem = context.ProblemDetails;
                problem.Extensions["traceId"] = context.HttpContext.TraceIdentifier;

                (string Code, string TitleKey)? general = problem switch
                {
                    HttpValidationProblemDetails or ValidationProblemDetails =>
                        ("Validation.Failed", MessageKeys.Common.ValidationFailed),
                    { Status: StatusCodes.Status401Unauthorized } =>
                        (MessageKeys.Auth.Unauthorized, MessageKeys.Auth.Unauthorized),
                    { Status: StatusCodes.Status403Forbidden } =>
                        (MessageKeys.Auth.Forbidden, MessageKeys.Auth.Forbidden),
                    _ => null
                };

                // Exceptions already carry their own code, so it is never overwritten.
                if (general is { } value && problem.Extensions.TryAdd("code", value.Code))
                {
                    var localizer = context.HttpContext.RequestServices.GetRequiredService<IStringLocalizer<SharedResource>>();
                    problem.Title = localizer[value.TitleKey];
                }
            };
        });

        // Order matters: the first handler that returns true wins, so the global one is last.
        builder.Services.AddExceptionHandler<ConcurrencyExceptionHandler>();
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

        builder.Services.AddApiRateLimiting();

        builder.Services.AddApiCors();

        var app = builder.Build();

        // First, so everything after it sees the request culture, including the exception handler.
        app.UseRequestLocalization();

        app.UseExceptionHandler();

        // Gives empty error responses, such as 401 and 403 from the authorization middleware, a ProblemDetails body.
        app.UseStatusCodePages();

        // Configure the HTTP request pipeline.
        if (app.Environment.IsDevelopment())
        {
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

        // Before authentication and rate limiting: a preflight has no token, and 401/429 responses need CORS headers too.
        app.UseCors(CorsPolicyNames.Frontend);

        app.UseAuthentication();
        app.UseRateLimiter();
        app.UseAuthorization();


        app.MapControllers();

        app.Run();
    }
}
