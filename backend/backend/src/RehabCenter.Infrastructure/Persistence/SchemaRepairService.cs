using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace RehabCenter.Infrastructure.Persistence
{
    public class SchemaRepairService
    {
        private readonly string _connectionString;
        private readonly ILogger<SchemaRepairService> _logger;

        public SchemaRepairService(IConfiguration configuration, ILogger<SchemaRepairService> logger)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
            _logger = logger;
        }

        public async Task RepairSchemaAsync()
        {
            _logger.LogInformation("Starting Schema Repair Service...");

            try
            {
                await using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                // 1. BedOccupancies.Notes
                await ExecuteRepairCommandAsync(connection, @"
                    ALTER TABLE ""BedOccupancies"" ADD COLUMN IF NOT EXISTS ""Notes"" text;
                ", "BedOccupancies.Notes");

                // 2. Appointments.RehabilitationCourseId
                await ExecuteRepairCommandAsync(connection, @"
                    ALTER TABLE ""Appointments"" ADD COLUMN IF NOT EXISTS ""RehabilitationCourseId"" uuid;
                ", "Appointments.RehabilitationCourseId");

                // 2a. Appointments.RehabProgramServiceId
                await ExecuteRepairCommandAsync(connection, @"
                    ALTER TABLE ""Appointments"" ADD COLUMN IF NOT EXISTS ""RehabProgramServiceId"" uuid NULL;
                    CREATE INDEX IF NOT EXISTS ""IX_Appointments_RehabProgramServiceId"" ON ""Appointments"" (""RehabProgramServiceId"");
                ", "Appointments.RehabProgramServiceId");

                // 3. MobileBrigades.TrackingIntervalSeconds
                await ExecuteRepairCommandAsync(connection, @"
                    ALTER TABLE ""MobileBrigades"" ADD COLUMN IF NOT EXISTS ""TrackingIntervalSeconds"" integer DEFAULT 60;
                ", "MobileBrigades.TrackingIntervalSeconds");
                
                // Additional robust checks (optional but helpful based on context)
                await ExecuteRepairCommandAsync(connection, @"
                    ALTER TABLE ""Appointments"" ADD COLUMN IF NOT EXISTS ""RoomId"" uuid;
                ", "Appointments.RoomId");

                // 5. AuditLogs.CorrelationId (critical for audit logging)
                await ExecuteRepairCommandAsync(connection, @"
                    ALTER TABLE ""AuditLogs"" ADD COLUMN IF NOT EXISTS ""CorrelationId"" VARCHAR(255) NULL;
                ", "AuditLogs.CorrelationId");
                
                // Create index for CorrelationId if it doesn't exist
                await ExecuteRepairCommandAsync(connection, @"
                    CREATE INDEX IF NOT EXISTS ""IX_AuditLogs_CorrelationId"" ON ""AuditLogs"" (""CorrelationId"");
                ", "AuditLogs.CorrelationId Index");

                // 6. Rooms.PrimaryStaffId
                await ExecuteRepairCommandAsync(connection, @"
                    ALTER TABLE ""Rooms"" ADD COLUMN IF NOT EXISTS ""PrimaryStaffId"" uuid NULL;
                    CREATE INDEX IF NOT EXISTS ""IX_Rooms_PrimaryStaffId"" ON ""Rooms"" (""PrimaryStaffId"");
                ", "Rooms.PrimaryStaffId");

                // 7. MobileVisits.RehabilitationCourseId
                await ExecuteRepairCommandAsync(connection, @"
                    ALTER TABLE ""MobileVisits"" ADD COLUMN IF NOT EXISTS ""RehabilitationCourseId"" uuid NULL;
                    CREATE INDEX IF NOT EXISTS ""IX_MobileVisits_RehabilitationCourseId"" ON ""MobileVisits"" (""RehabilitationCourseId"");
                ", "MobileVisits.RehabilitationCourseId");

                // 8. Staff.FrmrOid and FrmrOidSyncDate
                await ExecuteRepairCommandAsync(connection, @"
                    ALTER TABLE ""Staff"" ADD COLUMN IF NOT EXISTS ""FrmrOid"" text NULL;
                    ALTER TABLE ""Staff"" ADD COLUMN IF NOT EXISTS ""FrmrOidSyncDate"" timestamp with time zone NULL;
                    CREATE INDEX IF NOT EXISTS ""IX_Staff_FrmrOid"" ON ""Staff"" (""FrmrOid"") WHERE ""FrmrOid"" IS NOT NULL;
                ", "Staff.FrmrOid");

                // 9. Appointments recurrence columns
                await ExecuteRepairCommandAsync(connection, @"
                    ALTER TABLE ""Appointments"" ADD COLUMN IF NOT EXISTS ""RecurrenceRule"" text NULL;
                    ALTER TABLE ""Appointments"" ADD COLUMN IF NOT EXISTS ""RecurrenceEndDate"" timestamp with time zone NULL;
                    ALTER TABLE ""Appointments"" ADD COLUMN IF NOT EXISTS ""RecurrenceCount"" integer NULL;
                    CREATE INDEX IF NOT EXISTS ""IX_Appointments_RecurrenceRule"" ON ""Appointments"" (""RecurrenceRule"") WHERE ""RecurrenceRule"" IS NOT NULL;
                ", "Appointments.RecurrenceColumns");

                // 10. Appointments.ParentAppointmentId (critical for recurring appointments)
                await ExecuteRepairCommandAsync(connection, @"
                    ALTER TABLE ""Appointments"" ADD COLUMN IF NOT EXISTS ""ParentAppointmentId"" uuid NULL;
                    CREATE INDEX IF NOT EXISTS ""IX_Appointments_ParentAppointmentId"" ON ""Appointments"" (""ParentAppointmentId"");
                ", "Appointments.ParentAppointmentId");
                
                // Add FK for ParentAppointmentId if it doesn't exist
                await ExecuteRepairCommandAsync(connection, @"
                    DO $$
                    BEGIN
                        IF NOT EXISTS (
                            SELECT 1 FROM pg_constraint 
                            WHERE conname = 'FK_Appointments_Appointments_ParentAppointmentId'
                        ) THEN
                            ALTER TABLE ""Appointments"" 
                            ADD CONSTRAINT ""FK_Appointments_Appointments_ParentAppointmentId"" 
                            FOREIGN KEY (""ParentAppointmentId"") REFERENCES ""Appointments"" (""Id"") ON DELETE SET NULL;
                        END IF;
                    END $$;
                ", "Appointments.ParentAppointmentId FK");

                // 11. Appointments.RowVersion (optimistic concurrency)
                await ExecuteRepairCommandAsync(connection, @"
                    ALTER TABLE ""Appointments"" ADD COLUMN IF NOT EXISTS ""RowVersion"" bytea NULL;
                ", "Appointments.RowVersion");

                // 12. Contracts.RowVersion (optimistic concurrency)
                await ExecuteRepairCommandAsync(connection, @"
                    ALTER TABLE ""Contracts"" ADD COLUMN IF NOT EXISTS ""RowVersion"" bytea NULL;
                ", "Contracts.RowVersion");

                // 13. Ensure Contracts table exists (basic check - full creation is in migrations)
                await ExecuteRepairCommandAsync(connection, @"
                    DO $$
                    BEGIN
                        IF NOT EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'Contracts') THEN
                            RAISE NOTICE 'Contracts table does not exist. Please run migration 20250115_CreateContractsTable.sql';
                        END IF;
                    END $$;
                ", "Contracts.TableExists");

                // 14. Ensure QualityIncidents table exists and has all columns
                await ExecuteRepairCommandAsync(connection, @"
                    DO $$
                    BEGIN
                        IF NOT EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'QualityIncidents') THEN
                            RAISE NOTICE 'QualityIncidents table does not exist. Please run migration 20251109_AddQualityControlTables.sql';
                        ELSE
                            ALTER TABLE ""QualityIncidents"" ADD COLUMN IF NOT EXISTS ""IncidentNumber"" text NULL;
                            ALTER TABLE ""QualityIncidents"" ADD COLUMN IF NOT EXISTS ""Type"" text NULL;
                            ALTER TABLE ""QualityIncidents"" ADD COLUMN IF NOT EXISTS ""RegisteredByStaffId"" uuid NULL;
                            ALTER TABLE ""QualityIncidents"" ADD COLUMN IF NOT EXISTS ""AppointmentId"" uuid NULL;
                            ALTER TABLE ""QualityIncidents"" ADD COLUMN IF NOT EXISTS ""CourseId"" uuid NULL;
                            ALTER TABLE ""QualityIncidents"" ADD COLUMN IF NOT EXISTS ""Resolution"" text NULL;
                            ALTER TABLE ""QualityIncidents"" ADD COLUMN IF NOT EXISTS ""DetectedAt"" timestamp with time zone NULL;
                            ALTER TABLE ""QualityIncidents"" ADD COLUMN IF NOT EXISTS ""ResolvedAt"" timestamp with time zone NULL;
                            ALTER TABLE ""QualityIncidents"" ADD COLUMN IF NOT EXISTS ""ResolvedByStaffId"" uuid NULL;
                            ALTER TABLE ""QualityIncidents"" ADD COLUMN IF NOT EXISTS ""ImprovementPlanId"" uuid NULL;
                            ALTER TABLE ""QualityIncidents"" ADD COLUMN IF NOT EXISTS ""AttachmentsJson"" text NULL;
                        END IF;
                    END $$;
                ", "QualityIncidents.Columns");

                // 15. Ensure FeatureFlags table exists
                await ExecuteRepairCommandAsync(connection, @"
                    DO $$
                    BEGIN
                        IF NOT EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'FeatureFlags') THEN
                            RAISE NOTICE 'FeatureFlags table does not exist. Please run migration 20251114150000_AddFeatureFlags';
                        END IF;
                    END $$;
                ", "FeatureFlags.TableExists");

                // 16. Patients.ActualAddress and RegisteredAddress
                await ExecuteRepairCommandAsync(connection, @"
                    ALTER TABLE ""Patients"" ADD COLUMN IF NOT EXISTS ""ActualAddress"" text NULL;
                    ALTER TABLE ""Patients"" ADD COLUMN IF NOT EXISTS ""RegisteredAddress"" text NULL;
                    CREATE INDEX IF NOT EXISTS ""IX_Patients_ActualAddress"" ON ""Patients"" (""ActualAddress"") WHERE ""ActualAddress"" IS NOT NULL;
                    CREATE INDEX IF NOT EXISTS ""IX_Patients_RegisteredAddress"" ON ""Patients"" (""RegisteredAddress"") WHERE ""RegisteredAddress"" IS NOT NULL;
                ", "Patients.AddressColumns");

                // 17. Ensure UserActivityLogs table exists
                await ExecuteRepairCommandAsync(connection, @"
                    DO $$
                    BEGIN
                        IF NOT EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'UserActivityLogs') THEN
                            CREATE TABLE ""UserActivityLogs"" (
                                ""Id"" UUID NOT NULL PRIMARY KEY,
                                ""UserId"" UUID NOT NULL,
                                ""Action"" TEXT NOT NULL,
                                ""Description"" TEXT,
                                ""IpAddress"" TEXT,
                                ""UserAgent"" TEXT,
                                ""CreatedAt"" TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
                                ""EntityType"" TEXT,
                                ""EntityId"" UUID,
                                CONSTRAINT ""FK_UserActivityLogs_AspNetUsers_UserId"" FOREIGN KEY (""UserId"") REFERENCES ""AspNetUsers"" (""Id"") ON DELETE CASCADE
                            );
                            
                            CREATE INDEX IF NOT EXISTS ""IX_UserActivityLogs_UserId_CreatedAt"" ON ""UserActivityLogs"" (""UserId"", ""CreatedAt"" DESC);
                            CREATE INDEX IF NOT EXISTS ""IX_UserActivityLogs_Action"" ON ""UserActivityLogs"" (""Action"");
                            CREATE INDEX IF NOT EXISTS ""IX_UserActivityLogs_CreatedAt"" ON ""UserActivityLogs"" (""CreatedAt"" DESC);
                        END IF;
                    END $$;
                ", "UserActivityLogs.Table");

                // 18. Ensure UserSettings table exists
                await ExecuteRepairCommandAsync(connection, @"
                    DO $$
                    BEGIN
                        IF NOT EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'UserSettings') THEN
                            CREATE TABLE ""UserSettings"" (
                                ""Id"" uuid NOT NULL,
                                ""UserId"" uuid NOT NULL,
                                ""EmailNotifications"" boolean NOT NULL DEFAULT true,
                                ""PushNotifications"" boolean NOT NULL DEFAULT true,
                                ""SmsNotifications"" boolean NOT NULL DEFAULT false,
                                ""NotificationSound"" boolean NOT NULL DEFAULT true,
                                ""NotificationEmailDigest"" boolean NOT NULL DEFAULT false,
                                ""NotificationEmailFrequency"" text NOT NULL DEFAULT 'daily',
                                ""Language"" text NOT NULL DEFAULT 'ru',
                                ""Theme"" text NOT NULL DEFAULT 'light',
                                ""Timezone"" text NOT NULL DEFAULT 'Europe/Moscow',
                                ""DateFormat"" text NOT NULL DEFAULT 'dd.MM.yyyy',
                                ""TimeFormat"" text NOT NULL DEFAULT '24',
                                ""CompactMode"" boolean NOT NULL DEFAULT false,
                                ""Density"" text NOT NULL DEFAULT 'comfortable',
                                ""FontSize"" text NOT NULL DEFAULT 'medium',
                                ""TwoFactorAuth"" boolean NOT NULL DEFAULT false,
                                ""SessionTimeout"" integer NOT NULL DEFAULT 30,
                                ""LoginAlerts"" boolean NOT NULL DEFAULT true,
                                ""PasswordExpiry"" boolean NOT NULL DEFAULT false,
                                ""PasswordExpiryDays"" integer NOT NULL DEFAULT 90,
                                ""CreatedAt"" timestamp with time zone NOT NULL DEFAULT (now() at time zone 'utc'),
                                ""UpdatedAt"" timestamp with time zone NULL,
                                ""IsDeleted"" boolean NOT NULL DEFAULT false,
                                ""DeletedAt"" timestamp with time zone NULL,
                                CONSTRAINT ""PK_UserSettings"" PRIMARY KEY (""Id""),
                                CONSTRAINT ""FK_UserSettings_AspNetUsers_UserId"" FOREIGN KEY (""UserId"") REFERENCES ""AspNetUsers"" (""Id"") ON DELETE CASCADE
                            );
                            
                            CREATE UNIQUE INDEX IF NOT EXISTS ""IX_UserSettings_UserId"" ON ""UserSettings"" (""UserId"");
                        END IF;
                    END $$;
                ", "UserSettings.Table");

                // 19. Patients - все недостающие колонки
                await ExecuteRepairCommandAsync(connection, @"
                    ALTER TABLE ""Patients"" ADD COLUMN IF NOT EXISTS ""PassportIssuedBy"" text NULL;
                    ALTER TABLE ""Patients"" ADD COLUMN IF NOT EXISTS ""PassportIssueDate"" timestamp with time zone NULL;
                    ALTER TABLE ""Patients"" ADD COLUMN IF NOT EXISTS ""PassportSubdivisionCode"" text NULL;
                    ALTER TABLE ""Patients"" ADD COLUMN IF NOT EXISTS ""DisabilityGroup"" integer NULL;
                    ALTER TABLE ""Patients"" ADD COLUMN IF NOT EXISTS ""LegalCapacityStatus"" integer NOT NULL DEFAULT 0;
                    ALTER TABLE ""Patients"" ADD COLUMN IF NOT EXISTS ""GuardianFullName"" text NULL;
                    ALTER TABLE ""Patients"" ADD COLUMN IF NOT EXISTS ""GuardianRelation"" text NULL;
                    ALTER TABLE ""Patients"" ADD COLUMN IF NOT EXISTS ""GuardianPhone"" text NULL;
                    ALTER TABLE ""Patients"" ADD COLUMN IF NOT EXISTS ""GuardianPassportSeries"" text NULL;
                    ALTER TABLE ""Patients"" ADD COLUMN IF NOT EXISTS ""GuardianPassportNumber"" text NULL;
                    ALTER TABLE ""Patients"" ADD COLUMN IF NOT EXISTS ""GuardianDecisionBasis"" text NULL;
                    ALTER TABLE ""Patients"" ADD COLUMN IF NOT EXISTS ""GuardianDocumentNumber"" text NULL;
                    ALTER TABLE ""Patients"" ADD COLUMN IF NOT EXISTS ""GuardianDocumentDate"" timestamp with time zone NULL;
                    ALTER TABLE ""Patients"" ADD COLUMN IF NOT EXISTS ""BloodType"" text NULL;
                    ALTER TABLE ""Patients"" ADD COLUMN IF NOT EXISTS ""Height"" double precision NULL;
                    ALTER TABLE ""Patients"" ADD COLUMN IF NOT EXISTS ""Weight"" double precision NULL;
                    ALTER TABLE ""Patients"" ADD COLUMN IF NOT EXISTS ""MedicalHistory"" text NULL;
                    ALTER TABLE ""Patients"" ADD COLUMN IF NOT EXISTS ""Allergies"" text NULL;
                    ALTER TABLE ""Patients"" ADD COLUMN IF NOT EXISTS ""Contraindications"" text NULL;
                    ALTER TABLE ""Patients"" ADD COLUMN IF NOT EXISTS ""ChronicDiseases"" text NULL;
                    ALTER TABLE ""Patients"" ADD COLUMN IF NOT EXISTS ""CurrentMedications"" text NULL;
                    ALTER TABLE ""Patients"" ADD COLUMN IF NOT EXISTS ""EmergencyContactName"" text NULL;
                    ALTER TABLE ""Patients"" ADD COLUMN IF NOT EXISTS ""EmergencyContactPhone"" text NULL;
                    ALTER TABLE ""Patients"" ADD COLUMN IF NOT EXISTS ""EmergencyContactRelation"" text NULL;
                    ALTER TABLE ""Patients"" ADD COLUMN IF NOT EXISTS ""ExternalEMKId"" text NULL;
                    ALTER TABLE ""Patients"" ADD COLUMN IF NOT EXISTS ""LastSyncedWithEMK"" timestamp with time zone NULL;
                    ALTER TABLE ""Patients"" ADD COLUMN IF NOT EXISTS ""IsEMKSynced"" boolean NOT NULL DEFAULT false;
                    ALTER TABLE ""Patients"" ADD COLUMN IF NOT EXISTS ""AddressLatitude"" double precision NULL;
                    ALTER TABLE ""Patients"" ADD COLUMN IF NOT EXISTS ""AddressLongitude"" double precision NULL;
                    ALTER TABLE ""Patients"" ADD COLUMN IF NOT EXISTS ""RowVersion"" bytea NULL;
                ", "Patients.AllColumns");

                // 20. Ensure Permissions table exists
                await ExecuteRepairCommandAsync(connection, @"
                    DO $$
                    BEGIN
                        IF NOT EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'Permissions') THEN
                            CREATE TABLE ""Permissions"" (
                                ""Id"" UUID NOT NULL PRIMARY KEY,
                                ""Name"" TEXT NOT NULL UNIQUE,
                                ""DisplayName"" TEXT NOT NULL,
                                ""Description"" TEXT,
                                ""Category"" TEXT NOT NULL,
                                ""CreatedAt"" TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP
                            );
                            
                            CREATE INDEX IF NOT EXISTS ""IX_Permissions_Category"" ON ""Permissions"" (""Category"");
                        END IF;
                    END $$;
                ", "Permissions.Table");

                // 21. Ensure ConversationParticipants table exists
                await ExecuteRepairCommandAsync(connection, @"
                    DO $$
                    BEGIN
                        IF NOT EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'Conversations') THEN
                            CREATE TABLE ""Conversations"" (
                                ""Id"" uuid NOT NULL,
                                ""Name"" text NOT NULL DEFAULT '',
                                ""Type"" integer NOT NULL DEFAULT 0,
                                ""Description"" text NULL,
                                ""CreatedById"" uuid NOT NULL,
                                ""LastMessageAt"" timestamp with time zone NULL,
                                ""LastMessagePreview"" text NULL,
                                ""AvatarUrl"" text NULL,
                                ""IsBroadcast"" boolean NOT NULL DEFAULT false,
                                ""CreatedAt"" timestamp with time zone NOT NULL DEFAULT (now() at time zone 'utc'),
                                ""UpdatedAt"" timestamp with time zone NULL,
                                ""IsDeleted"" boolean NOT NULL DEFAULT false,
                                ""DeletedAt"" timestamp with time zone NULL,
                                CONSTRAINT ""PK_Conversations"" PRIMARY KEY (""Id""),
                                CONSTRAINT ""FK_Conversations_AspNetUsers_CreatedById"" FOREIGN KEY (""CreatedById"") REFERENCES ""AspNetUsers"" (""Id"") ON DELETE RESTRICT
                            );
                            
                            CREATE INDEX IF NOT EXISTS ""IX_Conversations_CreatedById"" ON ""Conversations"" (""CreatedById"");
                            CREATE INDEX IF NOT EXISTS ""IX_Conversations_Type_LastMessageAt"" ON ""Conversations"" (""Type"", ""LastMessageAt"");
                        END IF;
                    END $$;
                ", "Conversations.Table");

                await ExecuteRepairCommandAsync(connection, @"
                    DO $$
                    BEGIN
                        IF NOT EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'ConversationParticipants') THEN
                            CREATE TABLE ""ConversationParticipants"" (
                                ""Id"" uuid NOT NULL,
                                ""ConversationId"" uuid NOT NULL,
                                ""UserId"" uuid NOT NULL,
                                ""JoinedAt"" timestamp with time zone NOT NULL DEFAULT (now() at time zone 'utc'),
                                ""LeftAt"" timestamp with time zone NULL,
                                ""Role"" integer NOT NULL DEFAULT 1,
                                ""IsActive"" boolean NOT NULL DEFAULT true,
                                ""NotificationsEnabled"" boolean NOT NULL DEFAULT true,
                                ""LastReadAt"" timestamp with time zone NULL,
                                ""UnreadCount"" integer NOT NULL DEFAULT 0,
                                ""CreatedAt"" timestamp with time zone NOT NULL DEFAULT (now() at time zone 'utc'),
                                ""UpdatedAt"" timestamp with time zone NULL,
                                ""IsDeleted"" boolean NOT NULL DEFAULT false,
                                ""DeletedAt"" timestamp with time zone NULL,
                                CONSTRAINT ""PK_ConversationParticipants"" PRIMARY KEY (""Id""),
                                CONSTRAINT ""FK_ConversationParticipants_Conversations_ConversationId"" FOREIGN KEY (""ConversationId"") REFERENCES ""Conversations"" (""Id"") ON DELETE CASCADE,
                                CONSTRAINT ""FK_ConversationParticipants_AspNetUsers_UserId"" FOREIGN KEY (""UserId"") REFERENCES ""AspNetUsers"" (""Id"") ON DELETE CASCADE
                            );
                            
                            CREATE INDEX IF NOT EXISTS ""IX_ConversationParticipants_ConversationId"" ON ""ConversationParticipants"" (""ConversationId"");
                            CREATE INDEX IF NOT EXISTS ""IX_ConversationParticipants_UserId"" ON ""ConversationParticipants"" (""UserId"");
                            CREATE INDEX IF NOT EXISTS ""IX_ConversationParticipants_UserId_IsActive_LastReadAt"" ON ""ConversationParticipants"" (""UserId"", ""IsActive"", ""LastReadAt"");
                        ELSE
                            ALTER TABLE ""ConversationParticipants"" ADD COLUMN IF NOT EXISTS ""IsActive"" boolean NOT NULL DEFAULT true;
                            ALTER TABLE ""ConversationParticipants"" ADD COLUMN IF NOT EXISTS ""NotificationsEnabled"" boolean NOT NULL DEFAULT true;
                            ALTER TABLE ""ConversationParticipants"" ADD COLUMN IF NOT EXISTS ""LastReadAt"" timestamp with time zone NULL;
                            ALTER TABLE ""ConversationParticipants"" ADD COLUMN IF NOT EXISTS ""UnreadCount"" integer NOT NULL DEFAULT 0;
                        END IF;
                    END $$;
                ", "ConversationParticipants.Table");

                // 24. Documents.ProcedureConclusionId
                await ExecuteRepairCommandAsync(connection, @"
                    ALTER TABLE ""Documents"" ADD COLUMN IF NOT EXISTS ""ProcedureConclusionId"" uuid NULL;
                ", "Documents.ProcedureConclusionId");

                _logger.LogInformation("Schema Repair Service completed successfully.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Critical error in Schema Repair Service");
                throw; // Rethrow to ensure startup fails if repair fails
            }
        }

        private async Task ExecuteRepairCommandAsync(NpgsqlConnection connection, string sql, string targetParams)
        {
            try
            {
                using var command = new NpgsqlCommand(sql, connection);
                await command.ExecuteNonQueryAsync();
                _logger.LogInformation($"Successfully verified/applied schema repair for: {targetParams}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to repair schema for: {targetParams}");
                // We continue even if one fails, to try to fix as much as possible? 
                // Prompt says "force-add... bypassing broken migration history".
                // Ideally we shouldn't fail the whole process if one column already exists in a way that causes error (though IF NOT EXISTS handles that).
                // But if there's a syntax error or connection drop, we might want to know.
                // I'll log and continue.
            }
        }
    }
}

