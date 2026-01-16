-- ============================================
-- Генерация 50+ тестовых клинических документов (заключений)
-- Создание разнообразных протоколов осмотров, выписок, консультаций
-- Кодировка: UTF-8 (поддержка русских символов)
-- ============================================

-- Включаем расширение pgcrypto для gen_random_uuid() и gen_random_bytes()
CREATE EXTENSION IF NOT EXISTS pgcrypto;

-- Объявляем переменные для хранения данных
DO $$
DECLARE
    -- Пациенты и врачи
    encounter_rec RECORD;
    staff_rec RECORD;
    icd10_rec RECORD;
    template_rec RECORD;
    
    -- Счетчики
    document_count INTEGER := 0;
    target_count INTEGER := 50; -- Минимум 50 документов
    
    -- ID для новых записей
    new_document_id UUID;
    
    -- Временные переменные
    random_days INTEGER;
    random_hours INTEGER;
    examination_date TIMESTAMP WITH TIME ZONE;
    structured_data_json JSONB;
    document_title TEXT;
    document_type INTEGER;
    bp_systolic INTEGER;
    bp_diastolic INTEGER;
    heart_rate INTEGER;
    temperature DECIMAL(4,2);
    respiratory_rate INTEGER;
    spo2 INTEGER;
    icd10_code VARCHAR(10);
    icd10_description VARCHAR(500);
    text_content TEXT;
    
    -- Типы документов (из enum ClinicalDocumentType)
    -- 1 = ExaminationProtocol (Протокол осмотра)
    -- 2 = DailyNote (Дневниковая запись)
    -- 3 = DischargeSummary (Выписной эпикриз)
    -- 4 = ConsultationNote (Консультативное заключение)
    -- 5 = ProcedureProtocol (Протокол процедуры)
    -- 6 = LabResult (Результат лабораторного исследования)
    -- 7 = ImagingResult (Результат инструментального исследования)
    
    -- Массивы для разнообразия
    titles TEXT[] := ARRAY[
        'Протокол осмотра терапевта',
        'Дневниковая запись',
        'Выписной эпикриз',
        'Консультативное заключение невролога',
        'Протокол процедуры массажа',
        'Результат общего анализа крови',
        'Результат ЭКГ',
        'Протокол осмотра реабилитолога',
        'Консультативное заключение кардиолога',
        'Протокол ЛФК',
        'Результат МРТ поясничного отдела',
        'Протокол осмотра ортопеда',
        'Дневниковая запись (стационар)',
        'Выписной эпикриз (стационар)',
        'Консультативное заключение эндокринолога',
        'Протокол физиотерапии',
        'Результат биохимического анализа крови',
        'Протокол осмотра пульмонолога',
        'Консультативное заключение гастроэнтеролога',
        'Протокол процедуры электрофореза'
    ];
    
    complaints TEXT[] := ARRAY[
        'Боль в груди',
        'Головная боль',
        'Повышение температуры',
        'Боль в спине',
        'Одышка',
        'Кашель',
        'Боль в суставах',
        'Головокружение',
        'Слабость',
        'Нарушение сна',
        'Боль в животе',
        'Тошнота',
        'Боль в ноге',
        'Отеки',
        'Сердцебиение'
    ];
    
    objective_findings TEXT[] := ARRAY[
        'Состояние удовлетворительное',
        'Состояние средней тяжести',
        'Состояние тяжелое',
        'Сознание ясное',
        'Кожные покровы чистые',
        'Кожные покровы бледные',
        'Дыхание везикулярное',
        'Хрипов нет',
        'Тоны сердца ясные',
        'Ритм правильный',
        'Живот мягкий',
        'Безболезненный',
        'Рефлексы живые',
        'Очаговой симптоматики нет'
    ];
    
