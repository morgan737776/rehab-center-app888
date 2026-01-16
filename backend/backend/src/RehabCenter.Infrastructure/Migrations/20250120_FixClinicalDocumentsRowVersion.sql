-- Миграция: Исправление RowVersion для ClinicalDocuments
-- Дата: 2025-01-20
-- Описание: Добавляет значение по умолчанию и триггер для автоматической генерации RowVersion
--           при создании новых записей в таблице ClinicalDocuments

-- Включаем расширение pgcrypto для gen_random_bytes
CREATE EXTENSION IF NOT EXISTS pgcrypto;

-- Устанавливаем значение по умолчанию для RowVersion (если колонка существует)
DO $$ 
BEGIN
    IF EXISTS (SELECT 1 FROM information_schema.columns 
               WHERE table_schema = 'clinical' 
               AND table_name = 'ClinicalDocuments' 
               AND column_name = 'RowVersion') THEN
        -- Устанавливаем значение по умолчанию
        ALTER TABLE clinical."ClinicalDocuments" 
        ALTER COLUMN "RowVersion" SET DEFAULT gen_random_bytes(8);
        
        -- Обновляем существующие записи, где RowVersion NULL
        UPDATE clinical."ClinicalDocuments" 
        SET "RowVersion" = gen_random_bytes(8)
        WHERE "RowVersion" IS NULL OR length("RowVersion") = 0;
    END IF;
END $$;

-- Создание функции для автоматической генерации RowVersion при INSERT
CREATE OR REPLACE FUNCTION clinical.generate_clinical_documents_rowversion_on_insert()
RETURNS TRIGGER AS $$
BEGIN
    -- Если RowVersion не установлен, генерируем его
    IF NEW."RowVersion" IS NULL OR length(NEW."RowVersion") = 0 THEN
        NEW."RowVersion" = gen_random_bytes(8);
    END IF;
    
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

-- Удаляем триггер, если существует
DROP TRIGGER IF EXISTS trigger_generate_clinical_documents_rowversion_on_insert ON clinical."ClinicalDocuments";

-- Создаем триггер BEFORE INSERT
CREATE TRIGGER trigger_generate_clinical_documents_rowversion_on_insert
    BEFORE INSERT ON clinical."ClinicalDocuments"
    FOR EACH ROW
    EXECUTE FUNCTION clinical.generate_clinical_documents_rowversion_on_insert();

-- Комментарий
COMMENT ON FUNCTION clinical.generate_clinical_documents_rowversion_on_insert() IS 'Автоматически генерирует RowVersion при создании записи ClinicalDocument, если он не установлен';

