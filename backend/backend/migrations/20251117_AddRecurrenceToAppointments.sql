-- Миграция: Добавление поддержки повторяющихся назначений (RRULE)
-- Дата: 2025-11-17

BEGIN;

-- Добавляем поля для повторяющихся назначений
ALTER TABLE "Appointments" 
ADD COLUMN IF NOT EXISTS "RecurrenceRule" TEXT NULL,
ADD COLUMN IF NOT EXISTS "RecurrenceEndDate" TIMESTAMP WITH TIME ZONE NULL,
ADD COLUMN IF NOT EXISTS "RecurrenceCount" INTEGER NULL,
ADD COLUMN IF NOT EXISTS "ParentAppointmentId" UUID NULL;

-- Добавляем внешний ключ для связи с родительским назначением
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint 
        WHERE conname = 'FK_Appointments_ParentAppointment'
    ) THEN
        ALTER TABLE "Appointments"
        ADD CONSTRAINT "FK_Appointments_ParentAppointment"
        FOREIGN KEY ("ParentAppointmentId")
        REFERENCES "Appointments"("Id")
        ON DELETE CASCADE;
    END IF;
END $$;

-- Создаем индекс для быстрого поиска дочерних назначений
CREATE INDEX IF NOT EXISTS "IX_Appointments_ParentAppointmentId" 
ON "Appointments"("ParentAppointmentId");

-- Создаем индекс для поиска по правилу повторения
CREATE INDEX IF NOT EXISTS "IX_Appointments_RecurrenceRule" 
ON "Appointments"("RecurrenceRule") 
WHERE "RecurrenceRule" IS NOT NULL;

COMMIT;

