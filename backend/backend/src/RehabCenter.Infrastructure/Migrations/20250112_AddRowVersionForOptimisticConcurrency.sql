-- Миграция: Добавление RowVersion для Optimistic Concurrency
-- Дата: 2025-01-12
-- Описание: Добавляет поле RowVersion (timestamp) в таблицы Appointment, Patient, Contract
--           для предотвращения конфликтов при одновременном редактировании

-- Включаем расширение pgcrypto для gen_random_bytes
CREATE EXTENSION IF NOT EXISTS pgcrypto;

-- Добавление RowVersion в таблицу Appointments
ALTER TABLE "Appointments" 
ADD COLUMN IF NOT EXISTS "RowVersion" BYTEA DEFAULT NULL;

-- Обновление существующих записей: создаем начальную версию
UPDATE "Appointments" 
SET "RowVersion" = encode(gen_random_bytes(8), 'hex')::bytea
WHERE "RowVersion" IS NULL;

-- Установка NOT NULL после обновления (только если таблица существует и колонка была добавлена)
DO $$ 
BEGIN
    IF EXISTS (SELECT 1 FROM information_schema.columns 
               WHERE table_name = 'Appointments' AND column_name = 'RowVersion') THEN
        ALTER TABLE "Appointments" ALTER COLUMN "RowVersion" SET NOT NULL;
    END IF;
END $$;

-- Создание триггера для автоматического обновления RowVersion при изменении записи
CREATE OR REPLACE FUNCTION update_appointments_rowversion()
RETURNS TRIGGER AS $$
BEGIN
    NEW."RowVersion" = encode(gen_random_bytes(8), 'hex')::bytea;
    NEW."UpdatedAt" = CURRENT_TIMESTAMP;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

DROP TRIGGER IF EXISTS trigger_update_appointments_rowversion ON "Appointments";
CREATE TRIGGER trigger_update_appointments_rowversion
    BEFORE UPDATE ON "Appointments"
    FOR EACH ROW
    EXECUTE FUNCTION update_appointments_rowversion();

-- Добавление RowVersion в таблицу Patients
ALTER TABLE "Patients" 
ADD COLUMN IF NOT EXISTS "RowVersion" BYTEA DEFAULT NULL;

-- Обновление существующих записей
UPDATE "Patients" 
SET "RowVersion" = encode(gen_random_bytes(8), 'hex')::bytea
WHERE "RowVersion" IS NULL;

ALTER TABLE "Patients" 
ALTER COLUMN "RowVersion" SET NOT NULL;

-- Триггер для Patients
CREATE OR REPLACE FUNCTION update_patients_rowversion()
RETURNS TRIGGER AS $$
BEGIN
    NEW."RowVersion" = encode(gen_random_bytes(8), 'hex')::bytea;
    NEW."UpdatedAt" = CURRENT_TIMESTAMP;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

DROP TRIGGER IF EXISTS trigger_update_patients_rowversion ON "Patients";
CREATE TRIGGER trigger_update_patients_rowversion
    BEFORE UPDATE ON "Patients"
    FOR EACH ROW
    EXECUTE FUNCTION update_patients_rowversion();

-- Добавление RowVersion в таблицу Contracts
ALTER TABLE "Contracts" 
ADD COLUMN IF NOT EXISTS "RowVersion" BYTEA DEFAULT NULL;

-- Обновление существующих записей
UPDATE "Contracts" 
SET "RowVersion" = encode(gen_random_bytes(8), 'hex')::bytea
WHERE "RowVersion" IS NULL;

ALTER TABLE "Contracts" 
ALTER COLUMN "RowVersion" SET NOT NULL;

-- Триггер для Contracts
CREATE OR REPLACE FUNCTION update_contracts_rowversion()
RETURNS TRIGGER AS $$
BEGIN
    NEW."RowVersion" = encode(gen_random_bytes(8), 'hex')::bytea;
    NEW."UpdatedAt" = CURRENT_TIMESTAMP;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

DROP TRIGGER IF EXISTS trigger_update_contracts_rowversion ON "Contracts";
CREATE TRIGGER trigger_update_contracts_rowversion
    BEFORE UPDATE ON "Contracts"
    FOR EACH ROW
    EXECUTE FUNCTION update_contracts_rowversion();

-- Комментарии для документации
COMMENT ON COLUMN "Appointments"."RowVersion" IS 'Версия строки для Optimistic Concurrency (автоматически обновляется при изменении)';
COMMENT ON COLUMN "Patients"."RowVersion" IS 'Версия строки для Optimistic Concurrency (автоматически обновляется при изменении)';
COMMENT ON COLUMN "Contracts"."RowVersion" IS 'Версия строки для Optimistic Concurrency (автоматически обновляется при изменении)';

