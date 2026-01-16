using System.Text.RegularExpressions;

namespace RehabCenter.Core.ValueObjects;

/// <summary>
/// Value Object для телефонного номера
/// Обеспечивает валидацию и неизменяемость
/// </summary>
public class Phone : IEquatable<Phone>
{
    private static readonly Regex PhoneRegex = new(
        @"^(\+7|7|8)?[\s\-]?\(?[0-9]{3}\)?[\s\-]?[0-9]{3}[\s\-]?[0-9]{2}[\s\-]?[0-9]{2}$",
        RegexOptions.Compiled);

    public string Value { get; }

    private Phone(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Phone cannot be null or empty", nameof(value));

        // Нормализуем номер (убираем пробелы, дефисы, скобки)
        var normalized = value.Replace(" ", "").Replace("-", "").Replace("(", "").Replace(")", "");

        // Проверяем длину (минимум 10 цифр, максимум 15)
        if (normalized.Length < 10 || normalized.Length > 15)
            throw new ArgumentException("Phone number must be between 10 and 15 digits", nameof(value));

        // Проверяем формат
        if (!PhoneRegex.IsMatch(value))
            throw new ArgumentException($"Invalid phone format: {value}", nameof(value));

        Value = normalized;
    }

    public static Phone Create(string value)
    {
        return new Phone(value);
    }

    public static bool TryCreate(string value, out Phone? phone)
    {
        phone = null;
        try
        {
            phone = new Phone(value);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public bool Equals(Phone? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;
        return Value == other.Value;
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as Phone);
    }

    public override int GetHashCode()
    {
        return Value.GetHashCode();
    }

    public override string ToString()
    {
        // Форматируем номер для отображения: +7 (XXX) XXX-XX-XX
        if (Value.Length == 11 && Value.StartsWith("7"))
        {
            return $"+7 ({Value.Substring(1, 3)}) {Value.Substring(4, 3)}-{Value.Substring(7, 2)}-{Value.Substring(9, 2)}";
        }
        return Value;
    }

    public static implicit operator string(Phone phone) => phone.Value;
}

