-- ============================================
-- СКРИПТ ДЛЯ СОЗДАНИЯ ТЕСТОВЫХ ДАННЫХ ЕМИАС
-- ============================================
-- Этот скрипт создает тестовые данные для клинического модуля ЕМИАС
-- Связанные с существующими пациентами, врачами и другими сущностями

-- Проверка наличия данных и таблиц
-- Этот скрипт выполняется без ошибок, даже если таблицы ещё не созданы
-- Таблицы будут созданы через EF Core миграции при запуске приложения

DO $$
DECLARE
    patient_count INTEGER := 0;
    staff_count INTEGER := 0;
    drug_count INTEGER := 0;
    service_count INTEGER := 0;
    icd10_count INTEGER := 0;
    tables_exist BOOLEAN := false;
    clinical_schema_exists BOOLEAN := false;
    clinical_tables_exist BOOLEAN := false;
BEGIN
    -- Проверяем, существует ли схема clinical
    SELECT EXISTS (
        SELECT 1 FROM information_schema.schemata 
        WHERE schema_name = 'clinical'
    ) INTO clinical_schema_exists;
    
    IF NOT clinical_schema_exists THEN
        RAISE NOTICE 'Схема clinical ещё не создана. Тестовые данные будут созданы позже через Entity Framework при запуске приложения.';
        RETURN;
    END IF;
    
    -- Проверяем, существуют ли основные таблицы в public
    SELECT EXISTS (
        SELECT 1 FROM information_schema.tables 
        WHERE table_schema = 'public' 
        AND table_name IN ('Patients', 'Staff', 'Drugs', 'Services', 'ICD10Codes')
    ) INTO tables_exist;
    
    IF NOT tables_exist THEN
        RAISE NOTICE 'Таблицы ещё не созданы. Тестовые данные будут созданы позже через Entity Framework при запуске приложения.';
        RETURN;
    END IF;
    
    -- Проверяем, существуют ли таблицы в схеме clinical
    SELECT EXISTS (
        SELECT 1 FROM information_schema.tables 
        WHERE table_schema = 'clinical' 
        AND table_name IN ('Encounters', 'ClinicalDocuments', 'EncounterDiagnoses', 'ClinicalOrders', 'OrderExecutions')
    ) INTO clinical_tables_exist;
    
    IF NOT clinical_tables_exist THEN
        RAISE NOTICE 'Таблицы схемы clinical ещё не созданы. Тестовые данные будут созданы позже через Entity Framework при запуске приложения.';
        RETURN;
    END IF;
    
BEGIN
    -- Проверяем наличие данных
    SELECT COUNT(*) INTO patient_count FROM "Patients" WHERE "IsDeleted" = false;
    SELECT COUNT(*) INTO staff_count FROM "Staff" WHERE "IsDeleted" = false AND "IsActive" = true;
    SELECT COUNT(*) INTO drug_count FROM "Drugs" WHERE "IsDeleted" = false AND "IsActive" = true;
    SELECT COUNT(*) INTO service_count FROM "Services" WHERE "IsDeleted" = false AND "IsActive" = true;
    SELECT COUNT(*) INTO icd10_count FROM "ICD10Codes" LIMIT 1;
    
    -- Если нет данных, выходим
    IF patient_count = 0 OR staff_count = 0 THEN
        RAISE NOTICE 'Недостаточно данных для создания тестовых записей. Пациентов: %, Врачей: %', patient_count, staff_count;
        RETURN;
    END IF;
    
    RAISE NOTICE 'Найдено: Пациентов: %, Врачей: %, Лекарств: %, Услуг: %, МКБ-10: %', 
        patient_count, staff_count, drug_count, service_count, icd10_count;
    EXCEPTION WHEN OTHERS THEN
        RAISE NOTICE 'Таблицы ещё не готовы. Тестовые данные будут созданы позже через Entity Framework. Ошибка: %', SQLERRM;
        RETURN;
    END;
    
    -- Если дошли сюда, значит все проверки пройдены
    -- Но не выполняем вставку данных здесь, так как это будет сделано через API
    RAISE NOTICE 'Проверки пройдены. Данные будут созданы через API после запуска приложения.';
    RETURN;
