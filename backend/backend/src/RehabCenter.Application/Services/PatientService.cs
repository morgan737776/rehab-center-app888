using AutoMapper;
using Microsoft.EntityFrameworkCore;
using MediatR;
using RehabCenter.Application.DTOs.Patients;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Application.Queries;
using RehabCenter.Core.Events;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.Application.Services;

public class PatientService : IPatientService
{
    private readonly RehabCenterDbContext _context;
    private readonly IMapper _mapper;
    private readonly IMediator _mediator;

    public PatientService(RehabCenterDbContext context, IMapper mapper, IMediator mediator)
    {
        _context = context;
        _mapper = mapper;
        _mediator = mediator;
    }

    public async Task<PatientDto> GetByIdAsync(Guid id)
    {
        // Compiled queries не поддерживают фильтрацию в Include, используем обычный запрос
        // с оптимизациями AsNoTracking() и AsSplitQuery()
        var patient = await _context.Patients
            .AsNoTracking() // Оптимизация: read-only запрос
            .Where(p => p.Id == id && !p.IsDeleted)
            .Include(p => p.Diagnoses.Where(d => !d.IsDeleted))
            .Include(p => p.RehabilitationCourses.Where(c => !c.IsDeleted))
            .AsSplitQuery() // Разделяем запрос на несколько для оптимизации
            .FirstOrDefaultAsync();

        if (patient == null)
            throw new KeyNotFoundException($"Patient with ID {id} not found");

        // Фильтруем активные диагнозы после загрузки (если IsActive есть в сущности)
        if (patient.Diagnoses != null)
        {
            patient.Diagnoses = patient.Diagnoses.Where(d => d.IsActive).ToList();
        }

        return _mapper.Map<PatientDto>(patient);
    }

    public async Task<IEnumerable<PatientDto>> GetAllAsync()
    {
        // Используем AsSplitQuery() для оптимизации множественных Include
        var patients = await _context.Patients
            .AsNoTracking() // Оптимизация: read-only запрос
            .Where(p => !p.IsDeleted)
            .Include(p => p.Diagnoses.Where(d => !d.IsDeleted))
            .Include(p => p.RehabilitationCourses.Where(c => !c.IsDeleted))
            .AsSplitQuery() // Разделяем запрос на несколько для оптимизации
            .ToListAsync();

        // Фильтруем активные диагнозы после загрузки (если IsActive есть в сущности)
        foreach (var patient in patients)
        {
            if (patient.Diagnoses != null)
            {
                patient.Diagnoses = patient.Diagnoses.Where(d => d.IsActive).ToList();
            }
        }

        return _mapper.Map<IEnumerable<PatientDto>>(patients);
    }

