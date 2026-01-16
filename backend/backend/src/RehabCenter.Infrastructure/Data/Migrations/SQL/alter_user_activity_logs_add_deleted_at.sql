-- Добавление колонок DeletedAt и IsDeleted в таблицу UserActivityLogs
DO $$ 
BEGIN
    IF NOT EXISTS (
        SELECT 1 
        FROM information_schema.columns 
        WHERE table_name = 'UserActivityLogs' 
        AND column_name = 'DeletedAt'
    ) THEN
        ALTER TABLE "UserActivityLogs" 
        ADD COLUMN "DeletedAt" timestamp with time zone NULL;
    END IF;

    IF NOT EXISTS (
        SELECT 1 
        FROM information_schema.columns 
        WHERE table_name = 'UserActivityLogs' 
        AND column_name = 'IsDeleted'
    ) THEN
        ALTER TABLE "UserActivityLogs" 
        ADD COLUMN "IsDeleted" boolean NOT NULL DEFAULT FALSE;
    END IF;
END $$;



