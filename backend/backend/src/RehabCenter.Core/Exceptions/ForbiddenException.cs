namespace RehabCenter.Core.Exceptions;

/// <summary>
/// Исключение, выбрасываемое когда у пользователя нет прав доступа
/// </summary>
public class ForbiddenException : Exception
{
    public ForbiddenException(string message) : base(message)
    {
    }

    public ForbiddenException(string message, Exception innerException) : base(message, innerException)
    {
    }
}