    public async Task<PatientDto> CreateAsync(CreatePatientDto dto)
    {
        var patient = _mapper.Map<Core.Entities.Patient>(dto);
        
        // Инициализация базовых полей
        patient.Id = Guid.NewGuid();
        patient.CreatedAt = DateTime.UtcNow;
        patient.IsDeleted = false;
        
        // ВАЖНО: RowVersion должен быть установлен СРАЗУ после маппинга
        // AutoMapper может установить его в Array.Empty<byte>(), поэтому перезаписываем
        var initialGuidBytes = Guid.NewGuid().ToByteArray();
        patient.RowVersion = new byte[8];
        Array.Copy(initialGuidBytes, 0, patient.RowVersion, 0, Math.Min(8, initialGuidBytes.Length));
        
        // Заполняем дополнительные поля, которые не маппятся автоматически
        patient.RegisteredAddress = dto.RegisteredAddress;
        patient.ActualAddress = dto.ActualAddress;
        patient.PassportSeries = dto.PassportSeries;
        patient.PassportNumber = dto.PassportNumber;
        patient.PassportIssuedBy = dto.PassportIssuedBy;
        patient.PassportIssueDate = dto.PassportIssueDate;
        patient.PassportSubdivisionCode = dto.PassportSubdivisionCode;
        patient.BloodType = dto.BloodType;
        patient.Height = dto.Height;
        patient.Weight = dto.Weight;
        patient.MedicalHistory = dto.MedicalHistory;
        patient.Allergies = dto.Allergies;
        patient.Contraindications = dto.Contraindications;
        patient.ChronicDiseases = dto.ChronicDiseases;
        patient.CurrentMedications = dto.CurrentMedications;
        patient.EmergencyContactName = dto.EmergencyContactName;
        patient.EmergencyContactPhone = dto.EmergencyContactPhone;
        patient.EmergencyContactRelation = dto.EmergencyContactRelation;
        patient.DisabilityGroup = dto.DisabilityGroup;
        patient.LegalCapacityStatus = dto.LegalCapacityStatus;
        patient.GuardianFullName = dto.GuardianFullName;
        patient.GuardianRelation = dto.GuardianRelation;
        patient.GuardianPhone = dto.GuardianPhone;
        patient.GuardianPassportSeries = dto.GuardianPassportSeries;
        patient.GuardianPassportNumber = dto.GuardianPassportNumber;
        patient.GuardianDecisionBasis = dto.GuardianDecisionBasis;
        patient.GuardianDocumentNumber = dto.GuardianDocumentNumber;
        patient.GuardianDocumentDate = dto.GuardianDocumentDate;
        
        // Расширенные персональные данные
        patient.SocialStatus = dto.SocialStatus;
        patient.EducationLevel = dto.EducationLevel;
        patient.Profession = dto.Profession;
        patient.Workplace = dto.Workplace;
        patient.WorkPosition = dto.WorkPosition;
        patient.WorkAddress = dto.WorkAddress;
        patient.WorkExperienceYears = dto.WorkExperienceYears;
        patient.MaritalStatus = dto.MaritalStatus;
        patient.ChildrenCount = dto.ChildrenCount;
        patient.PhoneSecondary = dto.PhoneSecondary;
        patient.PhoneWork = dto.PhoneWork;
        patient.EmailSecondary = dto.EmailSecondary;
        patient.WhatsApp = dto.WhatsApp;
        patient.Telegram = dto.Telegram;
        patient.Viber = dto.Viber;
        patient.HousingType = dto.HousingType;
        patient.Floor = dto.Floor;
        patient.HasElevator = dto.HasElevator;
        patient.HousingArea = dto.HousingArea;
        patient.ResidentsCount = dto.ResidentsCount;
        patient.HousingConditions = dto.HousingConditions;
        patient.IsAccessibleForDisabled = dto.IsAccessibleForDisabled;
        patient.DistanceToClinic = dto.DistanceToClinic;
        patient.IncomeLevel = dto.IncomeLevel;
        patient.IncomeSources = dto.IncomeSources;
        patient.SocialBenefits = dto.SocialBenefits;
        patient.HasFreeTreatmentRight = dto.HasFreeTreatmentRight;
        patient.FreeTreatmentBasis = dto.FreeTreatmentBasis;
        patient.HasPrivateInsurance = dto.HasPrivateInsurance;
        patient.PrivateInsuranceCompany = dto.PrivateInsuranceCompany;
        patient.AllergiesDetailed = dto.AllergiesDetailed;
        patient.FoodAllergies = dto.FoodAllergies;
        patient.MaterialAllergies = dto.MaterialAllergies;
        patient.DrugIntolerances = dto.DrugIntolerances;
        patient.FamilyMedicalHistory = dto.FamilyMedicalHistory;
        patient.GeneticRisks = dto.GeneticRisks;
        patient.MobilityLimitations = dto.MobilityLimitations;
        patient.SelfCareLimitations = dto.SelfCareLimitations;
        patient.CommunicationLimitations = dto.CommunicationLimitations;
        patient.CognitiveLimitations = dto.CognitiveLimitations;
        patient.PsychologicalState = dto.PsychologicalState;
        
        // Убеждаемся, что RowVersion установлен (на случай, если что-то его перезаписало)
        if (patient.RowVersion == null || patient.RowVersion.Length == 0)
        {
            var fallbackGuidBytes = Guid.NewGuid().ToByteArray();
            patient.RowVersion = new byte[8];
            Array.Copy(fallbackGuidBytes, 0, patient.RowVersion, 0, Math.Min(8, fallbackGuidBytes.Length));
        }
        
        try
        {
            // ВАЖНО: Проверяем, что RowVersion установлен перед добавлением в контекст
            if (patient.RowVersion == null || patient.RowVersion.Length == 0)
            {
                var finalGuidBytes = Guid.NewGuid().ToByteArray();
                patient.RowVersion = new byte[8];
                Array.Copy(finalGuidBytes, 0, patient.RowVersion, 0, Math.Min(8, finalGuidBytes.Length));
            }
            
            _context.Patients.Add(patient);
            
            // Явно устанавливаем значение через Entry, чтобы EF Core точно его увидел
            var entry = _context.Entry(patient);
            entry.Property(p => p.RowVersion).CurrentValue = patient.RowVersion;
            entry.Property(p => p.RowVersion).IsModified = true;
            
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            // Логируем детали ошибки для отладки
            throw new InvalidOperationException(
                $"Ошибка при сохранении пациента: {ex.Message}. " +
                $"Inner: {ex.InnerException?.Message}. " +
                $"Проверьте обязательные поля и ограничения БД.", ex);
        }

        // Публикуем Domain Event для слабой связанности
        var domainEvent = new Core.Events.PatientCreatedEvent(
            patient.Id,
            patient.FirstName,
            patient.LastName,
            patient.CreatedAt);
        await _mediator.Publish(new Application.Events.PatientCreatedNotification(domainEvent), cancellationToken: default);

        return _mapper.Map<PatientDto>(patient);
    }

    public async Task<PatientDto> UpdateAsync(Guid id, PatientDto dto)
    {
        var patient = await _context.Patients
            .FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);
        
        if (patient == null)
            throw new KeyNotFoundException($"Patient with ID {id} not found");

