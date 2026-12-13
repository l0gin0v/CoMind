using MediatR.Pipeline;
using Microsoft.Extensions.Logging;

namespace CoMind.Application.Common.Behaviours;

public class LoggingBehaviour<TRequest>(
    ILogger<TRequest> logger,
    IUser user)
    : IRequestPreProcessor<TRequest>
    where TRequest : notnull
{
    public Task Process(
        TRequest request,
        CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "CoMind Request: {Name}, UserId: {UserId}",
            typeof(TRequest).Name,
            user.Id);

        return Task.CompletedTask;
    }
}
