-- ============================================
-- Генерация тестовых данных для клинической системы (ЕМИАС)
-- Создание диагнозов, документов, назначений для имеющихся пациентов
-- Кодировка: UTF-8 (поддержка русских символов)
-- ============================================

-- Включаем расширение pgcrypto для gen_random_uuid() и gen_random_bytes()
CREATE EXTENSION IF NOT EXISTS pgcrypto;

-- Объявляем переменные для хранения данных
DO $$
DECLARE
    -- Пациенты и врачи
    patient_rec RECORD;
    staff_rec RECORD;
    icd10_rec RECORD;
    template_rec RECORD;
    encounter_rec RECORD;
    
    -- Счетчики
    encounter_count INTEGER := 0;
    diagnosis_count INTEGER := 0;
    document_count INTEGER := 0;
    order_count INTEGER := 0;
    execution_count INTEGER := 0;
    
    -- ID для новых записей
    new_encounter_id UUID;
    new_diagnosis_id UUID;
    new_document_id UUID;
    new_order_id UUID;
    new_execution_id UUID;
    
    -- Временные переменные
    random_days INTEGER;
    random_hours INTEGER;
    examination_date TIMESTAMP WITH TIME ZONE;
    structured_data_json JSONB;
    medication_details_json JSONB;
BEGIN
    -- ============================================
    -- 1. СОЗДАНИЕ ENCOUNTERS (случаи обслуживания)
    -- ============================================
    RAISE NOTICE 'Создание Encounters...';
    
    -- Выбираем случайных пациентов и врачей
    FOR patient_rec IN 
        SELECT "Id" 
        FROM "Patients" 
        WHERE "IsDeleted" = false 
        ORDER BY RANDOM() 
        LIMIT 20
    LOOP
        -- Выбираем случайного врача
        SELECT * INTO staff_rec 
        FROM "Staff" 
        WHERE "IsDeleted" = false 
        AND "IsActive" = true 
        AND "Position" LIKE '%Врач%' 
        ORDER BY RANDOM() 
        LIMIT 1;
        
        IF staff_rec."Id" IS NULL THEN
            CONTINUE;
        END IF;
        
        -- Генерируем случайную дату в последние 30 дней
        random_days := (RANDOM() * 30)::INTEGER;
        random_hours := (RANDOM() * 24)::INTEGER;
        examination_date := NOW() - (random_days || ' days')::INTERVAL - (random_hours || ' hours')::INTERVAL;
        
        new_encounter_id := gen_random_uuid();
        
        -- Создаем Encounter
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
            "IsDeleted",
            "RowVersion"
        ) VALUES (
            new_encounter_id,
            patient_rec."Id",
            staff_rec."Id",
            examination_date,
            examination_date + INTERVAL '30 minutes',
            1, -- Visit (амбулаторный прием)
            CASE 
                WHEN RANDOM() < 0.3 THEN 4  -- Signed (30% подписаны)
                WHEN RANDOM() < 0.6 THEN 3  -- Completed (30% завершены)
                ELSE 2  -- InProgress (40% в процессе)
            END,
            1, -- Outpatient
            CASE 
                WHEN RANDOM() < 0.25 THEN 'Боль в груди'
                WHEN RANDOM() < 0.5 THEN 'Головная боль'
                WHEN RANDOM() < 0.75 THEN 'Повышение температуры'
                ELSE 'Общий осмотр'
            END,
            examination_date,
            false,
            gen_random_bytes(8)
        );
        
        encounter_count := encounter_count + 1;
        
        -- ============================================
        -- 2. СОЗДАНИЕ ENCOUNTER DIAGNOSES (диагнозы)
        -- ============================================
        -- Выбираем случайный МКБ-10 код
        SELECT * INTO icd10_rec 
        FROM "ICD10Codes" 
        WHERE "IsDeleted" = false 
        AND "Code" ~ '^[IJKLMN]'  -- Коды из распространенных разделов
        ORDER BY RANDOM() 
        LIMIT 1;
        
        IF icd10_rec."Id" IS NOT NULL THEN
            new_diagnosis_id := gen_random_uuid();
            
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
                "IsDeleted",
                "RowVersion"
            ) VALUES (
                new_diagnosis_id,
                new_encounter_id,
                icd10_rec."Code",
                icd10_rec."Description",
                1, -- Main (основной)
                CASE 
                    WHEN RANDOM() < 0.5 THEN 1  -- Preliminary
                    ELSE 2  -- Confirmed
                END,
                true, -- IsPrimary
                examination_date,
                staff_rec."Id",
                examination_date,
                false,
                gen_random_bytes(8)
            );
            
            diagnosis_count := diagnosis_count + 1;
            
            -- Иногда добавляем сопутствующий диагноз (30% случаев)
            IF RANDOM() < 0.3 THEN
                SELECT * INTO icd10_rec 
                FROM "ICD10Codes" 
                WHERE "IsDeleted" = false 
                AND "Code" != (SELECT "ICD10Code" FROM clinical."EncounterDiagnoses" WHERE "EncounterId" = new_encounter_id AND "IsPrimary" = true LIMIT 1)
                AND "Code" ~ '^[IJKLMN]'
                ORDER BY RANDOM() 
                LIMIT 1;
                
                IF icd10_rec."Id" IS NOT NULL THEN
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
                        "IsDeleted",
                        "RowVersion"
                    ) VALUES (
                        gen_random_uuid(),
                        new_encounter_id,
                        icd10_rec."Code",
                        icd10_rec."Description",
                        3, -- Concomitant (сопутствующий)
                        2, -- Confirmed
                        false,
                        examination_date,
                        staff_rec."Id",
                        examination_date,
                        false,
                        gen_random_bytes(8)
                    );
                    
                    diagnosis_count := diagnosis_count + 1;
                END IF;
            END IF;
        END IF;
        
        -- ============================================
        -- 3. СОЗДАНИЕ CLINICAL DOCUMENTS (клинические документы)
        -- ============================================
        -- Выбираем случайный шаблон документа
        SELECT * INTO template_rec 
        FROM "DocumentTemplates" 
        WHERE "IsActive" = true 
        AND "Category" = 'Осмотр врача' 
        ORDER BY RANDOM() 
        LIMIT 1;
        
        IF template_rec."Id" IS NOT NULL THEN
            new_document_id := gen_random_uuid();
            
            -- Формируем StructuredData в формате JSON
            structured_data_json := jsonb_build_object(
                'subjective', jsonb_build_object(
                    'chiefComplaint', CASE 
                        WHEN RANDOM() < 0.25 THEN 'Боль в груди при физической нагрузке'
                        WHEN RANDOM() < 0.5 THEN 'Головная боль, головокружение'
                        WHEN RANDOM() < 0.75 THEN 'Повышение температуры до 38.5°C, слабость'
                        ELSE 'Боль в суставах, ограничение движений'
                    END,
                    'historyOfPresentIllness', 'Симптомы появились ' || (RANDOM() * 7 + 1)::INTEGER || ' дней назад. Обратился за медицинской помощью.',
                    'allergies', CASE 
                        WHEN RANDOM() < 0.3 THEN jsonb_build_array('Пенициллин', 'Аспирин')
                        ELSE jsonb_build_array('Не выявлено')
                    END
                ),
                'objective', jsonb_build_object(
                    'generalCondition', 'Состояние удовлетворительное. Сознание ясное. Кожные покровы обычной окраски.',
                    'bloodPressure', jsonb_build_object(
                        'systolic', (110 + RANDOM() * 30)::INTEGER,
                        'diastolic', (70 + RANDOM() * 20)::INTEGER
                    ),
                    'heartRate', (60 + RANDOM() * 30)::INTEGER,
                    'temperature', ROUND((36.5 + RANDOM() * 1.5)::NUMERIC, 1),
                    'respiratoryRate', (16 + RANDOM() * 6)::INTEGER,
                    'spO2', (95 + RANDOM() * 3)::INTEGER
                ),
                'assessment', jsonb_build_object(
                    'diagnosis', jsonb_build_array(
                        jsonb_build_object(
                            'icd10', icd10_rec."Code",
                            'description', icd10_rec."Description",
                            'type', 'main'
                        )
                    )
                ),
                'plan', jsonb_build_object(
                    'investigation', 'Общий анализ крови, ЭКГ, консультация специалиста',
                    'medication', 'Назначена медикаментозная терапия согласно протоколу',
                    'recommendations', 'Режим обычный, диета №15. Повторный осмотр через 7 дней.'
                )
            );
            
            INSERT INTO clinical."ClinicalDocuments" (
                "Id",
                "EncounterId",
                "StaffId",
                "Title",
                "TemplateId",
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
                "VersionNumber",
                "IsCurrentVersion",
                "CreatedByStaffId",
                "CreatedAt",
                "IsDeleted",
                "RowVersion"
            ) VALUES (
                new_document_id,
                new_encounter_id,
                staff_rec."Id",
                CASE 
                    WHEN template_rec."Name" LIKE '%Первичный%' THEN 'Протокол первичного осмотра'
                    WHEN template_rec."Name" LIKE '%Повторный%' THEN 'Протокол повторного осмотра'
                    ELSE 'Протокол осмотра врача'
                END,
                template_rec."Id",
                1, -- SOAPNote
                icd10_rec."Code",
                icd10_rec."Description",
                (110 + RANDOM() * 30)::INTEGER,
                (70 + RANDOM() * 20)::INTEGER,
                (60 + RANDOM() * 30)::INTEGER,
                ROUND((36.5 + RANDOM() * 1.5)::NUMERIC, 2),
                (16 + RANDOM() * 6)::INTEGER,
                (95 + RANDOM() * 3)::INTEGER,
                examination_date,
                structured_data_json::text,
                'Пациент предъявляет жалобы. При объективном осмотре выявлено. Установлен диагноз. Назначено лечение.',
                CASE WHEN RANDOM() < 0.3 THEN true ELSE false END,
                CASE WHEN RANDOM() < 0.3 THEN examination_date + INTERVAL '10 minutes' ELSE NULL END,
                CASE WHEN RANDOM() < 0.3 THEN staff_rec."Id" ELSE NULL END,
                1,
                true,
                staff_rec."Id",
                examination_date,
                false,
                gen_random_bytes(8)
            );
            
            document_count := document_count + 1;
        END IF;
        
        -- ============================================
        -- 4. СОЗДАНИЕ CLINICAL ORDERS (клинические назначения)
        -- ============================================
        -- Создаем 2-3 назначения для каждого Encounter
        FOR i IN 1..(2 + (RANDOM() * 2)::INTEGER) LOOP
            new_order_id := gen_random_uuid();
            
            -- Формируем MedicationDetails для лекарственных назначений
            medication_details_json := jsonb_build_object(
                'dose', CASE 
                    WHEN RANDOM() < 0.3 THEN '500 мг'
                    WHEN RANDOM() < 0.6 THEN '100 мг'
                    ELSE '250 мг'
                END,
                'form', CASE 
                    WHEN RANDOM() < 0.5 THEN 'таблетки'
                    ELSE 'капсулы'
                END,
                'frequency', CASE 
                    WHEN RANDOM() < 0.3 THEN '3 раза в день'
                    WHEN RANDOM() < 0.6 THEN '2 раза в день'
                    ELSE '1 раз в день'
                END,
                'route', CASE 
                    WHEN RANDOM() < 0.8 THEN 'per os'
                    ELSE 'внутримышечно'
                END,
                'duration', CASE 
                    WHEN RANDOM() < 0.5 THEN '7 дней'
                    ELSE '10 дней'
                END,
                'instructions', CASE 
                    WHEN RANDOM() < 0.5 THEN 'После еды'
                    WHEN RANDOM() < 0.8 THEN 'Натощак'
                    ELSE 'Во время еды'
                END
            );
            
            INSERT INTO clinical."ClinicalOrders" (
                "Id",
                "EncounterId",
                "StaffId",
                "Type",
                "MedicationDetails",
                "Instructions",
                "Status",
                "Priority",
                "StartDate",
                "EndDate",
                "CreatedAt",
                "IsDeleted",
                "RowVersion"
            ) VALUES (
                new_order_id,
                new_encounter_id,
                staff_rec."Id",
                CASE 
                    WHEN RANDOM() < 0.4 THEN 1  -- Medication
                    WHEN RANDOM() < 0.7 THEN 2  -- Lab
                    ELSE 3  -- Procedure
                END,
                CASE WHEN RANDOM() < 0.4 THEN medication_details_json::text ELSE NULL END,
                CASE 
                    WHEN RANDOM() < 0.4 THEN 'Принимать согласно инструкции. Курс лечения ' || (7 + (RANDOM() * 7)::INTEGER) || ' дней.'
                    WHEN RANDOM() < 0.7 THEN 'Провести лабораторное исследование. Натощак.'
                    ELSE 'Выполнить процедуру по назначению врача.'
                END,
                CASE 
                    WHEN RANDOM() < 0.3 THEN 1  -- Ordered
                    WHEN RANDOM() < 0.7 THEN 2  -- InProgress
                    ELSE 3  -- Completed
                END,
                CASE 
                    WHEN RANDOM() < 0.2 THEN 1  -- Stat
                    WHEN RANDOM() < 0.5 THEN 2  -- Urgent
                    ELSE 3  -- Routine
                END,
                examination_date,
                examination_date + INTERVAL '7 days',
                examination_date,
                false,
                gen_random_bytes(8)
            );
            
            order_count := order_count + 1;
            
            -- ============================================
            -- 5. СОЗДАНИЕ ORDER EXECUTIONS (выполнения назначений)
            -- ============================================
            -- Создаем выполнение для завершенных назначений (50% случаев)
            IF RANDOM() < 0.5 THEN
                -- Выбираем случайную медсестру
                SELECT * INTO staff_rec 
                FROM "Staff" 
                WHERE "IsDeleted" = false 
                AND "IsActive" = true 
                AND ("Position" LIKE '%сестра%' OR "Position" LIKE '%медсестра%')
                ORDER BY RANDOM() 
                LIMIT 1;
                
                IF staff_rec."Id" IS NOT NULL THEN
                    new_execution_id := gen_random_uuid();
                    
                    INSERT INTO clinical."OrderExecutions" (
                        "Id",
                        "OrderId",
                        "EncounterId",
                        "ExecutedByStaffId",
                        "ScheduledTime",
                        "ExecutedTime",
                        "Status",
                        "Notes",
                        "CreatedAt",
                        "IsDeleted",
                        "RowVersion"
                    ) VALUES (
                        new_execution_id,
                        new_order_id,
                        new_encounter_id,
                        staff_rec."Id",
                        examination_date + INTERVAL '1 day',
                        examination_date + INTERVAL '1 day' + INTERVAL '30 minutes',
                        CASE 
                            WHEN RANDOM() < 0.8 THEN 2  -- Completed
                            ELSE 1  -- Scheduled
                        END,
                        'Назначение выполнено согласно инструкции врача. Реакция пациента нормальная.',
                        examination_date + INTERVAL '1 day',
                        false,
                        gen_random_bytes(8)
                    );
                    
                    execution_count := execution_count + 1;
                END IF;
            END IF;
        END LOOP;
    END LOOP;
    
    RAISE NOTICE '✅ Тестовые данные созданы:';
    RAISE NOTICE '   - Encounters: %', encounter_count;
    RAISE NOTICE '   - Diagnoses: %', diagnosis_count;
    RAISE NOTICE '   - Documents: %', document_count;
    RAISE NOTICE '   - Orders: %', order_count;
    RAISE NOTICE '   - Executions: %', execution_count;
