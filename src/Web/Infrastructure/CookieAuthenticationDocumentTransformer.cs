using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;

namespace CoMind.Web.Infrastructure;

internal sealed class CookieAuthenticationDocumentTransformer(
    IOptionsMonitor<CookieAuthenticationOptions> cookieOptions)
    : IOpenApiDocumentTransformer
{
    public const string SchemeName = "IdentityCookie";

    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        var options = cookieOptions.Get(IdentityConstants.ApplicationScheme);

        var cookieName = options.Cookie.Name
                         ?? $".AspNetCore.{IdentityConstants.ApplicationScheme}";

        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??=
            new Dictionary<string, IOpenApiSecurityScheme>();

        document.Components.SecuritySchemes[SchemeName] =
            new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.ApiKey,
                In = ParameterLocation.Cookie,
                Name = cookieName,
                Description = "ASP.NET Core Identity authentication cookie."
            };

        return Task.CompletedTask;
    }
}
