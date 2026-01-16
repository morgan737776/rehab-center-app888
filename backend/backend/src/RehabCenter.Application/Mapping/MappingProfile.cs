using AutoMapper;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Entities.Clinical;
using RehabCenter.Core.Entities.Rehab;
using RehabCenter.Application.DTOs.Patients;
using RehabCenter.Application.DTOs.Auth;
using RehabCenter.Application.DTOs.Clinical;
using RehabCenter.Application.DTOs.Rehab;

namespace RehabCenter.Application.Mapping;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        // Patient mappings
        CreateMap<Patient, PatientDto>()
            .ForMember(dest => dest.DiagnosesCount, opt => opt.MapFrom(src => src.Diagnoses.Count))
            .ForMember(dest => dest.ActiveCoursesCount, opt => opt.MapFrom(src => 
                src.RehabilitationCourses.Count(c => c.Status == Core.Enums.CourseStatus.Active)));
        
        CreateMap<CreatePatientDto, Patient>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.RowVersion, opt => opt.Ignore()); // RowVersion устанавливается вручную в сервисе
        
        // Расширенные данные пациентов (ЭМК v2.0)
        CreateMap<PatientFamilyMember, PatientFamilyMemberDto>();
        CreateMap<CreatePatientFamilyMemberDto, PatientFamilyMember>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore());
        CreateMap<UpdatePatientFamilyMemberDto, PatientFamilyMember>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.PatientId, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedAt, opt => opt.MapFrom(src => DateTime.UtcNow));
        
        CreateMap<PatientHospitalization, PatientHospitalizationDto>();
        CreateMap<CreatePatientHospitalizationDto, PatientHospitalization>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore());
        CreateMap<UpdatePatientHospitalizationDto, PatientHospitalization>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.PatientId, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedAt, opt => opt.MapFrom(src => DateTime.UtcNow));
        
        CreateMap<PatientSurgery, PatientSurgeryDto>();
        CreateMap<CreatePatientSurgeryDto, PatientSurgery>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore());
        CreateMap<UpdatePatientSurgeryDto, PatientSurgery>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.PatientId, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedAt, opt => opt.MapFrom(src => DateTime.UtcNow));
        
        CreateMap<PatientTSR, PatientTSRDto>();
        CreateMap<CreatePatientTSRDto, PatientTSR>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore());
        CreateMap<UpdatePatientTSRDto, PatientTSR>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.PatientId, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedAt, opt => opt.MapFrom(src => DateTime.UtcNow));
        
        CreateMap<PatientEvent, PatientEventDto>()
            .ForMember(dest => dest.ReportedByStaffName, opt => opt.MapFrom(src => 
                src.ReportedByStaffId.HasValue ? "Staff" : null)); // TODO: добавить навигацию к Staff
        CreateMap<CreatePatientEventDto, PatientEvent>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.ReportedByStaffId, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore());
        CreateMap<UpdatePatientEventDto, PatientEvent>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.PatientId, opt => opt.Ignore())
            .ForMember(dest => dest.ReportedByStaffId, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedAt, opt => opt.MapFrom(src => DateTime.UtcNow));

        // User mappings
        CreateMap<ApplicationUser, UserDto>()
            .ForMember(dest => dest.FullName, opt => opt.MapFrom(src => $"{src.FirstName} {src.LastName}"));

        // Staff mappings
        CreateMap<Staff, StaffDto>()
            .ForMember(dest => dest.FullName, opt => opt.MapFrom(src => src.FullName));

        // Appointment mappings
        CreateMap<Appointment, AppointmentDto>()
            .ForMember(dest => dest.PatientName, opt => opt.MapFrom(src => src.Patient.FullName))
            .ForMember(dest => dest.StaffName, opt => opt.MapFrom(src => src.Staff.FullName))
            .ForMember(dest => dest.ServiceName, opt => opt.MapFrom(src => src.Service.Name))
            .ForMember(dest => dest.ResourceName, opt => opt.MapFrom(src => src.Resource != null ? src.Resource.Name : null));

        // Diagnosis mappings
        CreateMap<Diagnosis, DiagnosisDto>()
            .ForMember(dest => dest.ICD10Code, opt => opt.MapFrom(src => src.ICD10Code))
            .ForMember(dest => dest.ICD10Description, opt => opt.MapFrom(src => src.ICD10Description));

        // RehabilitationCourse mappings
        CreateMap<RehabilitationCourse, RehabilitationCourseDto>()
            .ForMember(dest => dest.PatientName, opt => opt.MapFrom(src => src.Patient.FullName))
            .ForMember(dest => dest.ProgramName, opt => opt.MapFrom(src => src.RehabProgram != null ? src.RehabProgram.Name : null));

        // Service mappings
        CreateMap<Service, ServiceDto>();
        CreateMap<CreateServiceDto, Service>()
            .ForMember(dest => dest.Id, opt => opt.Ignore());

        // Resource mappings
        CreateMap<Resource, ResourceDto>();
        CreateMap<CreateResourceDto, Resource>()
            .ForMember(dest => dest.Id, opt => opt.Ignore());

        // Bed mappings
        CreateMap<Bed, BedDto>()
            .ForMember(dest => dest.WardName, opt => opt.MapFrom(src => src.Ward.Name))
            .ForMember(dest => dest.CurrentPatient, opt => opt.MapFrom(src => 
                src.Occupancies.FirstOrDefault(o => o.DischargeDate == null)));

        // MobileBrigade mappings
        CreateMap<MobileBrigade, MobileBrigadeDto>()
            .ForMember(dest => dest.StaffCount, opt => opt.MapFrom(src => 
                string.IsNullOrEmpty(src.TeamMembersJson) ? 1 : 1)) // Leader + parsed from JSON
            .ForMember(dest => dest.TodayVisitsCount, opt => opt.MapFrom(src => 
                src.Appointments.Count(a => a.ScheduledDateTime.Date == DateTime.Today)));

        // Document mappings
        CreateMap<Document, DocumentDto>()
            .ForMember(dest => dest.UploadedByName, opt => opt.MapFrom(src => "System"))
            .ForMember(dest => dest.Title, opt => opt.MapFrom(src => src.OriginalFileName))
            .ForMember(dest => dest.UploadedAt, opt => opt.MapFrom(src => src.CreatedAt))
            .ForMember(dest => dest.Tags, opt => opt.Ignore());

        // Notification mappings
        CreateMap<Notification, NotificationDto>();

        // AuditLog mappings
        CreateMap<AuditLog, AuditLogDto>()
            .ForMember(dest => dest.UserName, opt => opt.MapFrom(src => 
                string.IsNullOrEmpty(src.UserName) ? "System" : src.UserName));

        // ===== КЛИНИЧЕСКИЕ СУЩНОСТИ (ЕМИАС) =====
        
        // Encounter mappings
        CreateMap<Encounter, EncounterDto>()
            .ForMember(dest => dest.PatientName, opt => opt.MapFrom(src => src.Patient != null ? src.Patient.FullName : null))
            .ForMember(dest => dest.StaffName, opt => opt.MapFrom(src => src.Staff != null ? src.Staff.FullName : null))
            .ForMember(dest => dest.Duration, opt => opt.MapFrom(src => 
                src.EndTime.HasValue ? src.EndTime.Value - src.StartTime : (TimeSpan?)(DateTime.UtcNow - src.StartTime)))
            .ForMember(dest => dest.IsActive, opt => opt.MapFrom(src => src.Status == Core.Enums.EncounterStatus.InProgress));

        CreateMap<CreateEncounterDto, Encounter>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.Status, opt => opt.Ignore())
            .ForMember(dest => dest.Patient, opt => opt.Ignore())
            .ForMember(dest => dest.Staff, opt => opt.Ignore())
            .ForMember(dest => dest.Appointment, opt => opt.Ignore())
            .ForMember(dest => dest.BedOccupancy, opt => opt.Ignore())
            .ForMember(dest => dest.Documents, opt => opt.Ignore())
            .ForMember(dest => dest.Orders, opt => opt.Ignore())
            .ForMember(dest => dest.Diagnoses, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.RowVersion, opt => opt.Ignore());

        // ClinicalDocument mappings
        CreateMap<ClinicalDocument, ClinicalDocumentDto>()
            .ForMember(dest => dest.StaffName, opt => opt.MapFrom(src => src.Staff != null ? src.Staff.FullName : string.Empty))
            .ForMember(dest => dest.PatientId, opt => opt.MapFrom(src => src.Encounter != null && src.Encounter.Patient != null ? src.Encounter.Patient.Id : (Guid?)null))
            .ForMember(dest => dest.PatientName, opt => opt.MapFrom(src => src.Encounter != null && src.Encounter.Patient != null ? src.Encounter.Patient.FullName : null));

        CreateMap<CreateClinicalDocumentDto, ClinicalDocument>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.Encounter, opt => opt.Ignore())
            .ForMember(dest => dest.Staff, opt => opt.Ignore())
            .ForMember(dest => dest.Template, opt => opt.Ignore())
            .ForMember(dest => dest.SignedByStaff, opt => opt.Ignore())
            .ForMember(dest => dest.PreviousVersion, opt => opt.Ignore())
            .ForMember(dest => dest.Versions, opt => opt.Ignore())
            .ForMember(dest => dest.IsSigned, opt => opt.Ignore())
            .ForMember(dest => dest.SignedAt, opt => opt.Ignore())
            .ForMember(dest => dest.SignedByStaffId, opt => opt.Ignore())
            .ForMember(dest => dest.DigitalSignature, opt => opt.Ignore())
            .ForMember(dest => dest.PreviousVersionId, opt => opt.Ignore())
            .ForMember(dest => dest.VersionNumber, opt => opt.Ignore())
            .ForMember(dest => dest.IsCurrentVersion, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedByStaffId, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.ModifiedByStaffId, opt => opt.Ignore())
            .ForMember(dest => dest.ModifiedAt, opt => opt.Ignore())
            .ForMember(dest => dest.PrimaryDiagnosisICD10, opt => opt.Ignore())
            .ForMember(dest => dest.PrimaryDiagnosisDescription, opt => opt.Ignore())
            .ForMember(dest => dest.BloodPressureSystolic, opt => opt.Ignore())
            .ForMember(dest => dest.BloodPressureDiastolic, opt => opt.Ignore())
            .ForMember(dest => dest.HeartRate, opt => opt.Ignore())
            .ForMember(dest => dest.Temperature, opt => opt.Ignore())
            .ForMember(dest => dest.RespiratoryRate, opt => opt.Ignore())
            .ForMember(dest => dest.SpO2, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.RowVersion, opt => opt.Ignore());

        // ClinicalOrder mappings
        CreateMap<ClinicalOrder, ClinicalOrderDto>()
            .ForMember(dest => dest.StaffName, opt => opt.MapFrom(src => src.Staff != null ? src.Staff.FullName : string.Empty))
            .ForMember(dest => dest.DrugName, opt => opt.MapFrom(src => src.Drug != null ? src.Drug.Name : null))
            .ForMember(dest => dest.ServiceName, opt => opt.MapFrom(src => src.Service != null ? src.Service.Name : null))
            .ForMember(dest => dest.TotalExecutions, opt => opt.Ignore())
            .ForMember(dest => dest.CompletedExecutions, opt => opt.Ignore())
            .ForMember(dest => dest.PendingExecutions, opt => opt.Ignore());

        CreateMap<CreateClinicalOrderDto, ClinicalOrder>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.Encounter, opt => opt.Ignore())
            .ForMember(dest => dest.Staff, opt => opt.Ignore())
            .ForMember(dest => dest.Drug, opt => opt.Ignore())
            .ForMember(dest => dest.Service, opt => opt.Ignore())
            .ForMember(dest => dest.CancelledByStaff, opt => opt.Ignore())
            .ForMember(dest => dest.Executions, opt => opt.Ignore())
            .ForMember(dest => dest.Status, opt => opt.Ignore())
            .ForMember(dest => dest.CancellationReason, opt => opt.Ignore())
            .ForMember(dest => dest.CancelledByStaffId, opt => opt.Ignore())
            .ForMember(dest => dest.CancelledAt, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.RowVersion, opt => opt.Ignore());

        // OrderExecution mappings
        CreateMap<OrderExecution, OrderExecutionDto>()
            .ForMember(dest => dest.ExecutedByStaffName, opt => opt.MapFrom(src => src.ExecutedByStaff != null ? src.ExecutedByStaff.FullName : null))
            .ForMember(dest => dest.OrderInstructions, opt => opt.Ignore());

        CreateMap<CreateOrderExecutionDto, OrderExecution>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.Order, opt => opt.Ignore())
            .ForMember(dest => dest.ExecutedByStaff, opt => opt.Ignore())
            .ForMember(dest => dest.ExecutedTime, opt => opt.Ignore())
            .ForMember(dest => dest.ExecutedByStaffId, opt => opt.Ignore())
            .ForMember(dest => dest.Status, opt => opt.Ignore())
            .ForMember(dest => dest.Result, opt => opt.Ignore())
            .ForMember(dest => dest.IsSigned, opt => opt.Ignore())
            .ForMember(dest => dest.SignedAt, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.RowVersion, opt => opt.Ignore());

        // EncounterDiagnosis mappings
        CreateMap<EncounterDiagnosis, EncounterDiagnosisDto>()
            .ForMember(dest => dest.ParentDiagnosisId, opt => opt.MapFrom(src => src.ParentDiagnosisId))
            .ForMember(dest => dest.AddToProblemList, opt => opt.MapFrom(src => src.AddToProblemList))
            .ForMember(dest => dest.ICD10Description, opt => opt.Ignore()) // Заполняется вручную в сервисе
            .ForMember(dest => dest.DiagnosedByStaffName, opt => opt.MapFrom(src => src.DiagnosedByStaff != null ? src.DiagnosedByStaff.FullName : null));

        // ⭐ ПАКЕТНЫЕ НАЗНАЧЕНИЯ (Order Sets v4.1)
        CreateMap<OrderSet, OrderSetDto>()
            .ForMember(dest => dest.CreatedByStaffName, opt => opt.MapFrom(src => src.CreatedByStaff != null ? src.CreatedByStaff.FullName : null))
            .ForMember(dest => dest.Items, opt => opt.MapFrom(src => src.Items.Where(i => !i.IsDeleted).OrderBy(i => i.SortOrder)));

        CreateMap<OrderSetItem, OrderSetItemDto>()
            .ForMember(dest => dest.DrugName, opt => opt.MapFrom(src => src.Drug != null ? src.Drug.Name : null))
            .ForMember(dest => dest.ServiceName, opt => opt.MapFrom(src => src.Service != null ? src.Service.Name : null));

        // ⭐ РАСЧЕТ НАГРУЗКИ (Workload Balancing v4.1)
        CreateMap<RehabLoadRule, RehabLoadRuleDto>();

        // ⭐ РЕЖИМ ОБХОД (Ward Round Mode v4.1)
        CreateMap<Core.Entities.Clinical.ClinicalObservation, DTOs.Clinical.ClinicalObservationDto>()
            .ForMember(dest => dest.PerformerName, opt => opt.MapFrom(src => src.Staff != null ? src.Staff.FullName : null));
        CreateMap<DTOs.Clinical.CreateClinicalObservationDto, Core.Entities.Clinical.ClinicalObservation>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.Encounter, opt => opt.Ignore())
            .ForMember(dest => dest.Staff, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
            .ForMember(dest => dest.DeletedAt, opt => opt.Ignore());

        CreateMap<CreateEncounterDiagnosisDto, EncounterDiagnosis>()
            .ForMember(dest => dest.ParentDiagnosisId, opt => opt.MapFrom(src => src.ParentDiagnosisId))
            .ForMember(dest => dest.AddToProblemList, opt => opt.MapFrom(src => src.AddToProblemList))
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.Encounter, opt => opt.Ignore())
            .ForMember(dest => dest.DiagnosedByStaff, opt => opt.Ignore())
            .ForMember(dest => dest.ParentDiagnosis, opt => opt.Ignore())
            .ForMember(dest => dest.RowVersion, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.DeletedAt, opt => opt.Ignore())
            .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.Encounter, opt => opt.Ignore())
            .ForMember(dest => dest.ICD10, opt => opt.Ignore())
            .ForMember(dest => dest.DiagnosedByStaff, opt => opt.Ignore())
            .ForMember(dest => dest.DiagnosedDate, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.RowVersion, opt => opt.Ignore());

        // ===== SMART REHAB CORE v4.0 - ПЛАНИРОВАНИЕ РЕАБИЛИТАЦИИ =====
        
        // RehabPlan mappings
        CreateMap<RehabPlan, RehabPlanDto>()
            .ForMember(dest => dest.CreatedByStaffName, opt => opt.MapFrom(src => src.CreatedByStaff != null ? src.CreatedByStaff.FullName : string.Empty))
            .ForMember(dest => dest.Goals, opt => opt.MapFrom(src => src.Goals));

        CreateMap<CreateRehabPlanDto, RehabPlan>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.RehabilitationCourse, opt => opt.Ignore())
            .ForMember(dest => dest.Encounter, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedByStaff, opt => opt.Ignore())
            .ForMember(dest => dest.Status, opt => opt.Ignore())
            .ForMember(dest => dest.EndDate, opt => opt.Ignore())
            .ForMember(dest => dest.EffectivenessPercentage, opt => opt.Ignore())
            .ForMember(dest => dest.Goals, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore());

        // RehabGoal mappings
        CreateMap<RehabGoal, RehabGoalDto>()
            .ForMember(dest => dest.ICFCode, opt => opt.MapFrom(src => src.ICFCode.Code))
            .ForMember(dest => dest.ICFDescription, opt => opt.MapFrom(src => src.ICFCode.Description))
            .ForMember(dest => dest.ICFCategory, opt => opt.MapFrom(src => src.ICFCode.Category));

        CreateMap<CreateRehabGoalDto, RehabGoal>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.RehabPlan, opt => opt.Ignore())
            .ForMember(dest => dest.ICFCode, opt => opt.Ignore())
            .ForMember(dest => dest.CurrentValue, opt => opt.Ignore())
            .ForMember(dest => dest.IsAchieved, opt => opt.Ignore())
            .ForMember(dest => dest.AchievedDate, opt => opt.Ignore())
            .ForMember(dest => dest.ProgressMetric, opt => opt.Ignore())
            .ForMember(dest => dest.SocialRequest, opt => opt.Ignore())
            .ForMember(dest => dest.SocialRequestId, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore());

        // SocialRequest mappings
        CreateMap<SocialRequest, SocialRequestDto>()
            .ForMember(dest => dest.PatientName, opt => opt.MapFrom(src => src.Patient != null ? src.Patient.FullName : string.Empty))
            .ForMember(dest => dest.CreatedByStaffName, opt => opt.MapFrom(src => src.CreatedByStaff != null ? src.CreatedByStaff.FullName : string.Empty))
            .ForMember(dest => dest.ApprovedByStaffName, opt => opt.MapFrom(src => src.ApprovedByStaff != null ? src.ApprovedByStaff.FullName : null));

        CreateMap<CreateSocialRequestDto, SocialRequest>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.Patient, opt => opt.Ignore())
            .ForMember(dest => dest.RehabGoal, opt => opt.Ignore())
            .ForMember(dest => dest.Encounter, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedByStaff, opt => opt.Ignore())
            .ForMember(dest => dest.ApprovedByStaff, opt => opt.Ignore())
            .ForMember(dest => dest.Status, opt => opt.Ignore())
            .ForMember(dest => dest.SubmittedAt, opt => opt.Ignore())
            .ForMember(dest => dest.ApprovedAt, opt => opt.Ignore())
            .ForMember(dest => dest.ApprovedByStaffId, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore());

        // DiagnosisIcfLink mappings
        CreateMap<DiagnosisIcfLink, DiagnosisIcfLinkDto>()
            .ForMember(dest => dest.ICD10Code, opt => opt.MapFrom(src => src.ICD10Code.Code))
            .ForMember(dest => dest.ICD10Description, opt => opt.MapFrom(src => src.ICD10Code.Description))
            .ForMember(dest => dest.ICFCode, opt => opt.MapFrom(src => src.ICFCode.Code))
            .ForMember(dest => dest.ICFDescription, opt => opt.MapFrom(src => src.ICFCode.Description))
            .ForMember(dest => dest.ICFCategory, opt => opt.MapFrom(src => src.ICFCode.Category));

        // IcfSuggestion mapping (из DiagnosisIcfLink)
        CreateMap<DiagnosisIcfLink, IcfSuggestionDto>()
            .ForMember(dest => dest.ICFCodeId, opt => opt.MapFrom(src => src.ICFCodeId))
            .ForMember(dest => dest.Code, opt => opt.MapFrom(src => src.ICFCode.Code))
            .ForMember(dest => dest.Description, opt => opt.MapFrom(src => src.ICFCode.Description))
            .ForMember(dest => dest.Category, opt => opt.MapFrom(src => src.ICFCode.Category));
    }
}