END $$;

-- Проверка созданных данных и кодировки
DO $$
BEGIN
    RAISE NOTICE '========================================';
    RAISE NOTICE 'Проверка созданных данных:';
    RAISE NOTICE '========================================';
END $$;

-- Статистика по созданным данным
SELECT 
    'Encounters' as entity_type,
    COUNT(*) as total_count,
    COUNT(*) FILTER (WHERE "Status" = 4) as signed_count,
    COUNT(*) FILTER (WHERE "IsDeleted" = false) as active_count
FROM clinical."Encounters"
UNION ALL
SELECT 
    'EncounterDiagnoses' as entity_type,
    COUNT(*) as total_count,
    COUNT(*) FILTER (WHERE "IsPrimary" = true) as primary_count,
    COUNT(*) FILTER (WHERE "IsDeleted" = false) as active_count
FROM clinical."EncounterDiagnoses"
UNION ALL
SELECT 
    'ClinicalDocuments' as entity_type,
    COUNT(*) as total_count,
    COUNT(*) FILTER (WHERE "IsSigned" = true) as signed_count,
    COUNT(*) FILTER (WHERE "IsDeleted" = false) as active_count
FROM clinical."ClinicalDocuments"
UNION ALL
SELECT 
    'ClinicalOrders' as entity_type,
    COUNT(*) as total_count,
    COUNT(*) FILTER (WHERE "Status" = 3) as completed_count,
    COUNT(*) FILTER (WHERE "IsDeleted" = false) as active_count
