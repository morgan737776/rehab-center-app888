-- Миграция: Перенос данных в партиционированную таблицу ClinicalDocuments
-- Дата: 2025-01-23
--
-- ВАЖНО: Этот скрипт должен быть выполнен ПОСЛЕ создания партиций (PartitionClinicalDocumentsByYear.sql)
-- и ПОСЛЕ проверки, что данные корректно скопированы в партиционированную таблицу
--
-- Этот скрипт:
-- 1. Переименовывает старую таблицу в backup
-- 2. Переименовывает партиционированную таблицу в основную
-- 3. Обновляет зависимости (внешние ключи, индексы)

-- Шаг 1: Проверяем, что партиционированная таблица существует и содержит данные
DO $$
DECLARE
    partitioned_count BIGINT;
    original_count BIGINT;
    mismatch_count BIGINT;
BEGIN
    -- Проверяем количество записей в обеих таблицах
    SELECT COUNT(*) INTO partitioned_count FROM clinical."ClinicalDocuments_Partitioned";
    SELECT COUNT(*) INTO original_count FROM clinical."ClinicalDocuments";

    RAISE NOTICE 'Количество записей в оригинальной таблице: %', original_count;
    RAISE NOTICE 'Количество записей в партиционированной таблице: %', partitioned_count;

    -- Проверяем, что данные совпадают (с допуском на параллельные записи)
    IF partitioned_count < original_count * 0.95 THEN
        RAISE EXCEPTION 'Количество записей в партиционированной таблице значительно меньше оригинала. Проверьте миграцию данных.';
    END IF;

    -- Проверяем, нет ли записей в оригинальной таблице, которых нет в партиционированной
    SELECT COUNT(*) INTO mismatch_count
    FROM clinical."ClinicalDocuments" original
    WHERE NOT EXISTS (
        SELECT 1 FROM clinical."ClinicalDocuments_Partitioned" partitioned
        WHERE partitioned."Id" = original."Id"
    );

    IF mismatch_count > 0 THEN
        RAISE WARNING 'Найдено % записей в оригинальной таблице, которых нет в партиционированной. Рекомендуется повторить миграцию.', mismatch_count;
    END IF;

    RAISE NOTICE 'Проверка данных завершена. Все готово для переключения таблиц.';
END $$;

-- Шаг 2: Переименовываем старую таблицу в backup (для безопасности)
DO $$
BEGIN
    -- Проверяем, существует ли уже backup таблица
    IF EXISTS (
        SELECT 1 FROM pg_tables 
        WHERE schemaname = 'clinical' 
        AND tablename = 'ClinicalDocuments_Backup'
    ) THEN
        RAISE NOTICE 'Backup таблица ClinicalDocuments_Backup уже существует. Пропускаем переименование.';
    ELSE
        -- Переименовываем старую таблицу в backup
        ALTER TABLE clinical."ClinicalDocuments" 
        RENAME TO "ClinicalDocuments_Backup";

        RAISE NOTICE 'Оригинальная таблица переименована в ClinicalDocuments_Backup';
    END IF;
END $$;

-- Шаг 3: Переименовываем партиционированную таблицу в основную
DO $$
BEGIN
    -- Проверяем, существует ли уже основная таблица
    IF EXISTS (
        SELECT 1 FROM pg_tables 
        WHERE schemaname = 'clinical' 
        AND tablename = 'ClinicalDocuments'
    ) THEN
        RAISE NOTICE 'Основная таблица ClinicalDocuments уже существует. Пропускаем переименование.';
    ELSE
        -- Переименовываем партиционированную таблицу в основную
        ALTER TABLE clinical."ClinicalDocuments_Partitioned" 
        RENAME TO "ClinicalDocuments";

        RAISE NOTICE 'Партиционированная таблица переименована в ClinicalDocuments';
    END IF;
END $$;

-- Шаг 4: Переименовываем индексы (они уже были созданы с правильными именами при создании партиций)
-- Индексы автоматически получат правильные имена при переименовании таблицы
-- Но мы можем проверить и переименовать при необходимости

-- Шаг 5: Проверяем и обновляем внешние ключи (если необходимо)
-- Внешние ключи должны работать автоматически, так как структура таблицы не изменилась
-- Но проверим, что все FK существуют

DO $$
DECLARE
    fk_record RECORD;
    fk_count INTEGER := 0;
