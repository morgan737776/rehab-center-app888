-- Миграция: Тестовая генерация документов для пациентов
-- Дата: 2025-11-17

SET client_encoding = 'UTF8';

BEGIN;

-- Функция для замены плейсхолдеров в шаблоне
CREATE OR REPLACE FUNCTION replace_template_placeholders(
    template_content TEXT,
    patient_name TEXT DEFAULT '',
    patient_birth_date TEXT DEFAULT '',
    patient_snils TEXT DEFAULT '',
    patient_policy TEXT DEFAULT '',
    course_start_date TEXT DEFAULT '',
    course_end_date TEXT DEFAULT '',
    program_name TEXT DEFAULT '',
    generated_date TEXT DEFAULT ''
) RETURNS TEXT AS $$
BEGIN
    RETURN REPLACE(
        REPLACE(
            REPLACE(
                REPLACE(
                    REPLACE(
                        REPLACE(
                            REPLACE(
                                REPLACE(
                                    REPLACE(template_content, '{{PatientName}}', patient_name),
                                    '{{PatientBirthDate}}', patient_birth_date
                                ),
                                '{{PatientSNILS}}', patient_snils
                            ),
                            '{{PatientPolicy}}', patient_policy
                        ),
                        '{{CourseStartDate}}', course_start_date
                    ),
                    '{{CourseEndDate}}', course_end_date
                ),
                '{{ProgramName}}', program_name
            ),
            '{{GeneratedDate}}', generated_date
        ),
        '{{GeneratedTime}}', generated_date || ' ' || TO_CHAR(NOW(), 'HH24:MI')
    );
END;
$$ LANGUAGE plpgsql;

-- Генерируем документы для первых 10 пациентов
DO $$
DECLARE
    patient_record RECORD;
    template_record RECORD;
    doc_id UUID;
    doc_number TEXT;
    doc_content TEXT;
    category_prefix TEXT;
    year_num INT;
    doc_counter INT;
    template_categories TEXT[] := ARRAY['Справка', 'Выписка', 'Отчёт'];
    current_category TEXT;
BEGIN
    year_num := EXTRACT(YEAR FROM NOW());
    
    -- Проходим по каждому пациенту
    FOR patient_record IN 
        SELECT p."Id", p."LastName", p."FirstName", p."MiddleName", 
               p."DateOfBirth", p."SNILS", p."MedicalPolicy"
        FROM "Patients" p
        WHERE p."IsDeleted" = false
        ORDER BY p."CreatedAt"
        LIMIT 10
    LOOP
        -- Для каждого пациента создаем по одному документу каждого типа
        FOREACH current_category IN ARRAY template_categories
        LOOP
            -- Находим шаблон для этой категории
            SELECT t."Id", t."TemplateContent", t."Category"
            INTO template_record
            FROM "DocumentTemplates" t
            WHERE t."Category" = current_category
              AND t."IsDeleted" = false
              AND t."IsActive" = true
            ORDER BY t."CreatedAt"
            LIMIT 1;
            
            -- Если шаблон найден, создаем документ
            IF template_record."Id" IS NOT NULL THEN
                -- Генерируем номер документа
                SELECT COUNT(*) + 1 INTO doc_counter
                FROM "GeneratedDocuments"
                WHERE "DocumentNumber" LIKE category_prefix || '-' || year_num || '-%';
                
                category_prefix := CASE current_category
                    WHEN 'Справка' THEN 'SPR'
                    WHEN 'Выписка' THEN 'VYP'
                    WHEN 'Отчёт' THEN 'RPT'
                    ELSE 'DOC'
                END;
                
                doc_number := category_prefix || '-' || year_num || '-' || LPAD(doc_counter::TEXT, 6, '0');
                
                -- Генерируем содержимое документа
                doc_content := replace_template_placeholders(
                    template_record."TemplateContent",
                    COALESCE(patient_record."LastName" || ' ' || patient_record."FirstName" || ' ' || COALESCE(patient_record."MiddleName", ''), ''),
                    TO_CHAR(patient_record."DateOfBirth", 'DD.MM.YYYY'),
                    COALESCE(patient_record."SNILS", ''),
                    COALESCE(patient_record."MedicalPolicy", ''),
                    '',
                    '',
                    '',
                    TO_CHAR(NOW(), 'DD.MM.YYYY')
                );
                
                -- Создаем документ
                doc_id := gen_random_uuid();
                
                INSERT INTO "GeneratedDocuments" (
                    "Id",
                    "TemplateId",
                    "PatientId",
                    "CourseId",
                    "DocumentType",
                    "DocumentNumber",
                    "DataJson",
                    "GeneratedContent",
                    "IsSigned",
                    "CreatedAt",
                    "UpdatedAt",
                    "IsDeleted"
                ) VALUES (
                    doc_id,
                    template_record."Id",
                    patient_record."Id",
                    NULL,
                    current_category,
                    doc_number,
                    '{}'::jsonb,
                    doc_content,
                    false,
                    NOW(),
                    NOW(),
                    false
                );
                
                RAISE NOTICE 'Создан документ % для пациента % %', doc_number, patient_record."LastName", patient_record."FirstName";
            END IF;
        END LOOP;
    END LOOP;
END $$;

-- Удаляем временную функцию
DROP FUNCTION IF EXISTS replace_template_placeholders;

COMMIT;

-- Проверка: показываем количество созданных документов
SELECT 
    COUNT(*) as total_documents,
    "DocumentType",
    COUNT(*) as count_by_type
FROM "GeneratedDocuments"
WHERE "IsDeleted" = false
  AND "CreatedAt" >= NOW() - INTERVAL '1 minute'
GROUP BY "DocumentType"
ORDER BY "DocumentType";



