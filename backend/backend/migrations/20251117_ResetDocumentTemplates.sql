-- Полный сброс шаблонов документов и связанных с ними сгенерированных документов
-- Используется для очистки дублей и неправильной кодировки

SET client_encoding = 'UTF8';

BEGIN;

-- Удаляем все сгенерированные документы, связанные с шаблонами
DO $$
BEGIN
    IF EXISTS (
        SELECT 1
        FROM information_schema.tables
        WHERE table_schema = 'public'
          AND table_name = 'GeneratedDocuments'
    ) THEN
        TRUNCATE TABLE "GeneratedDocuments" CASCADE;
    END IF;
END $$;

-- Удаляем все шаблоны документов, если таблица существует
DO $$
BEGIN
    IF EXISTS (
        SELECT 1
        FROM information_schema.tables
        WHERE table_schema = 'public'
          AND table_name = 'DocumentTemplates'
    ) THEN
        TRUNCATE TABLE "DocumentTemplates" CASCADE;
    END IF;
END $$;

COMMIT;




