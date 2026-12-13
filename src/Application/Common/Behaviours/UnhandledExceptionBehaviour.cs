using Microsoft.Extensions.Logging;

namespace CoMind.Application.Common.Behaviours;

public class UnhandledExceptionBehaviour<TRequest, TResponse>(
    ILogger<TRequest> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        try
        {
            return await next();
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "CoMind Request: Unhandled Exception for Request {Name}",
                typeof(TRequest).Name);

            throw;
        }
    }
}
