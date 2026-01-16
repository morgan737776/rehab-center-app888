namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Интерфейс для отправки уведомлений через SignalR
/// Используется для абстракции от конкретной реализации в API слое
/// </summary>
public interface ISignalRNotificationService
{
    Task SendNotificationAsync(string userId, object notification, CancellationToken cancellationToken = default);
}


