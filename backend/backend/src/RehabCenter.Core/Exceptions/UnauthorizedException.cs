namespace RehabCenter.Core.Exceptions;

/// <summary>
/// Исключение, выбрасываемое когда доступ запрещен
/// </summary>
public class UnauthorizedException : Exception
{
    public UnauthorizedException(string message) : base(message)
    {
    }

    public UnauthorizedException(string message, Exception innerException) : base(message, innerException)
    {
    }
}

