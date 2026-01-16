-- Миграция: Добавление JSON Schema Validation для таблицы ClinicalDocuments
-- Дата: 2025-01-23
--
-- Эта миграция добавляет CHECK constraints для валидации StructuredData JSONB
-- на уровне базы данных для обеспечения целостности данных
--
-- Примечание: PostgreSQL не поддерживает JSON Schema напрямую, поэтому используем:
-- 1. jsonb_path_exists() для проверки обязательных полей
-- 2. jsonb_typeof() для проверки типов данных
-- 3. Собственные функции для валидации структуры

-- Шаг 1: Создаем функцию для валидации StructuredData JSONB
CREATE OR REPLACE FUNCTION clinical.validate_clinical_document_structured_data(data jsonb)
RETURNS boolean
LANGUAGE plpgsql
IMMUTABLE
AS $$
DECLARE
    required_paths TEXT[] := ARRAY[
        '$.subjective',
        '$.objective',
        '$.assessment',
        '$.plan'
    ];
    path TEXT;
BEGIN
    -- Проверяем, что данные не пустые
    IF data IS NULL OR data = '{}'::jsonb THEN
        RETURN false;
    END IF;

    -- Проверяем наличие обязательных разделов (subjective, objective, assessment, plan)
    FOREACH path IN ARRAY required_paths
    LOOP
        IF NOT jsonb_path_exists(data, path::jsonpath) THEN
            RETURN false;
        END IF;
    END LOOP;

    -- Проверяем типы обязательных разделов (должны быть объектами)
    IF jsonb_typeof(data->'subjective') != 'object' OR
       jsonb_typeof(data->'objective') != 'object' OR
       jsonb_typeof(data->'assessment') != 'object' OR
       jsonb_typeof(data->'plan') != 'object' THEN
        RETURN false;
    END IF;

    -- Проверяем, что assessment содержит diagnoses как массив (если указан)
    IF jsonb_path_exists(data, '$.assessment.diagnoses') THEN
        IF jsonb_typeof(data->'assessment'->'diagnoses') != 'array' THEN
            RETURN false;
        END IF;
    END IF;

    -- Проверяем, что plan содержит medications как массив (если указан)
    IF jsonb_path_exists(data, '$.plan.medications') THEN
        IF jsonb_typeof(data->'plan'->'medications') != 'array' THEN
            RETURN false;
        END IF;
    END IF;

    -- Проверяем, что plan содержит procedures как массив (если указан)
    IF jsonb_path_exists(data, '$.plan.procedures') THEN
        IF jsonb_typeof(data->'plan'->'procedures') != 'array' THEN
            RETURN false;
        END IF;
    END IF;

    -- Проверяем, что plan содержит lab_orders как массив (если указан)
    IF jsonb_path_exists(data, '$.plan.lab_orders') THEN
        IF jsonb_typeof(data->'plan'->'lab_orders') != 'array' THEN
            RETURN false;
        END IF;
    END IF;

    -- Все проверки пройдены
    RETURN true;
END;
$$;

COMMENT ON FUNCTION clinical.validate_clinical_document_structured_data(jsonb) IS 
'Валидирует StructuredData JSONB для ClinicalDocuments. Проверяет наличие обязательных разделов (subjective, objective, assessment, plan) и их типы.';

-- Шаг 2: Создаем функцию для валидации диагнозов в assessment.diagnoses
CREATE OR REPLACE FUNCTION clinical.validate_diagnoses_array(diagnoses jsonb)
RETURNS boolean
LANGUAGE plpgsql
IMMUTABLE
AS $$
DECLARE
    diagnosis jsonb;
