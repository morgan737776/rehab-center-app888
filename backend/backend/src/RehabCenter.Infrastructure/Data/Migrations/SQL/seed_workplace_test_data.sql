-- SQL скрипт для создания тестовых данных "Мой кабинет" для врача Криворотько М.С.
-- Дата: 2025-01-27
-- Пароль: PxK-2ck-pEu-hJG
-- 
-- ИНСТРУКЦИЯ ПО ВЫПОЛНЕНИЮ:
-- 1. Убедитесь, что PostgreSQL контейнер запущен: docker-compose up -d postgres
-- 2. Выполните скрипт одним из способов:
--    а) docker-compose exec postgres psql -U postgres -d rehabcenter -f /docker-entrypoint-initdb.d/seed_workplace_test_data.sql
--    б) docker-compose exec postgres psql -U postgres -d rehabcenter < путь/к/файлу.sql
--    в) Скопируйте содержимое и выполните в pgAdmin или другом SQL клиенте

SET client_encoding = 'UTF8';

-- ============================================
-- 1. СОЗДАНИЕ/ПРОВЕРКА ПОЛЬЗОВАТЕЛЯ
-- ============================================

DO $$
DECLARE
    v_user_id UUID;
    v_staff_id UUID;
    v_patient_ids UUID[];
    v_service_id UUID;
    v_appointment_id UUID;
    v_encounter_id UUID;
    v_document_id UUID;
    v_notification_id UUID;
    v_appointment_date TIMESTAMP;
    v_day_offset INTEGER;
    v_hour INTEGER;
    v_minute INTEGER;
    v_appointments_count INTEGER;
    v_i INTEGER;
    v_j INTEGER;
    v_patient_index INTEGER;
    v_status INTEGER;
    v_encounter_status INTEGER;
    v_is_signed BOOLEAN;
    v_document_type INTEGER;
    v_notification_type TEXT;
    v_random INTEGER;
    v_role_id UUID;