EXCEPTION WHEN OTHERS THEN
    RAISE NOTICE 'Скрипт создания тестовых данных пропущен из-за ошибки: %. Таблицы будут созданы позже через Entity Framework.', SQLERRM;
END $$;

-- ============================================
-- ВСТАВКА ДАННЫХ ОТКЛЮЧЕНА ПРИ ИНИЦИАЛИЗАЦИИ БД
-- Данные будут созданы через API после запуска приложения
-- ============================================

/*
-- ============================================
-- 1. СОЗДАНИЕ ENCOUNTERS (Случаи обслуживания)
-- ============================================

-- Получаем первых 5 пациентов и первых 3 врачей
WITH patient_ids AS (
    SELECT "Id" FROM "Patients" WHERE "IsDeleted" = false LIMIT 5
),
staff_ids AS (
    SELECT "Id" FROM "Staff" WHERE "IsDeleted" = false AND "IsActive" = true LIMIT 3
),
encounter_data AS (
    SELECT 
        p."Id" as patient_id,
        s."Id" as staff_id,
        CASE (ROW_NUMBER() OVER ()) % 5
            WHEN 0 THEN 1  -- Visit
            WHEN 1 THEN 2  -- Hospitalization
            WHEN 2 THEN 3  -- HomeCall
            WHEN 3 THEN 4  -- Emergency
            ELSE 5         -- Consultation
        END as encounter_type,
        CASE (ROW_NUMBER() OVER ()) % 4
            WHEN 0 THEN 1  -- Scheduled
            WHEN 1 THEN 2  -- InProgress
            WHEN 2 THEN 3  -- Completed
            ELSE 4         -- Signed
        END as encounter_status,
        CASE (ROW_NUMBER() OVER ()) % 3
            WHEN 0 THEN 1  -- Ambulatory
            WHEN 1 THEN 2  -- Inpatient
            ELSE 3         -- Outpatient
        END as encounter_class
    FROM patient_ids p
    CROSS JOIN staff_ids s
    LIMIT 10
)
INSERT INTO clinical."Encounters" (
    "Id",
    "PatientId",
    "StaffId",
    "StartTime",
    "EndTime",
    "Type",
    "Status",
    "Class",
    "ChiefComplaint",
    "CreatedAt",
    "UpdatedAt",
    "IsDeleted",
    "RowVersion"
)
SELECT 
    gen_random_uuid(),
    patient_id,
    staff_id,
    NOW() - (ROW_NUMBER() OVER () || ' days')::INTERVAL,
    CASE 
        WHEN encounter_status IN (3, 4) THEN NOW() - (ROW_NUMBER() OVER () || ' days')::INTERVAL + INTERVAL '1 hour'
        ELSE NULL
    END,
    encounter_type,
    encounter_status,
    encounter_class,
    CASE encounter_type
        WHEN 1 THEN 'Боль в пояснице, ограничение движений'
        WHEN 2 THEN 'Госпитализация для комплексной реабилитации'
        WHEN 3 THEN 'Выезд на дом для осмотра'
        WHEN 4 THEN 'Острая боль в спине'
        ELSE 'Консультация по результатам обследования'
    END,
    NOW() - (ROW_NUMBER() OVER () || ' days')::INTERVAL,
    NOW() - (ROW_NUMBER() OVER () || ' days')::INTERVAL + INTERVAL '30 minutes',
    false,
    '\x0000000000000000'::bytea
FROM encounter_data
ON CONFLICT DO NOTHING;

-- ============================================
-- 2. СОЗДАНИЕ CLINICAL DOCUMENTS (Клинические документы)
-- ============================================

WITH encounter_ids AS (
    SELECT e."Id" as encounter_id, e."StaffId" as staff_id, e."PatientId" as patient_id
    FROM clinical."Encounters" e
    WHERE e."IsDeleted" = false
    LIMIT 10
),
document_data AS (
    SELECT 
        encounter_id,
        staff_id,
        patient_id,
        CASE (ROW_NUMBER() OVER ()) % 7
            WHEN 0 THEN 1  -- SOAPNote
            WHEN 1 THEN 2  -- ProgressNote
            WHEN 2 THEN 3  -- DischargeSummary
            WHEN 3 THEN 4  -- ConsultationNote
            WHEN 4 THEN 5  -- ProcedureNote
            WHEN 5 THEN 6  -- LabResult
            ELSE 7         -- ImagingResult
        END as doc_type,
        CASE (ROW_NUMBER() OVER ()) % 7
            WHEN 0 THEN 'Протокол осмотра реабилитолога'
            WHEN 1 THEN 'Дневниковая запись'
            WHEN 2 THEN 'Выписной эпикриз'
            WHEN 3 THEN 'Консультативное заключение невролога'
            WHEN 4 THEN 'Протокол процедуры массажа'
            WHEN 5 THEN 'Результат общего анализа крови'
            ELSE 'Результат МРТ поясничного отдела'
        END as doc_title
    FROM encounter_ids
)
INSERT INTO clinical."ClinicalDocuments" (
    "Id",
    "EncounterId",
    "StaffId",
    "CreatedByStaffId",
    "Title",
    "DocumentType",
    "PrimaryDiagnosisICD10",
    "PrimaryDiagnosisDescription",
    "BloodPressureSystolic",
    "BloodPressureDiastolic",
    "HeartRate",
    "Temperature",
    "RespiratoryRate",
    "SpO2",
    "ExaminationDate",
    "StructuredData",
    "TextContent",
    "IsSigned",
    "SignedAt",
    "SignedByStaffId",
    "PreviousVersionId",
    "VersionNumber",
    "IsCurrentVersion",
    "CreatedAt",
    "UpdatedAt",
    "IsDeleted",
    "RowVersion"
)
SELECT 
    gen_random_uuid(),
    encounter_id,
    staff_id,
    staff_id,
    doc_title,
    doc_type,
    CASE (ROW_NUMBER() OVER ()) % 5
        WHEN 0 THEN 'M54.5'
        WHEN 1 THEN 'M54.1'
        WHEN 2 THEN 'M51.2'
        WHEN 3 THEN 'G93.4'
        ELSE 'I10'
    END,
    CASE (ROW_NUMBER() OVER ()) % 5
        WHEN 0 THEN 'Боль в нижней части спины'
        WHEN 1 THEN 'Радикулопатия'
        WHEN 2 THEN 'Другая уточненная дорсопатия с радикулопатией'
        WHEN 3 THEN 'Энцефалопатия неуточненная'
        ELSE 'Эссенциальная (первичная) гипертензия'
    END,
    120 + (ROW_NUMBER() OVER () % 20),  -- Систолическое давление
    70 + (ROW_NUMBER() OVER () % 15),   -- Диастолическое давление
    65 + (ROW_NUMBER() OVER () % 20),  -- Пульс
    36.5 + (ROW_NUMBER() OVER () % 5)::numeric / 10,  -- Температура
    16 + (ROW_NUMBER() OVER () % 4),   -- Частота дыхания
    95 + (ROW_NUMBER() OVER () % 5),   -- SpO2
    NOW() - (ROW_NUMBER() OVER () || ' days')::INTERVAL,
    jsonb_build_object(
        'subjective', jsonb_build_object(
            'complaints', CASE (ROW_NUMBER() OVER ()) % 3
                WHEN 0 THEN 'Боль в пояснице, усиливающаяся при движении'
                WHEN 1 THEN 'Ограничение движений в поясничном отделе'
                ELSE 'Головная боль, головокружение'
            END,
            'anamnesis', 'Болеет в течение 2 недель. Обратился к врачу.'
        ),
        'objective', jsonb_build_object(
            'general_state', 'Удовлетворительное',
            'consciousness', 'Ясное',
            'skin', 'Чистые, обычной окраски',
            'respiratory_system', 'Дыхание везикулярное, хрипов нет',
            'cardiovascular_system', 'Тоны сердца ясные, ритмичные',
            'abdomen', 'Мягкий, безболезненный',
            'neurological_status', 'Без очаговой симптоматики'
        ),
        'assessment', jsonb_build_object(
            'diagnosis', 'Боль в нижней части спины',
            'icd10', 'M54.5'
        ),
        'plan', jsonb_build_object(
            'medications', ARRAY['Обезболивающие', 'Противовоспалительные'],
            'procedures', ARRAY['Массаж', 'ЛФК'],
            'recommendations', 'Ограничение физических нагрузок'
        )
    ),
    'Пациент предъявляет жалобы на боль в пояснице. При осмотре: состояние удовлетворительное. Назначено лечение.',
    (ROW_NUMBER() OVER () % 3) = 0,  -- Подписано каждое третье
    CASE 
        WHEN (ROW_NUMBER() OVER () % 3) = 0 THEN NOW() - (ROW_NUMBER() OVER () || ' days')::INTERVAL + INTERVAL '30 minutes'
        ELSE NULL
    END,
    CASE 
        WHEN (ROW_NUMBER() OVER () % 3) = 0 THEN staff_id
        ELSE NULL
    END,
    NULL,
    1,
    true,
    NOW() - (ROW_NUMBER() OVER () || ' days')::INTERVAL,
    NOW() - (ROW_NUMBER() OVER () || ' days')::INTERVAL + INTERVAL '15 minutes',
    false,
    '\x0000000000000000'::bytea
FROM document_data
ON CONFLICT DO NOTHING;

-- ============================================
-- 3. СОЗДАНИЕ ENCOUNTER DIAGNOSES (Диагнозы)
-- ============================================

WITH encounter_ids AS (
    SELECT e."Id" as encounter_id, e."StaffId" as staff_id
    FROM clinical."Encounters" e
    WHERE e."IsDeleted" = false
    LIMIT 10
),
icd10_codes AS (
    SELECT "Code", "Description" 
    FROM "ICD10Codes" 
    WHERE "Code" IN ('M54.5', 'M54.1', 'M51.2', 'G93.4', 'I10', 'M25.5', 'M79.3')
    LIMIT 7
),
diagnosis_data AS (
    SELECT 
        e.encounter_id,
        e.staff_id,
        icd."Code",
        icd."Description",
        ROW_NUMBER() OVER (PARTITION BY e.encounter_id ORDER BY icd."Code") as rn
    FROM encounter_ids e
    CROSS JOIN icd10_codes icd
)
INSERT INTO clinical."EncounterDiagnoses" (
    "Id",
    "EncounterId",
    "ICD10Code",
    "Description",
    "Type",
    "Status",
    "IsPrimary",
    "DiagnosedDate",
    "DiagnosedByStaffId",
    "CreatedAt",
    "UpdatedAt",
    "IsDeleted",
    "RowVersion"
)
SELECT 
    gen_random_uuid(),
    encounter_id,
    "Code",
    "Description" || ' (уточнение врача)',
    CASE rn
        WHEN 1 THEN 1  -- Main (первый - основной)
        WHEN 2 THEN 2  -- Complication
        ELSE 3         -- Concomitant
    END,
    CASE (hashtext(encounter_id::text || rn::text) % 2)
        WHEN 0 THEN 1  -- Preliminary
        ELSE 2         -- Confirmed
    END,
    rn = 1,  -- Первый диагноз - основной
    NOW() - (rn || ' days')::INTERVAL,
    staff_id,
    NOW() - (rn || ' days')::INTERVAL,
    NOW() - (rn || ' days')::INTERVAL + INTERVAL '10 minutes',
    false,
    '\x0000000000000000'::bytea
FROM diagnosis_data
WHERE rn <= 3  -- Максимум 3 диагноза на Encounter
ON CONFLICT DO NOTHING;

-- ============================================
-- 4. СОЗДАНИЕ CLINICAL ORDERS (Клинические назначения)
-- ============================================

WITH encounter_ids AS (
    SELECT e."Id" as encounter_id, e."StaffId" as staff_id, e."PatientId" as patient_id
    FROM clinical."Encounters" e
    WHERE e."IsDeleted" = false
    LIMIT 10
),
drug_ids AS (
    SELECT "Id", ROW_NUMBER() OVER () as rn FROM "Drugs" WHERE "IsDeleted" = false AND "IsActive" = true LIMIT 5
),
service_ids AS (
    SELECT "Id", ROW_NUMBER() OVER () as rn FROM "Services" WHERE "IsDeleted" = false AND "IsActive" = true LIMIT 5
),
encounter_with_rn AS (
    SELECT 
        e."Id" as encounter_id, 
        e."StaffId" as staff_id, 
        e."PatientId" as patient_id,
        ROW_NUMBER() OVER () as rn
    FROM clinical."Encounters" e
    WHERE e."IsDeleted" = false
    LIMIT 10
),
order_data AS (
    SELECT 
        e.encounter_id,
        e.staff_id,
        e.patient_id,
        CASE (e.rn % 7)
            WHEN 0 THEN 1  -- Medication
            WHEN 1 THEN 2  -- Lab
            WHEN 2 THEN 3  -- Procedure
            WHEN 3 THEN 4  -- Imaging
            WHEN 4 THEN 5  -- Diet
            WHEN 5 THEN 6  -- Regime
            ELSE 7         -- Consultation
        END as order_type,
        CASE (e.rn % 7)
            WHEN 0 THEN (SELECT "Id" FROM drug_ids LIMIT 1 OFFSET ((e.rn % 5)::int))
            WHEN 2 THEN (SELECT "Id" FROM service_ids LIMIT 1 OFFSET ((e.rn % 5)::int))
            ELSE NULL
        END as drug_or_service_id
    FROM encounter_with_rn e
    LIMIT 15
)
INSERT INTO clinical."ClinicalOrders" (
    "Id",
    "EncounterId",
    "StaffId",
    "Type",
    "DrugId",
    "ServiceId",
    "Instructions",
    "Status",
    "Priority",
    "StartDate",
    "EndDate",
    "CreatedAt",
    "UpdatedAt",
    "IsDeleted",
    "RowVersion"
)
SELECT 
    gen_random_uuid(),
    encounter_id,
    staff_id,
    order_type,
    CASE WHEN order_type = 1 THEN drug_or_service_id ELSE NULL END,
    CASE WHEN order_type = 3 THEN drug_or_service_id ELSE NULL END,
    CASE order_type
        WHEN 1 THEN 'Принимать по 1 таблетке 2 раза в день после еды. Курс 7 дней.'
        WHEN 2 THEN 'Общий анализ крови, биохимический анализ крови'
        WHEN 3 THEN 'Массаж пояснично-крестцового отдела позвоночника. Курс 10 процедур.'
        WHEN 4 THEN 'МРТ поясничного отдела позвоночника'
        WHEN 5 THEN 'Диета №15. Ограничение соли.'
        WHEN 6 THEN 'Постельный режим на 3 дня, затем щадящий режим'
        ELSE 'Консультация невролога'
    END,
    CASE (hashtext(encounter_id::text || order_type::text) % 4)
        WHEN 0 THEN 1  -- Ordered
        WHEN 1 THEN 2  -- InProgress
        WHEN 2 THEN 3  -- Completed
        ELSE 4         -- Cancelled
    END,
    CASE (hashtext(encounter_id::text || order_type::text) % 3)
        WHEN 0 THEN 1  -- Stat
        WHEN 1 THEN 2  -- Urgent
        ELSE 3         -- Routine
    END,
    NOW() - ((ABS(hashtext(encounter_id::text || order_type::text)) % 10) || ' days')::INTERVAL,
    CASE 
        WHEN order_type IN (1, 3) THEN NOW() - ((ABS(hashtext(encounter_id::text || order_type::text)) % 10) || ' days')::INTERVAL + INTERVAL '7 days'
        ELSE NULL
    END,
    NOW() - ((ABS(hashtext(encounter_id::text || order_type::text)) % 10) || ' days')::INTERVAL,
    NOW() - ((ABS(hashtext(encounter_id::text || order_type::text)) % 10) || ' days')::INTERVAL + INTERVAL '5 minutes',
    false,
    '\x0000000000000000'::bytea
FROM order_data
ON CONFLICT DO NOTHING;

-- ============================================
-- 5. СОЗДАНИЕ ORDER EXECUTIONS (Лист назначений)
-- ============================================

WITH active_orders AS (
    SELECT 
        o."Id" as order_id,
        o."EncounterId" as encounter_id,
        o."Type" as order_type,
        o."StartDate" as "StartDate",
        o."EndDate" as "EndDate",
        o."Instructions" as order_instructions
    FROM clinical."ClinicalOrders" o
    WHERE o."IsDeleted" = false 
        AND o."Status" IN (1, 2)  -- Ordered, InProgress
        AND o."Type" IN (1, 3)    -- Medication, Procedure
    LIMIT 10
),
execution_dates AS (
    SELECT 
        order_id,
        encounter_id,
        order_type,
        order_instructions,
        generate_series(
            COALESCE("StartDate"::date, CURRENT_DATE),
            COALESCE("EndDate"::date, CURRENT_DATE + INTERVAL '3 days'),
            INTERVAL '1 day'
        )::timestamp as scheduled_time
    FROM active_orders
    WHERE "EndDate" IS NOT NULL OR "StartDate" IS NOT NULL
)
INSERT INTO clinical."OrderExecutions" (
    "Id",
    "OrderId",
    "ScheduledTime",
    "ExecutedTime",
    "ExecutedByStaffId",
    "Status",
    "Notes",
    "IsSigned",
    "SignedAt",
    "CreatedAt",
    "UpdatedAt",
    "IsDeleted",
    "RowVersion"
)
SELECT 
    gen_random_uuid(),
    order_id,
    scheduled_time,
    CASE 
        WHEN scheduled_time < NOW() - INTERVAL '1 day' THEN scheduled_time + INTERVAL '30 minutes'
        ELSE NULL
    END,
    CASE 
        WHEN scheduled_time < NOW() - INTERVAL '1 day' THEN (
            SELECT "Id" FROM "Staff" 
            WHERE "IsDeleted" = false AND "IsActive" = true 
            LIMIT 1
        )
        ELSE NULL
    END,
    CASE 
        WHEN scheduled_time < NOW() - INTERVAL '1 day' THEN 3  -- Completed
        WHEN scheduled_time::date = CURRENT_DATE THEN 2        -- InProgress
        ELSE 1                                                 -- Scheduled
    END,
    CASE 
        WHEN scheduled_time < NOW() - INTERVAL '1 day' THEN 'Выполнено согласно назначению'
        ELSE NULL
    END,
    scheduled_time < NOW() - INTERVAL '1 day',
    CASE 
        WHEN scheduled_time < NOW() - INTERVAL '1 day' THEN scheduled_time + INTERVAL '30 minutes'
        ELSE NULL
    END,
    NOW() - INTERVAL '1 day',
    NOW() - INTERVAL '1 day' + INTERVAL '10 minutes',
    false,
    '\x0000000000000000'::bytea
FROM execution_dates
ON CONFLICT DO NOTHING;

-- ============================================
-- ИТОГОВАЯ СТАТИСТИКА
-- ============================================

DO $$
DECLARE
    encounter_count INTEGER;
    document_count INTEGER;
    diagnosis_count INTEGER;
    order_count INTEGER;
    execution_count INTEGER;
BEGIN
    SELECT COUNT(*) INTO encounter_count FROM clinical."Encounters" WHERE "IsDeleted" = false;
    SELECT COUNT(*) INTO document_count FROM clinical."ClinicalDocuments" WHERE "IsDeleted" = false;
    SELECT COUNT(*) INTO diagnosis_count FROM clinical."EncounterDiagnoses" WHERE "IsDeleted" = false;
    SELECT COUNT(*) INTO order_count FROM clinical."ClinicalOrders" WHERE "IsDeleted" = false;
    SELECT COUNT(*) INTO execution_count FROM clinical."OrderExecutions" WHERE "IsDeleted" = false;
    
    RAISE NOTICE '========================================';
    RAISE NOTICE 'ТЕСТОВЫЕ ДАННЫЕ ЕМИАС СОЗДАНЫ:';
    RAISE NOTICE '========================================';
    RAISE NOTICE 'Encounters (Случаи обслуживания): %', encounter_count;
    RAISE NOTICE 'ClinicalDocuments (Клинические документы): %', document_count;
    RAISE NOTICE 'EncounterDiagnoses (Диагнозы): %', diagnosis_count;
    RAISE NOTICE 'ClinicalOrders (Назначения): %', order_count;
    RAISE NOTICE 'OrderExecutions (Выполнения назначений): %', execution_count;
    RAISE NOTICE '========================================';
END $$;
*/

