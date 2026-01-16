-- Миграция: Добавление RowVersion для Optimistic Concurrency
-- Дата: 2025-01-12
-- Описание: Добавляет поле RowVersion (bytea) в таблицы Appointment, Patient, Contract

-- Включаем расширение pgcrypto для gen_random_bytes
CREATE EXTENSION IF NOT EXISTS pgcrypto;

-- Добавление RowVersion в таблицу Appointments
DO $$ 
BEGIN
    IF NOT EXISTS (SELECT 1 FROM information_schema.columns 
                   WHERE table_name = 'Appointments' AND column_name = 'RowVersion') THEN
        ALTER TABLE "Appointments" ADD COLUMN "RowVersion" BYTEA DEFAULT NULL;
        UPDATE "Appointments" SET "RowVersion" = gen_random_bytes(8) WHERE "RowVersion" IS NULL;
        ALTER TABLE "Appointments" ALTER COLUMN "RowVersion" SET NOT NULL;
    END IF;
END $$;

-- Добавление RowVersion в таблицу Patients
DO $$ 
BEGIN
    IF NOT EXISTS (SELECT 1 FROM information_schema.columns 
                   WHERE table_name = 'Patients' AND column_name = 'RowVersion') THEN
        ALTER TABLE "Patients" ADD COLUMN "RowVersion" BYTEA DEFAULT NULL;
        UPDATE "Patients" SET "RowVersion" = gen_random_bytes(8) WHERE "RowVersion" IS NULL;
        ALTER TABLE "Patients" ALTER COLUMN "RowVersion" SET NOT NULL;
    END IF;
END $$;

-- Добавление RowVersion в таблицу Contracts
DO $$ 
BEGIN
    IF NOT EXISTS (SELECT 1 FROM information_schema.columns 
                   WHERE table_name = 'Contracts' AND column_name = 'RowVersion') THEN
        ALTER TABLE "Contracts" ADD COLUMN "RowVersion" BYTEA DEFAULT NULL;
        UPDATE "Contracts" SET "RowVersion" = gen_random_bytes(8) WHERE "RowVersion" IS NULL;
        ALTER TABLE "Contracts" ALTER COLUMN "RowVersion" SET NOT NULL;
    END IF;
END $$;