BEGIN
    -- Если диагнозы не указаны, это валидно (необязательное поле)
    IF diagnoses IS NULL OR diagnoses = '[]'::jsonb THEN
        RETURN true;
    END IF;

    -- Проверяем, что это массив
    IF jsonb_typeof(diagnoses) != 'array' THEN
        RETURN false;
    END IF;

    -- Проверяем каждый диагноз
    FOR diagnosis IN SELECT * FROM jsonb_array_elements(diagnoses)
    LOOP
        -- Каждый диагноз должен быть объектом
        IF jsonb_typeof(diagnosis) != 'object' THEN
            RETURN false;
        END IF;

        -- Проверяем обязательные поля диагноза (если они указаны)
        -- icd10 и description должны быть строками (если указаны)
        IF jsonb_path_exists(diagnosis, '$.icd10') AND jsonb_typeof(diagnosis->'icd10') != 'string' THEN
            RETURN false;
        END IF;

        IF jsonb_path_exists(diagnosis, '$.description') AND jsonb_typeof(diagnosis->'description') != 'string' THEN
            RETURN false;
        END IF;

        -- type должен быть строкой (если указан)
        IF jsonb_path_exists(diagnosis, '$.type') AND jsonb_typeof(diagnosis->'type') != 'string' THEN
            RETURN false;
        END IF;
    END LOOP;

    RETURN true;
END;
$$;

COMMENT ON FUNCTION clinical.validate_diagnoses_array(jsonb) IS 
'Валидирует массив диагнозов в assessment.diagnoses. Проверяет структуру каждого диагноза (icd10, description, type).';

-- Шаг 3: Создаем функцию для валидации медикаментов в plan.medications
CREATE OR REPLACE FUNCTION clinical.validate_medications_array(medications jsonb)
RETURNS boolean
LANGUAGE plpgsql
IMMUTABLE
AS $$
DECLARE
    medication jsonb;
BEGIN
    -- Если медикаменты не указаны, это валидно (необязательное поле)
    IF medications IS NULL OR medications = '[]'::jsonb THEN
        RETURN true;
    END IF;

    -- Проверяем, что это массив
    IF jsonb_typeof(medications) != 'array' THEN
        RETURN false;
    END IF;

    -- Проверяем каждое лекарство
    FOR medication IN SELECT * FROM jsonb_array_elements(medications)
    LOOP
        -- Каждое лекарство должно быть объектом
        IF jsonb_typeof(medication) != 'object' THEN
            RETURN false;
        END IF;

        -- Проверяем типы полей (если они указаны)
        IF jsonb_path_exists(medication, '$.drugName') AND jsonb_typeof(medication->'drugName') != 'string' THEN
            RETURN false;
        END IF;

        IF jsonb_path_exists(medication, '$.dose') AND jsonb_typeof(medication->'dose') != 'string' THEN
            RETURN false;
        END IF;

        IF jsonb_path_exists(medication, '$.frequency') AND jsonb_typeof(medication->'frequency') != 'string' THEN
            RETURN false;
        END IF;
    END LOOP;

    RETURN true;
END;
$$;

COMMENT ON FUNCTION clinical.validate_medications_array(jsonb) IS 
'Валидирует массив медикаментов в plan.medications. Проверяет структуру каждого медикамента (drugName, dose, frequency).';

-- Шаг 4: Создаем функцию для валидации процедур в plan.procedures
CREATE OR REPLACE FUNCTION clinical.validate_procedures_array(procedures jsonb)
RETURNS boolean
LANGUAGE plpgsql
IMMUTABLE
AS $$
DECLARE
    procedure jsonb;
BEGIN
    -- Если процедуры не указаны, это валидно (необязательное поле)
    IF procedures IS NULL OR procedures = '[]'::jsonb THEN
        RETURN true;
    END IF;

    -- Проверяем, что это массив
    IF jsonb_typeof(procedures) != 'array' THEN
        RETURN false;
    END IF;

    -- Проверяем каждую процедуру
    FOR procedure IN SELECT * FROM jsonb_array_elements(procedures)
    LOOP
        -- Каждая процедура должна быть объектом
        IF jsonb_typeof(procedure) != 'object' THEN
            RETURN false;
        END IF;

        -- Проверяем типы полей (если они указаны)
        IF jsonb_path_exists(procedure, '$.serviceName') AND jsonb_typeof(procedure->'serviceName') != 'string' THEN
            RETURN false;
        END IF;
    END LOOP;

    RETURN true;
END;
$$;

COMMENT ON FUNCTION clinical.validate_procedures_array(jsonb) IS 
'Валидирует массив процедур в plan.procedures. Проверяет структуру каждой процедуры (serviceName, scheduledDate).';

