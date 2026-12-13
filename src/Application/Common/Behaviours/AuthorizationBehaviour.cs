using System.Reflection;
using CoMind.Application.Common.Security;

namespace CoMind.Application.Common.Behaviours;

public class AuthorizationBehaviour<TRequest, TResponse>(
    IUser user)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var requiresAuthorization =
            request.GetType()
                .GetCustomAttributes<AuthorizeAttribute>()
                .Any();

        if (requiresAuthorization &&
            string.IsNullOrWhiteSpace(user.Id))
        {
            throw new UnauthorizedAccessException();
        }

        return await next();
    }
}
