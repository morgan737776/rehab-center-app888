-- Миграция дополнительных таблиц
SELECT dblink_connect('old_db', 'dbname=old_rehabcenter user=postgres password=postgres');

-- ========================================
-- APPOINTMENT-RELATED TABLES
-- ========================================

-- AppointmentResources
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'scheduling' AND table_name = 'appointment_resource') THEN
        INSERT INTO scheduling.appointment_resource (id, appointment_id, resource_id, role, created_at, is_deleted)
        SELECT 
            COALESCE("Id", gen_random_uuid()),
            "AppointmentId",
            "ResourceId",
            COALESCE("Role", ''),
            COALESCE("CreatedAt", NOW()),
            false
        FROM dblink('old_db',
            'SELECT "Id", "AppointmentId", "ResourceId", "Role", "CreatedAt"
             FROM public."AppointmentResources"
             WHERE "AppointmentId" IS NOT NULL AND "ResourceId" IS NOT NULL')
        AS t("Id" uuid, "AppointmentId" uuid, "ResourceId" uuid, "Role" text, "CreatedAt" timestamptz)
        WHERE EXISTS (SELECT 1 FROM scheduling.appointment a WHERE a.id = t."AppointmentId")
        ON CONFLICT (id) DO NOTHING;
        
        RAISE NOTICE 'AppointmentResources migrated: %', (SELECT COUNT(*) FROM scheduling.appointment_resource);
    END IF;
END $$;

-- AppointmentStaff
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'scheduling' AND table_name = 'appointment_staff') THEN
        INSERT INTO scheduling.appointment_staff (id, appointment_id, staff_id, role, is_primary, created_at, is_deleted)
        SELECT 
            COALESCE("Id", gen_random_uuid()),
            "AppointmentId",
            "StaffId",
            COALESCE("Role", ''),
            CASE 
                WHEN "Role"::text ILIKE '%primary%' THEN true
                ELSE false
            END,
            COALESCE("CreatedAt", NOW()),
            false
        FROM dblink('old_db',
            'SELECT "Id", "AppointmentId", "StaffId", "Role", "CreatedAt"
             FROM public."AppointmentStaff"
             WHERE "AppointmentId" IS NOT NULL AND "StaffId" IS NOT NULL')
        AS t("Id" uuid, "AppointmentId" uuid, "StaffId" uuid, "Role" text, "CreatedAt" timestamptz)
        WHERE EXISTS (SELECT 1 FROM scheduling.appointment a WHERE a.id = t."AppointmentId")
          AND EXISTS (SELECT 1 FROM staff.staff s WHERE s.id = t."StaffId")
        ON CONFLICT (id) DO NOTHING;
        
        RAISE NOTICE 'AppointmentStaff migrated: %', (SELECT COUNT(*) FROM scheduling.appointment_staff);
    END IF;
END $$;

-- ========================================
-- BED AND WARD RELATED TABLES
-- ========================================

-- Wards
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'scheduling' AND table_name = 'wards') THEN
        INSERT INTO scheduling.wards (id, name, description, capacity, created_at, is_deleted)
        SELECT 
            "Id",
            "Name",
            "Description",
            COALESCE("Capacity", 0),
            COALESCE("CreatedAt", NOW()),
            COALESCE("IsDeleted", false)
        FROM dblink('old_db',
            'SELECT "Id", "Name", "Description", "Capacity", "CreatedAt", "IsDeleted"
             FROM public."Wards"')
        AS t("Id" uuid, "Name" text, "Description" text, "Capacity" int,
             "CreatedAt" timestamptz, "IsDeleted" boolean)
        ON CONFLICT (id) DO NOTHING;
        
        RAISE NOTICE 'Wards migrated: %', (SELECT COUNT(*) FROM scheduling.wards);
    END IF;
END $$;

-- Beds
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'scheduling' AND table_name = 'beds') THEN
        INSERT INTO scheduling.beds (id, ward_id, bed_number, status, created_at, is_deleted)
        SELECT 
            "Id",
            "WardId",
            "BedNumber",
            COALESCE("Status", 0),  -- 0 = Available
            COALESCE("CreatedAt", NOW()),
            COALESCE("IsDeleted", false)
        FROM dblink('old_db',
            'SELECT "Id", "WardId", "BedNumber", "Status", "CreatedAt", "IsDeleted"
             FROM public."Beds"
             WHERE "WardId" IS NOT NULL')
        AS t("Id" uuid, "WardId" uuid, "BedNumber" text,
             "Status" int, "CreatedAt" timestamptz, "IsDeleted" boolean)
        WHERE EXISTS (SELECT 1 FROM scheduling.wards w WHERE w.id = t."WardId")
        ON CONFLICT (id) DO NOTHING;
        
        RAISE NOTICE 'Beds migrated: %', (SELECT COUNT(*) FROM scheduling.beds);
    END IF;
END $$;

-- BedOccupancies (повторная попытка после исправления)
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
        
        RAISE NOTICE 'BedOccupancies migrated: %', (SELECT COUNT(*) FROM scheduling.bed_occupancies);
    END IF;
END $$;

-- ========================================
-- CLINICAL RELATED TABLES
-- ========================================

-- EncounterDiagnoses (упрощенная версия - только основные поля)
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'clinical' AND table_name = 'encounter_diagnosis') THEN
        INSERT INTO clinical.encounter_diagnosis (
            id, encounter_id, icd10code, description, type, status, is_primary,
            diagnosed_date, diagnosed_by_staff_id, parent_diagnosis_id, 
            add_to_problem_list, row_version, created_at, is_deleted
        )
        SELECT 
            "Id",
            "EncounterId",
            COALESCE("ICD10Code", ''),
            COALESCE("Description", ''),
            COALESCE("Type", 0),
            COALESCE("Status", 1),
            COALESCE("IsPrimary", false),
            COALESCE("DiagnosedDate", "CreatedAt", NOW()),
            "DiagnosedByStaffId",
            NULL, -- parent_diagnosis_id (нет в старой таблице)
            false, -- add_to_problem_list (нет в старой таблице)
            COALESCE("RowVersion", gen_random_bytes(8)),
            COALESCE("CreatedAt", NOW()),
            COALESCE("IsDeleted", false)
        FROM dblink('old_db',
            'SELECT "Id", "EncounterId", "ICD10Code", "Description", "Type", "Status",
             "IsPrimary", "DiagnosedDate", "DiagnosedByStaffId", "RowVersion", "CreatedAt", "IsDeleted"
             FROM clinical."EncounterDiagnoses"
             WHERE "EncounterId" IS NOT NULL')
        AS t("Id" uuid, "EncounterId" uuid, "ICD10Code" text, "Description" text,
             "Type" int, "Status" int, "IsPrimary" boolean, "DiagnosedDate" timestamptz,
             "DiagnosedByStaffId" uuid, "RowVersion" bytea, "CreatedAt" timestamptz, "IsDeleted" boolean)
        WHERE EXISTS (SELECT 1 FROM clinical.encounters e WHERE e.id = t."EncounterId")
        ON CONFLICT (id) DO NOTHING;
        
        RAISE NOTICE 'EncounterDiagnoses migrated: %', (SELECT COUNT(*) FROM clinical.encounter_diagnosis);
    END IF;
END $$;

-- ClinicalOrders (упрощенная версия - адаптация под новую структуру)
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'clinical' AND table_name = 'clinical_order') THEN
        INSERT INTO clinical.clinical_order (
            id, encounter_id, staff_id, type, drug_id, service_id, 
            instructions, status, priority, start_date, end_date,
            recipe_number, recipe_issue_date, row_version
        )
        SELECT 
            "Id",
            "EncounterId",
            "StaffId",
            COALESCE("Type", 0),
            "DrugId",
            "ServiceId",
            COALESCE("Instructions", ''),
            COALESCE("Status", 1),
            COALESCE("Priority", 3),
            "StartDate",
            "EndDate",
            "RecipeNumber",
            "RecipeIssueDate",
            COALESCE("RowVersion", gen_random_bytes(8))
        FROM dblink('old_db',
            'SELECT "Id", "EncounterId", "StaffId", "Type", "DrugId", "ServiceId",
             "Instructions", "Status", "Priority", "StartDate", "EndDate",
             "RecipeNumber", "RecipeIssueDate", "RowVersion"
             FROM clinical."ClinicalOrders"
             WHERE "EncounterId" IS NOT NULL AND "StaffId" IS NOT NULL')
        AS t("Id" uuid, "EncounterId" uuid, "StaffId" uuid, "Type" int,
             "DrugId" uuid, "ServiceId" uuid, "Instructions" text,
             "Status" int, "Priority" int, "StartDate" timestamptz, "EndDate" timestamptz,
             "RecipeNumber" text, "RecipeIssueDate" timestamptz, "RowVersion" bytea)
        WHERE EXISTS (SELECT 1 FROM clinical.encounters e WHERE e.id = t."EncounterId")
          AND EXISTS (SELECT 1 FROM staff.staff s WHERE s.id = t."StaffId")
        ON CONFLICT (id) DO NOTHING;
        
        RAISE NOTICE 'ClinicalOrders migrated: %', (SELECT COUNT(*) FROM clinical.clinical_order);
    END IF;
END $$;

-- ========================================
-- REHABILITATION RELATED TABLES
-- ========================================

-- RehabPlans
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'rehab' AND table_name = 'rehab_plan') THEN
        INSERT INTO rehab.rehab_plan (
            id, rehabilitation_course_id, plan_name, start_date, end_date, status,
            encounter_id, created_at, is_deleted
        )
        SELECT 
            "Id",
            "RehabilitationCourseId",
            "PlanName",
            "StartDate",
            "EndDate",
            COALESCE("Status", 0),
            "EncounterId",
            COALESCE("CreatedAt", NOW()),
            COALESCE("IsDeleted", false)
        FROM dblink('old_db',
            'SELECT "Id", "RehabilitationCourseId", "PlanName", "StartDate", "EndDate",
             "Status", "EncounterId", "CreatedAt", "IsDeleted"
             FROM public."RehabPlans"
             WHERE "RehabilitationCourseId" IS NOT NULL')
        AS t("Id" uuid, "RehabilitationCourseId" uuid, "PlanName" text,
             "StartDate" timestamptz, "EndDate" timestamptz, "Status" int,
             "EncounterId" uuid, "CreatedAt" timestamptz, "IsDeleted" boolean)
        WHERE EXISTS (SELECT 1 FROM rehab.rehabilitation_courses rc WHERE rc.id = t."RehabilitationCourseId")
        ON CONFLICT (id) DO NOTHING;
        
        RAISE NOTICE 'RehabPlans migrated: %', (SELECT COUNT(*) FROM rehab.rehab_plan);
    END IF;
END $$;

-- RehabGoals
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'rehab' AND table_name = 'rehab_goal') THEN
        INSERT INTO rehab.rehab_goal (
            id, rehab_plan_id, goal_description, target_date, status,
            progress_metric_id, social_request_id, created_at, is_deleted
        )
        SELECT 
            "Id",
            "RehabPlanId",
            "GoalDescription",
            "TargetDate",
            COALESCE("Status", 0),
            "ProgressMetricId",
            "SocialRequestId",
            COALESCE("CreatedAt", NOW()),
            COALESCE("IsDeleted", false)
        FROM dblink('old_db',
            'SELECT "Id", "RehabPlanId", "GoalDescription", "TargetDate", "Status",
             "ProgressMetricId", "SocialRequestId", "CreatedAt", "IsDeleted"
             FROM public."RehabGoals"
             WHERE "RehabPlanId" IS NOT NULL')
        AS t("Id" uuid, "RehabPlanId" uuid, "GoalDescription" text,
             "TargetDate" timestamptz, "Status" int, "ProgressMetricId" uuid,
             "SocialRequestId" uuid, "CreatedAt" timestamptz, "IsDeleted" boolean)
        WHERE EXISTS (SELECT 1 FROM rehab.rehab_plan rp WHERE rp.id = t."RehabPlanId")
        ON CONFLICT (id) DO NOTHING;
        
        RAISE NOTICE 'RehabGoals migrated: %', (SELECT COUNT(*) FROM rehab.rehab_goal);
    END IF;
END $$;

SELECT dblink_disconnect('old_db');

-- ИТОГОВАЯ СТАТИСТИКА (только существующие таблицы)
DO $$
DECLARE
    stats_text text := '';
BEGIN
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'scheduling' AND table_name = 'appointment_resource') THEN
        SELECT stats_text || 'AppointmentResources: ' || COUNT(*)::text || E'\n' INTO stats_text FROM scheduling.appointment_resource;
    END IF;
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'scheduling' AND table_name = 'appointment_staff') THEN
        SELECT stats_text || 'AppointmentStaff: ' || COUNT(*)::text || E'\n' INTO stats_text FROM scheduling.appointment_staff;
    END IF;
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'scheduling' AND table_name = 'wards') THEN
        SELECT stats_text || 'Wards: ' || COUNT(*)::text || E'\n' INTO stats_text FROM scheduling.wards;
    END IF;
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'scheduling' AND table_name = 'beds') THEN
        SELECT stats_text || 'Beds: ' || COUNT(*)::text || E'\n' INTO stats_text FROM scheduling.beds;
    END IF;
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'scheduling' AND table_name = 'bed_occupancies') THEN
        SELECT stats_text || 'BedOccupancies: ' || COUNT(*)::text || E'\n' INTO stats_text FROM scheduling.bed_occupancies;
    END IF;
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'clinical' AND table_name = 'encounter_diagnosis') THEN
        SELECT stats_text || 'EncounterDiagnoses: ' || COUNT(*)::text || E'\n' INTO stats_text FROM clinical.encounter_diagnosis;
    END IF;
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'clinical' AND table_name = 'clinical_order') THEN
        SELECT stats_text || 'ClinicalOrders: ' || COUNT(*)::text || E'\n' INTO stats_text FROM clinical.clinical_order;
    END IF;
    RAISE NOTICE '%', stats_text;
END $$;

