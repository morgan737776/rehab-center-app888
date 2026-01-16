-- Миграция остальных таблиц (часть 2)
SELECT dblink_connect('old_db', 'dbname=old_rehabcenter user=postgres password=postgres');

-- ========================================
-- PATIENT-RELATED TABLES
-- ========================================

-- PatientFamilyMember (единственное число)
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'patient' AND table_name = 'patient_family_member') THEN
        INSERT INTO patient.patient_family_member (
            id, patient_id, relation_type, first_name, last_name, middle_name,
            phone_number, email, created_at, is_deleted
        )
        SELECT 
            "Id",
            "PatientId",
            COALESCE("RelationType", ''),
            "FirstName",
            "LastName",
            "MiddleName",
            "PhoneNumber",
            "Email",
            COALESCE("CreatedAt", NOW()),
            COALESCE("IsDeleted", false)
        FROM dblink('old_db',
            'SELECT "Id", "PatientId", "RelationType", "FirstName", "LastName", "MiddleName",
             "PhoneNumber", "Email", "CreatedAt", "IsDeleted"
             FROM public."PatientFamilyMembers"
             WHERE "PatientId" IS NOT NULL')
        AS t("Id" uuid, "PatientId" uuid, "RelationType" text, "FirstName" text, "LastName" text,
             "MiddleName" text, "PhoneNumber" text, "Email" text, "CreatedAt" timestamptz, "IsDeleted" boolean)
        WHERE EXISTS (SELECT 1 FROM patient.patients p WHERE p.id = t."PatientId")
        ON CONFLICT (id) DO NOTHING;
        
        RAISE NOTICE 'PatientFamilyMember migrated: %', (SELECT COUNT(*) FROM patient.patient_family_member);
    END IF;
END $$;

-- Diagnoses (patient.diagnoses)
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'patient' AND table_name = 'diagnoses') THEN
        INSERT INTO patient.diagnoses (
            id, patient_id, icd10_code, diagnosis_text, diagnosis_date,
            is_primary, is_chronic, is_active, created_at, is_deleted
        )
        SELECT 
            "Id",
            "PatientId",
            COALESCE("ICD10Code", ''),
            COALESCE("DiagnosisText", ''),
            COALESCE("DiagnosisDate", NOW()),
            COALESCE("IsPrimary", false),
            COALESCE("IsChronic", false),
            COALESCE("IsActive", true),
            COALESCE("CreatedAt", NOW()),
            COALESCE("IsDeleted", false)
        FROM dblink('old_db',
            'SELECT "Id", "PatientId", "ICD10Code", "DiagnosisText", "DiagnosisDate",
             "IsPrimary", "IsChronic", "IsActive", "CreatedAt", "IsDeleted"
             FROM public."Diagnoses"
             WHERE "PatientId" IS NOT NULL')
        AS t("Id" uuid, "PatientId" uuid, "ICD10Code" text, "DiagnosisText" text,
             "DiagnosisDate" timestamptz, "IsPrimary" boolean, "IsChronic" boolean,
             "IsActive" boolean, "CreatedAt" timestamptz, "IsDeleted" boolean)
        WHERE EXISTS (SELECT 1 FROM patient.patients p WHERE p.id = t."PatientId")
        ON CONFLICT (id) DO NOTHING;
        
        RAISE NOTICE 'Diagnoses migrated: %', (SELECT COUNT(*) FROM patient.diagnoses);
    END IF;
END $$;

-- Medications (clinical.medications)
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'clinical' AND table_name = 'medications') THEN
        INSERT INTO clinical.medications (
            id, patient_id, name, dosage, frequency, route, start_date, end_date,
            prescribed_by_staff_id, drug_id, notes, is_active, before_meal, after_meal, with_food
            created_at, is_deleted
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
            COALESCE("Instructions", "Notes"),
            COALESCE("IsActive", true),
            false, -- before_meal
            false, -- after_meal
            false, -- with_food
            COALESCE("CreatedAt", NOW()),
            COALESCE("IsDeleted", false)
        FROM dblink('old_db',
            'SELECT "Id", "PatientId", "DrugId", "DrugName", "Name", "Dosage", "Frequency", "Route",
             "StartDate", "EndDate", "Instructions", "Notes", "PrescribedById", "IsActive",
             "CreatedAt", "IsDeleted"
             FROM public."Medications"
             WHERE "PatientId" IS NOT NULL')
        AS t("Id" uuid, "PatientId" uuid, "DrugId" uuid, "DrugName" text, "Name" text,
             "Dosage" text, "Frequency" text, "Route" text, "StartDate" timestamptz,
             "EndDate" timestamptz, "Instructions" text, "Notes" text, "PrescribedById" uuid,
             "IsActive" boolean, "CreatedAt" timestamptz, "IsDeleted" boolean)
        WHERE EXISTS (SELECT 1 FROM patient.patients p WHERE p.id = t."PatientId")
        ON CONFLICT (id) DO NOTHING;
        
        RAISE NOTICE 'Medications migrated: %', (SELECT COUNT(*) FROM clinical.medications);
    END IF;
END $$;

-- ========================================
-- REHABILITATION RELATED TABLES
-- ========================================

-- RehabPlans (проверка правильного имени таблицы)
DO $$
DECLARE
    table_exists boolean;
BEGIN
    SELECT EXISTS (
        SELECT 1 FROM information_schema.tables 
        WHERE table_schema = 'rehab' 
        AND (table_name = 'rehab_plan' OR table_name = 'rehab_plans')
    ) INTO table_exists;
    
    IF table_exists THEN
        -- Попробуем найти правильное имя таблицы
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
        WHERE EXISTS (
            SELECT 1 FROM information_schema.tables 
            WHERE table_schema = 'rehab' 
            AND (table_name = 'rehab_plan' OR table_name = 'rehab_plans')
        )
        AND EXISTS (
            SELECT 1 FROM dblink('old_db', 
                'SELECT "RehabPlanId" FROM public."RehabPlans" WHERE "Id" = $1') 
            AS t("RehabPlanId" uuid)
        )
        ON CONFLICT (id) DO NOTHING;
        
        RAISE NOTICE 'RehabGoals migration attempted';
    END IF;
END $$;

-- ========================================
-- SCHEDULING RELATED TABLES
-- ========================================

-- Rooms
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'scheduling' AND table_name = 'rooms') THEN
        INSERT INTO scheduling.rooms (
            id, room_number, room_type, capacity, is_available, created_at, is_deleted
        )
        SELECT 
            "Id",
            "RoomNumber",
            COALESCE("RoomType", ''),
            COALESCE("Capacity", 1),
            COALESCE("IsAvailable", true),
            COALESCE("CreatedAt", NOW()),
            COALESCE("IsDeleted", false)
        FROM dblink('old_db',
            'SELECT "Id", "RoomNumber", "RoomType", "Capacity", "IsAvailable", "CreatedAt", "IsDeleted"
             FROM public."Rooms"')
        AS t("Id" uuid, "RoomNumber" text, "RoomType" text, "Capacity" int,
             "IsAvailable" boolean, "CreatedAt" timestamptz, "IsDeleted" boolean)
        ON CONFLICT (id) DO NOTHING;
        
        RAISE NOTICE 'Rooms migrated: %', (SELECT COUNT(*) FROM scheduling.rooms);
    END IF;
END $$;

SELECT dblink_disconnect('old_db');

-- ИТОГОВАЯ СТАТИСТИКА (проверка существования таблиц)
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'patient' AND table_name = 'patient_family_member') THEN
        RAISE NOTICE 'PatientFamilyMember: %', (SELECT COUNT(*) FROM patient.patient_family_member);
    END IF;
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'patient' AND table_name = 'diagnoses') THEN
        RAISE NOTICE 'Diagnoses: %', (SELECT COUNT(*) FROM patient.diagnoses);
    END IF;
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'clinical' AND table_name = 'medications') THEN
        RAISE NOTICE 'Medications: %', (SELECT COUNT(*) FROM clinical.medications);
    END IF;
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'scheduling' AND table_name = 'rooms') THEN
        RAISE NOTICE 'Rooms: %', (SELECT COUNT(*) FROM scheduling.rooms);
    END IF;
END $$;

