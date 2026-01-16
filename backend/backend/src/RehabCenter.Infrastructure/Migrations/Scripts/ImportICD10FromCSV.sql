-- ============================================
-- ИМПОРТ МКБ-10 ИЗ CSV ФАЙЛА
-- ============================================
-- Скрипт для массового импорта справочника МКБ-10 из CSV файла
-- Формат CSV: Код диагноза;Название диагноза;Код родителя
-- Первые 4 строки - заголовки (пропускаются)

-- Создаем временную таблицу для импорта
CREATE TEMP TABLE IF NOT EXISTS temp_icd10_import (
    code VARCHAR(20),
    description TEXT,
    parent_code VARCHAR(20)
);

-- Очищаем временную таблицу
TRUNCATE TABLE temp_icd10_import;

-- ВАЖНО: CSV файл должен быть загружен в контейнер БД
-- Скопируйте файл mkb10.csv в контейнер:
-- docker cp mkb10.csv rehabcenter-db-1:/tmp/mkb10.csv
-- Затем выполните COPY команду:
-- COPY temp_icd10_import(code, description, parent_code) 
-- FROM '/tmp/mkb10.csv' 
-- WITH (FORMAT csv, DELIMITER ';', HEADER false, ENCODING 'UTF8');

-- Или используйте альтернативный способ через стандартный ввод:
-- cat mkb10.csv | docker exec -i rehabcenter-db-1 psql -U postgres -d rehabcenter -c "\COPY temp_icd10_import(code, description, parent_code) FROM STDIN WITH (FORMAT csv, DELIMITER ';', HEADER false, ENCODING 'UTF8');"

-- Пропускаем первые 4 строки (заголовки) и импортируем только валидные данные
-- Примечание: COPY команда должна быть выполнена отдельно с фильтрацией

-- После импорта во временную таблицу, очищаем существующие данные (опционально)
-- TRUNCATE TABLE "ICD10Codes";

-- Или помечаем как удаленные
-- UPDATE "ICD10Codes" SET "IsDeleted" = true, "DeletedAt" = NOW() WHERE "IsDeleted" = false;

-- Вставляем новые данные в основную таблицу (игнорируем дубликаты)
INSERT INTO "ICD10Codes" ("Id", "Code", "Description", "CreatedAt", "IsDeleted")
SELECT 
    gen_random_uuid() AS "Id",
    TRIM(code) AS "Code",
    TRIM(description) AS "Description",
    NOW() AS "CreatedAt",
    false AS "IsDeleted"
FROM temp_icd10_import
WHERE 
    TRIM(code) IS NOT NULL 
    AND TRIM(code) != ''
    AND TRIM(description) IS NOT NULL
    AND TRIM(description) != ''
    AND LENGTH(TRIM(code)) <= 20  -- Валидация длины кода
    AND NOT EXISTS (
        SELECT 1 FROM "ICD10Codes" 
        WHERE "Code" = TRIM(temp_icd10_import.code) 
        AND "IsDeleted" = false
    )
ON CONFLICT DO NOTHING;

-- Обновляем существующие записи, если коды совпадают
UPDATE "ICD10Codes" AS icd
SET 
    "Description" = TRIM(imp.description),
    "UpdatedAt" = NOW(),
    "IsDeleted" = false,
    "DeletedAt" = NULL
FROM temp_icd10_import AS imp
WHERE 
    icd."Code" = TRIM(imp.code)
    AND icd."Description" != TRIM(imp.description)
    AND TRIM(imp.code) IS NOT NULL
    AND TRIM(imp.description) IS NOT NULL;

-- Статистика
SELECT 
    COUNT(*) AS total_imported,
    COUNT(DISTINCT code) AS unique_codes,
    MIN(code) AS min_code,
    MAX(code) AS max_code
FROM temp_icd10_import
WHERE TRIM(code) IS NOT NULL AND TRIM(code) != '';

-- Итоговая статистика в таблице ICD10Codes
SELECT 
    COUNT(*) AS total_codes,
    COUNT(CASE WHEN "IsDeleted" = false THEN 1 END) AS active_codes,
    COUNT(CASE WHEN "IsDeleted" = true THEN 1 END) AS deleted_codes
FROM "ICD10Codes";

-- Очищаем временную таблицу
DROP TABLE IF EXISTS temp_icd10_import;

COMMENT ON TABLE "ICD10Codes" IS 'Справочник МКБ-10 (Международная классификация болезней 10-го пересмотра). Импортировано из mkb10.csv';

