-- Миграция: Партиционирование таблицы ClinicalDocuments по годам (ExaminationDate)
-- Дата: 2025-01-23
-- 
-- Эта миграция создает партиции для таблицы ClinicalDocuments по годам для оптимизации:
-- - Быстрый поиск по датам
-- - Эффективное удаление старых данных
-- - Улучшенная производительность запросов по времени
--
-- ВАЖНО: Эта миграция должна быть выполнена в транзакции и может занять время при большом объеме данных

-- Шаг 1: Проверяем, существует ли уже партиционированная таблица
DO $$
DECLARE
    partition_exists BOOLEAN;
    current_year INTEGER;
    year_start DATE;
    year_end DATE;
    partition_name TEXT;
    sql_command TEXT;
BEGIN
    -- Проверяем, существует ли уже партиционированная таблица
    SELECT EXISTS (
        SELECT 1 FROM pg_tables 
        WHERE schemaname = 'clinical' 
        AND tablename = 'ClinicalDocuments_Partitioned'
    ) INTO partition_exists;

    -- Если партиционированная таблица уже существует, пропускаем создание
    IF partition_exists THEN
        RAISE NOTICE 'Партиционированная таблица ClinicalDocuments_Partitioned уже существует. Пропускаем создание.';
        RETURN;
    END IF;

    RAISE NOTICE 'Начало создания партиций для ClinicalDocuments...';

    -- Шаг 2: Создаем новую партиционированную таблицу с той же структурой
    CREATE TABLE IF NOT EXISTS clinical."ClinicalDocuments_Partitioned" (
        LIKE clinical."ClinicalDocuments" INCLUDING ALL
    ) PARTITION BY RANGE ("ExaminationDate");

    RAISE NOTICE 'Создана партиционированная таблица ClinicalDocuments_Partitioned';

    -- Шаг 3: Создаем партиции для каждого года (с 2020 по текущий год + 1)
    current_year := EXTRACT(YEAR FROM CURRENT_DATE);

    -- Создаем партиции для каждого года
    FOR year_counter IN 2020..(current_year + 1) LOOP
        year_start := MAKE_DATE(year_counter, 1, 1);
        year_end := MAKE_DATE(year_counter + 1, 1, 1);
        partition_name := 'ClinicalDocuments_' || year_counter;

        -- Создаем партицию для текущего года
        sql_command := format(
            'CREATE TABLE IF NOT EXISTS clinical."%s" PARTITION OF clinical."ClinicalDocuments_Partitioned"
            FOR VALUES FROM (%L) TO (%L)',
            partition_name,
            year_start,
            year_end
        );

        EXECUTE sql_command;

        RAISE NOTICE 'Создана партиция: % (с % по %)', partition_name, year_start, year_end;

        -- Создаем индексы для партиции (копируем структуру индексов из основной таблицы)
        -- Индексы будут автоматически наследоваться, но мы можем создать локальные для оптимизации
        -- Примечание: Индексы на партициях создаются автоматически при создании индексов на партиционированной таблице
        
    END LOOP;

    -- Шаг 4: Создаем дефолтную партицию для будущих дат (после текущего года + 1)
    partition_name := 'ClinicalDocuments_Future';
    year_start := MAKE_DATE(current_year + 2, 1, 1);
    
    sql_command := format(
        'CREATE TABLE IF NOT EXISTS clinical."%s" PARTITION OF clinical."ClinicalDocuments_Partitioned"
        FOR VALUES FROM (%L) TO (MAXVALUE)',
        partition_name,
        year_start
    );

    EXECUTE sql_command;

    RAISE NOTICE 'Создана дефолтная партиция для будущих дат: %', partition_name;

    -- Шаг 5: Создаем партицию для старых дат (до 2020 года)
    partition_name := 'ClinicalDocuments_Before2020';
    year_start := MAKE_DATE(2020, 1, 1);
    
    sql_command := format(
        'CREATE TABLE IF NOT EXISTS clinical."%s" PARTITION OF clinical."ClinicalDocuments_Partitioned"
        FOR VALUES FROM (MINVALUE) TO (%L)',
        partition_name,
        year_start
    );

    EXECUTE sql_command;

    RAISE NOTICE 'Создана партиция для старых дат: %', partition_name;

    RAISE NOTICE 'Партиционирование завершено успешно!';
END $$;

-- Шаг 6: Копируем данные из старой таблицы в партиционированную (если данные есть)
-- ВАЖНО: Это может занять много времени при большом объеме данных
DO $$
DECLARE
    row_count BIGINT;
    start_time TIMESTAMP;
    end_time TIMESTAMP;
BEGIN
    -- Проверяем, есть ли данные в старой таблице
    SELECT COUNT(*) INTO row_count FROM clinical."ClinicalDocuments";
    
    IF row_count > 0 THEN
        RAISE NOTICE 'Найдено % записей для миграции в партиции. Начинаем копирование...', row_count;
        start_time := clock_timestamp();

        -- Копируем данные
        INSERT INTO clinical."ClinicalDocuments_Partitioned"
        SELECT * FROM clinical."ClinicalDocuments";

        end_time := clock_timestamp();
        RAISE NOTICE 'Копирование завершено. Миграция заняла: %', end_time - start_time;
        RAISE NOTICE 'Мигрировано % записей', row_count;
    ELSE
        RAISE NOTICE 'Данные в таблице ClinicalDocuments отсутствуют. Пропускаем копирование.';
    END IF;
