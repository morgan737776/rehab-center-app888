-- Партиционирование таблицы AuditLogs по месяцам
-- Это ускорит запросы за текущий период и упростит удаление старых данных

-- Создаем партиционированную таблицу
CREATE TABLE IF NOT EXISTS "AuditLogs_partitioned" (
    LIKE "AuditLogs" INCLUDING ALL
) PARTITION BY RANGE ("CreatedAt");

-- Создаем партиции на год вперед (по месяцам)
DO $$
DECLARE
    start_date DATE := DATE_TRUNC('month', CURRENT_DATE);
    end_date DATE := start_date + INTERVAL '1 year';
    current_month DATE;
    partition_name TEXT;
BEGIN
    current_month := start_date;
    
    WHILE current_month < end_date LOOP
        partition_name := 'AuditLogs_' || TO_CHAR(current_month, 'YYYY_MM');
        
        EXECUTE format('
            CREATE TABLE IF NOT EXISTS %I PARTITION OF "AuditLogs_partitioned"
            FOR VALUES FROM %L TO %L',
            partition_name,
            current_month,
            current_month + INTERVAL '1 month'
        );
        
        current_month := current_month + INTERVAL '1 month';
    END LOOP;
END $$;

-- Копируем существующие данные (опционально, если таблица уже содержит данные)
-- DO $$
-- BEGIN
--     INSERT INTO "AuditLogs_partitioned" SELECT * FROM "AuditLogs";
-- END $$;

-- Создаем функцию для автоматического создания партиций
CREATE OR REPLACE FUNCTION create_audit_logs_partition(partition_date DATE)
RETURNS VOID AS $$
DECLARE
    partition_name TEXT;
    start_date DATE;
    end_date DATE;
BEGIN
    start_date := DATE_TRUNC('month', partition_date);
    end_date := start_date + INTERVAL '1 month';
    partition_name := 'AuditLogs_' || TO_CHAR(start_date, 'YYYY_MM');
    
    -- Проверяем, существует ли партиция
    IF NOT EXISTS (
        SELECT 1 FROM pg_class WHERE relname = partition_name
    ) THEN
        EXECUTE format('
            CREATE TABLE %I PARTITION OF "AuditLogs_partitioned"
            FOR VALUES FROM %L TO %L',
            partition_name,
            start_date,
            end_date
        );
        
        RAISE NOTICE 'Created partition %', partition_name;
    END IF;
END;
$$ LANGUAGE plpgsql;

-- Создаем функцию для удаления старых партиций (старше N месяцев)
CREATE OR REPLACE FUNCTION drop_old_audit_logs_partitions(months_to_keep INTEGER DEFAULT 12)
RETURNS VOID AS $$
DECLARE
    partition_record RECORD;
    cutoff_date DATE;
BEGIN
    cutoff_date := DATE_TRUNC('month', CURRENT_DATE - (months_to_keep || ' months')::INTERVAL);
    
    FOR partition_record IN
        SELECT tablename
        FROM pg_tables
        WHERE schemaname = 'public'
          AND tablename LIKE 'AuditLogs_%'
          AND tablename ~ '^AuditLogs_\d{4}_\d{2}$'
    LOOP
        -- Извлекаем дату из имени партиции
        DECLARE
            partition_date DATE;
        BEGIN
            partition_date := TO_DATE(
                SUBSTRING(partition_record.tablename FROM 'AuditLogs_(\d{4}_\d{2})'),
                'YYYY_MM'
            );
            
            IF partition_date < cutoff_date THEN
                EXECUTE format('DROP TABLE IF EXISTS %I', partition_record.tablename);
                RAISE NOTICE 'Dropped old partition %', partition_record.tablename;
            END IF;
        EXCEPTION
            WHEN OTHERS THEN
                RAISE NOTICE 'Could not parse partition name: %', partition_record.tablename;
        END;
    END LOOP;
END;
$$ LANGUAGE plpgsql;

-- Комментарии
COMMENT ON FUNCTION create_audit_logs_partition IS 'Создает партицию для AuditLogs на указанный месяц';
COMMENT ON FUNCTION drop_old_audit_logs_partitions IS 'Удаляет партиции AuditLogs старше указанного количества месяцев';

-- Примечание: После создания партиционированной таблицы нужно:
-- 1. Переименовать старую таблицу: ALTER TABLE "AuditLogs" RENAME TO "AuditLogs_old";
-- 2. Переименовать новую: ALTER TABLE "AuditLogs_partitioned" RENAME TO "AuditLogs";
-- 3. Обновить внешние ключи и индексы
-- 4. Удалить старую таблицу после проверки







