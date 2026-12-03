using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace CoMind.Application.Common.Behaviours;

public class PerformanceBehaviour<TRequest, TResponse>(
    ILogger<TRequest> logger,
    IUser user)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var timer = Stopwatch.StartNew();

        var response = await next();

        timer.Stop();

        if (timer.ElapsedMilliseconds > 500)
        {
            logger.LogWarning(
                "CoMind Long Running Request: {Name}, " +
                "Elapsed: {ElapsedMilliseconds} ms, UserId: {UserId}",
                typeof(TRequest).Name,
                timer.ElapsedMilliseconds,
                user.Id);
        }

        return response;
    }
}
