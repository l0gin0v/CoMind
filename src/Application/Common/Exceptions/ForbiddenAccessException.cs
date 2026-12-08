namespace CoMind.Application.Common.Exceptions;

/// <summary>
/// The authenticated user is not allowed to perform this operation.
/// </summary>
public class ForbiddenAccessException : Exception
{
    public ForbiddenAccessException()
        : base("Access denied.")
    {
    }

    public ForbiddenAccessException(string message)
        : base(message)
    {
    }
}
