-- Исправление и проверка структуры таблиц для комиссий
-- Этот скрипт проверяет и создает недостающие индексы и ограничения

-- Проверка и создание индекса для оптимизации поиска по расписанию
CREATE INDEX IF NOT EXISTS "IX_CommitteeAppointments_ScheduledDateTime_Floor_CommitteeType" 
ON "CommitteeAppointments" ("ScheduledDateTime", "Floor", "CommitteeType");

-- Проверка и создание индекса для статуса
CREATE INDEX IF NOT EXISTS "IX_CommitteeAppointments_Status" 
ON "CommitteeAppointments" ("Status");

-- Проверка внешнего ключа для WaitingListEntryId
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint 
        WHERE conname = 'FK_CommitteeAppointments_WaitingListEntries_WaitingListEntryId'
    ) THEN
        ALTER TABLE "CommitteeAppointments"
        ADD CONSTRAINT "FK_CommitteeAppointments_WaitingListEntries_WaitingListEntryId"
        FOREIGN KEY ("WaitingListEntryId")
        REFERENCES "WaitingListEntries" ("Id")
        ON DELETE SET NULL;
    END IF;
END $$;

-- Проверка, что все необходимые колонки существуют
DO $$
BEGIN
    -- Проверка колонки UpdatedAt
    IF NOT EXISTS (
        SELECT 1 FROM information_schema.columns 
        WHERE table_name = 'CommitteeAppointments' AND column_name = 'UpdatedAt'
    ) THEN
        ALTER TABLE "CommitteeAppointments" ADD COLUMN "UpdatedAt" timestamp with time zone;
    END IF;
    
    -- Проверка колонки CreatedAt
    IF NOT EXISTS (
        SELECT 1 FROM information_schema.columns 
        WHERE table_name = 'CommitteeAppointments' AND column_name = 'CreatedAt'
    ) THEN
        ALTER TABLE "CommitteeAppointments" ADD COLUMN "CreatedAt" timestamp with time zone NOT NULL DEFAULT (now() at time zone 'utc');
    END IF;
    
    -- Проверка колонки IsDeleted
    IF NOT EXISTS (
        SELECT 1 FROM information_schema.columns 
        WHERE table_name = 'CommitteeAppointments' AND column_name = 'IsDeleted'
    ) THEN
        ALTER TABLE "CommitteeAppointments" ADD COLUMN "IsDeleted" boolean NOT NULL DEFAULT false;
    END IF;
    
    -- Проверка колонки DeletedAt
    IF NOT EXISTS (
        SELECT 1 FROM information_schema.columns 
        WHERE table_name = 'CommitteeAppointments' AND column_name = 'DeletedAt'
    ) THEN
        ALTER TABLE "CommitteeAppointments" ADD COLUMN "DeletedAt" timestamp with time zone;
    END IF;
END $$;

-- Обновление значений по умолчанию для существующих записей
UPDATE "CommitteeAppointments" 
SET "UpdatedAt" = "CreatedAt" 
WHERE "UpdatedAt" IS NULL;

UPDATE "CommitteeAppointments" 
SET "IsDeleted" = false 
WHERE "IsDeleted" IS NULL;

