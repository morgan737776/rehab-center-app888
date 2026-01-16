-- Финальная комплексная миграция всех данных
SELECT dblink_connect('old_db', 'dbname=old_rehabcenter user=postgres password=postgres');

-- ========================================
-- APPOINTMENTS (упрощенная версия - только обязательные поля)
-- ========================================
INSERT INTO scheduling.appointment (
    id, patient_id, service_id, staff_id, form_type, scheduled_date_time, duration_minutes, status,
    created_at, is_deleted, row_version
)
SELECT 
    "Id",
    "PatientId",
    "ServiceId",
    "StaffId",
    COALESCE("FormType", 0),
    "ScheduledDateTime",
    COALESCE("DurationMinutes", 30),
    COALESCE("Status", 0),
    COALESCE("CreatedAt", NOW()),
    COALESCE("IsDeleted", false),
    COALESCE("RowVersion", '\x00'::bytea)
FROM dblink('old_db',
    'SELECT "Id", "PatientId", "ServiceId", "StaffId", "FormType", "ScheduledDateTime", 
     "DurationMinutes", "Status", "CreatedAt", "IsDeleted", "RowVersion"
     FROM public."Appointments"
     WHERE "PatientId" IS NOT NULL AND "StaffId" IS NOT NULL AND "ServiceId" IS NOT NULL')
AS t("Id" uuid, "PatientId" uuid, "ServiceId" uuid, "StaffId" uuid, "FormType" int,
     "ScheduledDateTime" timestamptz, "DurationMinutes" int, "Status" int,
     "CreatedAt" timestamptz, "IsDeleted" boolean, "RowVersion" bytea)
WHERE EXISTS (SELECT 1 FROM patient.patients p WHERE p.id = t."PatientId")
  AND EXISTS (SELECT 1 FROM staff.staff s WHERE s.id = t."StaffId")
  AND EXISTS (SELECT 1 FROM public.service sv WHERE sv.id = t."ServiceId")
ON CONFLICT (id) DO NOTHING;

-- ========================================
-- CLINICAL DOCUMENTS (упрощенная версия)
-- ========================================
INSERT INTO clinical.clinical_document (
    id, encounter_id, staff_id, title, document_type, examination_date,
    structured_data, text_content, is_signed, version_number, is_current_version, 
    created_by_staff_id, created_at, is_deleted
)
SELECT 
    "Id",
    "EncounterId",
    "StaffId",
    COALESCE("Title", 'Документ'),
    COALESCE("DocumentType", 0),
    COALESCE("ExaminationDate", "CreatedAt", NOW()),
    CASE 
        WHEN "StructuredData" IS NOT NULL AND "StructuredData"::text != '' 
        THEN "StructuredData"::jsonb
        ELSE '{}'::jsonb
    END,
    "TextContent",
    COALESCE("IsSigned", false),
    COALESCE("VersionNumber", 1),
    COALESCE("IsCurrentVersion", true),
    COALESCE("CreatedByStaffId", "StaffId"),
    COALESCE("CreatedAt", NOW()),
    false
FROM dblink('old_db',
    'SELECT "Id", "EncounterId", "StaffId", "DocumentType", "Title", "TextContent",
     "ExaminationDate", "StructuredData", "IsSigned", "VersionNumber", "IsCurrentVersion",
     "CreatedByStaffId", "CreatedAt"
     FROM clinical."ClinicalDocuments"
     WHERE "EncounterId" IS NOT NULL AND "StaffId" IS NOT NULL')
AS t("Id" uuid, "EncounterId" uuid, "StaffId" uuid, "DocumentType" int,
     "Title" text, "TextContent" text, "ExaminationDate" timestamptz,
     "StructuredData" text, "IsSigned" boolean, "VersionNumber" int, "IsCurrentVersion" boolean,
     "CreatedByStaffId" uuid, "CreatedAt" timestamptz)
WHERE EXISTS (SELECT 1 FROM clinical.encounters e WHERE e.id = t."EncounterId")
  AND EXISTS (SELECT 1 FROM staff.staff s WHERE s.id = t."StaffId")
ON CONFLICT (id) DO NOTHING;

-- ========================================
-- МИГРАЦИЯ ДОПОЛНИТЕЛЬНЫХ ТАБЛИЦ
-- ========================================

-- AppointmentResources (связи записей с ресурсами)
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'scheduling' AND table_name = 'appointment_resource') THEN
        INSERT INTO scheduling.appointment_resource (appointment_id, resource_id, created_at)
        SELECT 
            "AppointmentId",
            "ResourceId",
            COALESCE("CreatedAt", NOW())
        FROM dblink('old_db',
            'SELECT "AppointmentId", "ResourceId", "CreatedAt"
             FROM public."AppointmentResources"
             WHERE "AppointmentId" IS NOT NULL AND "ResourceId" IS NOT NULL')
        AS t("AppointmentId" uuid, "ResourceId" uuid, "CreatedAt" timestamptz)
        WHERE EXISTS (SELECT 1 FROM scheduling.appointment a WHERE a.id = t."AppointmentId")
        ON CONFLICT DO NOTHING;
    END IF;
END $$;

-- AppointmentStaff (связи записей с персоналом)
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'scheduling' AND table_name = 'appointment_staff') THEN
        INSERT INTO scheduling.appointment_staff (appointment_id, staff_id, role, created_at)
        SELECT 
            "AppointmentId",
            "StaffId",
            COALESCE("Role", 0),
            COALESCE("CreatedAt", NOW())
        FROM dblink('old_db',
            'SELECT "AppointmentId", "StaffId", "Role", "CreatedAt"
             FROM public."AppointmentStaff"
             WHERE "AppointmentId" IS NOT NULL AND "StaffId" IS NOT NULL')
        AS t("AppointmentId" uuid, "StaffId" uuid, "Role" int, "CreatedAt" timestamptz)
        WHERE EXISTS (SELECT 1 FROM scheduling.appointment a WHERE a.id = t."AppointmentId")
          AND EXISTS (SELECT 1 FROM staff.staff s WHERE s.id = t."StaffId")
        ON CONFLICT DO NOTHING;
    END IF;
END $$;

-- BedOccupancies (занятость коек)
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'scheduling' AND table_name = 'bed_occupancies') THEN
        INSERT INTO scheduling.bed_occupancies (
            id, bed_id, patient_id, admission_date, discharge_date, 
            admission_reason, discharge_reason, notes, created_at, is_deleted
        )
        SELECT 
            "Id",
            "BedId",
            "PatientId",
            COALESCE("AdmissionDate", NOW()),
            "DischargeDate",
            "AdmissionReason",
            "DischargeReason",
            "Notes",
            COALESCE("CreatedAt", NOW()),
            COALESCE("IsDeleted", false)
        FROM dblink('old_db',
            'SELECT "Id", "BedId", "PatientId", "AdmissionDate", "DischargeDate",
             "AdmissionReason", "DischargeReason", "Notes", "CreatedAt", "IsDeleted"
             FROM public."BedOccupancies"
             WHERE "BedId" IS NOT NULL AND "PatientId" IS NOT NULL')
        AS t("Id" uuid, "BedId" uuid, "PatientId" uuid, "AdmissionDate" timestamptz,
             "DischargeDate" timestamptz, "AdmissionReason" text, "DischargeReason" text,
             "Notes" text, "CreatedAt" timestamptz, "IsDeleted" boolean)
        WHERE EXISTS (SELECT 1 FROM patient.patients p WHERE p.id = t."PatientId")
          AND EXISTS (SELECT 1 FROM scheduling.beds b WHERE b.id = t."BedId")
        ON CONFLICT (id) DO NOTHING;
    END IF;
END $$;

-- Medications (лекарства/назначения) - упрощенная версия
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'clinical' AND table_name = 'medications') THEN
        INSERT INTO clinical.medications (
            id, patient_id, name, dosage, frequency, route, start_date, end_date,
            prescribed_by_staff_id, drug_id, appointment_id, notes, 
            is_active, before_meal, after_meal, with_food, created_at, is_deleted
        )
        SELECT 
            "Id",
            "PatientId",
            COALESCE("DrugName", "Name", 'Лекарство'),
            "Dosage",
            "Frequency",
            "Route",
            "StartDate",
            "EndDate",
            "PrescribedById",
            "DrugId",
            NULL, -- appointment_id (можно заполнить позже если есть связь)
            COALESCE("Instructions", "Notes"),
            COALESCE("IsActive", true),
            false, -- before_meal
            false, -- after_meal
            false, -- with_food
            COALESCE("CreatedAt", NOW()),
            COALESCE("IsDeleted", false)
        FROM dblink('old_db',
            'SELECT "Id", "PatientId", "DrugId", "DrugName", "Name", "Dosage", 
             "Frequency", "Route", "StartDate", "EndDate", "Instructions", "Notes",
             "PrescribedById", "IsActive", "CreatedAt", "IsDeleted"
             FROM public."Medications"
             WHERE "PatientId" IS NOT NULL')
        AS t("Id" uuid, "PatientId" uuid, "DrugId" uuid, "DrugName" text, "Name" text,
             "Dosage" text, "Frequency" text, "Route" text, "StartDate" timestamptz,
             "EndDate" timestamptz, "Instructions" text, "Notes" text, "PrescribedById" uuid,
             "IsActive" boolean, "CreatedAt" timestamptz, "IsDeleted" boolean)
        WHERE EXISTS (SELECT 1 FROM patient.patients p WHERE p.id = t."PatientId")
        ON CONFLICT (id) DO NOTHING;
    END IF;
END $$;

SELECT dblink_disconnect('old_db');

-- ИТОГОВАЯ СТАТИСТИКА
SELECT 'Users: ' || COUNT(*)::text FROM identity.asp_net_users
UNION ALL SELECT 'Patients: ' || COUNT(*)::text FROM patient.patients
UNION ALL SELECT 'Staff: ' || COUNT(*)::text FROM staff.staff
UNION ALL SELECT 'Services: ' || COUNT(*)::text FROM public.service
UNION ALL SELECT 'RehabCourses: ' || COUNT(*)::text FROM rehab.rehabilitation_courses
UNION ALL SELECT 'Appointments: ' || COUNT(*)::text FROM scheduling.appointment
UNION ALL SELECT 'Encounters: ' || COUNT(*)::text FROM clinical.encounters
UNION ALL SELECT 'ClinicalDocuments: ' || COUNT(*)::text FROM clinical.clinical_document;