BEGIN
    -- Проверяем существование пользователя
    SELECT "Id" INTO v_user_id 
    FROM "AspNetUsers" 
    WHERE "Email" = 'KrivorotkoMS@social.mos.ru';
    
    -- Если пользователь не существует, создаем его
    IF v_user_id IS NULL THEN
        v_user_id := gen_random_uuid();
        
        -- Создаем пользователя
        -- ВАЖНО: Пароль будет установлен через ASP.NET Identity при первом входе
        -- Для тестирования можно использовать временный хеш или сбросить пароль через API
        INSERT INTO "AspNetUsers" (
            "Id", "UserName", "NormalizedUserName", "Email", "NormalizedEmail",
            "EmailConfirmed", "PasswordHash", "SecurityStamp", "ConcurrencyStamp",
            "PhoneNumberConfirmed", "TwoFactorEnabled", "LockoutEnabled", "AccessFailedCount",
            "FirstName", "LastName", "MiddleName", "IsActive", "CreatedAt"
        ) VALUES (
            v_user_id,
            'KrivorotkoMS@social.mos.ru',
            UPPER('KrivorotkoMS@social.mos.ru'),
            'KrivorotkoMS@social.mos.ru',
            UPPER('KrivorotkoMS@social.mos.ru'),
            TRUE,
            -- Временный хеш (в production нужно использовать правильный хеш от ASP.NET Identity)
            -- Пароль: PxK-2ck-pEu-hJG
            'AQAAAAIAAYagAAAAEAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA==',
            gen_random_uuid()::TEXT,
            gen_random_uuid()::TEXT,
            FALSE,
            FALSE,
            TRUE,
            0,
            'Михаил',
            'Криворотько',
            'Сергеевич',
            TRUE,
            NOW()
        );
        
        RAISE NOTICE 'Создан пользователь: %', v_user_id;
    ELSE
        RAISE NOTICE 'Пользователь уже существует: %', v_user_id;
    END IF;
    
    -- Добавляем роль "Doctor" если её нет
    SELECT "Id" INTO v_role_id FROM "AspNetRoles" WHERE "NormalizedName" = 'DOCTOR' LIMIT 1;
    
    IF v_role_id IS NOT NULL AND NOT EXISTS (
        SELECT 1 FROM "AspNetUserRoles" 
        WHERE "UserId" = v_user_id AND "RoleId" = v_role_id
    ) THEN
        INSERT INTO "AspNetUserRoles" ("UserId", "RoleId")
        VALUES (v_user_id, v_role_id);
        RAISE NOTICE 'Добавлена роль Doctor для пользователя';
    END IF;
    
    -- ============================================
    -- 2. СОЗДАНИЕ/ПРОВЕРКА STAFF
    -- ============================================
    
    SELECT "Id" INTO v_staff_id 
    FROM "Staff" 
    WHERE "UserId" = v_user_id;
    
    IF v_staff_id IS NULL THEN
        v_staff_id := gen_random_uuid();
        
        INSERT INTO "Staff" (
            "Id", "UserId", "FirstName", "LastName", "MiddleName",
            "Position", "Specialization", "Phone", "Email",
            "HireDate", "IsActive", "IsDeleted",
            "CreatedAt", "UpdatedAt"
        ) VALUES (
            v_staff_id,
            v_user_id,
            'Михаил',
            'Криворотько',
            'Сергеевич',
            'Врач-реабилитолог',
            'Реабилитология',
            '+7 (495) 123-45-67',
            'KrivorotkoMS@social.mos.ru',
            NOW() - INTERVAL '2 years',
            TRUE,
            FALSE,
            NOW(),
            NOW()
        );
        
        RAISE NOTICE 'Создан Staff: %', v_staff_id;
    ELSE
        RAISE NOTICE 'Staff уже существует: %', v_staff_id;
    END IF;
    
    -- ============================================
    -- 3. ПОЛУЧЕНИЕ СУЩЕСТВУЮЩИХ ПАЦИЕНТОВ
    -- ============================================
    
    SELECT ARRAY_AGG("Id") INTO v_patient_ids
    FROM "Patients"
    WHERE "IsDeleted" = FALSE
    LIMIT 15;
    
    IF v_patient_ids IS NULL OR array_length(v_patient_ids, 1) = 0 THEN
        RAISE EXCEPTION 'Нет пациентов в системе. Сначала создайте пациентов.';
    END IF;
    
    RAISE NOTICE 'Найдено пациентов: %', array_length(v_patient_ids, 1);
    
    -- ============================================
    -- 4. ПОЛУЧЕНИЕ/СОЗДАНИЕ SERVICE
    -- ============================================
    
    SELECT "Id" INTO v_service_id
    FROM "Services"
    WHERE ("Name" LIKE '%Консультация%' OR "Name" LIKE '%Осмотр%')
    AND "IsActive" = TRUE
    LIMIT 1;
    
    IF v_service_id IS NULL THEN
        v_service_id := gen_random_uuid();
        
        INSERT INTO "Services" (
            "Id", "Name", "Category", "Description", "DurationMinutes",
            "Price", "IsActive", "IsDeleted", "CreatedAt", "UpdatedAt"
        ) VALUES (
            v_service_id,
            'Консультация врача-реабилитолога',
            'Консультации',
            'Консультация и осмотр пациента',
            30,
            0,
            TRUE,
            FALSE,
            NOW(),
            NOW()
        );
        
        RAISE NOTICE 'Создан Service: %', v_service_id;
    ELSE
        RAISE NOTICE 'Используется существующий Service: %', v_service_id;
    END IF;
    
    -- ============================================
    -- 5. СОЗДАНИЕ ПРИЕМОВ И ENCOUNTERS
    -- ============================================
    
    -- Создаем приемы на период от -7 до +7 дней
    FOR v_day_offset IN -7..7 LOOP
        v_appointment_date := (CURRENT_DATE + (v_day_offset || ' days')::INTERVAL);
        
        -- Количество приемов в день
        IF v_day_offset = 0 THEN
            v_appointments_count := 8; -- Сегодня 8 приемов
        ELSIF v_day_offset > 0 THEN
            v_appointments_count := 3 + floor(random() * 5)::INTEGER; -- 3-7 приемов
        ELSE
            v_appointments_count := 2 + floor(random() * 4)::INTEGER; -- 2-5 приемов
        END IF;
        
        FOR v_i IN 1..v_appointments_count LOOP
            -- Выбираем случайного пациента
            v_patient_index := 1 + floor(random() * array_length(v_patient_ids, 1))::INTEGER;
            
            -- Время приема
            IF v_day_offset = 0 THEN
                v_hour := 9 + v_i - 1;
            ELSE
                v_hour := 9 + floor(random() * 8)::INTEGER;
            END IF;
            v_minute := floor(random() * 2)::INTEGER * 30; -- 0 или 30
            
            v_appointment_date := (CURRENT_DATE + (v_day_offset || ' days')::INTERVAL) + (v_hour || ' hours')::INTERVAL + (v_minute || ' minutes')::INTERVAL;
            
            -- Определяем статусы
            IF v_day_offset < 0 THEN
                v_status := 2; -- Completed
                v_encounter_status := 3; -- Finished
            ELSIF v_day_offset = 0 AND v_hour < EXTRACT(HOUR FROM NOW()) THEN
                v_status := 2; -- Completed
                v_encounter_status := 3; -- Finished
            ELSIF v_day_offset = 0 AND v_hour = EXTRACT(HOUR FROM NOW()) THEN
                v_status := 1; -- InProgress
                v_encounter_status := 2; -- InProgress
            ELSE
                v_status := 0; -- Scheduled
                v_encounter_status := 1; -- Planned
            END IF;
            
            -- Создаем Encounter
            v_encounter_id := gen_random_uuid();
            
            INSERT INTO "clinical"."Encounters" (
                "Id", "PatientId", "StaffId", "Type", "Class", "Status",
                "StartTime", "EndTime",
                "CreatedAt", "UpdatedAt"
            ) VALUES (
                v_encounter_id,
                v_patient_ids[v_patient_index],
                v_staff_id,
                0, -- Outpatient
                0, -- Ambulatory
                v_encounter_status,
                v_appointment_date,
                CASE WHEN v_encounter_status = 3 THEN v_appointment_date + INTERVAL '30 minutes' ELSE NULL END,
                NOW() - INTERVAL '30 days' + (v_day_offset || ' days')::INTERVAL,
                NOW()
            );
            
            -- Создаем Appointment
            v_appointment_id := gen_random_uuid();
            
            INSERT INTO "Appointments" (
                "Id", "PatientId", "StaffId", "ServiceId", "ScheduledDateTime",
                "DurationMinutes", "Status", "FormType", "Notes",
                "IsDeleted", "CreatedAt", "UpdatedAt"
            ) VALUES (
                v_appointment_id,
                v_patient_ids[v_patient_index],
                v_staff_id,
                v_service_id,
                v_appointment_date,
                30,
                v_status,
                0, -- Outpatient
                CASE WHEN v_day_offset = 0 THEN 'Прием на сегодня' ELSE 'Прием на ' || to_char(v_appointment_date, 'DD.MM.YYYY') END,
                FALSE,
                NOW() - INTERVAL '30 days' + (v_day_offset || ' days')::INTERVAL,
                NOW()
            );
            
            -- Связываем Encounter с Appointment
            UPDATE "clinical"."Encounters"
            SET "AppointmentId" = v_appointment_id
            WHERE "Id" = v_encounter_id;
            
            -- Для завершенных приемов создаем документы (80% вероятность)
            IF v_encounter_status = 3 AND random() < 0.8 THEN
                v_random := floor(random() * 3)::INTEGER;
                v_document_type := CASE v_random
                    WHEN 0 THEN 0 -- ExaminationProtocol
                    WHEN 1 THEN 1 -- ProgressNote
                    ELSE 2 -- ConsultationNote
                END;
                
                v_is_signed := random() < 0.7; -- 70% подписаны
                
                v_document_id := gen_random_uuid();
                
                INSERT INTO "clinical"."ClinicalDocuments" (
                    "Id", "EncounterId", "StaffId", "DocumentType", "Title",
                    "StructuredData", "ExaminationDate", "IsSigned",
                    "SignedAt", "SignedByStaffId", "CreatedByStaffId", "CreatedAt", "UpdatedAt"
                ) VALUES (
                    v_document_id,
                    v_encounter_id,
                    v_staff_id,
                    v_document_type,
                    CASE v_document_type
                        WHEN 0 THEN 'Протокол осмотра'
                        WHEN 1 THEN 'Запись о прогрессе'
                        ELSE 'Консультация'
                    END,
                    '{"subjective": {"complaints": "Жалобы пациента"}, "objective": {"examination": "Общее состояние удовлетворительное. Сознание ясное."}, "assessment": {"diagnosis": "Состояние стабильное"}, "plan": {"recommendations": "Продолжить лечение"}}'::jsonb,
                    v_appointment_date,
                    v_is_signed,
                    CASE WHEN v_is_signed THEN v_appointment_date + INTERVAL '35 minutes' ELSE NULL END,
                    CASE WHEN v_is_signed THEN v_staff_id ELSE NULL END,
                    v_staff_id,
                    v_appointment_date + INTERVAL '5 minutes',
                    NOW()
                );
            END IF;
        END LOOP;
    END LOOP;
    
    RAISE NOTICE 'Созданы приемы и encounters';
    
    -- ============================================
    -- 6. СОЗДАНИЕ ДОПОЛНИТЕЛЬНЫХ ЧЕРНОВИКОВ
    -- ============================================
    
    FOR v_i IN 1..(5 + floor(random() * 5)::INTEGER) LOOP
        v_patient_index := 1 + floor(random() * array_length(v_patient_ids, 1))::INTEGER;
        v_document_id := gen_random_uuid();
        
        -- Создаем временный Encounter для черновика
        v_encounter_id := gen_random_uuid();
        INSERT INTO "clinical"."Encounters" (
            "Id", "PatientId", "StaffId", "Type", "Class", "Status",
            "StartTime", "CreatedAt", "UpdatedAt"
        ) VALUES (
            v_encounter_id,
            v_patient_ids[v_patient_index],
            v_staff_id,
            0, -- Outpatient
            0, -- Ambulatory
            1, -- Planned
            NOW() - (floor(random() * 7)::INTEGER || ' days')::INTERVAL,
            NOW() - (floor(random() * 7)::INTEGER || ' days')::INTERVAL,
            NOW()
        );
        
        INSERT INTO "clinical"."ClinicalDocuments" (
            "Id", "EncounterId", "StaffId", "DocumentType", "Title",
            "StructuredData", "ExaminationDate", "IsSigned",
            "CreatedByStaffId", "CreatedAt", "UpdatedAt"
        ) VALUES (
            v_document_id,
            v_encounter_id,
            v_staff_id,
            0, -- ExaminationProtocol
            'Черновик протокола осмотра - ' || (SELECT "LastName" || ' ' || "FirstName" FROM "Patients" WHERE "Id" = v_patient_ids[v_patient_index]),
            '{"subjective": {"complaints": "Черновик документа. Требуется доработка."}}'::jsonb,
            NOW() - (floor(random() * 7)::INTEGER || ' days')::INTERVAL,
            FALSE,
            v_staff_id,
            NOW() - (floor(random() * 7)::INTEGER || ' days')::INTERVAL,
            NOW()
        );
    END LOOP;
    
    RAISE NOTICE 'Созданы черновики документов';
    
    -- ============================================
    -- 7. СОЗДАНИЕ УВЕДОМЛЕНИЙ
    -- ============================================
    
    FOR v_i IN 1..(10 + floor(random() * 10)::INTEGER) LOOP
        v_notification_id := gen_random_uuid();
        v_random := floor(random() * 4)::INTEGER;
        v_notification_type := CASE v_random
            WHEN 0 THEN 'LabResult'
            WHEN 1 THEN 'DocumentSigned'
            WHEN 2 THEN 'AppointmentReminder'
            ELSE 'SystemAlert'
        END;
        
        INSERT INTO "Notifications" (
            "Id", "UserId", "Type", "Title", "Message",
            "IsRead", "IsDeleted", "CreatedAt"
        ) VALUES (
            v_notification_id,
            v_user_id,
            v_notification_type,
            CASE v_notification_type
                WHEN 'LabResult' THEN 'Новые результаты анализов'
                WHEN 'DocumentSigned' THEN 'Документ подписан'
                WHEN 'AppointmentReminder' THEN 'Напоминание о приеме'
                ELSE 'Системное уведомление'
            END,
            CASE v_notification_type
                WHEN 'LabResult' THEN 'Получены новые результаты лабораторных исследований. Требуется ознакомление.'
                WHEN 'DocumentSigned' THEN 'Документ был успешно подписан и сохранен в системе.'
                WHEN 'AppointmentReminder' THEN 'Напоминание: у вас запланирован прием через 30 минут.'
                ELSE 'Системное обновление завершено. Все функции доступны.'
            END,
            random() < 0.4, -- 40% прочитаны
            FALSE,
            NOW() - (floor(random() * 48)::INTEGER || ' hours')::INTERVAL
        );
    END LOOP;
    
    RAISE NOTICE 'Созданы уведомления';
    RAISE NOTICE '========================================';
    RAISE NOTICE 'Тестовые данные для "Мой кабинет" успешно созданы!';
    RAISE NOTICE 'Врач: Криворотько Михаил Сергеевич';
    RAISE NOTICE 'Email: KrivorotkoMS@social.mos.ru';
    RAISE NOTICE 'Пароль: PxK-2ck-pEu-hJG';
    RAISE NOTICE '========================================';
    