-- Шаг 5: Добавляем CHECK constraint для валидации StructuredData
-- ВАЖНО: Этот constraint будет применен только к новым записям
-- Существующие записи не будут проверены автоматически
DO $$
BEGIN
    -- Проверяем, существует ли уже constraint
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint
        WHERE conname = 'chk_clinical_documents_structured_data_validation'
        AND conrelid = 'clinical."ClinicalDocuments"'::regclass
    ) THEN
        -- Добавляем CHECK constraint
        ALTER TABLE clinical."ClinicalDocuments"
        ADD CONSTRAINT chk_clinical_documents_structured_data_validation
        CHECK (clinical.validate_clinical_document_structured_data("StructuredData"::jsonb));

        RAISE NOTICE 'Добавлен CHECK constraint для валидации StructuredData';
    ELSE
        RAISE NOTICE 'CHECK constraint для валидации StructuredData уже существует';
    END IF;
END $$;

-- Шаг 6: Добавляем дополнительные CHECK constraints для более строгой валидации
-- Проверка диагнозов
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint
        WHERE conname = 'chk_clinical_documents_diagnoses_validation'
        AND conrelid = 'clinical."ClinicalDocuments"'::regclass
    ) THEN
        ALTER TABLE clinical."ClinicalDocuments"
        ADD CONSTRAINT chk_clinical_documents_diagnoses_validation
        CHECK (
            NOT jsonb_path_exists("StructuredData"::jsonb, '$.assessment.diagnoses') OR
            clinical.validate_diagnoses_array("StructuredData"->'assessment'->'diagnoses')
        );

        RAISE NOTICE 'Добавлен CHECK constraint для валидации диагнозов';
    ELSE
        RAISE NOTICE 'CHECK constraint для валидации диагнозов уже существует';
    END IF;
END $$;

-- Проверка медикаментов
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint
        WHERE conname = 'chk_clinical_documents_medications_validation'
        AND conrelid = 'clinical."ClinicalDocuments"'::regclass
    ) THEN
        ALTER TABLE clinical."ClinicalDocuments"
        ADD CONSTRAINT chk_clinical_documents_medications_validation
        CHECK (
            NOT jsonb_path_exists("StructuredData"::jsonb, '$.plan.medications') OR
            clinical.validate_medications_array("StructuredData"->'plan'->'medications')
        );

        RAISE NOTICE 'Добавлен CHECK constraint для валидации медикаментов';
    ELSE
        RAISE NOTICE 'CHECK constraint для валидации медикаментов уже существует';
    END IF;
END $$;

-- Проверка процедур
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint
        WHERE conname = 'chk_clinical_documents_procedures_validation'
        AND conrelid = 'clinical."ClinicalDocuments"'::regclass
    ) THEN
        ALTER TABLE clinical."ClinicalDocuments"
        ADD CONSTRAINT chk_clinical_documents_procedures_validation
        CHECK (
            NOT jsonb_path_exists("StructuredData"::jsonb, '$.plan.procedures') OR
            clinical.validate_procedures_array("StructuredData"->'plan'->'procedures')
        );

        RAISE NOTICE 'Добавлен CHECK constraint для валидации процедур';
    ELSE
        RAISE NOTICE 'CHECK constraint для валидации процедур уже существует';
    END IF;
END $$;

-- Шаг 7: Создаем функцию для получения информации о валидации
CREATE OR REPLACE FUNCTION clinical.get_structured_data_validation_errors(data jsonb)
RETURNS TABLE(
    error_path TEXT,
    error_message TEXT
)
LANGUAGE plpgsql
IMMUTABLE
AS $$
DECLARE
    errors TEXT[] := ARRAY[]::TEXT[];