BEGIN
    RAISE NOTICE 'Начало создания тестовых клинических документов...';
    
    -- ============================================
    -- СОЗДАНИЕ КЛИНИЧЕСКИХ ДОКУМЕНТОВ
    -- ============================================
    
    -- Выбираем случайные Encounters
    FOR encounter_rec IN 
        SELECT e."Id", e."PatientId", e."StaffId", e."StartTime"
        FROM clinical."Encounters" e
        WHERE e."IsDeleted" = false
        ORDER BY RANDOM()
        LIMIT target_count
    LOOP
        -- Выбираем случайного врача (может быть тот же, что в Encounter, или другой)
        SELECT * INTO staff_rec 
        FROM "Staff" 
        WHERE "IsDeleted" = false 
        AND "IsActive" = true 
        AND ("Position" LIKE '%Врач%' OR "Position" LIKE '%Специалист%')
        ORDER BY RANDOM() 
        LIMIT 1;
        
        IF staff_rec."Id" IS NULL THEN
            CONTINUE;
        END IF;
        
        -- Генерируем случайную дату осмотра (в пределах Encounter или близко к нему)
        random_days := (RANDOM() * 5)::INTEGER - 2; -- От -2 до +2 дней от StartTime
        random_hours := (RANDOM() * 8)::INTEGER; -- От 0 до 8 часов
        examination_date := encounter_rec."StartTime" + (random_days || ' days')::INTERVAL + (random_hours || ' hours')::INTERVAL;
        
        -- Выбираем случайный МКБ-10 код
        SELECT "Code", "Description" INTO icd10_rec
        FROM "ICD10Codes"
        WHERE "IsDeleted" = false
        AND "Code" ~ '^[IJKLMNG]' -- Распространенные разделы
        ORDER BY RANDOM()
        LIMIT 1;
        
        IF icd10_rec."Code" IS NULL THEN
            icd10_code := 'M54.5';
            icd10_description := 'Боль в нижней части спины';
        ELSE
            icd10_code := icd10_rec."Code";
            icd10_description := icd10_rec."Description";
        END IF;
        
        -- Генерируем витальные показатели
        bp_systolic := 110 + (RANDOM() * 40)::INTEGER; -- 110-150
        bp_diastolic := 70 + (RANDOM() * 20)::INTEGER; -- 70-90
        heart_rate := 60 + (RANDOM() * 40)::INTEGER; -- 60-100
        temperature := 36.2 + (RANDOM() * 1.0)::DECIMAL(4,2); -- 36.2-37.2
        respiratory_rate := 16 + (RANDOM() * 4)::INTEGER; -- 16-20
        spo2 := 95 + (RANDOM() * 5)::INTEGER; -- 95-100
        
        -- Выбираем случайный тип документа
        document_type := 1 + (RANDOM() * 6)::INTEGER; -- 1-7
        
        -- Выбираем название документа
        document_title := titles[1 + (RANDOM() * (array_length(titles, 1) - 1))::INTEGER];
        
        -- Генерируем структурированные данные (JSONB)
        structured_data_json := jsonb_build_object(
            'subjective', jsonb_build_object(
                'complaints', complaints[1 + (RANDOM() * (array_length(complaints, 1) - 1))::INTEGER],
                'anamnesis', jsonb_build_object(
                    'morbi', 'Болеет ' || (1 + (RANDOM() * 14)::INTEGER) || ' дней',
                    'vitae', 'Хронические заболевания: ' || CASE 
                        WHEN RANDOM() < 0.3 THEN 'гипертония'
                        WHEN RANDOM() < 0.6 THEN 'ИБС'
                        ELSE 'нет'
                    END
                ),
                'allergies', CASE 
                    WHEN RANDOM() < 0.2 THEN jsonb_build_array('Пенициллин')
                    ELSE jsonb_build_array()
                END
            ),
            'objective', jsonb_build_object(
                'general_state', objective_findings[1 + (RANDOM() * (array_length(objective_findings, 1) - 1))::INTEGER],
                'vital_signs', jsonb_build_object(
                    'bp_sys', bp_systolic,
                    'bp_dia', bp_diastolic,
                    'heart_rate', heart_rate,
                    'temperature', temperature,
                    'respiratory_rate', respiratory_rate,
                    'spo2', spo2
                ),
                'examination', jsonb_build_object(
                    'skin', 'Чистые, обычной окраски',
                    'respiratory_system', 'Дыхание везикулярное, хрипов нет',
                    'cardiovascular_system', 'Тоны сердца ясные, ритмичные',
                    'abdomen', 'Мягкий, безболезненный',
                    'neurological_status', 'Без очаговой симптоматики',
                    'consciousness', 'Ясное'
                )
            ),
            'assessment', jsonb_build_object(
                'diagnoses', jsonb_build_array(
                    jsonb_build_object(
                        'icd10', icd10_code,
                        'description', icd10_description,
                        'type', 'main'
                    )
                )
            ),
            'plan', jsonb_build_object(
                'medications', jsonb_build_array(
                    jsonb_build_object(
                        'drugName', CASE 
                            WHEN RANDOM() < 0.3 THEN 'Аспирин'
                            WHEN RANDOM() < 0.6 THEN 'Парацетамол'
                            ELSE 'Ибупрофен'
                        END,
                        'dose', '100 мг',
                        'frequency', '2 раза в день',
                        'duration', '7 дней'
                    )
                ),
                'procedures', jsonb_build_array('Массаж', 'ЛФК'),
                'recommendations', 'Ограничение физических нагрузок'
            )
        );
        
        -- Генерируем текстовое содержание
        text_content := document_title || E'\n\n' ||
            'Дата осмотра: ' || to_char(examination_date, 'DD.MM.YYYY HH24:MI') || E'\n\n' ||
            'Жалобы: ' || complaints[1 + (RANDOM() * (array_length(complaints, 1) - 1))::INTEGER] || E'\n\n' ||
            'Объективно: ' || objective_findings[1 + (RANDOM() * (array_length(objective_findings, 1) - 1))::INTEGER] || E'\n\n' ||
            'Диагноз: ' || icd10_code || ' - ' || icd10_description || E'\n\n' ||
            'Назначения: симптоматическое лечение, наблюдение.';
        
        new_document_id := gen_random_uuid();
        
        -- Вставляем документ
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
            encounter_rec."Id",
            staff_rec."Id",
            document_title,
            NULL, -- TemplateId (можно заполнить позже)
            document_type,
            icd10_code,
            icd10_description,
            bp_systolic,
            bp_diastolic,
            heart_rate,
            temperature,
            respiratory_rate,
            spo2,
            examination_date,
            structured_data_json::jsonb,
            text_content,
            CASE WHEN RANDOM() < 0.3 THEN true ELSE false END, -- 30% подписаны
            CASE WHEN RANDOM() < 0.3 THEN examination_date + INTERVAL '1 hour' ELSE NULL END,
            CASE WHEN RANDOM() < 0.3 THEN staff_rec."Id" ELSE NULL END,
            1, -- VersionNumber
            true, -- IsCurrentVersion
            staff_rec."Id",
            examination_date,
            false, -- IsDeleted
            gen_random_bytes(8)
        );
        
        document_count := document_count + 1;
        
        -- Каждые 10 документов выводим прогресс
        IF document_count % 10 = 0 THEN
            RAISE NOTICE 'Создано документов: %', document_count;
        END IF;
    END LOOP;
    
    -- Если не хватило Encounters, создаем дополнительные документы для существующих
    IF document_count < target_count THEN
        FOR encounter_rec IN 
            SELECT e."Id", e."PatientId", e."StaffId", e."StartTime"
            FROM clinical."Encounters" e
            WHERE e."IsDeleted" = false
            ORDER BY RANDOM()
            LIMIT (target_count - document_count)
        LOOP
            -- Повторяем логику создания документа (код выше)
            -- ... (можно вынести в функцию, но для простоты дублируем)
            
            SELECT * INTO staff_rec 
            FROM "Staff" 
            WHERE "IsDeleted" = false 
            AND "IsActive" = true 
            AND ("Position" LIKE '%Врач%' OR "Position" LIKE '%Специалист%')
            ORDER BY RANDOM() 
            LIMIT 1;
            
            IF staff_rec."Id" IS NULL THEN
                CONTINUE;
            END IF;
            
            random_days := (RANDOM() * 5)::INTEGER - 2;
            random_hours := (RANDOM() * 8)::INTEGER;
            examination_date := encounter_rec."StartTime" + (random_days || ' days')::INTERVAL + (random_hours || ' hours')::INTERVAL;
            
            SELECT "Code", "Description" INTO icd10_rec
            FROM "ICD10Codes"
            WHERE "IsDeleted" = false
            AND "Code" ~ '^[IJKLMNG]'
            ORDER BY RANDOM()
            LIMIT 1;
            
            IF icd10_rec."Code" IS NULL THEN
                icd10_code := 'M54.5';
                icd10_description := 'Боль в нижней части спины';
            ELSE
                icd10_code := icd10_rec."Code";
                icd10_description := icd10_rec."Description";
            END IF;
            
            bp_systolic := 110 + (RANDOM() * 40)::INTEGER;
            bp_diastolic := 70 + (RANDOM() * 20)::INTEGER;
            heart_rate := 60 + (RANDOM() * 40)::INTEGER;
            temperature := 36.2 + (RANDOM() * 1.0)::DECIMAL(4,2);
            respiratory_rate := 16 + (RANDOM() * 4)::INTEGER;
            spo2 := 95 + (RANDOM() * 5)::INTEGER;
            
            document_type := 1 + (RANDOM() * 6)::INTEGER;
            document_title := titles[1 + (RANDOM() * (array_length(titles, 1) - 1))::INTEGER];
            
            structured_data_json := jsonb_build_object(
                'subjective', jsonb_build_object(
                    'complaints', complaints[1 + (RANDOM() * (array_length(complaints, 1) - 1))::INTEGER],
                    'anamnesis', jsonb_build_object(
                        'morbi', 'Болеет ' || (1 + (RANDOM() * 14)::INTEGER) || ' дней',
                        'vitae', 'Хронические заболевания: нет'
                    )
                ),
                'objective', jsonb_build_object(
                    'general_state', objective_findings[1 + (RANDOM() * (array_length(objective_findings, 1) - 1))::INTEGER],
                    'vital_signs', jsonb_build_object(
                        'bp_sys', bp_systolic,
                        'bp_dia', bp_diastolic,
                        'heart_rate', heart_rate,
                        'temperature', temperature,
                        'respiratory_rate', respiratory_rate,
                        'spo2', spo2
                    )
                ),
                'assessment', jsonb_build_object(
                    'diagnoses', jsonb_build_array(
                        jsonb_build_object(
                            'icd10', icd10_code,
                            'description', icd10_description,
                            'type', 'main'
                        )
                    )
                ),
                'plan', jsonb_build_object(
                    'medications', jsonb_build_array(),
                    'procedures', jsonb_build_array(),
                    'recommendations', 'Наблюдение'
                )
            );
            
            text_content := document_title || E'\n\n' ||
                'Дата осмотра: ' || to_char(examination_date, 'DD.MM.YYYY HH24:MI') || E'\n\n' ||
                'Диагноз: ' || icd10_code || ' - ' || icd10_description;
            
            new_document_id := gen_random_uuid();
            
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
                "VersionNumber",
                "IsCurrentVersion",
                "CreatedByStaffId",
                "CreatedAt",
                "IsDeleted",
                "RowVersion"
            ) VALUES (
                new_document_id,
                encounter_rec."Id",
                staff_rec."Id",
                document_title,
                NULL,
                document_type,
                icd10_code,
                icd10_description,
                bp_systolic,
                bp_diastolic,
                heart_rate,
                temperature,
                respiratory_rate,
                spo2,
                examination_date,
                structured_data_json::jsonb,
                text_content,
                false,
                1,
                true,
                staff_rec."Id",
                examination_date,
                false,
                gen_random_bytes(8)
            );
            
            document_count := document_count + 1;
        END LOOP;
    END IF;
    
    RAISE NOTICE 'Создание тестовых документов завершено. Всего создано: %', document_count;
END $$;

-- Проверка результата
SELECT 
    COUNT(*) as total_documents,
    COUNT(DISTINCT "EncounterId") as unique_encounters,
    COUNT(DISTINCT "StaffId") as unique_staff,
    COUNT(CASE WHEN "IsSigned" = true THEN 1 END) as signed_documents,
    COUNT(CASE WHEN "DocumentType" = 1 THEN 1 END) as examination_protocols,
    COUNT(CASE WHEN "DocumentType" = 2 THEN 1 END) as daily_notes,
    COUNT(CASE WHEN "DocumentType" = 3 THEN 1 END) as discharge_summaries,
    COUNT(CASE WHEN "DocumentType" = 4 THEN 1 END) as consultation_notes
FROM clinical."ClinicalDocuments"
WHERE "IsDeleted" = false;