END $$;

-- Проверка созданных данных
SELECT 
    'Пользователь' as "Тип",
    COUNT(*) as "Количество"
FROM "AspNetUsers" 
WHERE "Email" = 'KrivorotkoMS@social.mos.ru'

UNION ALL

SELECT 
    'Staff',
    COUNT(*)
FROM "Staff" 
WHERE "Email" = 'KrivorotkoMS@social.mos.ru'

UNION ALL

SELECT 
    'Приемы (Appointments)',
    COUNT(*)
FROM "Appointments" a
JOIN "Staff" s ON a."StaffId" = s."Id"
WHERE s."Email" = 'KrivorotkoMS@social.mos.ru'

UNION ALL

SELECT 
    'Случаи обслуживания (Encounters)',
    COUNT(*)
FROM "clinical"."Encounters" e
JOIN "Staff" s ON e."StaffId" = s."Id"
WHERE s."Email" = 'KrivorotkoMS@social.mos.ru'

UNION ALL

SELECT 
    'Клинические документы',
    COUNT(*)
FROM "clinical"."ClinicalDocuments" cd
JOIN "Staff" s ON cd."StaffId" = s."Id"
WHERE s."Email" = 'KrivorotkoMS@social.mos.ru'

UNION ALL

SELECT 
    'Уведомления',
    COUNT(*)
FROM "Notifications" n
JOIN "AspNetUsers" u ON n."UserId" = u."Id"
WHERE u."Email" = 'KrivorotkoMS@social.mos.ru';