FROM clinical."ClinicalOrders"
UNION ALL
SELECT 
    'OrderExecutions' as entity_type,
    COUNT(*) as total_count,
    COUNT(*) FILTER (WHERE "Status" = 2) as completed_count,
    COUNT(*) FILTER (WHERE "IsDeleted" = false) as active_count
FROM clinical."OrderExecutions";

-- Проверка кодировки: примеры данных с русскими символами
SELECT 
    'Пример диагноза' as check_type,
    "ICD10Code" as code,
    "Description" as russian_text,
    LENGTH("Description") as text_length
FROM clinical."EncounterDiagnoses"
WHERE "Description" ~ '[А-Яа-я]'
LIMIT 3
UNION ALL
SELECT 
    'Пример документа' as check_type,
    "PrimaryDiagnosisICD10" as code,
    LEFT("PrimaryDiagnosisDescription", 50) as russian_text,
    LENGTH("PrimaryDiagnosisDescription") as text_length
FROM clinical."ClinicalDocuments"
WHERE "PrimaryDiagnosisDescription" ~ '[А-Яа-я]'
LIMIT 3
UNION ALL
SELECT 
    'Пример назначения' as check_type,
    NULL::varchar as code,
    LEFT("Instructions", 50) as russian_text,
    LENGTH("Instructions") as text_length
FROM clinical."ClinicalOrders"
WHERE "Instructions" ~ '[А-Яа-я]'
LIMIT 3;

COMMENT ON TABLE clinical."Encounters" IS 'Случаи обслуживания ЕМИАС - тестовые данные созданы через SeedClinicalTestData.sql';
COMMENT ON TABLE clinical."EncounterDiagnoses" IS 'Диагнозы в рамках Encounters - тестовые данные с поддержкой UTF-8';
COMMENT ON TABLE clinical."ClinicalDocuments" IS 'Клинические документы (SOAP) - тестовые данные с русским текстом';
COMMENT ON TABLE clinical."ClinicalOrders" IS 'Клинические назначения - тестовые данные для резервного копирования';

