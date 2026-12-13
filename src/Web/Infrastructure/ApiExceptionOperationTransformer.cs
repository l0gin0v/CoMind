using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace CoMind.Web.Infrastructure;

/// <summary>
/// Adds standard error responses to every OpenAPI operation. A 400 Bad Request is added to all
/// operations because every request passes through <c>ValidationBehaviour</c> in the MediatR
/// pipeline. 401 Unauthorized and 403 Forbidden are added only to operations that carry
/// <see cref="IAuthorizeData"/> metadata.
/// </summary>
internal sealed class ApiExceptionOperationTransformer : IOpenApiOperationTransformer
{
    
    public Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        operation.Responses ??= [];
        operation.Responses.TryAdd(
            "400",
            new OpenApiResponse { Description = "Bad Request" });

        var requiresAuth = context.Description.ActionDescriptor.EndpointMetadata
            .Any(m => m is IAuthorizeData);

        if (requiresAuth)
        {
            operation.Responses.TryAdd(
                "401",
                new OpenApiResponse { Description = "Unauthorized" });
            operation.Responses.TryAdd(
                "403",
                new OpenApiResponse { Description = "Forbidden" });
            
            operation.Security ??= [];

            if (operation.Security.Count == 0)
            {
                operation.Security.Add(new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference(
                        CookieAuthenticationDocumentTransformer.SchemeName,
                        context.Document)] = []
                });
            }
        }

        var method = context.Description.HttpMethod;

        if (method is not null
            && !HttpMethods.IsGet(method)
            && !HttpMethods.IsHead(method)
            && !HttpMethods.IsOptions(method)
            && !HttpMethods.IsTrace(method))
        {
            operation.Parameters ??= [];

            if (!operation.Parameters.Any(p =>
                    p.In == ParameterLocation.Header
                    && p.Name == "X-CSRF-TOKEN"))
            {
                operation.Parameters.Add(new OpenApiParameter
                {
                    Name = "X-CSRF-TOKEN",
                    In = ParameterLocation.Header,
                    Required = true,
                    Description = "Antiforgery request token.",
                    Schema = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String
                    }
                });
            }
        }

        return Task.CompletedTask;
    }
}
