-- Комплексная миграция всех остальных таблиц с учетом зависимостей
-- Выполнить: docker exec -i rehabcenter-db psql -U postgres -d rehabcenter < migrate-all-remaining-tables.sql

SELECT dblink_connect('old_db', 'dbname=old_rehabcenter user=postgres password=postgres');

-- ========================================
-- 1. МИГРАЦИЯ СЛОВАРЕЙ И СПРАВОЧНИКОВ (без зависимостей)
-- ========================================

-- Services - адаптация под новую структуру
INSERT INTO public.service (
    id, code, name, category, description, duration_minutes, service_type,
    is_paid, is_active, created_at, is_deleted
)
SELECT 
    "Id",
    COALESCE("Code", 'SERVICE_' || SUBSTRING("Id"::text, 1, 8)),
    "Name",
    CASE 
        WHEN "Category" IS NULL OR "Category" = '' THEN 0
        WHEN "Category" ~ '^[0-9]+$' THEN "Category"::int
        ELSE 0
    END,
    "Description",
    COALESCE("DurationMinutes", 30),
    COALESCE("ServiceType", 0),
    COALESCE("IsPaid", false),
    COALESCE("IsActive", true),
    COALESCE("CreatedAt", NOW()),
    COALESCE("IsDeleted", false)