END $$;

-- Шаг 7: Создаем индексы на партиционированной таблице (они автоматически создадутся на всех партициях)
-- Индексы будут наследоваться всеми партициями

-- Индекс по EncounterId
CREATE INDEX IF NOT EXISTS "IX_ClinicalDocuments_Partitioned_EncounterId" 
    ON clinical."ClinicalDocuments_Partitioned"("EncounterId");

-- Индекс по StaffId
CREATE INDEX IF NOT EXISTS "IX_ClinicalDocuments_Partitioned_StaffId" 
    ON clinical."ClinicalDocuments_Partitioned"("StaffId");

-- Индекс по ExaminationDate (для оптимизации запросов по датам)
CREATE INDEX IF NOT EXISTS "IX_ClinicalDocuments_Partitioned_ExaminationDate" 
    ON clinical."ClinicalDocuments_Partitioned"("ExaminationDate" DESC);

-- Индекс по PrimaryDiagnosisICD10
CREATE INDEX IF NOT EXISTS "IX_ClinicalDocuments_Partitioned_PrimaryDiagnosisICD10" 
    ON clinical."ClinicalDocuments_Partitioned"("PrimaryDiagnosisICD10") 
    WHERE "PrimaryDiagnosisICD10" IS NOT NULL;

-- Составной индекс по ExaminationDate и PrimaryDiagnosisICD10
CREATE INDEX IF NOT EXISTS "IX_ClinicalDocuments_Partitioned_ExaminationDate_Diagnosis" 
    ON clinical."ClinicalDocuments_Partitioned"("ExaminationDate" DESC, "PrimaryDiagnosisICD10") 
    WHERE "PrimaryDiagnosisICD10" IS NOT NULL;

-- Индекс по витальным показателям
CREATE INDEX IF NOT EXISTS "IX_ClinicalDocuments_Partitioned_VitalSigns" 
    ON clinical."ClinicalDocuments_Partitioned"("BloodPressureSystolic", "HeartRate", "Temperature") 
    WHERE "BloodPressureSystolic" IS NOT NULL;

-- Индекс по статусу подписания
CREATE INDEX IF NOT EXISTS "IX_ClinicalDocuments_Partitioned_IsSigned" 
    ON clinical."ClinicalDocuments_Partitioned"("IsSigned");

-- Индекс по текущим версиям
CREATE INDEX IF NOT EXISTS "IX_ClinicalDocuments_Partitioned_CurrentVersion_Encounter" 
    ON clinical."ClinicalDocuments_Partitioned"("IsCurrentVersion", "EncounterId") 
    WHERE "IsCurrentVersion" = true;

-- GIN индекс для JSONB (StructuredData)
CREATE INDEX IF NOT EXISTS "IX_ClinicalDocuments_Partitioned_StructuredData_gin" 
    ON clinical."ClinicalDocuments_Partitioned" USING GIN ("StructuredData" jsonb_path_ops);

-- Шаг 8: Комментарии для партиций
COMMENT ON TABLE clinical."ClinicalDocuments_Partitioned" IS 'Партиционированная таблица клинических документов по годам (ExaminationDate) для оптимизации запросов по времени';
COMMENT ON TABLE clinical."ClinicalDocuments_Before2020" IS 'Партиция для документов до 2020 года';
COMMENT ON TABLE clinical."ClinicalDocuments_Future" IS 'Партиция для будущих документов (после текущего года + 1)';

-- Шаг 9: Функция для автоматического создания партиций на следующий год (можно вызвать ежегодно)
CREATE OR REPLACE FUNCTION clinical.create_clinical_documents_partition_for_year(target_year INTEGER)
RETURNS VOID
LANGUAGE plpgsql
AS $$
DECLARE
    partition_name TEXT;
    year_start DATE;
    year_end DATE;
    sql_command TEXT;
BEGIN
    partition_name := 'ClinicalDocuments_' || target_year;
    year_start := MAKE_DATE(target_year, 1, 1);
    year_end := MAKE_DATE(target_year + 1, 1, 1);

    -- Проверяем, существует ли уже партиция
    IF EXISTS (
        SELECT 1 FROM pg_tables 
        WHERE schemaname = 'clinical' 
        AND tablename = partition_name
    ) THEN
        RAISE NOTICE 'Партиция % уже существует. Пропускаем создание.', partition_name;
        RETURN;
    END IF;

    -- Создаем партицию
    sql_command := format(
        'CREATE TABLE IF NOT EXISTS clinical."%s" PARTITION OF clinical."ClinicalDocuments_Partitioned"
        FOR VALUES FROM (%L) TO (%L)',
        partition_name,
        year_start,
        year_end
    );

    EXECUTE sql_command;

    RAISE NOTICE 'Создана партиция: % (с % по %)', partition_name, year_start, year_end;
