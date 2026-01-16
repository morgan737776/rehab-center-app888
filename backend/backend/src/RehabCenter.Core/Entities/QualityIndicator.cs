namespace RehabCenter.Core.Entities;

/// <summary>
/// Показатель качества медицинских услуг
/// </summary>
public class QualityIndicator : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty; // Уникальный код показателя
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty; // Клинический, Процессный, Результативный, Удовлетворенность
    
    // Единицы измерения и расчет
    public string MeasurementUnit { get; set; } = string.Empty; // %, дни, количество, балл
    public string CalculationFormula { get; set; } = string.Empty; // Формула расчета (JSON или выражение)
    public string DataSource { get; set; } = string.Empty; // Откуда берутся данные (Appointments, Patients, Courses, etc.)
    
    // Целевые значения
    public decimal? TargetValue { get; set; } // Целевое значение
    public decimal? MinimumAcceptable { get; set; } // Минимально допустимое
    public decimal? MaximumAcceptable { get; set; } // Максимально допустимое
    public bool HigherIsBetter { get; set; } = true; // Больше - лучше или меньше - лучше
    
    // Настройки мониторинга
    public bool IsActive { get; set; } = true;
    public bool IsAutoCalculated { get; set; } = false; // Автоматический расчет
    public string? CalculationSchedule { get; set; } // Расписание расчета (cron)
    public int EvaluationPeriodDays { get; set; } = 30; // Период оценки (дни)
    
    // Связь со стандартами
    public string? RegulatoryReference { get; set; } // Ссылка на нормативный документ (ФЗ-323, приказы МЗ и т.д.)
    public Guid? QualityStandardId { get; set; }
    public QualityStandard? QualityStandard { get; set; }
    
    // Ответственность
    public Guid? ResponsibleStaffId { get; set; } // Ответственный сотрудник
    public Staff? ResponsibleStaff { get; set; }
    
    // Навигационные свойства
    public ICollection<QualityMetricValue> MetricValues { get; set; } = new List<QualityMetricValue>();
    public ICollection<QualityIndicatorThreshold> Thresholds { get; set; } = new List<QualityIndicatorThreshold>();
}

/// <summary>
/// Пороговые значения показателя (для разных периодов или условий)
/// </summary>
public class QualityIndicatorThreshold : BaseEntity
{
    public Guid QualityIndicatorId { get; set; }
    public QualityIndicator QualityIndicator { get; set; } = null!;
    
    public string Name { get; set; } = string.Empty; // Название порога (например, "Квартал 1", "2024")
    public decimal? MinValue { get; set; }
    public decimal? MaxValue { get; set; }
    public decimal? TargetValue { get; set; }
    public DateTime? ValidFrom { get; set; }
    public DateTime? ValidTo { get; set; }
}

/// <summary>
/// Значение показателя качества за период
/// </summary>
public class QualityMetricValue : BaseEntity
{
    public Guid QualityIndicatorId { get; set; }
    public QualityIndicator QualityIndicator { get; set; } = null!;
    
    public DateTime MeasurementDate { get; set; } = DateTime.UtcNow;
    public DateTime PeriodStart { get; set; } // Начало периода измерения
    public DateTime PeriodEnd { get; set; } // Конец периода измерения
    
    public decimal Value { get; set; } // Значение показателя
    public string? RawDataJson { get; set; } // Исходные данные (JSON)
    public string? CalculationDetails { get; set; } // Детали расчета
    
    // Статус и оценка
    public string Status { get; set; } = "Calculated"; // Calculated, Verified, Approved
    public string? Assessment { get; set; } // Excellent, Good, Acceptable, Poor, Critical
    
    // Связь с источником данных
    public Guid? CalculatedByStaffId { get; set; }
    public Staff? CalculatedByStaff { get; set; }
    
    public Guid? VerifiedByStaffId { get; set; }
    public Staff? VerifiedByStaff { get; set; }
    public DateTime? VerifiedAt { get; set; }
    
    public string? Comments { get; set; }
}





