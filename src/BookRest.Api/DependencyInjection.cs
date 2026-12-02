using BookRest.Api.Options;
using BookRest.Api.Services;
using BookRest.Application.Common.Interfaces;
using BookRest.Application.Common.Interfaces.Emailing;
using Microsoft.AspNetCore.Mvc;

// Placing the extension method in this namespace makes it
// available without requiring an additional using.
namespace Microsoft.Extensions.DependencyInjection;

public static class DependencyInjection
{
    public static void AddApiServices(this IHostApplicationBuilder builder)
    {
        builder.Services.AddDatabaseDeveloperPageExceptionFilter();

        builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();

        builder.Services.AddHttpContextAccessor();

        builder.Services.AddProblemDetails();
        builder.Services.AddExceptionHandler<ProblemDetailsExceptionHandler>();

        // Configure default API behaviour so I have the full control over exception handling.
        // The default behaviour sets 400 error code in case validation of the incoming data failed.
        builder.Services.Configure<ApiBehaviorOptions>(options =>
            options.SuppressModelStateInvalidFilter = true);

        builder.Services.AddControllers();

        builder.Services.AddRouting(options =>
            options.LowercaseUrls = true);

        builder.Services.AddOpenApi(options =>
        {
            options.AddOperationTransformer<ApiExceptionOperationTransformer>();
            options.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
        });

        builder.Services.AddVersioning();

        builder.Services.AddCors();

        builder.Services.AddHsts(options =>
        {
            options.MaxAge = TimeSpan.FromDays(365);
            options.IncludeSubDomains = true;
            // Enable only when fully ready https://hstspreload.org/
            options.Preload = false;
        });

        builder.Services.AddOptions<ApiOptions>()
            .BindConfiguration(ApiOptions.SectionName);

        builder.Services.AddOptions<ClientOptions>()
            .BindConfiguration(ClientOptions.SectionName)
            .Validate(options => Uri.IsWellFormedUriString(options.ResetPasswordUrl, UriKind.Absolute),
                "ClientOptions:ResetPasswordUrl must be an absolute URL.")
            .Validate(options => Uri.IsWellFormedUriString(options.ConfirmEmailChangeUrl, UriKind.Absolute),
                "ClientOptions:ConfirmEmailChangeUrl must be an absolute URL.")
            .ValidateOnStart();

        builder.Services.AddScoped<IEmailVerificationLinkFactory, EmailVerificationLinkFactory>();
        builder.Services.AddScoped<IPasswordResetLinkFactory, PasswordResetLinkFactory>();
        builder.Services.AddScoped<IEmailChangeLinkFactory, EmailChangeLinkFactory>();
    }
}
