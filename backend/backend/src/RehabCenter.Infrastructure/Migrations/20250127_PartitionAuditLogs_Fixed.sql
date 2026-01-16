-- Партиционирование таблицы AuditLogs по месяцам
-- Исправлено: используется поле Timestamp вместо CreatedAt
-- Соответствие FZ-152: хранение логов 5 лет (1825 дней)
-- Это ускорит запросы за текущий период и упростит удаление старых данных

-- ВАЖНО: Перед выполнением этого скрипта убедитесь, что:
-- 1. Таблица AuditLogs существует и содержит данные
-- 2. Сделана резервная копия базы данных
-- 3. Приложение остановлено или работает в режиме только чтения

-- Шаг 1: Создаем партиционированную таблицу с правильным полем (Timestamp)
DO $$
BEGIN
    -- Проверяем, не существует ли уже партиционированная таблица
    IF NOT EXISTS (
        SELECT 1 FROM pg_class WHERE relname = 'AuditLogs_partitioned'
    ) THEN
        -- Создаем партиционированную таблицу
        CREATE TABLE "AuditLogs_partitioned" (
            LIKE "AuditLogs" INCLUDING ALL
        ) PARTITION BY RANGE ("Timestamp");
        
        RAISE NOTICE 'Создана партиционированная таблица AuditLogs_partitioned';
    ELSE
        RAISE NOTICE 'Таблица AuditLogs_partitioned уже существует';
    END IF;
END $$;

-- Шаг 2: Создаем партиции для текущего месяца и следующего месяца
DO $$
DECLARE
    start_date DATE := DATE_TRUNC('month', CURRENT_DATE);
    end_date DATE := start_date + INTERVAL '2 months'; -- Текущий + следующий месяц
    current_month DATE;
    partition_name TEXT;
    month_start DATE;
    month_end DATE;
BEGIN
    current_month := start_date;
    
    WHILE current_month < end_date LOOP
        month_start := current_month;
        month_end := current_month + INTERVAL '1 month';
        partition_name := 'audit_logs_y' || TO_CHAR(current_month, 'YYYY') || 'm' || TO_CHAR(current_month, 'MM');
        
        -- Проверяем, существует ли партиция
        IF NOT EXISTS (
            SELECT 1 FROM pg_class WHERE relname = partition_name
        ) THEN
            EXECUTE format('
                CREATE TABLE %I PARTITION OF "AuditLogs_partitioned"
                FOR VALUES FROM %L TO %L',
                partition_name,
                month_start,
                month_end
            );
            
            RAISE NOTICE 'Создана партиция: % (с % по %)', partition_name, month_start, month_end;
        ELSE
            RAISE NOTICE 'Партиция % уже существует', partition_name;
        END IF;
        
        current_month := current_month + INTERVAL '1 month';
    END LOOP;
END $$;

-- Шаг 3: Создаем функцию для автоматического создания партиций
CREATE OR REPLACE FUNCTION create_audit_logs_partition(partition_date DATE)
RETURNS VOID AS $$
DECLARE
    partition_name TEXT;
    start_date DATE;
    end_date DATE;
BEGIN
    start_date := DATE_TRUNC('month', partition_date);
    end_date := start_date + INTERVAL '1 month';
    partition_name := 'audit_logs_y' || TO_CHAR(start_date, 'YYYY') || 'm' || TO_CHAR(start_date, 'MM');
    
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
        
        RAISE NOTICE 'Создана партиция %', partition_name;
    ELSE
        RAISE NOTICE 'Партиция % уже существует', partition_name;
    END IF;
END;
$$ LANGUAGE plpgsql;

-- Шаг 4: Создаем функцию для удаления старых партиций (старше периода хранения)
CREATE OR REPLACE FUNCTION drop_old_audit_logs_partitions(retention_days INTEGER DEFAULT 1825)
RETURNS INTEGER AS $$
DECLARE
    partition_record RECORD;
    cutoff_date DATE;
    dropped_count INTEGER := 0;
    partition_date DATE;
BEGIN
    cutoff_date := DATE_TRUNC('month', CURRENT_DATE - (retention_days || ' days')::INTERVAL);
    
    FOR partition_record IN
        SELECT tablename
        FROM pg_tables
        WHERE schemaname = 'public'
          AND tablename LIKE 'audit_logs_y%m%'
          AND tablename ~ '^audit_logs_y\d{4}m\d{2}$'
    LOOP
        -- Извлекаем дату из имени партиции
        BEGIN
            partition_date := TO_DATE(
                SUBSTRING(partition_record.tablename FROM 'audit_logs_y(\d{4})m(\d{2})'),
                'YYYYMM'
            );
            
            IF partition_date < cutoff_date THEN
                EXECUTE format('DROP TABLE IF EXISTS %I CASCADE', partition_record.tablename);
                dropped_count := dropped_count + 1;
                RAISE NOTICE 'Удалена старая партиция: % (дата: %)', partition_record.tablename, partition_date;
            END IF;
        EXCEPTION
            WHEN OTHERS THEN
                RAISE NOTICE 'Не удалось распарсить имя партиции: %', partition_record.tablename;
        END;
    END LOOP;
    
    RETURN dropped_count;
END;
$$ LANGUAGE plpgsql;

-- Комментарии
COMMENT ON FUNCTION create_audit_logs_partition IS 'Создает партицию для AuditLogs на указанный месяц (использует поле Timestamp)';
COMMENT ON FUNCTION drop_old_audit_logs_partitions IS 'Удаляет партиции AuditLogs старше указанного количества дней (по умолчанию 1825 дней = 5 лет)';

-- Шаг 5: Миграция данных (опционально, раскомментируйте при необходимости)
/*
DO $$
DECLARE
    row_count BIGINT;
BEGIN
    -- Проверяем, есть ли данные в старой таблице
    SELECT COUNT(*) INTO row_count FROM "AuditLogs";
    
    IF row_count > 0 THEN
        RAISE NOTICE 'Найдено % записей для миграции', row_count;
        
        -- Копируем данные в партиционированную таблицу
        INSERT INTO "AuditLogs_partitioned" 
        SELECT * FROM "AuditLogs";
        
        RAISE NOTICE 'Данные успешно скопированы в партиционированную таблицу';
    ELSE
        RAISE NOTICE 'В таблице AuditLogs нет данных для миграции';
    END IF;
END $$;
*/

-- ПРИМЕЧАНИЯ ПО МИГРАЦИИ:
-- 
-- После создания партиционированной таблицы и миграции данных:
-- 
-- 1. Переименовать старую таблицу:
--    ALTER TABLE "AuditLogs" RENAME TO "AuditLogs_old";
-- 
-- 2. Переименовать новую:
--    ALTER TABLE "AuditLogs_partitioned" RENAME TO "AuditLogs";
-- 
-- 3. Обновить индексы (если нужно):
--    CREATE INDEX IF NOT EXISTS "IX_AuditLogs_Timestamp" ON "AuditLogs" ("Timestamp");
--    CREATE INDEX IF NOT EXISTS "IX_AuditLogs_UserId" ON "AuditLogs" ("UserId");
--    CREATE INDEX IF NOT EXISTS "IX_AuditLogs_EntityType" ON "AuditLogs" ("EntityType");
-- 
-- 4. Проверить работу приложения
-- 
-- 5. Удалить старую таблицу после проверки (через несколько дней):
--    DROP TABLE "AuditLogs_old";
-- 
-- ВАЖНО: Убедитесь, что приложение использует поле Timestamp для всех операций!


