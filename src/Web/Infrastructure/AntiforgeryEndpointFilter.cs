using Microsoft.AspNetCore.Antiforgery;

namespace CoMind.Web.Infrastructure;

public sealed class AntiforgeryEndpointFilter(
    IAntiforgery antiforgery) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var request = context.HttpContext.Request;

        if (HttpMethods.IsGet(request.Method)
            || HttpMethods.IsHead(request.Method)
            || HttpMethods.IsOptions(request.Method)
            || HttpMethods.IsTrace(request.Method))
        {
            return await next(context);
        }

        var isValid = await antiforgery.IsRequestValidAsync(
            context.HttpContext);

        if (!isValid)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Antiforgery token validation failed.",
                detail: "A valid antiforgery token is required for this request.");
        }

        return await next(context);
    }
}
