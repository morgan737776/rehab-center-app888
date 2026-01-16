-- Добавление колонки CorrelationId в таблицу AuditLogs
DO $$
BEGIN
    -- Проверяем, существует ли таблица AuditLogs
    IF EXISTS (
        SELECT 1 
        FROM information_schema.tables 
        WHERE table_schema = 'public' 
        AND table_name = 'AuditLogs'
    ) THEN
        -- Добавляем колонку CorrelationId, если её нет
        IF NOT EXISTS (
            SELECT 1 
            FROM information_schema.columns 
            WHERE table_schema = 'public' 
            AND table_name = 'AuditLogs' 
            AND column_name = 'CorrelationId'
        ) THEN
            ALTER TABLE "AuditLogs" 
            ADD COLUMN "CorrelationId" VARCHAR(255) NULL;
            
            RAISE NOTICE 'Колонка CorrelationId добавлена в таблицу AuditLogs ✓';
        ELSE
            RAISE NOTICE 'Колонка CorrelationId уже существует в таблице AuditLogs';
        END IF;

        -- Создаем индекс для быстрого поиска по Correlation ID, если его нет
        IF NOT EXISTS (
            SELECT 1 
            FROM pg_indexes 
            WHERE schemaname = 'public' 
            AND tablename = 'AuditLogs' 
            AND indexname = 'IX_AuditLogs_CorrelationId'
        ) THEN
            CREATE INDEX "IX_AuditLogs_CorrelationId" 
            ON "AuditLogs" ("CorrelationId") 
            WHERE "CorrelationId" IS NOT NULL;
            
            RAISE NOTICE 'Индекс IX_AuditLogs_CorrelationId создан ✓';
        ELSE
            RAISE NOTICE 'Индекс IX_AuditLogs_CorrelationId уже существует';
        END IF;
    ELSE
        RAISE NOTICE 'Таблица AuditLogs не найдена';
    END IF;
END $$;


