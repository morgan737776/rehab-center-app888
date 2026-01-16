namespace RehabCenter.Core.Entities;

/// <summary>
/// Опрос удовлетворенности пациентов
/// </summary>
public class PatientSatisfactionSurvey : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty; // Общий, По процедуре, По курсу лечения, По персоналу
    
    public bool IsActive { get; set; } = true;
    public int Version { get; set; } = 1;
    
    // Когда показывать
    public string? TriggerEvent { get; set; } // AfterAppointment, AfterCourse, OnDemand, Periodic
    public int? DaysAfterEvent { get; set; } // Через сколько дней после события
    
    // Навигационные свойства
    public ICollection<SurveyQuestion> Questions { get; set; } = new List<SurveyQuestion>();
    public ICollection<SurveyResponse> Responses { get; set; } = new List<SurveyResponse>();
}

/// <summary>
/// Вопрос в опросе
/// </summary>
public class SurveyQuestion : BaseEntity
{
    public Guid SurveyId { get; set; }
    public PatientSatisfactionSurvey Survey { get; set; } = null!;
    
    public int Order { get; set; }
    public string QuestionText { get; set; } = string.Empty;
    public string QuestionType { get; set; } = "Rating"; // Rating (1-5), YesNo, Text, Choice
    public bool IsRequired { get; set; } = true;
    public string? OptionsJson { get; set; } // Варианты ответов (для Choice)
}

/// <summary>
/// Ответ пациента на опрос
/// </summary>
public class SurveyResponse : BaseEntity
{
    public Guid SurveyId { get; set; }
    public PatientSatisfactionSurvey Survey { get; set; } = null!;
    
    public Guid PatientId { get; set; }
    public Patient Patient { get; set; } = null!;
    
    // Связь с событием
    public Guid? AppointmentId { get; set; }
    public Appointment? Appointment { get; set; }
    
    public Guid? CourseId { get; set; }
    public RehabilitationCourse? Course { get; set; }
    
    // Заполнение
    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
    public string? SubmittedBy { get; set; } // Patient, Staff (если заполнял персонал)
    
    // Результаты
    public decimal? OverallScore { get; set; } // Общая оценка (если применимо)
    public string? OverallRating { get; set; } // Excellent, Good, Fair, Poor
    
    public string? Comments { get; set; } // Общие комментарии
    public bool IsAnonymous { get; set; } = false;
    
    // Навигационные свойства
    public ICollection<SurveyAnswer> Answers { get; set; } = new List<SurveyAnswer>();
}

/// <summary>
/// Ответ на конкретный вопрос
/// </summary>
public class SurveyAnswer : BaseEntity
{
    public Guid ResponseId { get; set; }
    public SurveyResponse Response { get; set; } = null!;
    
    public Guid QuestionId { get; set; }
    public SurveyQuestion Question { get; set; } = null!;
    
    public string Answer { get; set; } = string.Empty; // JSON для сложных ответов
    public int? Score { get; set; } // Числовая оценка (если применимо)
    public string? TextAnswer { get; set; } // Текстовый ответ
}





