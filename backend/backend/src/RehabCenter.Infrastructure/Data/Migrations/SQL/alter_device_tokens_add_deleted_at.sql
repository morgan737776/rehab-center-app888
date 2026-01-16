-- Добавление колонок DeletedAt и IsDeleted в таблицу DeviceTokens
-- Выполняется автоматически при запуске приложения или вручную через psql

DO $$ 
BEGIN
    -- Добавляем колонку DeletedAt, если её нет
    IF NOT EXISTS (
        SELECT 1 
        FROM information_schema.columns 
        WHERE table_name = 'DeviceTokens' 
        AND column_name = 'DeletedAt'
    ) THEN
        ALTER TABLE "DeviceTokens" 
        ADD COLUMN "DeletedAt" timestamp with time zone NULL;
    END IF;

    -- Добавляем колонку IsDeleted, если её нет
    IF NOT EXISTS (
        SELECT 1 
        FROM information_schema.columns 
        WHERE table_name = 'DeviceTokens' 
        AND column_name = 'IsDeleted'
    ) THEN
        ALTER TABLE "DeviceTokens" 
        ADD COLUMN "IsDeleted" boolean NOT NULL DEFAULT FALSE;
    END IF;
END $$;

-- Выводим информацию о добавленных колонках
SELECT 
    column_name,
    data_type,
    is_nullable,
    column_default
FROM information_schema.columns
WHERE table_name = 'DeviceTokens'
    AND column_name IN ('DeletedAt', 'IsDeleted')
ORDER BY column_name;