END;
$$;

COMMENT ON FUNCTION clinical.create_clinical_documents_partition_for_year(INTEGER) IS 
'Создает партицию для ClinicalDocuments на указанный год. Вызывать ежегодно для создания новых партиций.';

-- Шаг 10: Создаем функцию для автоматического управления партициями (опционально)
-- Эта функция может быть вызвана периодически (например, через cron) для создания партиций на будущие годы
CREATE OR REPLACE FUNCTION clinical.ensure_clinical_documents_partitions_for_next_years(years_ahead INTEGER DEFAULT 2)
RETURNS VOID
LANGUAGE plpgsql
AS $$
DECLARE
    current_year INTEGER;
    target_year INTEGER;
BEGIN
    current_year := EXTRACT(YEAR FROM CURRENT_DATE);

    FOR i IN 0..years_ahead LOOP
        target_year := current_year + i;
        
        -- Пытаемся создать партицию для каждого года
        BEGIN
            PERFORM clinical.create_clinical_documents_partition_for_year(target_year);
        EXCEPTION
            WHEN OTHERS THEN
                RAISE NOTICE 'Ошибка при создании партиции для года %: %', target_year, SQLERRM;
        END;
    END LOOP;

    RAISE NOTICE 'Проверка партиций завершена. Партиции созданы для % лет вперед от текущего года.', years_ahead;
END;
$$;

COMMENT ON FUNCTION clinical.ensure_clinical_documents_partitions_for_next_years(INTEGER) IS 
'Создает партиции для ClinicalDocuments на указанное количество лет вперед. Рекомендуется вызывать ежегодно.';

-- Пример использования:
-- SELECT clinical.ensure_clinical_documents_partitions_for_next_years(2);

-- Шаг 11: Создаем функцию для переноса данных из старой таблицы в партиционированную
-- Эта функция может быть вызвана для безопасной миграции данных
CREATE OR REPLACE FUNCTION clinical.migrate_clinical_documents_to_partitioned(
    batch_size INTEGER DEFAULT 1000,
    max_batches INTEGER DEFAULT 100
)
RETURNS TABLE(
    batch_number INTEGER,
    rows_migrated BIGINT,
    total_migrated BIGINT,
    elapsed_time INTERVAL
)
LANGUAGE plpgsql
AS $$
DECLARE
    batch_num INTEGER := 0;
    rows_in_batch BIGINT;
    total_rows BIGINT := 0;
    start_time TIMESTAMP;
    end_time TIMESTAMP;
    batch_start_time TIMESTAMP;
    batch_end_time TIMESTAMP;
BEGIN
    RAISE NOTICE 'Начало миграции данных в партиционированную таблицу...';

    WHILE batch_num < max_batches LOOP
        batch_start_time := clock_timestamp();

        -- Копируем пакет данных
        WITH batch AS (
            SELECT * FROM clinical."ClinicalDocuments"
            WHERE "Id" NOT IN (SELECT "Id" FROM clinical."ClinicalDocuments_Partitioned")
            LIMIT batch_size
        )
        INSERT INTO clinical."ClinicalDocuments_Partitioned"
        SELECT * FROM batch
        ON CONFLICT ("Id") DO NOTHING;

        GET DIAGNOSTICS rows_in_batch = ROW_COUNT;
        batch_end_time := clock_timestamp();

        total_rows := total_rows + rows_in_batch;
        batch_num := batch_num + 1;

        -- Возвращаем информацию о пакете
        RETURN QUERY SELECT 
            batch_num,
            rows_in_batch,
            total_rows,
            batch_end_time - batch_start_time;

        -- Если пакет пустой, значит все данные мигрированы
        IF rows_in_batch = 0 THEN
            EXIT;
        END IF;

        -- Небольшая задержка между пакетами для снижения нагрузки на БД
        PERFORM pg_sleep(0.1);
    END LOOP;

    RAISE NOTICE 'Миграция завершена. Всего мигрировано % записей за % пакетов.', total_rows, batch_num;
END;
$$;

COMMENT ON FUNCTION clinical.migrate_clinical_documents_to_partitioned(INTEGER, INTEGER) IS 
'Безопасно мигрирует данные из ClinicalDocuments в ClinicalDocuments_Partitioned пакетами. Возвращает прогресс миграции.';

-- Пример использования:
-- SELECT * FROM clinical.migrate_clinical_documents_to_partitioned(1000, 100);

-- Завершаем миграцию
DO $$
BEGIN
    RAISE NOTICE 'Миграция партиционирования ClinicalDocuments завершена успешно!';
    RAISE NOTICE 'Следующие шаги:';
    RAISE NOTICE '1. Проверьте, что данные скопированы корректно: SELECT COUNT(*) FROM clinical."ClinicalDocuments_Partitioned";';
    RAISE NOTICE '2. После проверки переименуйте таблицы (см. следующий скрипт MigrateDataToPartitionedTable.sql)';
    RAISE NOTICE '3. Обновите внешние ключи и зависимости';
END $$;

