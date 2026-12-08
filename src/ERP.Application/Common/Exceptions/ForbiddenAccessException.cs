namespace ERP.Application.Common.Exceptions;

/// <summary>
/// Thrown when an authenticated caller violates resource ownership or data-scope boundaries.
/// </summary>
public sealed class ForbiddenAccessException : Exception
{
    public ForbiddenAccessException(string message = "You do not have permission to access this resource.")
        : base(message)
    {
    }
}
