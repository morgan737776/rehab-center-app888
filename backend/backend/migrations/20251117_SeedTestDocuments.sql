-- Миграция: Создание тестовых документов для проверки функционала
-- Дата: 2025-11-17

BEGIN;

-- Получаем первый шаблон и первого пациента для тестовых документов
DO $$
DECLARE
    v_template_id UUID;
    v_patient_id UUID;
    v_course_id UUID;
    v_staff_id UUID;
    v_doc_id UUID;
BEGIN
    -- Получаем первый активный шаблон
    SELECT "Id" INTO v_template_id 
    FROM "DocumentTemplates" 
    WHERE "IsActive" = true AND "IsDeleted" = false 
    LIMIT 1;
    
    -- Получаем первого пациента
    SELECT "Id" INTO v_patient_id 
    FROM "Patients" 
    WHERE "IsDeleted" = false 
    LIMIT 1;
    
    -- Получаем первый курс реабилитации
    SELECT "Id" INTO v_course_id 
    FROM "RehabilitationCourses" 
    WHERE "IsDeleted" = false 
    LIMIT 1;
    
    -- Получаем первого сотрудника
    SELECT "Id" INTO v_staff_id 
    FROM "Staff" 
    WHERE "IsDeleted" = false 
    LIMIT 1;
    
    -- Создаем тестовые документы только если есть необходимые данные
    IF v_template_id IS NOT NULL AND v_patient_id IS NOT NULL THEN
        -- 1. Тестовый документ - Справка о прохождении реабилитации
        v_doc_id := gen_random_uuid();
        INSERT INTO "GeneratedDocuments" (
            "Id", "TemplateId", "PatientId", "CourseId", "DocumentType", 
            "DocumentNumber", "DataJson", "GeneratedContent", "IsSigned", 
            "CreatedAt", "UpdatedAt", "IsDeleted"
        ) VALUES (
            v_doc_id,
            v_template_id,
            v_patient_id,
            v_course_id,
            'Справка',
            'SPR-2025-000001',
            '{"RehabilitationType": "Амбулаторная", "TotalProcedures": 25, "RehabilitationResults": "Положительная динамика", "Recommendations": "Продолжить реабилитацию", "DoctorName": "Иванов Иван Иванович"}'::jsonb,
            '<!DOCTYPE html><html><head><meta charset="UTF-8"><style>body { font-family: "Times New Roman", serif; font-size: 14pt; margin: 40px; }</style></head><body><h2>СПРАВКА</h2><p>о прохождении реабилитации</p><p>Настоящая справка выдана пациенту о том, что он проходил курс реабилитации.</p><p>Вид реабилитации: Амбулаторная</p><p>Количество процедур: 25</p><p>Результаты: Положительная динамика</p><p>Врач: Иванов Иван Иванович</p><p>Дата: ' || TO_CHAR(NOW(), 'DD.MM.YYYY') || '</p></body></html>',
            false,
            NOW() - INTERVAL ''5 days'',
            NOW() - INTERVAL ''5 days'',
            false
        );
        
        -- 2. Тестовый документ - Выписка из истории болезни (подписанный)
        v_doc_id := gen_random_uuid();
        INSERT INTO "GeneratedDocuments" (
            "Id", "TemplateId", "PatientId", "CourseId", "DocumentType", 
            "DocumentNumber", "DataJson", "GeneratedContent", "IsSigned", 
            "SignedDate", "SignedByStaffId", "SigningMethod", "CreatedAt", "UpdatedAt", "IsDeleted"
        ) VALUES (
            v_doc_id,
            v_template_id,
            v_patient_id,
            v_course_id,
            'Выписка',
            'VYP-2025-000001',
            '{"AdmissionDate": "01.01.2025", "DischargeDate": "15.01.2025", "MainDiagnosis": "Последствия травмы", "DoctorName": "Петров Петр Петрович"}'::jsonb,
            '<!DOCTYPE html><html><head><meta charset="UTF-8"><style>body { font-family: "Times New Roman", serif; font-size: 12pt; margin: 40px; }</style></head><body><h2>ВЫПИСКА</h2><p>из истории болезни</p><p>Дата поступления: 01.01.2025</p><p>Дата выписки: 15.01.2025</p><p>Диагноз: Последствия травмы</p><p>Врач: Петров Петр Петрович</p><p>Дата: ' || TO_CHAR(NOW() - INTERVAL ''3 days'', 'DD.MM.YYYY') || '</p></body></html>',
            true,
            NOW() - INTERVAL ''3 days'',
            v_staff_id,
            'Digital',
            NOW() - INTERVAL ''3 days'',
            NOW() - INTERVAL ''3 days'',
            false
        );
        
        -- 3. Тестовый документ - Направление на реабилитацию
        v_doc_id := gen_random_uuid();
        INSERT INTO "GeneratedDocuments" (
            "Id", "TemplateId", "PatientId", "CourseId", "DocumentType", 
            "DocumentNumber", "DataJson", "GeneratedContent", "IsSigned", 
            "CreatedAt", "UpdatedAt", "IsDeleted"
        ) VALUES (
            v_doc_id,
            v_template_id,
            v_patient_id,
            v_course_id,
            'Направление',
            'NAPR-2025-000001',
            '{"Indications": "Показания к реабилитации", "RecommendedProgram": "Программа восстановления", "PlannedStartDate": "20.01.2025", "DoctorName": "Сидоров Сидор Сидорович"}'::jsonb,
            '<!DOCTYPE html><html><head><meta charset="UTF-8"><style>body { font-family: "Times New Roman", serif; font-size: 14pt; margin: 40px; }</style></head><body><h2>НАПРАВЛЕНИЕ</h2><p>на реабилитацию</p><p>Показания: Показания к реабилитации</p><p>Программа: Программа восстановления</p><p>Врач: Сидоров Сидор Сидорович</p><p>Дата: ' || TO_CHAR(NOW() - INTERVAL ''1 day'', 'DD.MM.YYYY') || '</p></body></html>',
            false,
            NOW() - INTERVAL ''1 day'',
            NOW() - INTERVAL ''1 day'',
            false
        );
        
        -- 4. Тестовый документ - Заключение врача
        v_doc_id := gen_random_uuid();
        INSERT INTO "GeneratedDocuments" (
            "Id", "TemplateId", "PatientId", "CourseId", "DocumentType", 
            "DocumentNumber", "DataJson", "GeneratedContent", "IsSigned", 
            "CreatedAt", "UpdatedAt", "IsDeleted"
        ) VALUES (
            v_doc_id,
            v_template_id,
            v_patient_id,
            v_course_id,
            'Заключение',
            'ZAKL-2025-000001',
            '{"ExaminationDate": "10.01.2025", "Conclusion": "Состояние удовлетворительное", "DoctorName": "Кузнецов Кузьма Кузьмич"}'::jsonb,
            '<!DOCTYPE html><html><head><meta charset="UTF-8"><style>body { font-family: "Times New Roman", serif; font-size: 14pt; margin: 40px; }</style></head><body><h2>ЗАКЛЮЧЕНИЕ</h2><p>врача-реабилитолога</p><p>Дата осмотра: 10.01.2025</p><p>Заключение: Состояние удовлетворительное</p><p>Врач: Кузнецов Кузьма Кузьмич</p><p>Дата: ' || TO_CHAR(NOW(), 'DD.MM.YYYY') || '</p></body></html>',
            false,
            NOW(),
            NOW(),
            false
        );
        
        -- 5. Тестовый документ - Акт выполненных работ
        v_doc_id := gen_random_uuid();
        INSERT INTO "GeneratedDocuments" (
            "Id", "TemplateId", "PatientId", "CourseId", "DocumentType", 
            "DocumentNumber", "DataJson", "GeneratedContent", "IsSigned", 
            "CreatedAt", "UpdatedAt", "IsDeleted"
        ) VALUES (
            v_doc_id,
            v_template_id,
            v_patient_id,
            v_course_id,
            'Акт',
            'AKT-2025-000001',
            '{"OrganizationName": "ГБУЗ Реабилитационный центр", "TotalAmount": 50000, "VATAmount": 10000, "TotalWithVAT": 60000}'::jsonb,
            '<!DOCTYPE html><html><head><meta charset="UTF-8"><style>body { font-family: "Times New Roman", serif; font-size: 12pt; margin: 40px; }</style></head><body><h2>АКТ</h2><p>выполненных работ</p><p>Организация: ГБУЗ Реабилитационный центр</p><p>Общая сумма: 50000 руб.</p><p>НДС: 10000 руб.</p><p>Всего к оплате: 60000 руб.</p><p>Дата: ' || TO_CHAR(NOW() - INTERVAL ''2 days'', 'DD.MM.YYYY') || '</p></body></html>',
            false,
            NOW() - INTERVAL ''2 days'',
            NOW() - INTERVAL ''2 days'',
            false
        );
    END IF;
END $$;

COMMIT;