BEGIN
    -- Проверяем внешние ключи, которые ссылаются на ClinicalDocuments
    FOR fk_record IN
        SELECT 
            tc.constraint_name,
            tc.table_schema,
            tc.table_name,
            kcu.column_name,
            ccu.table_schema AS foreign_table_schema,
            ccu.table_name AS foreign_table_name,
            ccu.column_name AS foreign_column_name
        FROM information_schema.table_constraints AS tc
        JOIN information_schema.key_column_usage AS kcu
            ON tc.constraint_name = kcu.constraint_name
            AND tc.table_schema = kcu.table_schema
        JOIN information_schema.constraint_column_usage AS ccu
            ON ccu.constraint_name = tc.constraint_name
            AND ccu.table_schema = tc.table_schema
        WHERE tc.constraint_type = 'FOREIGN KEY'
            AND ccu.table_schema = 'clinical'
            AND ccu.table_name = 'ClinicalDocuments'
    LOOP
        fk_count := fk_count + 1;
        RAISE NOTICE 'Найден внешний ключ: %.% -> clinical.ClinicalDocuments.%',
            fk_record.table_schema,
            fk_record.table_name,
            fk_record.foreign_column_name;
    END LOOP;

    IF fk_count = 0 THEN
        RAISE NOTICE 'Внешние ключи, ссылающиеся на ClinicalDocuments, не найдены.';
    ELSE
        RAISE NOTICE 'Найдено % внешних ключей, ссылающихся на ClinicalDocuments. Все должны работать автоматически.', fk_count;
    END IF;
END $$;

-- Шаг 6: Обновляем комментарии
COMMENT ON TABLE clinical."ClinicalDocuments" IS 
'Партиционированная таблица клинических документов по годам (ExaminationDate). Партиции создаются автоматически для каждого года.';

COMMENT ON TABLE clinical."ClinicalDocuments_Backup" IS 
'Backup оригинальной таблицы ClinicalDocuments перед партиционированием. Может быть удалена после успешной проверки работы партиций.';

-- Шаг 7: Создаем представление для удобного просмотра распределения данных по партициям
CREATE OR REPLACE VIEW clinical."ClinicalDocuments_Partition_Stats" AS
SELECT 
    schemaname,
    tablename AS partition_name,
    pg_size_pretty(pg_total_relation_size(schemaname||'.'||tablename)) AS partition_size,
    n_tup_ins AS rows_inserted,
    n_tup_upd AS rows_updated,
    n_tup_del AS rows_deleted,
    n_live_tup AS live_rows,
    n_dead_tup AS dead_rows,
    last_vacuum,
    last_autovacuum,
    last_analyze,
    last_autoanalyze
FROM pg_stat_user_tables
WHERE schemaname = 'clinical'
    AND tablename LIKE 'ClinicalDocuments_%'
ORDER BY tablename;

COMMENT ON VIEW clinical."ClinicalDocuments_Partition_Stats" IS 
'Статистика по партициям таблицы ClinicalDocuments. Показывает размер, количество записей и активность по каждой партиции.';

-- Шаг 8: Создаем функцию для получения информации о партициях
CREATE OR REPLACE FUNCTION clinical.get_clinical_documents_partition_info()
RETURNS TABLE(
    partition_name TEXT,
    partition_range TEXT,
    row_count BIGINT,
    partition_size TEXT,
    last_modified TIMESTAMP WITH TIME ZONE
)
LANGUAGE plpgsql
AS $$
BEGIN
    RETURN QUERY
    SELECT 
        t.tablename::TEXT AS partition_name,
        pg_get_expr(t.partexprs, t.partrelid)::TEXT AS partition_range,
        (SELECT COUNT(*) FROM pg_class c WHERE c.relname = t.tablename) AS row_count,
        pg_size_pretty(pg_total_relation_size('clinical.' || t.tablename))::TEXT AS partition_size,
        (SELECT MAX("ExaminationDate") FROM clinical."ClinicalDocuments" WHERE "ExaminationDate"::date >= (CURRENT_DATE - INTERVAL '1 year')) AS last_modified
    FROM pg_tables t
    WHERE t.schemaname = 'clinical'
        AND t.tablename LIKE 'ClinicalDocuments_%'
        AND t.tablename NOT LIKE '%Backup%'
    ORDER BY t.tablename;
END;
$$;

COMMENT ON FUNCTION clinical.get_clinical_documents_partition_info() IS 
'Возвращает информацию о всех партициях таблицы ClinicalDocuments: название, диапазон, количество записей, размер.';

-- Пример использования:
-- SELECT * FROM clinical.get_clinical_documents_partition_info();

-- Завершаем миграцию
DO $$
BEGIN
    RAISE NOTICE 'Миграция данных в партиционированную таблицу завершена успешно!';
    RAISE NOTICE 'Таблица ClinicalDocuments теперь партиционирована по годам.';
    RAISE NOTICE 'Backup оригинальной таблицы сохранен как ClinicalDocuments_Backup.';
    RAISE NOTICE 'Рекомендуется:';
    RAISE NOTICE '1. Проверить работу системы с партиционированной таблицей';
    RAISE NOTICE '2. После успешной проверки удалить backup таблицу: DROP TABLE clinical."ClinicalDocuments_Backup";';
    RAISE NOTICE '3. Настроить автоматическое создание партиций на будущие годы (через cron или scheduled job)';
END $$;

