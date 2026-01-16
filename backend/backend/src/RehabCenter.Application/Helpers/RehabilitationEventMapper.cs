using RehabCenter.Core.Events.Rehabilitation;

namespace RehabCenter.Application.Helpers;

/// <summary>
/// Хелпер для маппинга событий реабилитации в удобочитаемый формат для фронтенда
/// </summary>
public static class RehabilitationEventMapper
{
    /// <summary>
    /// Получить иконку для типа события
    /// </summary>
    public static string GetIconForEventType(string eventTypeName)
    {
        return eventTypeName switch
        {
            nameof(CourseStarted) => "play_circle",
            nameof(GoalAdded) => "flag",
            nameof(WorkloadChanged) => "trending_up",
            nameof(ProgressRecorded) => "assessment",
            nameof(CourseCompleted) => "check_circle",
            _ => "event"
        };
    }

    /// <summary>
    /// Получить описание события на русском языке
    /// </summary>
    public static string GetDescriptionForEvent(object eventData)
    {
        return eventData switch
        {
            CourseStarted started => $"Начат курс реабилитации. Цель: {started.Goal}",
            GoalAdded goalAdded => $"Добавлена цель: {goalAdded.Description}",
            WorkloadChanged workloadChanged => $"Изменена нагрузка: {workloadChanged.NewLevel}. Причина: {workloadChanged.Reason}",
            ProgressRecorded progressRecorded => $"Зафиксирован прогресс: {progressRecorded.MetricType} = {progressRecorded.Value}",
            CourseCompleted completed => $"Курс реабилитации завершен. Результат: {completed.Result ?? "Не указан"}",
            _ => "Событие реабилитации"
        };
    }
}