        patient.FirstName = dto.FirstName;
        patient.LastName = dto.LastName;
        patient.MiddleName = dto.MiddleName;
        patient.DateOfBirth = dto.DateOfBirth;
        patient.Gender = dto.Gender;
        patient.Phone = dto.Phone;
        patient.Email = dto.Email;
        patient.Address = dto.Address;
        patient.RegisteredAddress = dto.RegisteredAddress;
        patient.ActualAddress = dto.ActualAddress;
        patient.PassportSeries = dto.PassportSeries;
        patient.PassportNumber = dto.PassportNumber;
        patient.PassportIssuedBy = dto.PassportIssuedBy;
        patient.PassportIssueDate = dto.PassportIssueDate;
        patient.PassportSubdivisionCode = dto.PassportSubdivisionCode;
        patient.SNILS = dto.SNILS;
        patient.MedicalPolicy = dto.MedicalPolicy;
        patient.DisabilityGroup = dto.DisabilityGroup;
        patient.LegalCapacityStatus = dto.LegalCapacityStatus;
        patient.GuardianFullName = dto.GuardianFullName;
        patient.GuardianRelation = dto.GuardianRelation;
        patient.GuardianPhone = dto.GuardianPhone;
        patient.GuardianPassportSeries = dto.GuardianPassportSeries;
        patient.GuardianPassportNumber = dto.GuardianPassportNumber;
        patient.GuardianDecisionBasis = dto.GuardianDecisionBasis;
        patient.GuardianDocumentNumber = dto.GuardianDocumentNumber;
        patient.GuardianDocumentDate = dto.GuardianDocumentDate;
        
        // Расширенные персональные данные
        patient.SocialStatus = dto.SocialStatus;
        patient.EducationLevel = dto.EducationLevel;
        patient.Profession = dto.Profession;
        patient.Workplace = dto.Workplace;
        patient.WorkPosition = dto.WorkPosition;
        patient.WorkAddress = dto.WorkAddress;
        patient.WorkExperienceYears = dto.WorkExperienceYears;
        patient.MaritalStatus = dto.MaritalStatus;
        patient.ChildrenCount = dto.ChildrenCount;
        patient.PhoneSecondary = dto.PhoneSecondary;
        patient.PhoneWork = dto.PhoneWork;
        patient.EmailSecondary = dto.EmailSecondary;
        patient.WhatsApp = dto.WhatsApp;
        patient.Telegram = dto.Telegram;
        patient.Viber = dto.Viber;
        patient.HousingType = dto.HousingType;
        patient.Floor = dto.Floor;
        patient.HasElevator = dto.HasElevator;
        patient.HousingArea = dto.HousingArea;
        patient.ResidentsCount = dto.ResidentsCount;
        patient.HousingConditions = dto.HousingConditions;
        patient.IsAccessibleForDisabled = dto.IsAccessibleForDisabled;
        patient.DistanceToClinic = dto.DistanceToClinic;
        patient.IncomeLevel = dto.IncomeLevel;
        patient.IncomeSources = dto.IncomeSources;
        patient.SocialBenefits = dto.SocialBenefits;
        patient.HasFreeTreatmentRight = dto.HasFreeTreatmentRight;
        patient.FreeTreatmentBasis = dto.FreeTreatmentBasis;
        patient.HasPrivateInsurance = dto.HasPrivateInsurance;
        patient.PrivateInsuranceCompany = dto.PrivateInsuranceCompany;
        patient.AllergiesDetailed = dto.AllergiesDetailed;
        patient.FoodAllergies = dto.FoodAllergies;
        patient.MaterialAllergies = dto.MaterialAllergies;
        patient.DrugIntolerances = dto.DrugIntolerances;
        patient.FamilyMedicalHistory = dto.FamilyMedicalHistory;
        patient.GeneticRisks = dto.GeneticRisks;
        patient.MobilityLimitations = dto.MobilityLimitations;
        patient.SelfCareLimitations = dto.SelfCareLimitations;
        patient.CommunicationLimitations = dto.CommunicationLimitations;
        patient.CognitiveLimitations = dto.CognitiveLimitations;
        patient.PsychologicalState = dto.PsychologicalState;
        
        patient.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        // Публикуем Domain Event для слабой связанности
        var updatedAt = patient.UpdatedAt ?? DateTime.UtcNow; // Гарантируем, что UpdatedAt не null
        var domainEvent = new Core.Events.PatientUpdatedEvent(patient.Id, updatedAt);
        // TODO: Создать PatientUpdatedNotification аналогично PatientCreatedNotification

        return _mapper.Map<PatientDto>(patient);
    }

    public async Task DeleteAsync(Guid id)
    {
        var patient = await _context.Patients
            .FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);
        
        if (patient == null)
            throw new KeyNotFoundException($"Patient with ID {id} not found");

        patient.IsDeleted = true;
        patient.DeletedAt = DateTime.UtcNow;
        
        await _context.SaveChangesAsync();
    }
}


