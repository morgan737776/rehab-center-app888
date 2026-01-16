namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Сервис для VoIP интеграции (автоматические звонки)
/// </summary>
public interface IVoipService
{
    /// <summary>
    /// Совершить телефонный звонок с текстом для прочтения
    /// </summary>
    Task<bool> MakeCallAsync(string phoneNumber, string message, CancellationToken cancellationToken = default);

    /// <summary>
    /// Совершить звонок по шаблону
    /// </summary>
    Task<bool> MakeTemplateCallAsync(string phoneNumber, string templateName, Dictionary<string, object> parameters, CancellationToken cancellationToken = default);

    /// <summary>
    /// Проверить статус звонка
    /// </summary>
    Task<string> GetCallStatusAsync(string callId, CancellationToken cancellationToken = default);
}





