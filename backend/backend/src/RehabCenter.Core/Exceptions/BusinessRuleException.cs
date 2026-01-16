namespace RehabCenter.Core.Exceptions;

/// <summary>
/// Исключение для бизнес-правил
/// Используется когда операция нарушает бизнес-логику системы
/// </summary>
public class BusinessRuleException : Exception
{
    public string? RuleName { get; }
    public object? Context { get; }

    public BusinessRuleException(string message) : base(message)
    {
    }

    public BusinessRuleException(string message, Exception innerException) 
        : base(message, innerException)
    {
    }

    public BusinessRuleException(string ruleName, string message, object? context = null) 
        : base(message)
    {
        RuleName = ruleName;
        Context = context;
    }
}







