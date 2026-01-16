namespace RehabCenter.Application.DTOs.Contracts;

/// <summary>
/// DTO для аналитики по договорам
/// </summary>
public class ContractAnalyticsDto
{
    /// <summary>
    /// Распределение по типам договоров
    /// </summary>
    public Dictionary<string, int> TypeDistribution { get; set; } = new();
    
    /// <summary>
    /// Количество курсов по типам
    /// </summary>
    public Dictionary<string, int> TypeCourses { get; set; } = new();
    
    /// <summary>
    /// Динамика по месяцам (ключ: "YYYY-MM", значение: количество договоров)
    /// </summary>
    public Dictionary<string, int> MonthlyTrend { get; set; } = new();
    
    /// <summary>
    /// Динамика по неделям (ключ: "YYYY-WW", значение: количество договоров)
    /// </summary>
    public Dictionary<string, int> WeeklyTrend { get; set; } = new();
    
    /// <summary>
    /// Динамика по дням (ключ: "YYYY-MM-DD", значение: количество договоров)
    /// </summary>
    public Dictionary<string, int> DailyTrend { get; set; } = new();
    
    /// <summary>
    /// Динамика по кварталам (ключ: "YYYY-Q", значение: количество договоров)
    /// </summary>
    public Dictionary<string, int> QuarterlyTrend { get; set; } = new();
    
    /// <summary>
    /// Динамика по годам (ключ: "YYYY", значение: количество договоров)
    /// </summary>
    public Dictionary<string, int> YearlyTrend { get; set; } = new();
    
    /// <summary>
    /// Количество курсов по месяцам
    /// </summary>
    public Dictionary<string, int> MonthlyCourses { get; set; } = new();
    
    /// <summary>
    /// Количество курсов по неделям
    /// </summary>
    public Dictionary<string, int> WeeklyCourses { get; set; } = new();
    
    /// <summary>
    /// Количество курсов по дням
    /// </summary>
    public Dictionary<string, int> DailyCourses { get; set; } = new();
    
    /// <summary>
    /// Количество курсов по кварталам
    /// </summary>
    public Dictionary<string, int> QuarterlyCourses { get; set; } = new();
    
    /// <summary>
    /// Количество курсов по годам
    /// </summary>
    public Dictionary<string, int> YearlyCourses { get; set; } = new();
    
    /// <summary>
    /// Распределение по источникам направления
    /// </summary>
    public Dictionary<string, int> ReferralSourceDistribution { get; set; } = new();
    
    /// <summary>
    /// Распределение по группам инвалидности
    /// </summary>
    public Dictionary<string, int> DisabilityGroupDistribution { get; set; } = new();
    
    /// <summary>
    /// Распределение по полу
    /// </summary>
    public Dictionary<string, int> GenderDistribution { get; set; } = new();
    
    /// <summary>
    /// Распределение по возрастам (группы: 0-18, 19-30, 31-50, 51-70, 71+)
    /// </summary>
    public Dictionary<string, int> AgeGroupDistribution { get; set; } = new();
    
    /// <summary>
    /// Общая статистика
    /// </summary>
    public ContractSummaryDto Summary { get; set; } = new();
    
    /// <summary>
    /// Период аналитики
    /// </summary>
    public string? Period { get; set; }
    
    /// <summary>
    /// Дата начала периода
    /// </summary>
    public DateTime? StartDate { get; set; }
    
    /// <summary>
    /// Дата окончания периода
    /// </summary>
    public DateTime? EndDate { get; set; }
}

/// <summary>
/// Сводная статистика по договорам
/// </summary>
public class ContractSummaryDto
{
    public int TotalContracts { get; set; }
    public int TotalCourses { get; set; }
    public int PrimaryCourses { get; set; }
    public int RepeatCourses { get; set; }
    
    /// <summary>
    /// Среднее количество курсов на договор
    /// </summary>
    public decimal AverageCoursesPerContract { get; set; }
    
    /// <summary>
    /// Минимальное количество курсов в договоре
    /// </summary>
    public int MinCourses { get; set; }
    
    /// <summary>
    /// Максимальное количество курсов в договоре
    /// </summary>
    public int MaxCourses { get; set; }
    
    /// <summary>
    /// Медианное количество курсов в договоре
    /// </summary>
    public int MedianCourses { get; set; }
    
    /// <summary>
    /// Средний возраст пациентов
    /// </summary>
    public decimal? AverageAge { get; set; }
    
    /// <summary>
    /// Процент первичных курсов
    /// </summary>
    public decimal PrimaryCoursesPercentage { get; set; }
    
    /// <summary>
    /// Процент повторных курсов
    /// </summary>
    public decimal RepeatCoursesPercentage { get; set; }
    
    /// <summary>
    /// Среднее количество процедур на договор (сумма всех процедур)
    /// </summary>
    public decimal AverageProceduresPerContract { get; set; }
}

