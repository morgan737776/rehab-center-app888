using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Entities.Clinical;
using RehabCenter.Core.Entities.Rehab;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data.Configurations;

namespace RehabCenter.Infrastructure.Data;

public class RehabCenterDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>
{
    public RehabCenterDbContext(DbContextOptions<RehabCenterDbContext> options)
        : base(options)
    {
        // ⚡ Performance: Global command timeout to prevent zombie queries blocking connection pool
        // Set to 30 seconds for all database commands
        Database.SetCommandTimeout(30);
    }
    
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        base.OnConfiguring(optionsBuilder);
        
        // ⚡ Performance optimizations for production with 100+ concurrent users
        if (!optionsBuilder.IsConfigured)
        {
            // These are applied when options aren't provided (e.g. in migrations)
            optionsBuilder
                .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking) // Default no-tracking for read queries
                .EnableSensitiveDataLogging(false) // Disable in production
                .EnableDetailedErrors(false); // Disable in production
        }
    }

    // Пациенты и реабилитация
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Diagnosis> Diagnoses => Set<Diagnosis>();
    public DbSet<RehabilitationCourse> RehabilitationCourses => Set<RehabilitationCourse>();
    public DbSet<ProgressMetric> ProgressMetrics => Set<ProgressMetric>();
    public DbSet<Medication> Medications => Set<Medication>();
    public DbSet<MedicalHistoryEntry> MedicalHistoryEntries => Set<MedicalHistoryEntry>();
    public DbSet<Drug> Drugs => Set<Drug>();
    public DbSet<DrugInteraction> DrugInteractions => Set<DrugInteraction>();
    
    // Расширенные данные пациентов (ЭМК v2.0)
    public DbSet<PatientFamilyMember> PatientFamilyMembers => Set<PatientFamilyMember>();
    public DbSet<PatientHospitalization> PatientHospitalizations => Set<PatientHospitalization>();
    public DbSet<PatientSurgery> PatientSurgeries => Set<PatientSurgery>();
    public DbSet<PatientTSR> PatientTSRs => Set<PatientTSR>();
    public DbSet<PatientEvent> PatientEvents => Set<PatientEvent>();

    // Персонал
    public DbSet<Staff> Staff => Set<Staff>();
    public DbSet<StaffAbsence> StaffAbsences => Set<StaffAbsence>();

    // Услуги и ресурсы
    public DbSet<Service> Services => Set<Service>();
    public DbSet<Resource> Resources => Set<Resource>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Equipment> Equipment => Set<Equipment>();
    public DbSet<AppointmentResource> AppointmentResources => Set<AppointmentResource>();
    public DbSet<AppointmentStaff> AppointmentStaff => Set<AppointmentStaff>();
    
    // Связи кабинетов и оборудования
    public DbSet<StaffRoom> StaffRooms => Set<StaffRoom>();
    public DbSet<RoomEquipment> RoomEquipments => Set<RoomEquipment>();
    public DbSet<StaffEquipment> StaffEquipments => Set<StaffEquipment>();
    
    // Связи услуг с сотрудниками, кабинетами и оборудованием
    public DbSet<ServiceStaff> ServiceStaffs => Set<ServiceStaff>();
    public DbSet<ServiceRoom> ServiceRooms => Set<ServiceRoom>();
    public DbSet<ServiceEquipment> ServiceEquipments => Set<ServiceEquipment>();

    // Назначения и процедуры
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<ProcedureLog> ProcedureLogs => Set<ProcedureLog>();
    public DbSet<ProcedureConclusion> ProcedureConclusions => Set<ProcedureConclusion>();

    // Стационар
    public DbSet<Ward> Wards => Set<Ward>();
    public DbSet<Bed> Beds => Set<Bed>();
    public DbSet<BedOccupancy> BedOccupancies => Set<BedOccupancy>();
    public DbSet<BedsideProcedure> BedsideProcedures => Set<BedsideProcedure>();
    public DbSet<BedQueueRequest> BedQueueRequests => Set<BedQueueRequest>();

    // Мобильные бригады
    public DbSet<MobileBrigade> MobileBrigades => Set<MobileBrigade>();
    public DbSet<MobileBrigadeMember> MobileBrigadeMembers => Set<MobileBrigadeMember>();
    public DbSet<MobileVisit> MobileVisits => Set<MobileVisit>();
    public DbSet<VisitReport> VisitReports => Set<VisitReport>();
    public DbSet<ReportMedia> ReportMedia => Set<ReportMedia>();
    public DbSet<VisitService> VisitServices => Set<VisitService>();
    public DbSet<RouteOptimization> RouteOptimizations => Set<RouteOptimization>();
    public DbSet<GPSTrackingPoint> GPSTrackingPoints => Set<GPSTrackingPoint>();

    // Документы
    public DbSet<Document> Documents => Set<Document>();

    // Справочники
    public DbSet<ICD10Code> ICD10Codes => Set<ICD10Code>();
    public DbSet<ICFCode> ICFCodes => Set<ICFCode>();
    public DbSet<RehabProgram> RehabPrograms => Set<RehabProgram>();
    public DbSet<RehabProgramService> RehabProgramServices => Set<RehabProgramService>();
    public DbSet<RehabProgramICFMapping> RehabProgramICFMappings => Set<RehabProgramICFMapping>();
    public DbSet<RehabProgramDiagnosisMapping> RehabProgramDiagnosisMappings => Set<RehabProgramDiagnosisMapping>();
    
    // Smart Rehab Core v4.0 - Планирование реабилитации
    public DbSet<RehabPlan> RehabPlans => Set<RehabPlan>();
    public DbSet<RehabGoal> RehabGoals => Set<RehabGoal>();
    public DbSet<SocialRequest> SocialRequests => Set<SocialRequest>();
    public DbSet<DiagnosisIcfLink> DiagnosisIcfLinks => Set<DiagnosisIcfLink>();
    
    // Rehab Core - Эпизоды реабилитации и МДБ
    public DbSet<RehabCycle> RehabCycles => Set<RehabCycle>();
    public DbSet<MdtMeeting> MdtMeetings => Set<MdtMeeting>();
    
    // ⭐ РАСЧЕТ НАГРУЗКИ (Workload Balancing v4.1)
    public DbSet<RehabLoadRule> RehabLoadRules => Set<RehabLoadRule>();

    // Система
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<UserSettings> UserSettings => Set<UserSettings>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();

    // Smart Phrases (Умные фразы для быстрого ввода)
    public DbSet<SmartPhrase> SmartPhrases => Set<SmartPhrase>();
    public DbSet<UserActivityLog> UserActivityLogs => Set<UserActivityLog>();
    public DbSet<DeviceToken> DeviceTokens => Set<DeviceToken>();
    public DbSet<FeatureFlag> FeatureFlags => Set<FeatureFlag>();
    public DbSet<EventStore> EventStore => Set<EventStore>();
    public DbSet<AggregateSnapshot> AggregateSnapshots => Set<AggregateSnapshot>();

    // Биллинг и финансы
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceItem> InvoiceItems => Set<InvoiceItem>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Contract> Contracts => Set<Contract>();

    // Документы и шаблоны
    public DbSet<DocumentTemplate> DocumentTemplates => Set<DocumentTemplate>();
    public DbSet<GeneratedDocument> GeneratedDocuments => Set<GeneratedDocument>();

    // Контроль качества
    public DbSet<Checklist> Checklists => Set<Checklist>();
    public DbSet<ChecklistItem> ChecklistItems => Set<ChecklistItem>();
    public DbSet<ChecklistCompletion> ChecklistCompletions => Set<ChecklistCompletion>();
    public DbSet<ChecklistItemCompletion> ChecklistItemCompletions => Set<ChecklistItemCompletion>();
    public DbSet<AuditLogEntry> AuditLogEntries => Set<AuditLogEntry>();
    
    // Расширенный контроль качества
    public DbSet<QualityIndicator> QualityIndicators => Set<QualityIndicator>();
    public DbSet<QualityIndicatorThreshold> QualityIndicatorThresholds => Set<QualityIndicatorThreshold>();
    public DbSet<QualityMetricValue> QualityMetricValues => Set<QualityMetricValue>();
    public DbSet<QualityIncident> QualityIncidents => Set<QualityIncident>();
    public DbSet<QualityIncidentComment> QualityIncidentComments => Set<QualityIncidentComment>();
    public DbSet<QualityIncidentHistory> QualityIncidentHistories => Set<QualityIncidentHistory>();
    public DbSet<QualityImprovementPlan> QualityImprovementPlans => Set<QualityImprovementPlan>();
    public DbSet<QualityImprovementAction> QualityImprovementActions => Set<QualityImprovementAction>();
    public DbSet<QualityStandard> QualityStandards => Set<QualityStandard>();
    public DbSet<ComplianceCheck> ComplianceChecks => Set<ComplianceCheck>();
    public DbSet<PatientSatisfactionSurvey> PatientSatisfactionSurveys => Set<PatientSatisfactionSurvey>();
    public DbSet<SurveyQuestion> SurveyQuestions => Set<SurveyQuestion>();
    public DbSet<SurveyResponse> SurveyResponses => Set<SurveyResponse>();
    public DbSet<SurveyAnswer> SurveyAnswers => Set<SurveyAnswer>();

    // Социальный мониторинг
    public DbSet<CallRecord> CallRecords => Set<CallRecord>();
    public DbSet<CommitteeAppointment> CommitteeAppointments => Set<CommitteeAppointment>();
    public DbSet<CommitteeMember> CommitteeMembers => Set<CommitteeMember>();
    public DbSet<WaitingListEntry> WaitingListEntries => Set<WaitingListEntry>();
    public DbSet<Blacklist> Blacklists => Set<Blacklist>();

    // Мессенджер
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<ConversationParticipant> ConversationParticipants => Set<ConversationParticipant>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<MessageRead> MessageReads => Set<MessageRead>();
    public DbSet<MessageReaction> MessageReactions => Set<MessageReaction>();

    // Клинические сущности (ЕМИАС)
    public DbSet<Encounter> Encounters => Set<Encounter>();
    public DbSet<ClinicalDocument> ClinicalDocuments => Set<ClinicalDocument>();
    public DbSet<ClinicalOrder> ClinicalOrders => Set<ClinicalOrder>();
    public DbSet<OrderExecution> OrderExecutions => Set<OrderExecution>();
    
    // ⭐ ПАКЕТНЫЕ НАЗНАЧЕНИЯ (Order Sets v4.1)
    public DbSet<OrderSet> OrderSets => Set<OrderSet>();
    public DbSet<OrderSetItem> OrderSetItems => Set<OrderSetItem>();
    
    // V4.0: Умные осмотры (Smart Assessments)
    public DbSet<DocTemplate> DocTemplates => Set<DocTemplate>();
    public DbSet<DocumentAttachment> DocumentAttachments => Set<DocumentAttachment>();
    public DbSet<EncounterDiagnosis> EncounterDiagnoses => Set<EncounterDiagnosis>();
    
    // V4.0: Structured Clinical Data
    public DbSet<ClinicalObservation> ClinicalObservations => Set<ClinicalObservation>();
    public DbSet<RehabScaleAssessment> RehabScaleAssessments => Set<RehabScaleAssessment>();

    // Интеграции
    public DbSet<RehabCenter.Infrastructure.Data.Entities.IntegrationLog> IntegrationLogs => Set<RehabCenter.Infrastructure.Data.Entities.IntegrationLog>();

    // MDM (Master Data Management)
    public DbSet<DataConflictTicket> DataConflictTickets => Set<DataConflictTicket>();

    // Break-glass Access (Экстренный доступ)
    public DbSet<BreakGlassAccess> BreakGlassAccesses => Set<BreakGlassAccess>();

    // МОДУЛЬ 5: Гранулярное управление согласиями
    public DbSet<PatientConsent> PatientConsents => Set<PatientConsent>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Применяем конфигурации с валидацией на уровне БД
        builder.ApplyConfiguration(new PatientConfiguration());
        builder.ApplyConfiguration(new PatientFamilyMemberConfiguration());
        builder.ApplyConfiguration(new PatientHospitalizationConfiguration());
        builder.ApplyConfiguration(new PatientSurgeryConfiguration());
        builder.ApplyConfiguration(new PatientTSRConfiguration());
        builder.ApplyConfiguration(new PatientEventConfiguration());
        builder.ApplyConfiguration(new StaffConfiguration());
        builder.ApplyConfiguration(new ServiceConfiguration());
        builder.ApplyConfiguration(new AppointmentConfiguration());
        builder.ApplyConfiguration(new ProcedureConclusionConfiguration());
        
        // Клинические сущности (ЕМИАС)
        builder.ApplyConfiguration(new EncounterConfiguration());
        builder.ApplyConfiguration(new ClinicalDocumentConfiguration());
        builder.ApplyConfiguration(new ClinicalOrderConfiguration());
        builder.ApplyConfiguration(new OrderExecutionConfiguration());
        builder.ApplyConfiguration(new EncounterDiagnosisConfiguration());
        
        // Диагнозы пациентов (Problem List Management v4.1)
        builder.ApplyConfiguration(new DiagnosisConfiguration());
        
        // ⭐ ПАКЕТНЫЕ НАЗНАЧЕНИЯ (Order Sets v4.1)
        builder.ApplyConfiguration(new OrderSetConfiguration());
        builder.ApplyConfiguration(new OrderSetItemConfiguration());
        
        // ⭐ РАСЧЕТ НАГРУЗКИ (Workload Balancing v4.1)
        builder.ApplyConfiguration(new RehabLoadRuleConfiguration());
        
        // V4.0: Умные осмотры (Smart Assessments)
        builder.ApplyConfiguration(new DocTemplateConfiguration());
        builder.ApplyConfiguration(new DocumentAttachmentConfiguration());
        
        // Программы реабилитации
        builder.ApplyConfiguration(new RehabProgramServiceConfiguration());
        builder.ApplyConfiguration(new RehabProgramICFMappingConfiguration());
        builder.ApplyConfiguration(new RehabProgramDiagnosisMappingConfiguration());
        
        // Связи услуг с сотрудниками, кабинетами и оборудованием
        builder.ApplyConfiguration(new ServiceStaffConfiguration());
        builder.ApplyConfiguration(new ServiceRoomConfiguration());
        builder.ApplyConfiguration(new ServiceEquipmentConfiguration());
        
        // Smart Rehab Core v4.0 - Планирование реабилитации
        builder.ApplyConfiguration(new ICFCodeConfiguration());
        builder.ApplyConfiguration(new RehabPlanConfiguration());
        builder.ApplyConfiguration(new RehabGoalConfiguration());
        builder.ApplyConfiguration(new SocialRequestConfiguration());
        builder.ApplyConfiguration(new DiagnosisIcfLinkConfiguration());
        
        // Rehab Core - Эпизоды реабилитации и МДБ
        builder.ApplyConfiguration(new RehabCycleConfiguration());
        builder.ApplyConfiguration(new MdtMeetingConfiguration());
        
        // Break-glass Access (Экстренный доступ)
        builder.ApplyConfiguration(new BreakGlassAccessConfiguration());

        // Настройка индексов
        builder.Entity<Patient>()
            .HasIndex(p => p.SNILS);

        builder.Entity<Patient>()
            .HasIndex(p => p.Email);

        builder.Entity<Staff>()
            .HasIndex(s => s.Email);

        builder.Entity<Appointment>()
            .HasIndex(a => new { a.ScheduledDateTime, a.ActualEndTime });

        builder.Entity<RefreshToken>()
            .HasIndex(rt => rt.Token);

        builder.Entity<AuditLog>()
            .HasIndex(al => al.Timestamp);

        // Настройка связей
        // Diagnosis-Patient связь теперь настроена в DiagnosisConfiguration

        builder.Entity<RehabilitationCourse>()
            .HasOne(rc => rc.Patient)
            .WithMany(p => p.RehabilitationCourses)
            .HasForeignKey(rc => rc.PatientId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<RehabilitationCourse>()
            .HasOne(rc => rc.AssignedMobileBrigade)
            .WithMany()
            .HasForeignKey(rc => rc.AssignedMobileBrigadeId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<MobileVisit>()
            .HasOne(v => v.RehabilitationCourse)
            .WithMany(c => c.MobileVisits)
            .HasForeignKey(v => v.RehabilitationCourseId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<Appointment>()
            .HasOne(a => a.Patient)
            .WithMany()
            .HasForeignKey(a => a.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Appointment>()
            .HasOne(a => a.Staff)
            .WithMany()
            .HasForeignKey(a => a.StaffId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Appointment>()
            .HasOne(a => a.Room)
            .WithMany(r => r.Appointments)
            .HasForeignKey(a => a.RoomId)
            .OnDelete(DeleteBehavior.SetNull);

        // Связь Appointment с RehabProgramService
        builder.Entity<Appointment>()
            .HasOne(a => a.RehabProgramService)
            .WithMany()
            .HasForeignKey(a => a.RehabProgramServiceId)
            .OnDelete(DeleteBehavior.SetNull);

        // Связь Appointment с RehabilitationCourse (для обратной совместимости)
        builder.Entity<Appointment>()
            .HasOne(a => a.Course)
            .WithMany(c => c.Appointments)
            .HasForeignKey(a => a.CourseId)
            .OnDelete(DeleteBehavior.SetNull);

        // Настройка связей для AppointmentResource (many-to-many)
        builder.Entity<AppointmentResource>()
            .HasKey(ar => ar.Id);

        builder.Entity<AppointmentResource>()
            .HasOne(ar => ar.Appointment)
            .WithMany(a => a.AppointmentResources)
            .HasForeignKey(ar => ar.AppointmentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<AppointmentResource>()
            .HasOne(ar => ar.Resource)
            .WithMany(r => r.AppointmentResources)
            .HasForeignKey(ar => ar.ResourceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<AppointmentResource>()
            .HasIndex(ar => new { ar.AppointmentId, ar.ResourceId });

        // Настройка связей для Room
        builder.Entity<Room>()
            .HasOne(r => r.Resource)
            .WithMany()
            .HasForeignKey(r => r.ResourceId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<Room>()
            .HasOne(r => r.PrimaryStaff)
            .WithMany(s => s.PrimaryRooms)
            .HasForeignKey(r => r.PrimaryStaffId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<Room>()
            .HasMany(r => r.Appointments)
            .WithOne(a => a.Room)
            .HasForeignKey(a => a.RoomId)
            .OnDelete(DeleteBehavior.SetNull);

        // Конфигурация Resource
        // Используем колонку Type (text) с конвертером string <-> enum через int
        builder.Entity<Resource>()
            .Property(r => r.ResourceType)
            .HasColumnName("Type")
            .HasConversion(
                v => ((int)v).ToString(),  // Enum -> string (для сохранения в БД)
                v => (ResourceType)int.Parse(v));  // string -> Enum (для чтения из БД)

        // Индексы для оптимизации запросов ресурсов
        builder.Entity<Resource>()
            .HasIndex(r => new { r.ResourceType, r.AvailabilityStatus, r.IsActive });

        builder.Entity<Resource>()
            .HasIndex(r => r.EntityId);

        builder.Entity<AppointmentResource>()
            .HasIndex(ar => new { ar.ResourceId, ar.StartTime, ar.EndTime });

        // Настройка связей для AppointmentStaff (many-to-many)
        builder.Entity<AppointmentStaff>()
            .HasKey(as_ => as_.Id);

        builder.Entity<AppointmentStaff>()
            .HasOne(as_ => as_.Appointment)
            .WithMany(a => a.AppointmentStaff)
            .HasForeignKey(as_ => as_.AppointmentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<AppointmentStaff>()
            .HasOne(as_ => as_.Staff)
            .WithMany()
            .HasForeignKey(as_ => as_.StaffId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<AppointmentStaff>()
            .HasIndex(as_ => new { as_.AppointmentId, as_.StaffId })
            .IsUnique();

        builder.Entity<AppointmentStaff>()
            .HasIndex(as_ => new { as_.StaffId, as_.IsPrimary });

        builder.Entity<Bed>()
            .HasOne(b => b.Ward)
            .WithMany(w => w.Beds)
            .HasForeignKey(b => b.WardId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<BedOccupancy>()
            .HasOne(bo => bo.Bed)
            .WithMany(b => b.Occupancies)
            .HasForeignKey(bo => bo.BedId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<BedOccupancy>()
            .HasOne(bo => bo.Patient)
            .WithMany(p => p.BedOccupancies)
            .HasForeignKey(bo => bo.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<BedQueueRequest>()
            .HasOne(bqr => bqr.Patient)
            .WithMany()
            .HasForeignKey(bqr => bqr.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<BedQueueRequest>()
            .HasOne(bqr => bqr.RequestedWard)
            .WithMany()
            .HasForeignKey(bqr => bqr.RequestedWardId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<BedQueueRequest>()
            .HasOne(bqr => bqr.AssignedBed)
            .WithMany()
            .HasForeignKey(bqr => bqr.AssignedBedId)
            .OnDelete(DeleteBehavior.SetNull);

        // Настройка связи Staff <-> ApplicationUser (one-to-one)
        builder.Entity<Staff>()
            .HasOne(s => s.User)
            .WithOne(u => u.Staff)
            .HasForeignKey<Staff>(s => s.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        // Настройка связей для новых сущностей
        builder.Entity<Medication>()
            .HasOne(m => m.Patient)
            .WithMany(p => p.Medications)
            .HasForeignKey(m => m.PatientId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Medication>()
            .HasOne(m => m.PrescribedByStaff)
            .WithMany()
            .HasForeignKey(m => m.PrescribedByStaffId)
            .OnDelete(DeleteBehavior.SetNull);

        // Связь Medication с ClinicalOrder
        builder.Entity<Medication>()
            .HasOne(m => m.ClinicalOrder)
            .WithMany()
            .HasForeignKey(m => m.ClinicalOrderId)
            .OnDelete(DeleteBehavior.SetNull);

        // Связь Medication с Appointment
        builder.Entity<Medication>()
            .HasOne(m => m.Appointment)
            .WithMany()
            .HasForeignKey(m => m.AppointmentId)
            .OnDelete(DeleteBehavior.SetNull);

        // Связь Medication с Drug
        builder.Entity<Medication>()
            .HasOne(m => m.Drug)
            .WithMany()
            .HasForeignKey(m => m.DrugId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<MedicalHistoryEntry>()
            .HasOne(e => e.Patient)
            .WithMany(p => p.MedicalHistoryEntries)
            .HasForeignKey(e => e.PatientId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<MedicalHistoryEntry>()
            .HasOne(e => e.CreatedByStaff)
            .WithMany()
            .HasForeignKey(e => e.CreatedByStaffId)
            .OnDelete(DeleteBehavior.SetNull);

        // Настройка связей для биллинга
        builder.Entity<Invoice>()
            .HasOne(i => i.Patient)
            .WithMany()
            .HasForeignKey(i => i.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Invoice>()
            .HasOne(i => i.Course)
            .WithMany()
            .HasForeignKey(i => i.CourseId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<Invoice>()
            .HasOne(i => i.CreatedByStaff)
            .WithMany()
            .HasForeignKey(i => i.CreatedByStaffId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<InvoiceItem>()
            .HasOne(ii => ii.Invoice)
            .WithMany(i => i.Items)
            .HasForeignKey(ii => ii.InvoiceId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<InvoiceItem>()
            .HasOne(ii => ii.Service)
            .WithMany()
            .HasForeignKey(ii => ii.ServiceId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<InvoiceItem>()
            .HasOne(ii => ii.Appointment)
            .WithMany()
            .HasForeignKey(ii => ii.AppointmentId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<Payment>()
            .HasOne(p => p.Invoice)
            .WithMany(i => i.Payments)
            .HasForeignKey(p => p.InvoiceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Payment>()
            .HasOne(p => p.ProcessedByStaff)
            .WithMany()
            .HasForeignKey(p => p.ProcessedByStaffId)
            .OnDelete(DeleteBehavior.SetNull);

        // Настройка связей для договоров
        builder.Entity<Contract>()
            .HasOne(c => c.Patient)
            .WithMany()
            .HasForeignKey(c => c.PatientId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<Contract>()
            .HasIndex(c => c.ContractNumber);

        builder.Entity<Contract>()
            .HasIndex(c => c.ContractDate);

        builder.Entity<Contract>()
            .HasIndex(c => new { c.Type, c.ContractDate });

        builder.Entity<Contract>()
            .HasIndex(c => c.FullName);

        builder.Entity<Contract>()
            .Property(c => c.Type)
            .HasConversion<int>();

        builder.Entity<Contract>()
            .Property(c => c.ReferralSource)
            .HasConversion<int>();

        builder.Entity<Contract>()
            .Property(c => c.CourseType)
            .HasConversion<int>();

        builder.Entity<Contract>()
            .Property(c => c.Gender)
            .HasConversion<int>();

        builder.Entity<Contract>()
            .Property(c => c.DisabilityGroup)
            .HasConversion<int>();

        builder.Entity<Contract>()
            .Property(c => c.MobilityMethod)
            .HasConversion<int>();

        // Настройка RowVersion для Optimistic Concurrency (PostgreSQL)
        // Значение генерируется в коде перед сохранением
        builder.Entity<Contract>()
            .Property(c => c.RowVersion)
            .IsRequired();

        // Настройка связей для документов и шаблонов
        builder.Entity<GeneratedDocument>()
            .HasOne(gd => gd.Template)
            .WithMany()
            .HasForeignKey(gd => gd.TemplateId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<GeneratedDocument>()
            .HasOne(gd => gd.Patient)
            .WithMany()
            .HasForeignKey(gd => gd.PatientId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<GeneratedDocument>()
            .HasOne(gd => gd.SignedByStaff)
            .WithMany()
            .HasForeignKey(gd => gd.SignedByStaffId)
            .OnDelete(DeleteBehavior.SetNull);

        // Настройка связей для контроля качества
        builder.Entity<ChecklistItem>()
            .HasOne(ci => ci.Checklist)
            .WithMany(c => c.Items)
            .HasForeignKey(ci => ci.ChecklistId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<ChecklistCompletion>()
            .HasOne(cc => cc.Checklist)
            .WithMany(c => c.Completions)
            .HasForeignKey(cc => cc.ChecklistId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ChecklistCompletion>()
            .HasOne(cc => cc.CompletedByStaff)
            .WithMany()
            .HasForeignKey(cc => cc.CompletedByStaffId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ChecklistItemCompletion>()
            .HasOne(cic => cic.Completion)
            .WithMany(cc => cc.ItemCompletions)
            .HasForeignKey(cic => cic.CompletionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<ChecklistItemCompletion>()
            .HasOne(cic => cic.ChecklistItem)
            .WithMany()
            .HasForeignKey(cic => cic.ChecklistItemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<AuditLogEntry>()
            .HasOne(ale => ale.AuditedByStaff)
            .WithMany()
            .HasForeignKey(ale => ale.AuditedByStaffId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<AuditLogEntry>()
            .HasOne(ale => ale.ChecklistCompletion)
            .WithMany()
            .HasForeignKey(ale => ale.ChecklistCompletionId)
            .OnDelete(DeleteBehavior.SetNull);

        // Настройка связей для мобильной реабилитации
        builder.Entity<MobileVisit>()
            .HasOne(v => v.MobileBrigade)
            .WithMany(b => b.Visits)
            .HasForeignKey(v => v.MobileBrigadeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<MobileVisit>()
            .HasOne(v => v.Patient)
            .WithMany()
            .HasForeignKey(v => v.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<MobileVisit>()
            .HasOne(v => v.Appointment)
            .WithMany()
            .HasForeignKey(v => v.AppointmentId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<VisitReport>()
            .HasOne(r => r.Visit)
            .WithOne(v => v.VisitReport)
            .HasForeignKey<VisitReport>(r => r.VisitId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<ReportMedia>()
            .HasOne(m => m.Report)
            .WithMany(r => r.MediaFiles)
            .HasForeignKey(m => m.ReportId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<VisitService>()
            .HasOne(vs => vs.Visit)
            .WithMany(v => v.VisitServices)
            .HasForeignKey(vs => vs.VisitId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<VisitService>()
            .HasOne(vs => vs.Service)
            .WithMany()
            .HasForeignKey(vs => vs.ServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<VisitService>()
            .HasOne(vs => vs.Staff)
            .WithMany()
            .HasForeignKey(vs => vs.StaffId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<RouteOptimization>()
            .HasOne(ro => ro.MobileBrigade)
            .WithMany(b => b.RouteOptimizations)
            .HasForeignKey(ro => ro.MobileBrigadeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<GPSTrackingPoint>()
            .HasOne(gp => gp.MobileBrigade)
            .WithMany(b => b.GPSTrackingPoints)
            .HasForeignKey(gp => gp.MobileBrigadeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<GPSTrackingPoint>()
            .HasOne(gp => gp.Visit)
            .WithMany()
            .HasForeignKey(gp => gp.VisitId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<MobileBrigadeMember>()
            .HasOne(mbm => mbm.MobileBrigade)
            .WithMany(b => b.TeamMembers)
            .HasForeignKey(mbm => mbm.MobileBrigadeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<MobileBrigadeMember>()
            .HasOne(mbm => mbm.Staff)
            .WithMany()
            .HasForeignKey(mbm => mbm.StaffId)
            .OnDelete(DeleteBehavior.Restrict);

        // Индексы для оптимизации запросов
        builder.Entity<MobileVisit>()
            .HasIndex(v => new { v.ScheduledDateTime, v.Status });

        builder.Entity<GPSTrackingPoint>()
            .HasIndex(gp => new { gp.MobileBrigadeId, gp.Timestamp });

        builder.Entity<RouteOptimization>()
            .HasIndex(ro => ro.ScheduledDate);

        // Настройка связи UserSettings -> ApplicationUser (one-to-one)
        builder.Entity<UserSettings>()
            .HasOne(us => us.User)
            .WithOne(u => u.UserSettings)
            .HasForeignKey<UserSettings>(us => us.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<UserSettings>()
            .HasIndex(us => us.UserId)
            .IsUnique();

        // Фильтр для мягкого удаления
        builder.Entity<Patient>().HasQueryFilter(p => !p.IsDeleted);
        builder.Entity<Staff>().HasQueryFilter(s => !s.IsDeleted);
        builder.Entity<Service>().HasQueryFilter(s => !s.IsDeleted);
        builder.Entity<Resource>().HasQueryFilter(r => !r.IsDeleted);
        builder.Entity<MobileBrigade>().HasQueryFilter(mb => !mb.IsDeleted);
        builder.Entity<MobileVisit>().HasQueryFilter(mv => !mv.IsDeleted);
        builder.Entity<MobileBrigadeMember>().HasQueryFilter(mbm => !mbm.IsDeleted);
        builder.Entity<FeatureFlag>().HasQueryFilter(ff => !ff.IsDeleted);
        builder.Entity<EventStore>().HasQueryFilter(es => !es.IsDeleted);
        builder.Entity<AggregateSnapshot>().HasQueryFilter(sn => !sn.IsDeleted);
        builder.Entity<CallRecord>().HasQueryFilter(cr => !cr.IsDeleted);
        // Явная конфигурация CommitteeAppointments для EF Core
        builder.Entity<CommitteeAppointment>(entity =>
        {
            entity.ToTable("CommitteeAppointments", "public");
            entity.HasKey(e => e.Id);
            entity.HasQueryFilter(ca => !ca.IsDeleted);
            
            // Индексы для оптимизации запросов (проверяем, не созданы ли они уже ниже)
            // Основной индекс уже создан ниже (строка ~728), поэтому здесь не дублируем
        });
        
        builder.Entity<CommitteeMember>(entity =>
        {
            entity.ToTable("CommitteeMembers", "public");
            entity.HasKey(e => e.Id);
            entity.HasQueryFilter(cm => !cm.IsDeleted);
        });
        builder.Entity<WaitingListEntry>().HasQueryFilter(wle => !wle.IsDeleted);
        builder.Entity<Blacklist>().HasQueryFilter(bl => !bl.IsDeleted);

        // Индексы для FeatureFlags
        builder.Entity<FeatureFlag>()
            .HasIndex(ff => ff.Name)
            .IsUnique();

        builder.Entity<FeatureFlag>()
            .Property(ff => ff.Type)
            .HasConversion<int>();

        // Настройка ValueConverter для всех DateTime - автоматическое преобразование в UTC
        var dateTimeConverter = new DateTimeUtcValueConverter();
        var nullableDateTimeConverter = new NullableDateTimeUtcValueConverter();

        // Применяем конвертер ко всем DateTime свойствам всех сущностей
        foreach (var entityType in builder.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                if (property.ClrType == typeof(DateTime))
                {
                    property.SetValueConverter(dateTimeConverter);
                }
                else if (property.ClrType == typeof(DateTime?))
                {
                    property.SetValueConverter(nullableDateTimeConverter);
                }
            }
        }

        // Настройка связей для социального мониторинга
        builder.Entity<CallRecord>()
            .HasOne(cr => cr.Operator)
            .WithMany()
            .HasForeignKey(cr => cr.OperatorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<CallRecord>()
            .HasOne(cr => cr.Patient)
            .WithMany()
            .HasForeignKey(cr => cr.PatientId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<CallRecord>()
            .HasIndex(cr => cr.CallNumber)
            .IsUnique();

        builder.Entity<CallRecord>()
            .HasIndex(cr => new { cr.LastName, cr.FirstName, cr.MiddleName });

        builder.Entity<CommitteeAppointment>()
            .HasOne(ca => ca.CallRecord)
            .WithMany(cr => cr.CommitteeAppointments)
            .HasForeignKey(ca => ca.CallRecordId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<CommitteeAppointment>()
            .HasOne(ca => ca.Patient)
            .WithMany()
            .HasForeignKey(ca => ca.PatientId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<CommitteeAppointment>()
            .HasOne(ca => ca.WaitingListEntry)
            .WithOne(wle => wle.CommitteeAppointment)
            .HasForeignKey<CommitteeAppointment>(ca => ca.WaitingListEntryId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<CommitteeAppointment>()
            .HasIndex(ca => new { ca.ScheduledDateTime, ca.Floor, ca.CommitteeType });

        builder.Entity<CommitteeMember>()
            .HasOne(cm => cm.CommitteeAppointment)
            .WithMany(ca => ca.CommitteeMembers)
            .HasForeignKey(cm => cm.CommitteeAppointmentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<CommitteeMember>()
            .HasOne(cm => cm.Staff)
            .WithMany()
            .HasForeignKey(cm => cm.StaffId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<WaitingListEntry>()
            .HasOne(wle => wle.CallRecord)
            .WithMany()
            .HasForeignKey(wle => wle.CallRecordId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<WaitingListEntry>()
            .HasOne(wle => wle.Patient)
            .WithMany()
            .HasForeignKey(wle => wle.PatientId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<WaitingListEntry>()
            .HasIndex(wle => new { wle.CommitteeType, wle.Floor, wle.IsActive, wle.Priority });

        builder.Entity<Blacklist>()
            .HasOne(bl => bl.AddedByStaff)
            .WithMany()
            .HasForeignKey(bl => bl.AddedByStaffId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Blacklist>()
            .HasOne(bl => bl.CallRecord)
            .WithMany()
            .HasForeignKey(bl => bl.CallRecordId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<Blacklist>()
            .HasOne(bl => bl.CommitteeAppointment)
            .WithMany()
            .HasForeignKey(bl => bl.CommitteeAppointmentId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<Blacklist>()
            .HasIndex(bl => new { bl.LastName, bl.FirstName, bl.MiddleName });

        // Настройка связи Document с CommitteeAppointment
        builder.Entity<Document>()
            .HasOne(d => d.CommitteeAppointment)
            .WithMany()
            .HasForeignKey(d => d.CommitteeAppointmentId)
            .OnDelete(DeleteBehavior.SetNull);

        // Настройка связи Document с ProcedureConclusion
        builder.Entity<Document>()
            .HasOne(d => d.ProcedureConclusion)
            .WithMany(pc => pc.Documents)
            .HasForeignKey(d => d.ProcedureConclusionId)
            .OnDelete(DeleteBehavior.Cascade);

        // Настройка связей для мессенджера
        builder.Entity<Conversation>()
            .HasOne(c => c.CreatedBy)
            .WithMany()
            .HasForeignKey(c => c.CreatedById)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Conversation>()
            .HasIndex(c => new { c.Type, c.LastMessageAt });

        builder.Entity<ConversationParticipant>()
            .HasOne(cp => cp.Conversation)
            .WithMany(c => c.Participants)
            .HasForeignKey(cp => cp.ConversationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<ConversationParticipant>()
            .HasOne(cp => cp.User)
            .WithMany()
            .HasForeignKey(cp => cp.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ConversationParticipant>()
            .HasIndex(cp => new { cp.ConversationId, cp.UserId })
            .IsUnique();

        builder.Entity<ConversationParticipant>()
            .HasIndex(cp => new { cp.UserId, cp.IsActive, cp.LastReadAt });

        builder.Entity<ConversationParticipant>()
            .Property(cp => cp.Role)
            .HasConversion<int>();

        builder.Entity<MessageReaction>()
            .HasOne(mr => mr.Message)
            .WithMany(m => m.Reactions)
            .HasForeignKey(mr => mr.MessageId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<MessageReaction>()
            .HasOne(mr => mr.User)
            .WithMany()
            .HasForeignKey(mr => mr.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<MessageReaction>()
            .HasIndex(mr => new { mr.MessageId, mr.UserId, mr.Emoji })
            .IsUnique();

        builder.Entity<Message>()
            .HasOne(m => m.Conversation)
            .WithMany(c => c.Messages)
            .HasForeignKey(m => m.ConversationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Message>()
            .HasOne(m => m.Sender)
            .WithMany()
            .HasForeignKey(m => m.SenderId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Message>()
            .HasOne(m => m.ReplyToMessage)
            .WithMany()
            .HasForeignKey(m => m.ReplyToMessageId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<Message>()
            .HasIndex(m => new { m.ConversationId, m.SentAt });

        builder.Entity<Message>()
            .HasIndex(m => m.SenderId);

        builder.Entity<MessageRead>()
            .HasOne(mr => mr.Message)
            .WithMany(m => m.ReadBy)
            .HasForeignKey(mr => mr.MessageId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<MessageRead>()
            .HasOne(mr => mr.User)
            .WithMany()
            .HasForeignKey(mr => mr.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<MessageRead>()
            .HasIndex(mr => new { mr.MessageId, mr.UserId })
            .IsUnique();

        builder.Entity<MessageRead>()
            .HasIndex(mr => new { mr.UserId, mr.ReadAt });

        // Настройка связей для расширенного контроля качества
        builder.Entity<QualityIndicatorThreshold>()
            .HasOne(qit => qit.QualityIndicator)
            .WithMany(qi => qi.Thresholds)
            .HasForeignKey(qit => qit.QualityIndicatorId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<QualityMetricValue>()
            .HasOne(qmv => qmv.QualityIndicator)
            .WithMany(qi => qi.MetricValues)
            .HasForeignKey(qmv => qmv.QualityIndicatorId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<QualityMetricValue>()
            .HasOne(qmv => qmv.CalculatedByStaff)
            .WithMany()
            .HasForeignKey(qmv => qmv.CalculatedByStaffId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<QualityMetricValue>()
            .HasOne(qmv => qmv.VerifiedByStaff)
            .WithMany()
            .HasForeignKey(qmv => qmv.VerifiedByStaffId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<QualityIndicator>()
            .HasOne(qi => qi.ResponsibleStaff)
            .WithMany()
            .HasForeignKey(qi => qi.ResponsibleStaffId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<QualityIndicator>()
            .HasOne(qi => qi.QualityStandard)
            .WithMany(qs => qs.RelatedIndicators)
            .HasForeignKey(qi => qi.QualityStandardId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<QualityIndicator>()
            .HasIndex(qi => qi.Code)
            .IsUnique();

        builder.Entity<QualityIncident>()
            .HasOne(qi => qi.Patient)
            .WithMany()
            .HasForeignKey(qi => qi.PatientId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<QualityIncident>()
            .HasOne(qi => qi.RegisteredByStaff)
            .WithMany()
            .HasForeignKey(qi => qi.RegisteredByStaffId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<QualityIncident>()
            .HasOne(qi => qi.ResolvedByStaff)
            .WithMany()
            .HasForeignKey(qi => qi.ResolvedByStaffId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<QualityIncident>()
            .HasOne(qi => qi.ImprovementPlan)
            .WithMany(qip => qip.RelatedIncidents)
            .HasForeignKey(qi => qi.ImprovementPlanId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<QualityIncident>()
            .HasIndex(qi => qi.IncidentNumber)
            .IsUnique();

        builder.Entity<QualityIncidentComment>()
            .HasOne(qic => qic.QualityIncident)
            .WithMany(qi => qi.Comments)
            .HasForeignKey(qic => qic.QualityIncidentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<QualityIncidentHistory>()
            .HasOne(qih => qih.QualityIncident)
            .WithMany(qi => qi.History)
            .HasForeignKey(qih => qih.QualityIncidentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<QualityImprovementPlan>()
            .HasOne(qip => qip.ResponsibleStaff)
            .WithMany()
            .HasForeignKey(qip => qip.ResponsibleStaffId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<QualityImprovementPlan>()
            .HasOne(qip => qip.CreatedByStaff)
            .WithMany()
            .HasForeignKey(qip => qip.CreatedByStaffId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<QualityImprovementAction>()
            .HasOne(qia => qia.ImprovementPlan)
            .WithMany(qip => qip.Actions)
            .HasForeignKey(qia => qia.ImprovementPlanId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<QualityStandard>()
            .HasOne(qs => qs.ResponsibleStaff)
            .WithMany()
            .HasForeignKey(qs => qs.ResponsibleStaffId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<QualityStandard>()
            .HasIndex(qs => qs.Code);

        builder.Entity<ComplianceCheck>()
            .HasOne(cc => cc.QualityStandard)
            .WithMany(qs => qs.ComplianceChecks)
            .HasForeignKey(cc => cc.QualityStandardId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ComplianceCheck>()
            .HasOne(cc => cc.CheckedByStaff)
            .WithMany()
            .HasForeignKey(cc => cc.CheckedByStaffId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ComplianceCheck>()
            .HasOne(cc => cc.ImprovementPlan)
            .WithMany()
            .HasForeignKey(cc => cc.ImprovementPlanId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<SurveyQuestion>()
            .HasOne(sq => sq.Survey)
            .WithMany(ps => ps.Questions)
            .HasForeignKey(sq => sq.SurveyId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<SurveyResponse>()
            .HasOne(sr => sr.Survey)
            .WithMany(ps => ps.Responses)
            .HasForeignKey(sr => sr.SurveyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<SurveyResponse>()
            .HasOne(sr => sr.Patient)
            .WithMany()
            .HasForeignKey(sr => sr.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<SurveyAnswer>()
            .HasOne(sa => sa.Response)
            .WithMany(sr => sr.Answers)
            .HasForeignKey(sa => sa.ResponseId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<SurveyAnswer>()
            .HasOne(sa => sa.Question)
            .WithMany()
            .HasForeignKey(sa => sa.QuestionId)
            .OnDelete(DeleteBehavior.Restrict);

        // Индексы для оптимизации
        builder.Entity<QualityMetricValue>()
            .HasIndex(qmv => new { qmv.QualityIndicatorId, qmv.MeasurementDate });

        builder.Entity<QualityIncident>()
            .HasIndex(qi => new { qi.Status, qi.IncidentDate });

        builder.Entity<QualityImprovementPlan>()
            .HasIndex(qip => new { qip.Status, qip.StartDate });

        // Настройка связей для системы разрешений
        builder.Entity<Permission>()
            .HasIndex(p => p.Name)
            .IsUnique();

        builder.Entity<Permission>()
            .HasIndex(p => p.Category);

        builder.Entity<RolePermission>()
            .HasKey(rp => new { rp.RoleId, rp.PermissionId });

        builder.Entity<RolePermission>()
            .HasOne(rp => rp.Role)
            .WithMany()
            .HasForeignKey(rp => rp.RoleId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<RolePermission>()
            .HasOne(rp => rp.Permission)
            .WithMany(p => p.RolePermissions)
            .HasForeignKey(rp => rp.PermissionId)
            .OnDelete(DeleteBehavior.Cascade);

        // Настройка связей для журнала активности
        builder.Entity<UserActivityLog>()
            .HasIndex(ual => new { ual.UserId, ual.CreatedAt });

        builder.Entity<UserActivityLog>()
            .HasOne(ual => ual.User)
            .WithMany()
            .HasForeignKey(ual => ual.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Настройка связей для справочника лекарств и взаимодействий
        // Используются отдельные конфигурации: DrugConfiguration и DrugInteractionConfiguration

        // Настройка DeviceToken
        builder.Entity<DeviceToken>()
            .HasIndex(dt => dt.UserId);
        builder.Entity<DeviceToken>()
            .HasIndex(dt => dt.Token);
        builder.Entity<DeviceToken>()
            .HasIndex(dt => dt.Platform);
        builder.Entity<DeviceToken>()
            .HasIndex(dt => dt.IsActive);
        builder.Entity<DeviceToken>()
            .HasOne(dt => dt.User)
            .WithMany()
            .HasForeignKey(dt => dt.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        // Маппинг свойства Token на колонку DeviceToken в БД
        builder.Entity<DeviceToken>()
            .Property(dt => dt.Token)
            .HasColumnName("DeviceToken");

        // Настройка связей для Equipment
        builder.Entity<Equipment>()
            .HasOne(e => e.Room)
            .WithMany(r => r.Equipments)
            .HasForeignKey(e => e.RoomId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<Equipment>()
            .HasOne(e => e.Resource)
            .WithMany()
            .HasForeignKey(e => e.ResourceId)
            .OnDelete(DeleteBehavior.SetNull);

        // Настройка связей для StaffRoom (many-to-many)
        builder.Entity<StaffRoom>()
            .ToTable("staffrooms")
            .HasKey(sr => sr.Id);

        builder.Entity<StaffRoom>()
            .HasOne(sr => sr.Staff)
            .WithMany(s => s.StaffRooms)
            .HasForeignKey(sr => sr.StaffId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<StaffRoom>()
            .HasOne(sr => sr.Room)
            .WithMany(r => r.StaffRooms)
            .HasForeignKey(sr => sr.RoomId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<StaffRoom>()
            .HasIndex(sr => new { sr.StaffId, sr.RoomId, sr.IsDeleted })
            .IsUnique()
            .HasFilter("\"is_deleted\" = false");

        // Настройка связей для RoomEquipment (many-to-many)
        builder.Entity<RoomEquipment>()
            .ToTable("roomequipment")
            .HasKey(re => re.Id);

        builder.Entity<RoomEquipment>()
            .HasOne(re => re.Room)
            .WithMany(r => r.RoomEquipments)
            .HasForeignKey(re => re.RoomId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<RoomEquipment>()
            .HasOne(re => re.Equipment)
            .WithMany(e => e.RoomEquipments)
            .HasForeignKey(re => re.EquipmentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<RoomEquipment>()
            .HasIndex(re => new { re.RoomId, re.EquipmentId, re.IsDeleted })
            .IsUnique()
            .HasFilter("\"is_deleted\" = false");

        // Настройка связей для StaffEquipment (many-to-many)
        builder.Entity<StaffEquipment>()
            .ToTable("staffequipment")
            .HasKey(se => se.Id);

        builder.Entity<StaffEquipment>()
            .HasOne(se => se.Staff)
            .WithMany(s => s.StaffEquipments)
            .HasForeignKey(se => se.StaffId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<StaffEquipment>()
            .HasOne(se => se.Equipment)
            .WithMany(e => e.StaffEquipments)
            .HasForeignKey(se => se.EquipmentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<StaffEquipment>()
            .HasIndex(se => new { se.StaffId, se.EquipmentId, se.IsDeleted })
            .IsUnique()
            .HasFilter("\"is_deleted\" = false");

        // Индексы для оптимизации
        builder.Entity<Equipment>()
            .HasIndex(e => new { e.Status, e.IsActive });

        builder.Entity<Equipment>()
            .HasIndex(e => e.RoomId);

        builder.Entity<StaffRoom>()
            .HasIndex(sr => new { sr.StaffId, sr.IsPrimary });

        builder.Entity<RoomEquipment>()
            .HasIndex(re => new { re.RoomId, re.IsPermanent });

        builder.Entity<StaffEquipment>()
            .HasIndex(se => new { se.StaffId, se.IsResponsible });

        // Фильтры для мягкого удаления
        builder.Entity<Room>().HasQueryFilter(r => !r.IsDeleted);
        builder.Entity<Equipment>().HasQueryFilter(e => !e.IsDeleted);
        builder.Entity<StaffRoom>().HasQueryFilter(sr => !sr.IsDeleted);
        builder.Entity<RoomEquipment>().HasQueryFilter(re => !re.IsDeleted);
        builder.Entity<StaffEquipment>().HasQueryFilter(se => !se.IsDeleted);

        // Настройка клинических сущностей (ЕМИАС)
        // Связь Patient -> Encounters (добавлена в EncounterConfiguration)
        
        // Дополнительные связи для клинических сущностей
        builder.Entity<ClinicalDocument>()
            .HasOne(d => d.PreviousVersion)
            .WithMany(d => d.Versions)
            .HasForeignKey(d => d.PreviousVersionId)
            .OnDelete(DeleteBehavior.Restrict);

        // Индекс для полнотекстового поиска (создается через SQL миграцию)
        // builder.Entity<ClinicalDocument>()
        //     .HasIndex(d => d.TextContent)
        //     .HasMethod("gin")
        //     .HasOperators("to_tsvector('russian', \"TextContent\")")
        //     .HasFilter("\"TextContent\" IS NOT NULL");

        // Фильтры для мягкого удаления клинических сущностей
        builder.Entity<Encounter>().HasQueryFilter(e => !e.IsDeleted);
        builder.Entity<ClinicalDocument>().HasQueryFilter(d => !d.IsDeleted);
        builder.Entity<ClinicalOrder>().HasQueryFilter(o => !o.IsDeleted);
        builder.Entity<OrderExecution>().HasQueryFilter(e => !e.IsDeleted);
        builder.Entity<EncounterDiagnosis>().HasQueryFilter(d => !d.IsDeleted);
        
        // V4.0: Фильтры для умных осмотров
        builder.Entity<DocTemplate>().HasQueryFilter(t => !t.IsDeleted);
        builder.Entity<DocumentAttachment>().HasQueryFilter(a => !a.IsDeleted);
        
        // Фильтры для мягкого удаления Smart Rehab Core v4.0
        builder.Entity<RehabPlan>().HasQueryFilter(p => !p.IsDeleted);
        builder.Entity<RehabGoal>().HasQueryFilter(g => !g.IsDeleted);
        builder.Entity<SocialRequest>().HasQueryFilter(s => !s.IsDeleted);
        builder.Entity<DiagnosisIcfLink>().HasQueryFilter(l => !l.IsDeleted);
        
        // Фильтры для Rehab Core
        builder.Entity<RehabCycle>().HasQueryFilter(c => !c.IsDeleted);
        builder.Entity<MdtMeeting>().HasQueryFilter(m => !m.IsDeleted);
        
        // Фильтры для мягкого удаления расширенных данных ЭМК
        builder.Entity<PatientFamilyMember>().HasQueryFilter(p => !p.IsDeleted);
        builder.Entity<PatientHospitalization>().HasQueryFilter(p => !p.IsDeleted);
        builder.Entity<PatientSurgery>().HasQueryFilter(p => !p.IsDeleted);
        builder.Entity<PatientTSR>().HasQueryFilter(p => !p.IsDeleted);
        builder.Entity<PatientEvent>().HasQueryFilter(p => !p.IsDeleted);

        // ============================================================================
        // МОДУЛЬНЫЙ МОНОЛИТ: Динамическое сопоставление схем PostgreSQL
        // ============================================================================
        // Применяется ПОСЛЕ всех конфигураций, чтобы не перезаписать явные настройки
        ConfigureSchemaMapping(builder);
    }

    /// <summary>
    /// Настраивает динамическое сопоставление схем для всех сущностей
    /// Вызывается в OnModelCreating ПОСЛЕ применения всех конфигураций
    /// </summary>
    /// <summary>
    /// Настраивает СТРОГОЕ разделение схем PostgreSQL для обеспечения Enterprise-архитектуры
    /// </summary>
    private void ConfigureSchemaMapping(ModelBuilder builder)
    {
        // 1. Применяем СТРОГОЕ динамическое сопоставление (SetSchema + SetTableName для КАЖДОГО объекта)
        // Логика основана на entity.ClrType.Namespace
        SchemaMappingHelper.ApplyStrictSchemaMapping(builder);

        // 2. ЯВНОЕ сопоставление ASP.NET Core Identity (наивысший приоритет)
        ConfigureIdentitySchemas(builder);

        // 3. Исправление Ward и других критичных маппингов (wards в схеме scheduling)
        builder.Entity<RehabCenter.Core.Entities.Ward>().ToTable("wards", "scheduling");
        builder.Entity<RehabCenter.Core.Entities.RehabilitationCourse>().ToTable("rehabilitation_courses", "rehab");
        builder.Entity<RehabCenter.Core.Entities.Clinical.DocTemplate>().ToTable("doc_templates", "clinical");
        builder.Entity<RehabCenter.Core.Entities.Clinical.ClinicalObservation>().ToTable("clinical_observations", "clinical");

        // 4. Финальная защита системной таблицы миграций (всегда в public)
        builder.HasDefaultSchema("public");
    }

    /// <summary>
    /// Явно сопоставляет все таблицы ASP.NET Identity со схемой identity
    /// </summary>
    private void ConfigureIdentitySchemas(ModelBuilder builder)
    {
        builder.Entity<ApplicationUser>().ToTable("asp_net_users", "identity");
        builder.Entity<ApplicationRole>().ToTable("asp_net_roles", "identity");
        builder.Entity<Microsoft.AspNetCore.Identity.IdentityUserRole<Guid>>().ToTable("asp_net_user_roles", "identity");
        builder.Entity<Microsoft.AspNetCore.Identity.IdentityUserClaim<Guid>>().ToTable("asp_net_user_claims", "identity");
        builder.Entity<Microsoft.AspNetCore.Identity.IdentityRoleClaim<Guid>>().ToTable("asp_net_role_claims", "identity");
        builder.Entity<Microsoft.AspNetCore.Identity.IdentityUserLogin<Guid>>().ToTable("asp_net_user_logins", "identity");
        builder.Entity<Microsoft.AspNetCore.Identity.IdentityUserToken<Guid>>().ToTable("asp_net_user_tokens", "identity");
        
        // Явный маппинг колонок для ApplicationUser (snake_case)
        var userEntity = builder.Entity<ApplicationUser>();
        userEntity.Property(u => u.Id).HasColumnName("id");
        userEntity.Property(u => u.UserName).HasColumnName("user_name");
        userEntity.Property(u => u.NormalizedUserName).HasColumnName("normalized_user_name");
        userEntity.Property(u => u.Email).HasColumnName("email");
        userEntity.Property(u => u.NormalizedEmail).HasColumnName("normalized_email");
        userEntity.Property(u => u.PasswordHash).HasColumnName("password_hash");
        userEntity.Property(u => u.SecurityStamp).HasColumnName("security_stamp");
        userEntity.Property(u => u.ConcurrencyStamp).HasColumnName("concurrency_stamp");
        userEntity.Property(u => u.PhoneNumber).HasColumnName("phone_number");
        userEntity.Property(u => u.EmailConfirmed).HasColumnName("email_confirmed");
        userEntity.Property(u => u.PhoneNumberConfirmed).HasColumnName("phone_number_confirmed");
        userEntity.Property(u => u.TwoFactorEnabled).HasColumnName("two_factor_enabled");
        userEntity.Property(u => u.LockoutEnd).HasColumnName("lockout_end");
        userEntity.Property(u => u.LockoutEnabled).HasColumnName("lockout_enabled");
        userEntity.Property(u => u.AccessFailedCount).HasColumnName("access_failed_count");

        // NOTE: IdentityDbContext may configure some of these as shadow properties.
        // Enforce snake_case column names for those property-name mappings too.
        userEntity.Property<bool>("EmailConfirmed").HasColumnName("email_confirmed");
        userEntity.Property<bool>("PhoneNumberConfirmed").HasColumnName("phone_number_confirmed");
        userEntity.Property<bool>("TwoFactorEnabled").HasColumnName("two_factor_enabled");
        userEntity.Property<DateTimeOffset?>("LockoutEnd").HasColumnName("lockout_end");
        userEntity.Property<bool>("LockoutEnabled").HasColumnName("lockout_enabled");
        userEntity.Property<int>("AccessFailedCount").HasColumnName("access_failed_count");

        // NOTE: IdentityDbContext may configure some of these as shadow properties.
        // Enforce snake_case column names for those property-name mappings too.
        userEntity.Property<bool>("EmailConfirmed").HasColumnName("email_confirmed");
        userEntity.Property<bool>("PhoneNumberConfirmed").HasColumnName("phone_number_confirmed");
        userEntity.Property<bool>("TwoFactorEnabled").HasColumnName("two_factor_enabled");
        userEntity.Property<DateTimeOffset?>("LockoutEnd").HasColumnName("lockout_end");
        userEntity.Property<bool>("LockoutEnabled").HasColumnName("lockout_enabled");
        userEntity.Property<int>("AccessFailedCount").HasColumnName("access_failed_count");
        userEntity.Property(u => u.IsActive).HasColumnName("is_active");
        userEntity.Property(u => u.IsHidden).HasColumnName("is_hidden");
        userEntity.Property(u => u.FirstName).HasColumnName("first_name");
        userEntity.Property(u => u.LastName).HasColumnName("last_name");
        userEntity.Property(u => u.MiddleName).HasColumnName("middle_name");
        userEntity.Property(u => u.CreatedAt).HasColumnName("created_at");
        userEntity.Property(u => u.LastLoginAt).HasColumnName("last_login_at");
        
        // Явный маппинг колонок для ApplicationRole (snake_case)
        var roleEntity = builder.Entity<ApplicationRole>();
        roleEntity.Property(r => r.Id).HasColumnName("id");
        roleEntity.Property(r => r.Name).HasColumnName("name");
        roleEntity.Property(r => r.NormalizedName).HasColumnName("normalized_name");
        roleEntity.Property(r => r.ConcurrencyStamp).HasColumnName("concurrency_stamp");
        roleEntity.Property(r => r.Description).HasColumnName("description");
        roleEntity.Property(r => r.CreatedAt).HasColumnName("created_at");

        // Join/claims/logins/tokens column mappings (snake_case)
        builder.Entity<Microsoft.AspNetCore.Identity.IdentityUserRole<Guid>>(b =>
        {
            b.Property(x => x.UserId).HasColumnName("user_id");
            b.Property(x => x.RoleId).HasColumnName("role_id");
        });

        builder.Entity<Microsoft.AspNetCore.Identity.IdentityUserClaim<Guid>>(b =>
        {
            b.Property(x => x.Id).HasColumnName("id");
            b.Property(x => x.UserId).HasColumnName("user_id");
            b.Property(x => x.ClaimType).HasColumnName("claim_type");
            b.Property(x => x.ClaimValue).HasColumnName("claim_value");
        });

        builder.Entity<Microsoft.AspNetCore.Identity.IdentityRoleClaim<Guid>>(b =>
        {
            b.Property(x => x.Id).HasColumnName("id");
            b.Property(x => x.RoleId).HasColumnName("role_id");
            b.Property(x => x.ClaimType).HasColumnName("claim_type");
            b.Property(x => x.ClaimValue).HasColumnName("claim_value");
        });

        builder.Entity<Microsoft.AspNetCore.Identity.IdentityUserLogin<Guid>>(b =>
        {
            b.Property(x => x.LoginProvider).HasColumnName("login_provider");
            b.Property(x => x.ProviderKey).HasColumnName("provider_key");
            b.Property(x => x.ProviderDisplayName).HasColumnName("provider_display_name");
            b.Property(x => x.UserId).HasColumnName("user_id");
        });

        builder.Entity<Microsoft.AspNetCore.Identity.IdentityUserToken<Guid>>(b =>
        {
            b.Property(x => x.UserId).HasColumnName("user_id");
            b.Property(x => x.LoginProvider).HasColumnName("login_provider");
            b.Property(x => x.Name).HasColumnName("name");
            b.Property(x => x.Value).HasColumnName("value");
        });
    }

    private void ConfigurePartitioningComments(ModelBuilder builder)
    {
        // AuditLogs - секционирование по CreatedAt (Timestamp)
        builder.Entity<AuditLog>()
            .HasComment("Partitioned by CreatedAt (Timestamp). " +
                       "Consider partitioning strategy: monthly or quarterly partitions.");

        // GPSTrackingPoints - секционирование по Timestamp
        // Проверяем, есть ли такая сущность через ModelBuilder
        var gpsEntityType = builder.Model.FindEntityType("GPSTrackingPoint");
        if (gpsEntityType != null)
        {
            // Используем строковое имя, так как тип может быть не импортирован
            builder.Entity("GPSTrackingPoint")
                .HasComment("Partitioned by Timestamp. " +
                           "Consider partitioning strategy: daily or weekly partitions for high-volume GPS data.");
        }
    }
}



























































