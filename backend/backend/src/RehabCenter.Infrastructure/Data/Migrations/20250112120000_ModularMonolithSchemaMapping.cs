using System;
using Microsoft.EntityFrameworkCore.Migrations;

#if false
#nullable disable

namespace RehabCenter.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class ModularMonolithSchemaMapping : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Создание всех схем PostgreSQL для модульного монолита
            migrationBuilder.Sql(@"
                CREATE SCHEMA IF NOT EXISTS identity;
                CREATE SCHEMA IF NOT EXISTS patient;
                CREATE SCHEMA IF NOT EXISTS clinical;
                CREATE SCHEMA IF NOT EXISTS rehab;
                CREATE SCHEMA IF NOT EXISTS scheduling;
                CREATE SCHEMA IF NOT EXISTS staff;
                CREATE SCHEMA IF NOT EXISTS mobile;
                CREATE SCHEMA IF NOT EXISTS billing;
                CREATE SCHEMA IF NOT EXISTS dictionaries;
                CREATE SCHEMA IF NOT EXISTS system;
                CREATE SCHEMA IF NOT EXISTS social;
                CREATE SCHEMA IF NOT EXISTS messaging;
                CREATE SCHEMA IF NOT EXISTS quality;
            ");

            // Перенос Identity таблиц в схему identity
            migrationBuilder.Sql(@"
                ALTER TABLE ""AspNetUsers"" SET SCHEMA identity;
                ALTER TABLE ""AspNetRoles"" SET SCHEMA identity;
                ALTER TABLE ""AspNetUserRoles"" SET SCHEMA identity;
                ALTER TABLE ""AspNetUserClaims"" SET SCHEMA identity;
                ALTER TABLE ""AspNetRoleClaims"" SET SCHEMA identity;
                ALTER TABLE ""AspNetUserLogins"" SET SCHEMA identity;
                ALTER TABLE ""AspNetUserTokens"" SET SCHEMA identity;
                ALTER TABLE ""RefreshTokens"" SET SCHEMA identity;
                ALTER TABLE ""Permissions"" SET SCHEMA identity;
                ALTER TABLE ""RolePermissions"" SET SCHEMA identity;
                ALTER TABLE ""UserSettings"" SET SCHEMA identity;
                ALTER TABLE ""DeviceTokens"" SET SCHEMA identity;
                ALTER TABLE ""BreakGlassAccesses"" SET SCHEMA identity;
            ");

            // Перенос Patient таблиц в схему patient
            migrationBuilder.Sql(@"
                ALTER TABLE ""Patients"" SET SCHEMA patient;
                ALTER TABLE ""PatientFamilyMembers"" SET SCHEMA patient;
                ALTER TABLE ""PatientHospitalizations"" SET SCHEMA patient;
                ALTER TABLE ""PatientSurgeries"" SET SCHEMA patient;
                ALTER TABLE ""PatientTSRs"" SET SCHEMA patient;
                ALTER TABLE ""PatientEvents"" SET SCHEMA patient;
                ALTER TABLE ""PatientConsents"" SET SCHEMA patient;
                ALTER TABLE ""PatientDepartments"" SET SCHEMA patient;
            ");

            // Перенос Clinical таблиц в схему clinical
            migrationBuilder.Sql(@"
                ALTER TABLE ""Diagnoses"" SET SCHEMA clinical;
                ALTER TABLE ""ClinicalObservations"" SET SCHEMA clinical;
                ALTER TABLE ""RehabScaleAssessments"" SET SCHEMA clinical;
                ALTER TABLE ""ClinicalDocuments"" SET SCHEMA clinical;
                ALTER TABLE ""ClinicalOrders"" SET SCHEMA clinical;
                ALTER TABLE ""OrderExecutions"" SET SCHEMA clinical;
                ALTER TABLE ""OrderSets"" SET SCHEMA clinical;
                ALTER TABLE ""OrderSetItems"" SET SCHEMA clinical;
            ");

            // Перенос Rehab таблиц в схему rehab
            migrationBuilder.Sql(@"
                ALTER TABLE ""RehabilitationCourses"" SET SCHEMA rehab;
                ALTER TABLE ""ProgressMetrics"" SET SCHEMA rehab;
                ALTER TABLE ""RehabPlans"" SET SCHEMA rehab;
                ALTER TABLE ""RehabGoals"" SET SCHEMA rehab;
                ALTER TABLE ""RehabPrograms"" SET SCHEMA rehab;
                ALTER TABLE ""RehabProgramServices"" SET SCHEMA rehab;
                ALTER TABLE ""RehabProgramICFMappings"" SET SCHEMA rehab;
                ALTER TABLE ""RehabProgramDiagnosisMappings"" SET SCHEMA rehab;
                ALTER TABLE ""DiagnosisIcfLinks"" SET SCHEMA rehab;
                ALTER TABLE ""SocialRequests"" SET SCHEMA rehab;
                ALTER TABLE ""RehabCycles"" SET SCHEMA rehab;
                ALTER TABLE ""MdtMeetings"" SET SCHEMA rehab;
                ALTER TABLE ""RehabLoadRules"" SET SCHEMA rehab;
            ");

            // Перенос Scheduling таблиц в схему scheduling
            migrationBuilder.Sql(@"
                ALTER TABLE ""Appointments"" SET SCHEMA scheduling;
                ALTER TABLE ""AppointmentResources"" SET SCHEMA scheduling;
                ALTER TABLE ""AppointmentStaff"" SET SCHEMA scheduling;
                ALTER TABLE ""ProcedureLogs"" SET SCHEMA scheduling;
                ALTER TABLE ""procedureconclusions"" SET SCHEMA scheduling;
                ALTER TABLE ""Beds"" SET SCHEMA scheduling;
                ALTER TABLE ""BedOccupancies"" SET SCHEMA scheduling;
                ALTER TABLE ""BedsideProcedures"" SET SCHEMA scheduling;
                ALTER TABLE ""BedQueueRequests"" SET SCHEMA scheduling;
                ALTER TABLE ""Wards"" SET SCHEMA scheduling;
                ALTER TABLE ""Rooms"" SET SCHEMA scheduling;
                ALTER TABLE ""roomequipment"" SET SCHEMA scheduling;
                ALTER TABLE ""Equipment"" SET SCHEMA scheduling;
                ALTER TABLE ""Resources"" SET SCHEMA scheduling;
                ALTER TABLE ""ServiceRooms"" SET SCHEMA scheduling;
                ALTER TABLE ""ServiceEquipments"" SET SCHEMA scheduling;
            ");

            // Перенос Staff таблиц в схему staff
            migrationBuilder.Sql(@"
                ALTER TABLE ""Staff"" SET SCHEMA staff;
                ALTER TABLE ""StaffAbsences"" SET SCHEMA staff;
                ALTER TABLE ""StaffDepartments"" SET SCHEMA staff;
                ALTER TABLE ""staffrooms"" SET SCHEMA staff;
                ALTER TABLE ""staffequipment"" SET SCHEMA staff;
                ALTER TABLE ""ServiceStaffs"" SET SCHEMA staff;
            ");

            // Перенос Mobile таблиц в схему mobile
            migrationBuilder.Sql(@"
                ALTER TABLE ""MobileBrigades"" SET SCHEMA mobile;
                ALTER TABLE ""MobileBrigadeMembers"" SET SCHEMA mobile;
                ALTER TABLE ""MobileVisits"" SET SCHEMA mobile;
                ALTER TABLE ""VisitReports"" SET SCHEMA mobile;
                ALTER TABLE ""ReportMedia"" SET SCHEMA mobile;
                ALTER TABLE ""VisitServices"" SET SCHEMA mobile;
                ALTER TABLE ""RouteOptimizations"" SET SCHEMA mobile;
                ALTER TABLE ""GPSTrackingPoints"" SET SCHEMA mobile;
            ");

            // Перенос Billing таблиц в схему billing
            migrationBuilder.Sql(@"
                ALTER TABLE ""Invoices"" SET SCHEMA billing;
                ALTER TABLE ""InvoiceItems"" SET SCHEMA billing;
                ALTER TABLE ""Payments"" SET SCHEMA billing;
                ALTER TABLE ""Contracts"" SET SCHEMA billing;
            ");

            // Перенос Dictionaries таблиц в схему dictionaries
            migrationBuilder.Sql(@"
                ALTER TABLE ""ICD10Codes"" SET SCHEMA dictionaries;
                ALTER TABLE ""ICFCodes"" SET SCHEMA dictionaries;
                ALTER TABLE ""Drugs"" SET SCHEMA dictionaries;
                ALTER TABLE ""DrugInteractions"" SET SCHEMA dictionaries;
                ALTER TABLE ""Services"" SET SCHEMA dictionaries;
                ALTER TABLE ""DocumentTemplates"" SET SCHEMA dictionaries;
                ALTER TABLE ""GeneratedDocuments"" SET SCHEMA dictionaries;
                ALTER TABLE ""Documents"" SET SCHEMA dictionaries;
            ");

            // Перенос System таблиц в схему system
            migrationBuilder.Sql(@"
                ALTER TABLE ""AuditLogs"" SET SCHEMA system;
                ALTER TABLE ""AuditLogEntries"" SET SCHEMA system;
                ALTER TABLE ""IntegrationLogs"" SET SCHEMA system;
                ALTER TABLE ""FeatureFlags"" SET SCHEMA system;
                ALTER TABLE ""EventStore"" SET SCHEMA system;
                ALTER TABLE ""AggregateSnapshots"" SET SCHEMA system;
                ALTER TABLE ""DataConflictTickets"" SET SCHEMA system;
                ALTER TABLE ""Notifications"" SET SCHEMA system;
                ALTER TABLE ""UserActivityLogs"" SET SCHEMA system;
                ALTER TABLE ""SmartPhrases"" SET SCHEMA system;
            ");

            // Перенос Social таблиц в схему social
            migrationBuilder.Sql(@"
                ALTER TABLE ""CallRecords"" SET SCHEMA social;
                ALTER TABLE ""CommitteeAppointments"" SET SCHEMA social;
                ALTER TABLE ""CommitteeMembers"" SET SCHEMA social;
                ALTER TABLE ""WaitingListEntries"" SET SCHEMA social;
                ALTER TABLE ""Blacklists"" SET SCHEMA social;
            ");

            // Перенос Messaging таблиц в схему messaging
            migrationBuilder.Sql(@"
                ALTER TABLE ""Conversations"" SET SCHEMA messaging;
                ALTER TABLE ""ConversationParticipants"" SET SCHEMA messaging;
                ALTER TABLE ""Messages"" SET SCHEMA messaging;
                ALTER TABLE ""MessageReads"" SET SCHEMA messaging;
                ALTER TABLE ""MessageReactions"" SET SCHEMA messaging;
            ");

            // Перенос Quality таблиц в схему quality
            migrationBuilder.Sql(@"
                ALTER TABLE ""Checklists"" SET SCHEMA quality;
                ALTER TABLE ""ChecklistItems"" SET SCHEMA quality;
                ALTER TABLE ""ChecklistCompletions"" SET SCHEMA quality;
                ALTER TABLE ""ChecklistItemCompletions"" SET SCHEMA quality;
                ALTER TABLE ""QualityIndicators"" SET SCHEMA quality;
                ALTER TABLE ""QualityIndicatorThresholds"" SET SCHEMA quality;
                ALTER TABLE ""QualityMetricValues"" SET SCHEMA quality;
                ALTER TABLE ""QualityIncidents"" SET SCHEMA quality;
                ALTER TABLE ""QualityIncidentComments"" SET SCHEMA quality;
                ALTER TABLE ""QualityIncidentHistories"" SET SCHEMA quality;
                ALTER TABLE ""QualityImprovementPlans"" SET SCHEMA quality;
                ALTER TABLE ""QualityImprovementActions"" SET SCHEMA quality;
                ALTER TABLE ""QualityStandards"" SET SCHEMA quality;
                ALTER TABLE ""ComplianceChecks"" SET SCHEMA quality;
                ALTER TABLE ""PatientSatisfactionSurveys"" SET SCHEMA quality;
                ALTER TABLE ""SurveyQuestions"" SET SCHEMA quality;
                ALTER TABLE ""SurveyResponses"" SET SCHEMA quality;
                ALTER TABLE ""SurveyAnswers"" SET SCHEMA quality;
            ");

            // Перенос Medical History таблиц (они в patient схеме, но могут быть в clinical)
            migrationBuilder.Sql(@"
                ALTER TABLE ""Medications"" SET SCHEMA clinical;
                ALTER TABLE ""MedicalHistoryEntries"" SET SCHEMA clinical;
            ");

            // Перенос Department таблиц (они могут быть в staff или system)
            migrationBuilder.Sql(@"
                ALTER TABLE ""Departments"" SET SCHEMA staff;
                ALTER TABLE ""DepartmentUsers"" SET SCHEMA staff;
            ");

            // Комментарии для будущего секционирования
            migrationBuilder.Sql(@"
                COMMENT ON TABLE system.""AuditLogs"" IS 'TODO: Implement declarative partitioning by CreatedAt (timestamp) for performance optimization';
                COMMENT ON TABLE mobile.""GPSTrackingPoints"" IS 'TODO: Implement declarative partitioning by CreatedAt (timestamp) for performance optimization';
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Возврат всех таблиц в схему public (в обратном порядке)
            // Quality
            migrationBuilder.Sql(@"
                ALTER TABLE IF EXISTS quality.""SurveyAnswers"" SET SCHEMA public;
                ALTER TABLE IF EXISTS quality.""SurveyResponses"" SET SCHEMA public;
                ALTER TABLE IF EXISTS quality.""SurveyQuestions"" SET SCHEMA public;
                ALTER TABLE IF EXISTS quality.""PatientSatisfactionSurveys"" SET SCHEMA public;
                ALTER TABLE IF EXISTS quality.""ComplianceChecks"" SET SCHEMA public;
                ALTER TABLE IF EXISTS quality.""QualityStandards"" SET SCHEMA public;
                ALTER TABLE IF EXISTS quality.""QualityImprovementActions"" SET SCHEMA public;
                ALTER TABLE IF EXISTS quality.""QualityImprovementPlans"" SET SCHEMA public;
                ALTER TABLE IF EXISTS quality.""QualityIncidentHistories"" SET SCHEMA public;
                ALTER TABLE IF EXISTS quality.""QualityIncidentComments"" SET SCHEMA public;
                ALTER TABLE IF EXISTS quality.""QualityIncidents"" SET SCHEMA public;
                ALTER TABLE IF EXISTS quality.""QualityMetricValues"" SET SCHEMA public;
                ALTER TABLE IF EXISTS quality.""QualityIndicatorThresholds"" SET SCHEMA public;
                ALTER TABLE IF EXISTS quality.""QualityIndicators"" SET SCHEMA public;
                ALTER TABLE IF EXISTS quality.""ChecklistItemCompletions"" SET SCHEMA public;
                ALTER TABLE IF EXISTS quality.""ChecklistCompletions"" SET SCHEMA public;
                ALTER TABLE IF EXISTS quality.""ChecklistItems"" SET SCHEMA public;
                ALTER TABLE IF EXISTS quality.""Checklists"" SET SCHEMA public;
            ");

            // Messaging
            migrationBuilder.Sql(@"
                ALTER TABLE IF EXISTS messaging.""MessageReactions"" SET SCHEMA public;
                ALTER TABLE IF EXISTS messaging.""MessageReads"" SET SCHEMA public;
                ALTER TABLE IF EXISTS messaging.""Messages"" SET SCHEMA public;
                ALTER TABLE IF EXISTS messaging.""ConversationParticipants"" SET SCHEMA public;
                ALTER TABLE IF EXISTS messaging.""Conversations"" SET SCHEMA public;
            ");

            // Social
            migrationBuilder.Sql(@"
                ALTER TABLE IF EXISTS social.""Blacklists"" SET SCHEMA public;
                ALTER TABLE IF EXISTS social.""WaitingListEntries"" SET SCHEMA public;
                ALTER TABLE IF EXISTS social.""CommitteeMembers"" SET SCHEMA public;
                ALTER TABLE IF EXISTS social.""CommitteeAppointments"" SET SCHEMA public;
                ALTER TABLE IF EXISTS social.""CallRecords"" SET SCHEMA public;
            ");

            // System
            migrationBuilder.Sql(@"
                ALTER TABLE IF EXISTS system.""SmartPhrases"" SET SCHEMA public;
                ALTER TABLE IF EXISTS system.""UserActivityLogs"" SET SCHEMA public;
                ALTER TABLE IF EXISTS system.""Notifications"" SET SCHEMA public;
                ALTER TABLE IF EXISTS system.""DataConflictTickets"" SET SCHEMA public;
                ALTER TABLE IF EXISTS system.""AggregateSnapshots"" SET SCHEMA public;
                ALTER TABLE IF EXISTS system.""EventStore"" SET SCHEMA public;
                ALTER TABLE IF EXISTS system.""FeatureFlags"" SET SCHEMA public;
                ALTER TABLE IF EXISTS system.""IntegrationLogs"" SET SCHEMA public;
                ALTER TABLE IF EXISTS system.""AuditLogEntries"" SET SCHEMA public;
                ALTER TABLE IF EXISTS system.""AuditLogs"" SET SCHEMA public;
            ");

            // Dictionaries
            migrationBuilder.Sql(@"
                ALTER TABLE IF EXISTS dictionaries.""Documents"" SET SCHEMA public;
                ALTER TABLE IF EXISTS dictionaries.""GeneratedDocuments"" SET SCHEMA public;
                ALTER TABLE IF EXISTS dictionaries.""DocumentTemplates"" SET SCHEMA public;
                ALTER TABLE IF EXISTS dictionaries.""Services"" SET SCHEMA public;
                ALTER TABLE IF EXISTS dictionaries.""DrugInteractions"" SET SCHEMA public;
                ALTER TABLE IF EXISTS dictionaries.""Drugs"" SET SCHEMA public;
                ALTER TABLE IF EXISTS dictionaries.""ICFCodes"" SET SCHEMA public;
                ALTER TABLE IF EXISTS dictionaries.""ICD10Codes"" SET SCHEMA public;
            ");

            // Billing
            migrationBuilder.Sql(@"
                ALTER TABLE IF EXISTS billing.""Contracts"" SET SCHEMA public;
                ALTER TABLE IF EXISTS billing.""Payments"" SET SCHEMA public;
                ALTER TABLE IF EXISTS billing.""InvoiceItems"" SET SCHEMA public;
                ALTER TABLE IF EXISTS billing.""Invoices"" SET SCHEMA public;
            ");

            // Mobile
            migrationBuilder.Sql(@"
                ALTER TABLE IF EXISTS mobile.""GPSTrackingPoints"" SET SCHEMA public;
                ALTER TABLE IF EXISTS mobile.""RouteOptimizations"" SET SCHEMA public;
                ALTER TABLE IF EXISTS mobile.""VisitServices"" SET SCHEMA public;
                ALTER TABLE IF EXISTS mobile.""ReportMedia"" SET SCHEMA public;
                ALTER TABLE IF EXISTS mobile.""VisitReports"" SET SCHEMA public;
                ALTER TABLE IF EXISTS mobile.""MobileVisits"" SET SCHEMA public;
                ALTER TABLE IF EXISTS mobile.""MobileBrigadeMembers"" SET SCHEMA public;
                ALTER TABLE IF EXISTS mobile.""MobileBrigades"" SET SCHEMA public;
            ");

            // Staff
            migrationBuilder.Sql(@"
                ALTER TABLE IF EXISTS staff.""DepartmentUsers"" SET SCHEMA public;
                ALTER TABLE IF EXISTS staff.""Departments"" SET SCHEMA public;
                ALTER TABLE IF EXISTS staff.""ServiceStaffs"" SET SCHEMA public;
                ALTER TABLE IF EXISTS staff.""staffequipment"" SET SCHEMA public;
                ALTER TABLE IF EXISTS staff.""staffrooms"" SET SCHEMA public;
                ALTER TABLE IF EXISTS staff.""StaffDepartments"" SET SCHEMA public;
                ALTER TABLE IF EXISTS staff.""StaffAbsences"" SET SCHEMA public;
                ALTER TABLE IF EXISTS staff.""Staff"" SET SCHEMA public;
            ");

            // Scheduling
            migrationBuilder.Sql(@"
                ALTER TABLE IF EXISTS scheduling.""ServiceEquipments"" SET SCHEMA public;
                ALTER TABLE IF EXISTS scheduling.""ServiceRooms"" SET SCHEMA public;
                ALTER TABLE IF EXISTS scheduling.""Resources"" SET SCHEMA public;
                ALTER TABLE IF EXISTS scheduling.""Equipment"" SET SCHEMA public;
                ALTER TABLE IF EXISTS scheduling.""roomequipment"" SET SCHEMA public;
                ALTER TABLE IF EXISTS scheduling.""Rooms"" SET SCHEMA public;
                ALTER TABLE IF EXISTS scheduling.""Wards"" SET SCHEMA public;
                ALTER TABLE IF EXISTS scheduling.""BedQueueRequests"" SET SCHEMA public;
                ALTER TABLE IF EXISTS scheduling.""BedsideProcedures"" SET SCHEMA public;
                ALTER TABLE IF EXISTS scheduling.""BedOccupancies"" SET SCHEMA public;
                ALTER TABLE IF EXISTS scheduling.""Beds"" SET SCHEMA public;
                ALTER TABLE IF EXISTS scheduling.""procedureconclusions"" SET SCHEMA public;
                ALTER TABLE IF EXISTS scheduling.""ProcedureLogs"" SET SCHEMA public;
                ALTER TABLE IF EXISTS scheduling.""AppointmentStaff"" SET SCHEMA public;
                ALTER TABLE IF EXISTS scheduling.""AppointmentResources"" SET SCHEMA public;
                ALTER TABLE IF EXISTS scheduling.""Appointments"" SET SCHEMA public;
            ");

            // Rehab
            migrationBuilder.Sql(@"
                ALTER TABLE IF EXISTS rehab.""RehabLoadRules"" SET SCHEMA public;
                ALTER TABLE IF EXISTS rehab.""MdtMeetings"" SET SCHEMA public;
                ALTER TABLE IF EXISTS rehab.""RehabCycles"" SET SCHEMA public;
                ALTER TABLE IF EXISTS rehab.""SocialRequests"" SET SCHEMA public;
                ALTER TABLE IF EXISTS rehab.""DiagnosisIcfLinks"" SET SCHEMA public;
                ALTER TABLE IF EXISTS rehab.""RehabProgramDiagnosisMappings"" SET SCHEMA public;
                ALTER TABLE IF EXISTS rehab.""RehabProgramICFMappings"" SET SCHEMA public;
                ALTER TABLE IF EXISTS rehab.""RehabProgramServices"" SET SCHEMA public;
                ALTER TABLE IF EXISTS rehab.""RehabPrograms"" SET SCHEMA public;
                ALTER TABLE IF EXISTS rehab.""RehabGoals"" SET SCHEMA public;
                ALTER TABLE IF EXISTS rehab.""RehabPlans"" SET SCHEMA public;
                ALTER TABLE IF EXISTS rehab.""ProgressMetrics"" SET SCHEMA public;
                ALTER TABLE IF EXISTS rehab.""RehabilitationCourses"" SET SCHEMA public;
            ");

            // Clinical
            migrationBuilder.Sql(@"
                ALTER TABLE IF EXISTS clinical.""OrderSetItems"" SET SCHEMA public;
                ALTER TABLE IF EXISTS clinical.""OrderSets"" SET SCHEMA public;
                ALTER TABLE IF EXISTS clinical.""OrderExecutions"" SET SCHEMA public;
                ALTER TABLE IF EXISTS clinical.""ClinicalOrders"" SET SCHEMA public;
                ALTER TABLE IF EXISTS clinical.""ClinicalDocuments"" SET SCHEMA public;
                ALTER TABLE IF EXISTS clinical.""MedicalHistoryEntries"" SET SCHEMA public;
                ALTER TABLE IF EXISTS clinical.""Medications"" SET SCHEMA public;
                ALTER TABLE IF EXISTS clinical.""RehabScaleAssessments"" SET SCHEMA public;
                ALTER TABLE IF EXISTS clinical.""ClinicalObservations"" SET SCHEMA public;
                ALTER TABLE IF EXISTS clinical.""Diagnoses"" SET SCHEMA public;
            ");

            // Patient
            migrationBuilder.Sql(@"
                ALTER TABLE IF EXISTS patient.""PatientDepartments"" SET SCHEMA public;
                ALTER TABLE IF EXISTS patient.""PatientConsents"" SET SCHEMA public;
                ALTER TABLE IF EXISTS patient.""PatientEvents"" SET SCHEMA public;
                ALTER TABLE IF EXISTS patient.""PatientTSRs"" SET SCHEMA public;
                ALTER TABLE IF EXISTS patient.""PatientSurgeries"" SET SCHEMA public;
                ALTER TABLE IF EXISTS patient.""PatientHospitalizations"" SET SCHEMA public;
                ALTER TABLE IF EXISTS patient.""PatientFamilyMembers"" SET SCHEMA public;
                ALTER TABLE IF EXISTS patient.""Patients"" SET SCHEMA public;
            ");

            // Identity
            migrationBuilder.Sql(@"
                ALTER TABLE IF EXISTS identity.""BreakGlassAccesses"" SET SCHEMA public;
                ALTER TABLE IF EXISTS identity.""DeviceTokens"" SET SCHEMA public;
                ALTER TABLE IF EXISTS identity.""UserSettings"" SET SCHEMA public;
                ALTER TABLE IF EXISTS identity.""RolePermissions"" SET SCHEMA public;
                ALTER TABLE IF EXISTS identity.""Permissions"" SET SCHEMA public;
                ALTER TABLE IF EXISTS identity.""RefreshTokens"" SET SCHEMA public;
                ALTER TABLE IF EXISTS identity.""AspNetUserTokens"" SET SCHEMA public;
                ALTER TABLE IF EXISTS identity.""AspNetUserLogins"" SET SCHEMA public;
                ALTER TABLE IF EXISTS identity.""AspNetRoleClaims"" SET SCHEMA public;
                ALTER TABLE IF EXISTS identity.""AspNetUserClaims"" SET SCHEMA public;
                ALTER TABLE IF EXISTS identity.""AspNetUserRoles"" SET SCHEMA public;
                ALTER TABLE IF EXISTS identity.""AspNetRoles"" SET SCHEMA public;
                ALTER TABLE IF EXISTS identity.""AspNetUsers"" SET SCHEMA public;
            ");

            // Удаление схем
            migrationBuilder.Sql(@"
                DROP SCHEMA IF EXISTS quality CASCADE;
                DROP SCHEMA IF EXISTS messaging CASCADE;
                DROP SCHEMA IF EXISTS social CASCADE;
                DROP SCHEMA IF EXISTS system CASCADE;
                DROP SCHEMA IF EXISTS dictionaries CASCADE;
                DROP SCHEMA IF EXISTS billing CASCADE;
                DROP SCHEMA IF EXISTS mobile CASCADE;
                DROP SCHEMA IF EXISTS staff CASCADE;
                DROP SCHEMA IF EXISTS scheduling CASCADE;
                DROP SCHEMA IF EXISTS rehab CASCADE;
                DROP SCHEMA IF EXISTS clinical CASCADE;
                DROP SCHEMA IF EXISTS patient CASCADE;
                DROP SCHEMA IF EXISTS identity CASCADE;
            ");
        }
    }
}
#endif



#nullable disable

namespace RehabCenter.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class ModularMonolithSchemaMapping : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Создание всех схем PostgreSQL для модульного монолита
            migrationBuilder.Sql(@"
                CREATE SCHEMA IF NOT EXISTS identity;
                CREATE SCHEMA IF NOT EXISTS patient;
                CREATE SCHEMA IF NOT EXISTS clinical;
                CREATE SCHEMA IF NOT EXISTS rehab;
                CREATE SCHEMA IF NOT EXISTS scheduling;
                CREATE SCHEMA IF NOT EXISTS staff;
                CREATE SCHEMA IF NOT EXISTS mobile;
                CREATE SCHEMA IF NOT EXISTS billing;
                CREATE SCHEMA IF NOT EXISTS dictionaries;
                CREATE SCHEMA IF NOT EXISTS system;
                CREATE SCHEMA IF NOT EXISTS social;
                CREATE SCHEMA IF NOT EXISTS messaging;
                CREATE SCHEMA IF NOT EXISTS quality;
            ");

            // Перенос Identity таблиц в схему identity
            migrationBuilder.Sql(@"
                ALTER TABLE ""AspNetUsers"" SET SCHEMA identity;
                ALTER TABLE ""AspNetRoles"" SET SCHEMA identity;
                ALTER TABLE ""AspNetUserRoles"" SET SCHEMA identity;
                ALTER TABLE ""AspNetUserClaims"" SET SCHEMA identity;
                ALTER TABLE ""AspNetRoleClaims"" SET SCHEMA identity;
                ALTER TABLE ""AspNetUserLogins"" SET SCHEMA identity;
                ALTER TABLE ""AspNetUserTokens"" SET SCHEMA identity;
                ALTER TABLE ""RefreshTokens"" SET SCHEMA identity;
                ALTER TABLE ""Permissions"" SET SCHEMA identity;
                ALTER TABLE ""RolePermissions"" SET SCHEMA identity;
                ALTER TABLE ""UserSettings"" SET SCHEMA identity;
                ALTER TABLE ""DeviceTokens"" SET SCHEMA identity;
                ALTER TABLE ""BreakGlassAccesses"" SET SCHEMA identity;
            ");

            // Перенос Patient таблиц в схему patient
            migrationBuilder.Sql(@"
                ALTER TABLE ""Patients"" SET SCHEMA patient;
                ALTER TABLE ""PatientFamilyMembers"" SET SCHEMA patient;
                ALTER TABLE ""PatientHospitalizations"" SET SCHEMA patient;
                ALTER TABLE ""PatientSurgeries"" SET SCHEMA patient;
                ALTER TABLE ""PatientTSRs"" SET SCHEMA patient;
                ALTER TABLE ""PatientEvents"" SET SCHEMA patient;
                ALTER TABLE ""PatientConsents"" SET SCHEMA patient;
                ALTER TABLE ""PatientDepartments"" SET SCHEMA patient;
            ");

            // Перенос Clinical таблиц в схему clinical
            migrationBuilder.Sql(@"
                ALTER TABLE ""Diagnoses"" SET SCHEMA clinical;
                ALTER TABLE ""ClinicalObservations"" SET SCHEMA clinical;
                ALTER TABLE ""RehabScaleAssessments"" SET SCHEMA clinical;
                ALTER TABLE ""ClinicalDocuments"" SET SCHEMA clinical;
                ALTER TABLE ""ClinicalOrders"" SET SCHEMA clinical;
                ALTER TABLE ""OrderExecutions"" SET SCHEMA clinical;
                ALTER TABLE ""OrderSets"" SET SCHEMA clinical;
                ALTER TABLE ""OrderSetItems"" SET SCHEMA clinical;
            ");

            // Перенос Rehab таблиц в схему rehab
            migrationBuilder.Sql(@"
                ALTER TABLE ""RehabilitationCourses"" SET SCHEMA rehab;
                ALTER TABLE ""ProgressMetrics"" SET SCHEMA rehab;
                ALTER TABLE ""RehabPlans"" SET SCHEMA rehab;
                ALTER TABLE ""RehabGoals"" SET SCHEMA rehab;
                ALTER TABLE ""RehabPrograms"" SET SCHEMA rehab;
                ALTER TABLE ""RehabProgramServices"" SET SCHEMA rehab;
                ALTER TABLE ""RehabProgramICFMappings"" SET SCHEMA rehab;
                ALTER TABLE ""RehabProgramDiagnosisMappings"" SET SCHEMA rehab;
                ALTER TABLE ""DiagnosisIcfLinks"" SET SCHEMA rehab;
                ALTER TABLE ""SocialRequests"" SET SCHEMA rehab;
                ALTER TABLE ""RehabCycles"" SET SCHEMA rehab;
                ALTER TABLE ""MdtMeetings"" SET SCHEMA rehab;
                ALTER TABLE ""RehabLoadRules"" SET SCHEMA rehab;
            ");

            // Перенос Scheduling таблиц в схему scheduling
            migrationBuilder.Sql(@"
                ALTER TABLE ""Appointments"" SET SCHEMA scheduling;
                ALTER TABLE ""AppointmentResources"" SET SCHEMA scheduling;
                ALTER TABLE ""AppointmentStaff"" SET SCHEMA scheduling;
                ALTER TABLE ""ProcedureLogs"" SET SCHEMA scheduling;
                ALTER TABLE ""procedureconclusions"" SET SCHEMA scheduling;
                ALTER TABLE ""Beds"" SET SCHEMA scheduling;
                ALTER TABLE ""BedOccupancies"" SET SCHEMA scheduling;
                ALTER TABLE ""BedsideProcedures"" SET SCHEMA scheduling;
                ALTER TABLE ""BedQueueRequests"" SET SCHEMA scheduling;
                ALTER TABLE ""Wards"" SET SCHEMA scheduling;
                ALTER TABLE ""Rooms"" SET SCHEMA scheduling;
                ALTER TABLE ""roomequipment"" SET SCHEMA scheduling;
                ALTER TABLE ""Equipment"" SET SCHEMA scheduling;
                ALTER TABLE ""Resources"" SET SCHEMA scheduling;
                ALTER TABLE ""ServiceRooms"" SET SCHEMA scheduling;
                ALTER TABLE ""ServiceEquipments"" SET SCHEMA scheduling;
            ");

            // Перенос Staff таблиц в схему staff
            migrationBuilder.Sql(@"
                ALTER TABLE ""Staff"" SET SCHEMA staff;
                ALTER TABLE ""StaffAbsences"" SET SCHEMA staff;
                ALTER TABLE ""StaffDepartments"" SET SCHEMA staff;
                ALTER TABLE ""staffrooms"" SET SCHEMA staff;
                ALTER TABLE ""staffequipment"" SET SCHEMA staff;
                ALTER TABLE ""ServiceStaffs"" SET SCHEMA staff;
            ");

            // Перенос Mobile таблиц в схему mobile
            migrationBuilder.Sql(@"
                ALTER TABLE ""MobileBrigades"" SET SCHEMA mobile;
                ALTER TABLE ""MobileBrigadeMembers"" SET SCHEMA mobile;
                ALTER TABLE ""MobileVisits"" SET SCHEMA mobile;
                ALTER TABLE ""VisitReports"" SET SCHEMA mobile;
                ALTER TABLE ""ReportMedia"" SET SCHEMA mobile;
                ALTER TABLE ""VisitServices"" SET SCHEMA mobile;
                ALTER TABLE ""RouteOptimizations"" SET SCHEMA mobile;
                ALTER TABLE ""GPSTrackingPoints"" SET SCHEMA mobile;
            ");

            // Перенос Billing таблиц в схему billing
            migrationBuilder.Sql(@"
                ALTER TABLE ""Invoices"" SET SCHEMA billing;
                ALTER TABLE ""InvoiceItems"" SET SCHEMA billing;
                ALTER TABLE ""Payments"" SET SCHEMA billing;
                ALTER TABLE ""Contracts"" SET SCHEMA billing;
            ");

            // Перенос Dictionaries таблиц в схему dictionaries
            migrationBuilder.Sql(@"
                ALTER TABLE ""ICD10Codes"" SET SCHEMA dictionaries;
                ALTER TABLE ""ICFCodes"" SET SCHEMA dictionaries;
                ALTER TABLE ""Drugs"" SET SCHEMA dictionaries;
                ALTER TABLE ""DrugInteractions"" SET SCHEMA dictionaries;
                ALTER TABLE ""Services"" SET SCHEMA dictionaries;
                ALTER TABLE ""DocumentTemplates"" SET SCHEMA dictionaries;
                ALTER TABLE ""GeneratedDocuments"" SET SCHEMA dictionaries;
                ALTER TABLE ""Documents"" SET SCHEMA dictionaries;
            ");

            // Перенос System таблиц в схему system
            migrationBuilder.Sql(@"
                ALTER TABLE ""AuditLogs"" SET SCHEMA system;
                ALTER TABLE ""AuditLogEntries"" SET SCHEMA system;
                ALTER TABLE ""IntegrationLogs"" SET SCHEMA system;
                ALTER TABLE ""FeatureFlags"" SET SCHEMA system;
                ALTER TABLE ""EventStore"" SET SCHEMA system;
                ALTER TABLE ""AggregateSnapshots"" SET SCHEMA system;
                ALTER TABLE ""DataConflictTickets"" SET SCHEMA system;
                ALTER TABLE ""Notifications"" SET SCHEMA system;
                ALTER TABLE ""UserActivityLogs"" SET SCHEMA system;
                ALTER TABLE ""SmartPhrases"" SET SCHEMA system;
            ");

            // Перенос Social таблиц в схему social
            migrationBuilder.Sql(@"
                ALTER TABLE ""CallRecords"" SET SCHEMA social;
                ALTER TABLE ""CommitteeAppointments"" SET SCHEMA social;
                ALTER TABLE ""CommitteeMembers"" SET SCHEMA social;
                ALTER TABLE ""WaitingListEntries"" SET SCHEMA social;
                ALTER TABLE ""Blacklists"" SET SCHEMA social;
            ");

            // Перенос Messaging таблиц в схему messaging
            migrationBuilder.Sql(@"
                ALTER TABLE ""Conversations"" SET SCHEMA messaging;
                ALTER TABLE ""ConversationParticipants"" SET SCHEMA messaging;
                ALTER TABLE ""Messages"" SET SCHEMA messaging;
                ALTER TABLE ""MessageReads"" SET SCHEMA messaging;
                ALTER TABLE ""MessageReactions"" SET SCHEMA messaging;
            ");

            // Перенос Quality таблиц в схему quality
            migrationBuilder.Sql(@"
                ALTER TABLE ""Checklists"" SET SCHEMA quality;
                ALTER TABLE ""ChecklistItems"" SET SCHEMA quality;
                ALTER TABLE ""ChecklistCompletions"" SET SCHEMA quality;
                ALTER TABLE ""ChecklistItemCompletions"" SET SCHEMA quality;
                ALTER TABLE ""QualityIndicators"" SET SCHEMA quality;
                ALTER TABLE ""QualityIndicatorThresholds"" SET SCHEMA quality;
                ALTER TABLE ""QualityMetricValues"" SET SCHEMA quality;
                ALTER TABLE ""QualityIncidents"" SET SCHEMA quality;
                ALTER TABLE ""QualityIncidentComments"" SET SCHEMA quality;
                ALTER TABLE ""QualityIncidentHistories"" SET SCHEMA quality;
                ALTER TABLE ""QualityImprovementPlans"" SET SCHEMA quality;
                ALTER TABLE ""QualityImprovementActions"" SET SCHEMA quality;
                ALTER TABLE ""QualityStandards"" SET SCHEMA quality;
                ALTER TABLE ""ComplianceChecks"" SET SCHEMA quality;
                ALTER TABLE ""PatientSatisfactionSurveys"" SET SCHEMA quality;
                ALTER TABLE ""SurveyQuestions"" SET SCHEMA quality;
                ALTER TABLE ""SurveyResponses"" SET SCHEMA quality;
                ALTER TABLE ""SurveyAnswers"" SET SCHEMA quality;
            ");

            // Перенос Medical History таблиц (они в patient схеме, но могут быть в clinical)
            migrationBuilder.Sql(@"
                ALTER TABLE ""Medications"" SET SCHEMA clinical;
                ALTER TABLE ""MedicalHistoryEntries"" SET SCHEMA clinical;
            ");

            // Перенос Department таблиц (они могут быть в staff или system)
            migrationBuilder.Sql(@"
                ALTER TABLE ""Departments"" SET SCHEMA staff;
                ALTER TABLE ""DepartmentUsers"" SET SCHEMA staff;
            ");

            // Комментарии для будущего секционирования
            migrationBuilder.Sql(@"
                COMMENT ON TABLE system.""AuditLogs"" IS 'TODO: Implement declarative partitioning by CreatedAt (timestamp) for performance optimization';
                COMMENT ON TABLE mobile.""GPSTrackingPoints"" IS 'TODO: Implement declarative partitioning by CreatedAt (timestamp) for performance optimization';
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Возврат всех таблиц в схему public (в обратном порядке)
            // Quality
            migrationBuilder.Sql(@"
                ALTER TABLE IF EXISTS quality.""SurveyAnswers"" SET SCHEMA public;
                ALTER TABLE IF EXISTS quality.""SurveyResponses"" SET SCHEMA public;
                ALTER TABLE IF EXISTS quality.""SurveyQuestions"" SET SCHEMA public;
                ALTER TABLE IF EXISTS quality.""PatientSatisfactionSurveys"" SET SCHEMA public;
                ALTER TABLE IF EXISTS quality.""ComplianceChecks"" SET SCHEMA public;
                ALTER TABLE IF EXISTS quality.""QualityStandards"" SET SCHEMA public;
                ALTER TABLE IF EXISTS quality.""QualityImprovementActions"" SET SCHEMA public;
                ALTER TABLE IF EXISTS quality.""QualityImprovementPlans"" SET SCHEMA public;
                ALTER TABLE IF EXISTS quality.""QualityIncidentHistories"" SET SCHEMA public;
                ALTER TABLE IF EXISTS quality.""QualityIncidentComments"" SET SCHEMA public;
                ALTER TABLE IF EXISTS quality.""QualityIncidents"" SET SCHEMA public;
                ALTER TABLE IF EXISTS quality.""QualityMetricValues"" SET SCHEMA public;
                ALTER TABLE IF EXISTS quality.""QualityIndicatorThresholds"" SET SCHEMA public;
                ALTER TABLE IF EXISTS quality.""QualityIndicators"" SET SCHEMA public;
                ALTER TABLE IF EXISTS quality.""ChecklistItemCompletions"" SET SCHEMA public;
                ALTER TABLE IF EXISTS quality.""ChecklistCompletions"" SET SCHEMA public;
                ALTER TABLE IF EXISTS quality.""ChecklistItems"" SET SCHEMA public;
                ALTER TABLE IF EXISTS quality.""Checklists"" SET SCHEMA public;
            ");

            // Messaging
            migrationBuilder.Sql(@"
                ALTER TABLE IF EXISTS messaging.""MessageReactions"" SET SCHEMA public;
                ALTER TABLE IF EXISTS messaging.""MessageReads"" SET SCHEMA public;
                ALTER TABLE IF EXISTS messaging.""Messages"" SET SCHEMA public;
                ALTER TABLE IF EXISTS messaging.""ConversationParticipants"" SET SCHEMA public;
                ALTER TABLE IF EXISTS messaging.""Conversations"" SET SCHEMA public;
            ");

            // Social
            migrationBuilder.Sql(@"
                ALTER TABLE IF EXISTS social.""Blacklists"" SET SCHEMA public;
                ALTER TABLE IF EXISTS social.""WaitingListEntries"" SET SCHEMA public;
                ALTER TABLE IF EXISTS social.""CommitteeMembers"" SET SCHEMA public;
                ALTER TABLE IF EXISTS social.""CommitteeAppointments"" SET SCHEMA public;
                ALTER TABLE IF EXISTS social.""CallRecords"" SET SCHEMA public;
            ");

            // System
            migrationBuilder.Sql(@"
                ALTER TABLE IF EXISTS system.""SmartPhrases"" SET SCHEMA public;
                ALTER TABLE IF EXISTS system.""UserActivityLogs"" SET SCHEMA public;
                ALTER TABLE IF EXISTS system.""Notifications"" SET SCHEMA public;
                ALTER TABLE IF EXISTS system.""DataConflictTickets"" SET SCHEMA public;
                ALTER TABLE IF EXISTS system.""AggregateSnapshots"" SET SCHEMA public;
                ALTER TABLE IF EXISTS system.""EventStore"" SET SCHEMA public;
                ALTER TABLE IF EXISTS system.""FeatureFlags"" SET SCHEMA public;
                ALTER TABLE IF EXISTS system.""IntegrationLogs"" SET SCHEMA public;
                ALTER TABLE IF EXISTS system.""AuditLogEntries"" SET SCHEMA public;
                ALTER TABLE IF EXISTS system.""AuditLogs"" SET SCHEMA public;
            ");

            // Dictionaries
            migrationBuilder.Sql(@"
                ALTER TABLE IF EXISTS dictionaries.""Documents"" SET SCHEMA public;
                ALTER TABLE IF EXISTS dictionaries.""GeneratedDocuments"" SET SCHEMA public;
                ALTER TABLE IF EXISTS dictionaries.""DocumentTemplates"" SET SCHEMA public;
                ALTER TABLE IF EXISTS dictionaries.""Services"" SET SCHEMA public;
                ALTER TABLE IF EXISTS dictionaries.""DrugInteractions"" SET SCHEMA public;
                ALTER TABLE IF EXISTS dictionaries.""Drugs"" SET SCHEMA public;
                ALTER TABLE IF EXISTS dictionaries.""ICFCodes"" SET SCHEMA public;
                ALTER TABLE IF EXISTS dictionaries.""ICD10Codes"" SET SCHEMA public;
            ");

            // Billing
            migrationBuilder.Sql(@"
                ALTER TABLE IF EXISTS billing.""Contracts"" SET SCHEMA public;
                ALTER TABLE IF EXISTS billing.""Payments"" SET SCHEMA public;
                ALTER TABLE IF EXISTS billing.""InvoiceItems"" SET SCHEMA public;
                ALTER TABLE IF EXISTS billing.""Invoices"" SET SCHEMA public;
            ");

            // Mobile
            migrationBuilder.Sql(@"
                ALTER TABLE IF EXISTS mobile.""GPSTrackingPoints"" SET SCHEMA public;
                ALTER TABLE IF EXISTS mobile.""RouteOptimizations"" SET SCHEMA public;
                ALTER TABLE IF EXISTS mobile.""VisitServices"" SET SCHEMA public;
                ALTER TABLE IF EXISTS mobile.""ReportMedia"" SET SCHEMA public;
                ALTER TABLE IF EXISTS mobile.""VisitReports"" SET SCHEMA public;
                ALTER TABLE IF EXISTS mobile.""MobileVisits"" SET SCHEMA public;
                ALTER TABLE IF EXISTS mobile.""MobileBrigadeMembers"" SET SCHEMA public;
                ALTER TABLE IF EXISTS mobile.""MobileBrigades"" SET SCHEMA public;
            ");

            // Staff
            migrationBuilder.Sql(@"
                ALTER TABLE IF EXISTS staff.""DepartmentUsers"" SET SCHEMA public;
                ALTER TABLE IF EXISTS staff.""Departments"" SET SCHEMA public;
                ALTER TABLE IF EXISTS staff.""ServiceStaffs"" SET SCHEMA public;
                ALTER TABLE IF EXISTS staff.""staffequipment"" SET SCHEMA public;
                ALTER TABLE IF EXISTS staff.""staffrooms"" SET SCHEMA public;
                ALTER TABLE IF EXISTS staff.""StaffDepartments"" SET SCHEMA public;
                ALTER TABLE IF EXISTS staff.""StaffAbsences"" SET SCHEMA public;
                ALTER TABLE IF EXISTS staff.""Staff"" SET SCHEMA public;
            ");

            // Scheduling
            migrationBuilder.Sql(@"
                ALTER TABLE IF EXISTS scheduling.""ServiceEquipments"" SET SCHEMA public;
                ALTER TABLE IF EXISTS scheduling.""ServiceRooms"" SET SCHEMA public;
                ALTER TABLE IF EXISTS scheduling.""Resources"" SET SCHEMA public;
                ALTER TABLE IF EXISTS scheduling.""Equipment"" SET SCHEMA public;
                ALTER TABLE IF EXISTS scheduling.""roomequipment"" SET SCHEMA public;
                ALTER TABLE IF EXISTS scheduling.""Rooms"" SET SCHEMA public;
                ALTER TABLE IF EXISTS scheduling.""Wards"" SET SCHEMA public;
                ALTER TABLE IF EXISTS scheduling.""BedQueueRequests"" SET SCHEMA public;
                ALTER TABLE IF EXISTS scheduling.""BedsideProcedures"" SET SCHEMA public;
                ALTER TABLE IF EXISTS scheduling.""BedOccupancies"" SET SCHEMA public;
                ALTER TABLE IF EXISTS scheduling.""Beds"" SET SCHEMA public;
                ALTER TABLE IF EXISTS scheduling.""procedureconclusions"" SET SCHEMA public;
                ALTER TABLE IF EXISTS scheduling.""ProcedureLogs"" SET SCHEMA public;
                ALTER TABLE IF EXISTS scheduling.""AppointmentStaff"" SET SCHEMA public;
                ALTER TABLE IF EXISTS scheduling.""AppointmentResources"" SET SCHEMA public;
                ALTER TABLE IF EXISTS scheduling.""Appointments"" SET SCHEMA public;
            ");

            // Rehab
            migrationBuilder.Sql(@"
                ALTER TABLE IF EXISTS rehab.""RehabLoadRules"" SET SCHEMA public;
                ALTER TABLE IF EXISTS rehab.""MdtMeetings"" SET SCHEMA public;
                ALTER TABLE IF EXISTS rehab.""RehabCycles"" SET SCHEMA public;
                ALTER TABLE IF EXISTS rehab.""SocialRequests"" SET SCHEMA public;
                ALTER TABLE IF EXISTS rehab.""DiagnosisIcfLinks"" SET SCHEMA public;
                ALTER TABLE IF EXISTS rehab.""RehabProgramDiagnosisMappings"" SET SCHEMA public;
                ALTER TABLE IF EXISTS rehab.""RehabProgramICFMappings"" SET SCHEMA public;
                ALTER TABLE IF EXISTS rehab.""RehabProgramServices"" SET SCHEMA public;
                ALTER TABLE IF EXISTS rehab.""RehabPrograms"" SET SCHEMA public;
                ALTER TABLE IF EXISTS rehab.""RehabGoals"" SET SCHEMA public;
                ALTER TABLE IF EXISTS rehab.""RehabPlans"" SET SCHEMA public;
                ALTER TABLE IF EXISTS rehab.""ProgressMetrics"" SET SCHEMA public;
                ALTER TABLE IF EXISTS rehab.""RehabilitationCourses"" SET SCHEMA public;
            ");

            // Clinical
            migrationBuilder.Sql(@"
                ALTER TABLE IF EXISTS clinical.""OrderSetItems"" SET SCHEMA public;
                ALTER TABLE IF EXISTS clinical.""OrderSets"" SET SCHEMA public;
                ALTER TABLE IF EXISTS clinical.""OrderExecutions"" SET SCHEMA public;
                ALTER TABLE IF EXISTS clinical.""ClinicalOrders"" SET SCHEMA public;
                ALTER TABLE IF EXISTS clinical.""ClinicalDocuments"" SET SCHEMA public;
                ALTER TABLE IF EXISTS clinical.""MedicalHistoryEntries"" SET SCHEMA public;
                ALTER TABLE IF EXISTS clinical.""Medications"" SET SCHEMA public;
                ALTER TABLE IF EXISTS clinical.""RehabScaleAssessments"" SET SCHEMA public;
                ALTER TABLE IF EXISTS clinical.""ClinicalObservations"" SET SCHEMA public;
                ALTER TABLE IF EXISTS clinical.""Diagnoses"" SET SCHEMA public;
            ");

            // Patient
            migrationBuilder.Sql(@"
                ALTER TABLE IF EXISTS patient.""PatientDepartments"" SET SCHEMA public;
                ALTER TABLE IF EXISTS patient.""PatientConsents"" SET SCHEMA public;
                ALTER TABLE IF EXISTS patient.""PatientEvents"" SET SCHEMA public;
                ALTER TABLE IF EXISTS patient.""PatientTSRs"" SET SCHEMA public;
                ALTER TABLE IF EXISTS patient.""PatientSurgeries"" SET SCHEMA public;
                ALTER TABLE IF EXISTS patient.""PatientHospitalizations"" SET SCHEMA public;
                ALTER TABLE IF EXISTS patient.""PatientFamilyMembers"" SET SCHEMA public;
                ALTER TABLE IF EXISTS patient.""Patients"" SET SCHEMA public;
            ");

            // Identity
            migrationBuilder.Sql(@"
                ALTER TABLE IF EXISTS identity.""BreakGlassAccesses"" SET SCHEMA public;
                ALTER TABLE IF EXISTS identity.""DeviceTokens"" SET SCHEMA public;
                ALTER TABLE IF EXISTS identity.""UserSettings"" SET SCHEMA public;
                ALTER TABLE IF EXISTS identity.""RolePermissions"" SET SCHEMA public;
                ALTER TABLE IF EXISTS identity.""Permissions"" SET SCHEMA public;
                ALTER TABLE IF EXISTS identity.""RefreshTokens"" SET SCHEMA public;
                ALTER TABLE IF EXISTS identity.""AspNetUserTokens"" SET SCHEMA public;
                ALTER TABLE IF EXISTS identity.""AspNetUserLogins"" SET SCHEMA public;
                ALTER TABLE IF EXISTS identity.""AspNetRoleClaims"" SET SCHEMA public;
                ALTER TABLE IF EXISTS identity.""AspNetUserClaims"" SET SCHEMA public;
                ALTER TABLE IF EXISTS identity.""AspNetUserRoles"" SET SCHEMA public;
                ALTER TABLE IF EXISTS identity.""AspNetRoles"" SET SCHEMA public;
                ALTER TABLE IF EXISTS identity.""AspNetUsers"" SET SCHEMA public;
            ");

            // Удаление схем
            migrationBuilder.Sql(@"
                DROP SCHEMA IF EXISTS quality CASCADE;
                DROP SCHEMA IF EXISTS messaging CASCADE;
                DROP SCHEMA IF EXISTS social CASCADE;
                DROP SCHEMA IF EXISTS system CASCADE;
                DROP SCHEMA IF EXISTS dictionaries CASCADE;
                DROP SCHEMA IF EXISTS billing CASCADE;
                DROP SCHEMA IF EXISTS mobile CASCADE;
                DROP SCHEMA IF EXISTS staff CASCADE;
                DROP SCHEMA IF EXISTS scheduling CASCADE;
                DROP SCHEMA IF EXISTS rehab CASCADE;
                DROP SCHEMA IF EXISTS clinical CASCADE;
                DROP SCHEMA IF EXISTS patient CASCADE;
                DROP SCHEMA IF EXISTS identity CASCADE;
            ");
        }
    }
}