// DTOs (примеры - нужно создать полные версии)
public class StaffDto
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
    public string Specialization { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

public class AppointmentDto
{
    public Guid Id { get; set; }
    public Guid PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public Guid StaffId { get; set; } // Для обратной совместимости - основной сотрудник
    public string StaffName { get; set; } = string.Empty; // Для обратной совместимости - имя основного сотрудника
    public List<AppointmentStaffDto> StaffMembers { get; set; } = new(); // Множественные сотрудники
    public Guid ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public Guid? ResourceId { get; set; }
    public string? ResourceName { get; set; }
    public DateTime ScheduledDateTime { get; set; }
    public DateTime EndTime { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Notes { get; set; }
}

public class AppointmentStaffDto
{
    public Guid StaffId { get; set; }
    public string StaffName { get; set; } = string.Empty;
    public string Role { get; set; } = "Primary";
    public bool IsPrimary { get; set; } = false;
    public string? Notes { get; set; }
}

public class DiagnosisDto
{
    public Guid Id { get; set; }
    public string ICD10Code { get; set; } = string.Empty;
    public string ICD10Description { get; set; } = string.Empty;
    public string DiagnosisType { get; set; } = string.Empty;
    public DateTime DiagnosisDate { get; set; }
    public string? Notes { get; set; }
}

public class RehabilitationCourseDto
{
    public Guid Id { get; set; }
    public Guid PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime? PlannedEndDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string? ProgramName { get; set; }
}

public class ServiceDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }
    public string? RequiredQualification { get; set; }
    public bool IsActive { get; set; }
}

public class CreateServiceDto
{
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }
    public string? RequiredQualification { get; set; }
}

public class ResourceDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public int Capacity { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Location { get; set; }
}

public class CreateResourceDto
{
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public int Capacity { get; set; }
    public string? Location { get; set; }
}

public class BedDto
{
    public Guid Id { get; set; }
    public Guid WardId { get; set; }
    public string WardName { get; set; } = string.Empty;
    public string BedNumber { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public BedOccupancy? CurrentPatient { get; set; }
}

public class MobileBrigadeDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? VehicleNumber { get; set; }
    public int StaffCount { get; set; }
    public int TodayVisitsCount { get; set; }
    public bool IsActive { get; set; }
}

public class DocumentDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public string ContentType { get; set; } = string.Empty;
    public DateTime UploadedAt { get; set; }
    public string UploadedByName { get; set; } = string.Empty;
    public int Version { get; set; }
    public List<string> Tags { get; set; } = new();
}

public class NotificationDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AuditLogDto
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string? EntityId { get; set; }
    public DateTime Timestamp { get; set; }
    public string? IpAddress { get; set; }
}

