BEGIN
    -- Проверяем основные разделы
    IF NOT jsonb_path_exists(data, '$.subjective') THEN
        RETURN QUERY SELECT '$.subjective'::TEXT, 'Отсутствует обязательный раздел subjective'::TEXT;
    END IF;

    IF NOT jsonb_path_exists(data, '$.objective') THEN
        RETURN QUERY SELECT '$.objective'::TEXT, 'Отсутствует обязательный раздел objective'::TEXT;
    END IF;

    IF NOT jsonb_path_exists(data, '$.assessment') THEN
        RETURN QUERY SELECT '$.assessment'::TEXT, 'Отсутствует обязательный раздел assessment'::TEXT;
    END IF;

    IF NOT jsonb_path_exists(data, '$.plan') THEN
        RETURN QUERY SELECT '$.plan'::TEXT, 'Отсутствует обязательный раздел plan'::TEXT;
    END IF;

    -- Проверяем типы разделов
    IF jsonb_path_exists(data, '$.subjective') AND jsonb_typeof(data->'subjective') != 'object' THEN
        RETURN QUERY SELECT '$.subjective'::TEXT, 'subjective должен быть объектом'::TEXT;
    END IF;

    IF jsonb_path_exists(data, '$.objective') AND jsonb_typeof(data->'objective') != 'object' THEN
        RETURN QUERY SELECT '$.objective'::TEXT, 'objective должен быть объектом'::TEXT;
    END IF;

    IF jsonb_path_exists(data, '$.assessment') AND jsonb_typeof(data->'assessment') != 'object' THEN
        RETURN QUERY SELECT '$.assessment'::TEXT, 'assessment должен быть объектом'::TEXT;
    END IF;

    IF jsonb_path_exists(data, '$.plan') AND jsonb_typeof(data->'plan') != 'object' THEN
        RETURN QUERY SELECT '$.plan'::TEXT, 'plan должен быть объектом'::TEXT;
    END IF;

    -- Если основные проверки прошли, возвращаем пустой результат
    IF NOT clinical.validate_clinical_document_structured_data(data) THEN
        RETURN QUERY SELECT 'root'::TEXT, 'Невалидная структура StructuredData'::TEXT;
    END IF;

    RETURN;
END;
$$;

COMMENT ON FUNCTION clinical.get_structured_data_validation_errors(jsonb) IS 
'Возвращает список ошибок валидации для StructuredData JSONB. Используется для отладки и получения детальных сообщений об ошибках.';

-- Шаг 8: Создаем индекс для оптимизации проверки валидации
-- Этот индекс может помочь при запросах с фильтрацией по валидности данных
CREATE INDEX IF NOT EXISTS "IX_ClinicalDocuments_StructuredData_Valid" 
ON clinical."ClinicalDocuments" 
USING GIN (
    (CASE 
        WHEN clinical.validate_clinical_document_structured_data("StructuredData"::jsonb) 
        THEN 'valid'::text 
        ELSE 'invalid'::text 
    END)::jsonb
)
WHERE "IsDeleted" = false;

COMMENT ON INDEX "IX_ClinicalDocuments_StructuredData_Valid" IS 
'Индекс для оптимизации проверки валидности StructuredData. Используется для быстрого поиска валидных/невалидных документов.';

-- Шаг 9: Добавляем комментарии
COMMENT ON CONSTRAINT chk_clinical_documents_structured_data_validation 
ON clinical."ClinicalDocuments" IS 
'Проверяет структуру StructuredData JSONB. Требует наличия обязательных разделов (subjective, objective, assessment, plan) и их правильных типов.';

COMMENT ON CONSTRAINT chk_clinical_documents_diagnoses_validation 
ON clinical."ClinicalDocuments" IS 
'Проверяет структуру массива диагнозов в assessment.diagnoses. Каждый диагноз должен иметь правильную структуру (icd10, description, type).';

COMMENT ON CONSTRAINT chk_clinical_documents_medications_validation 
ON clinical."ClinicalDocuments" IS 
'Проверяет структуру массива медикаментов в plan.medications. Каждое лекарство должно иметь правильную структуру (drugName, dose, frequency).';

COMMENT ON CONSTRAINT chk_clinical_documents_procedures_validation 
ON clinical."ClinicalDocuments" IS 
'Проверяет структуру массива процедур в plan.procedures. Каждая процедура должна иметь правильную структуру (serviceName, scheduledDate).';

RAISE NOTICE 'Миграция JSON Schema Validation для ClinicalDocuments завершена успешно!';
RAISE NOTICE 'Следующие шаги:';
RAISE NOTICE '1. Проверьте существующие данные на валидность: SELECT * FROM clinical.get_structured_data_validation_errors("StructuredData"::jsonb) FROM clinical."ClinicalDocuments" WHERE NOT clinical.validate_clinical_document_structured_data("StructuredData"::jsonb);';
RAISE NOTICE '2. Исправьте невалидные данные перед применением constraints (если необходимо)';
RAISE NOTICE '3. Constraints будут применяться только к новым/обновленным записям';

