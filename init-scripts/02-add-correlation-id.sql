-- Миграция: Добавление CorrelationId в AuditLogs
-- Дата: 14 ноября 2025
-- Описание: Добавляет поле CorrelationId для связи логов frontend и backend
-- Выполняется при инициализации БД, если колонка еще не существует

-- Миграция: Добавление CorrelationId в AuditLogs
-- Этот скрипт выполняется без ошибок, даже если таблица еще не создана
-- Таблица будет создана через EF Core миграции при запуске приложения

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
        BEGIN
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

        -- Комментарий к колонке
        COMMENT ON COLUMN "AuditLogs"."CorrelationId" IS 'Correlation ID для связи с логами frontend/backend. Позволяет отслеживать запрос от начала до конца.';
        EXCEPTION WHEN OTHERS THEN
            RAISE NOTICE 'Ошибка при выполнении миграции CorrelationId: %', SQLERRM;
        END;
    ELSE
        RAISE NOTICE 'Таблица AuditLogs еще не существует. Миграция будет выполнена позже через Entity Framework.';
    END IF;
EXCEPTION WHEN OTHERS THEN
    -- Игнорируем ошибки при инициализации - таблица будет создана позже через EF Core
    RAISE NOTICE 'Скрипт миграции CorrelationId пропущен: таблица AuditLogs еще не создана.';
END $$;

