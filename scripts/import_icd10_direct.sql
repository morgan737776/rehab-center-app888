-- Импорт МКБ-10 из CSV файла напрямую в PostgreSQL
-- Файл должен быть скопирован в контейнер: docker cp mkb10.csv rehabcenter-db:/tmp/mkb10.csv

-- Создаем временную таблицу
CREATE TEMP TABLE IF NOT EXISTS temp_icd10_import (
    code VARCHAR(20),
    description TEXT,
    parent_code VARCHAR(20)
);

-- Очищаем временную таблицу
TRUNCATE TABLE temp_icd10_import;

-- Копируем данные из CSV (пропускаем первые 4 строки через sed или awk)
-- В PostgreSQL нет простого способа пропустить строки при COPY, поэтому используем другой подход

-- Вставляем данные напрямую через INSERT (более надежный способ для пропуска заголовков)
-- Этот скрипт будет выполнен через Python скрипт, который сгенерирует INSERT команды

-- После импорта удаляем заголовки, если они остались
DELETE FROM temp_icd10_import 
WHERE code LIKE '%Международная%' 
   OR code LIKE '%Сайт:%' 
   OR code LIKE '%Код диагноза%'
   OR code IS NULL 
   OR TRIM(code) = '';

-- Вставляем новые данные в основную таблицу
INSERT INTO "ICD10Codes" ("Id", "Code", "Description", "CreatedAt", "IsDeleted")
SELECT 
    gen_random_uuid(),
    TRIM(code),
    TRIM(COALESCE(description, code)),
    NOW(),
    false
FROM temp_icd10_import
WHERE 
    TRIM(code) IS NOT NULL 
    AND TRIM(code) != ''
    AND LENGTH(TRIM(code)) <= 20
    AND NOT EXISTS (
        SELECT 1 FROM "ICD10Codes" 
        WHERE "Code" = TRIM(temp_icd10_import.code) 
        AND "IsDeleted" = false
    )
ON CONFLICT DO NOTHING;

-- Обновляем существующие записи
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
    COUNT(*) AS imported_count
FROM temp_icd10_import
WHERE TRIM(code) IS NOT NULL AND TRIM(code) != '';

-- Итоговая статистика
SELECT 
    COUNT(*) AS total_codes,
    COUNT(CASE WHEN "IsDeleted" = false THEN 1 END) AS active_codes
FROM "ICD10Codes";

