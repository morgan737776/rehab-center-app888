-- Миграция: Переименование колонки SRM в CRI (ЦРИ)
-- Дата: 2025-01-12
-- Описание: Переименовывает колонку SRM в CRI в таблице Contracts

-- Переименование колонки SRM в CRI
DO $$ 
BEGIN
    IF EXISTS (SELECT 1 FROM information_schema.columns 
               WHERE table_name = 'Contracts' AND column_name = 'SRM') THEN
        ALTER TABLE "Contracts" RENAME COLUMN "SRM" TO "CRI";
    END IF;
END $$;