FROM dblink('old_db',
    'SELECT "Id", "Code", "Name", "Description", "Category", "DurationMinutes", 
     "ServiceType", "IsPaid", "IsActive", "CreatedAt", "IsDeleted"
     FROM public."Services"')
    AS t("Id" uuid, "Code" text, "Name" text, "Description" text, "Category" text,
         "DurationMinutes" int, "ServiceType" int, "IsPaid" boolean, "IsActive" boolean,
         "CreatedAt" timestamptz, "IsDeleted" boolean)
ON CONFLICT (id) DO NOTHING;

-- ========================================
-- 2. МИГРАЦИЯ КУРСОВ РЕАБИЛИТАЦИИ
-- ========================================

INSERT INTO rehab.rehabilitation_courses (
    id, patient_id, form_type, start_date, planned_end_date, end_date, status,
    diagnosis, treatment_plan, goals, outcome_notes, recommendations,
    assigned_mobile_brigade_id, created_at, is_deleted
)
SELECT 
    "Id",
    "PatientId",
    COALESCE("FormType", 0),
    "StartDate",
    "PlannedEndDate",
    "EndDate",
    COALESCE("Status", 0),
    "Diagnosis",
    "TreatmentPlan",
    "Goals",
    "OutcomeNotes",
    "Recommendations",
    "AssignedMobileBrigadeId",
    COALESCE("CreatedAt", NOW()),
    COALESCE("IsDeleted", false)
FROM dblink('old_db',
    'SELECT "Id", "PatientId", "FormType", "StartDate", "PlannedEndDate", "EndDate",
     "Status", "Diagnosis", "TreatmentPlan", "Goals", "OutcomeNotes", "Recommendations",
     "AssignedMobileBrigadeId", "CreatedAt", "IsDeleted"
     FROM public."RehabilitationCourses"')
    AS t("Id" uuid, "PatientId" uuid, "FormType" int, "StartDate" timestamptz,
         "PlannedEndDate" timestamptz, "EndDate" timestamptz, "Status" int,
         "Diagnosis" text, "TreatmentPlan" text, "Goals" text, "OutcomeNotes" text,
         "Recommendations" text, "AssignedMobileBrigadeId" uuid, "CreatedAt" timestamptz,
         "IsDeleted" boolean)
ON CONFLICT (id) DO NOTHING;

-- ========================================
-- 3. МИГРАЦИЯ ЗАПИСЕЙ (Appointments) - только если есть связанные записи
-- ========================================

INSERT INTO scheduling.appointment (
    id, patient_id, course_id, rehabilitation_course_id, rehab_program_service_id,
    service_id, staff_id, resource_id, room_id,
    form_type, scheduled_date_time, duration_minutes,
    actual_start_time, actual_end_time, status,
    mobile_brigade_id, location_address, location_latitude, location_longitude,
    notes, cancellation_reason, recurrence_rule, recurrence_end_date, recurrence_count,
    created_at, is_deleted, row_version
)
SELECT 
    a."Id",
    a."PatientId",
    a."CourseId",
    a."RehabilitationCourseId",
    a."RehabProgramServiceId",
    a."ServiceId",
    a."StaffId",
    a."ResourceId",
    a."RoomId",
    COALESCE(a."FormType", 0),
    a."ScheduledDateTime",
    COALESCE(a."DurationMinutes", 30),
    a."ActualStartTime",
    a."ActualEndTime",
    COALESCE(a."Status", 0),
    a."MobileBrigadeId",
    a."LocationAddress",
    a."LocationLatitude",
    a."LocationLongitude",
    a."Notes",
    a."CancellationReason",
    a."RecurrenceRule",
    a."RecurrenceEndDate",
    a."RecurrenceCount",
    COALESCE(a."CreatedAt", NOW()),
    COALESCE(a."IsDeleted", false),
    COALESCE(a."RowVersion", '\x00'::bytea)
FROM dblink('old_db',
    'SELECT "Id", "PatientId", "CourseId", "RehabilitationCourseId", "RehabProgramServiceId",
     "ServiceId", "StaffId", "ResourceId", "RoomId",
     "FormType", "ScheduledDateTime", "DurationMinutes", "ActualStartTime", "ActualEndTime",
     "Status", "MobileBrigadeId", "LocationAddress", "LocationLatitude", "LocationLongitude",
     "Notes", "CancellationReason", "RecurrenceRule", "RecurrenceEndDate", "RecurrenceCount",
     "CreatedAt", "IsDeleted", "RowVersion"
     FROM public."Appointments"
     WHERE "PatientId" IS NOT NULL AND "StaffId" IS NOT NULL')
    AS a("Id" uuid, "PatientId" uuid, "CourseId" uuid, "RehabilitationCourseId" uuid, 
         "RehabProgramServiceId" uuid, "ServiceId" uuid, "StaffId" uuid,
         "ResourceId" uuid, "RoomId" uuid, "FormType" int, "ScheduledDateTime" timestamptz,
         "DurationMinutes" int, "ActualStartTime" timestamptz, "ActualEndTime" timestamptz,
         "Status" int, "MobileBrigadeId" uuid, "LocationAddress" text, "LocationLatitude" double precision,
         "LocationLongitude" double precision, "Notes" text, "CancellationReason" text,
         "RecurrenceRule" text, "RecurrenceEndDate" timestamptz, "RecurrenceCount" int,
         "CreatedAt" timestamptz, "IsDeleted" boolean, "RowVersion" bytea)
WHERE EXISTS (SELECT 1 FROM patient.patients p WHERE p.id = a."PatientId")
  AND EXISTS (SELECT 1 FROM staff.staff s WHERE s.id = a."StaffId")
  AND (a."ServiceId" IS NULL OR EXISTS (SELECT 1 FROM public.service sv WHERE sv.id = a."ServiceId"))
ON CONFLICT (id) DO NOTHING;

-- ========================================
-- 4. МИГРАЦИЯ СЛУЧАЕВ ОБСЛУЖИВАНИЯ (Encounters) - только с валидными appointment_id
-- ========================================

INSERT INTO clinical.encounters (
    id, patient_id, staff_id, start_time, end_time, type, status, class,
    appointment_id, bed_occupancy_id, chief_complaint,
    row_version, created_at, is_deleted
)
SELECT 
    "Id",
    "PatientId",
    "StaffId",
    "StartTime",
    "EndTime",
    COALESCE("Type", 0),
    COALESCE("Status", 1),
    COALESCE("Class", 1),
    "AppointmentId",
    "BedOccupancyId",
    "ChiefComplaint",
    COALESCE("RowVersion", '\x00'::bytea),
    COALESCE("CreatedAt", NOW()),
    COALESCE("IsDeleted", false)
FROM dblink('old_db',
    'SELECT "Id", "PatientId", "StaffId", "StartTime", "EndTime", "Type", "Status", "Class",
     "AppointmentId", "BedOccupancyId", "ChiefComplaint", "RowVersion", "CreatedAt", "IsDeleted"
     FROM clinical."Encounters"
     WHERE "PatientId" IS NOT NULL')
    AS t("Id" uuid, "PatientId" uuid, "StaffId" uuid, "StartTime" timestamptz,
         "EndTime" timestamptz, "Type" int, "Status" int, "Class" int,
         "AppointmentId" uuid, "BedOccupancyId" uuid, "ChiefComplaint" text,
         "RowVersion" bytea, "CreatedAt" timestamptz, "IsDeleted" boolean)
WHERE EXISTS (SELECT 1 FROM patient.patients p WHERE p.id = t."PatientId")
  AND ("AppointmentId" IS NULL OR EXISTS (SELECT 1 FROM scheduling.appointment a WHERE a.id = t."AppointmentId"))
ON CONFLICT (id) DO NOTHING;

-- ========================================
-- 5. МИГРАЦИЯ КЛИНИЧЕСКИХ ДОКУМЕНТОВ (ClinicalDocuments → clinical_document)
-- Упрощенная версия - только основные поля
-- ========================================

INSERT INTO clinical.clinical_document (
    id, encounter_id, staff_id, title, document_type, examination_date,
    structured_data, text_content, is_signed, signed_at, signed_by_staff_id,
    version_number, is_current_version, created_by_staff_id, created_at
)
SELECT 
    "Id",
    "EncounterId",
    COALESCE("StaffId", (SELECT id FROM staff.staff LIMIT 1)), -- Fallback если нет staff
    COALESCE("Title", 'Документ'),
    COALESCE("DocumentType", 0),
    COALESCE("ExaminationDate", "CreatedAt", NOW()),
    CASE 
        WHEN "StructuredData" IS NOT NULL AND "StructuredData" != '' 
        THEN "StructuredData"::jsonb
        ELSE '{}'::jsonb
    END,
    "TextContent",
    COALESCE("IsSigned", false),
    "SignedAt",
    "SignedByStaffId",
    COALESCE("VersionNumber", 1),
    COALESCE("IsCurrentVersion", true),
    COALESCE("CreatedByStaffId", "StaffId"),
    COALESCE("CreatedAt", NOW())
FROM dblink('old_db',
    'SELECT "Id", "EncounterId", "StaffId", "DocumentType", "Title", "TextContent",
     "ExaminationDate", "StructuredData", "IsSigned", "SignedByStaffId", "SignedAt",
     "VersionNumber", "IsCurrentVersion", "CreatedByStaffId", "CreatedAt"
     FROM clinical."ClinicalDocuments"
     WHERE "EncounterId" IS NOT NULL AND "StaffId" IS NOT NULL')
    AS t("Id" uuid, "EncounterId" uuid, "StaffId" uuid, "DocumentType" int,
         "Title" text, "TextContent" text, "ExaminationDate" timestamptz,
         "StructuredData" text, "IsSigned" boolean, "SignedByStaffId" uuid,
         "SignedAt" timestamptz, "VersionNumber" int, "IsCurrentVersion" boolean,
         "CreatedByStaffId" uuid, "CreatedAt" timestamptz)
WHERE EXISTS (SELECT 1 FROM clinical.encounters e WHERE e.id = t."EncounterId")
  AND EXISTS (SELECT 1 FROM staff.staff s WHERE s.id = t."StaffId")
ON CONFLICT (id) DO NOTHING;

SELECT dblink_disconnect('old_db');

-- Проверка результатов
SELECT 'RehabCourses: ' || COUNT(*)::text FROM rehab.rehabilitation_courses
UNION ALL SELECT 'Appointments: ' || COUNT(*)::text FROM scheduling.appointment
UNION ALL SELECT 'Encounters: ' || COUNT(*)::text FROM clinical.encounters
UNION ALL SELECT 'ClinicalDocuments: ' || COUNT(*)::text FROM clinical.clinical_document
UNION ALL SELECT 'Services: ' || COUNT(*)::text FROM public.service;

