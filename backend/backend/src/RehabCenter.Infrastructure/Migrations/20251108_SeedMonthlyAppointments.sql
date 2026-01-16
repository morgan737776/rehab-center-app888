-- Массовое создание назначений на весь месяц для сотрудников реабилитации
-- Назначает процедуры на всех активных пациентов для 15 новых сотрудников

DO $$
DECLARE
    staff_record RECORD;
    resource_id_var UUID;
    work_date DATE;
    start_date_var DATE;
    end_date_var DATE;
    appointment_time TIME;
    appointment_datetime TIMESTAMP WITH TIME ZONE;
    service_duration INT;
    service_id_var UUID;
    appointment_id UUID;
    form_type_value INT;
    course_id_var UUID;
    patient_id_var UUID;
    hour_slot INT;
    appointments_per_day INT;
    created_count INT := 0;
BEGIN
    -- Начало периода: сегодня
    start_date_var := CURRENT_DATE;
    -- Конец периода: через 30 дней
    end_date_var := start_date_var + INTERVAL '30 days';
    
    -- Получаем первый доступный ресурс
    SELECT "Id" INTO resource_id_var
    FROM "Resources"
    WHERE "IsActive" = true 
      AND "IsDeleted" = false
      AND ("Type" = 'Кабинет' OR "Type" = 'Процедурный кабинет')
    ORDER BY "Name"
    LIMIT 1;
    
    -- Итерируем по всем новым сотрудникам реабилитации
    FOR staff_record IN
        SELECT s."Id", s."Position", s."Specialization"
        FROM "Staff" s
        WHERE s."IsActive" = true 
          AND s."IsDeleted" = false
          AND s."Position" IN ('Реабилитолог', 'Специалист ЛФК', 'Массажист', 'Психолог', 'Врач')
          AND s."Email" LIKE '%@rehabcenter.local'
        ORDER BY s."CreatedAt" DESC
        LIMIT 15
    LOOP
        -- Получаем подходящую услугу для данного сотрудника
        SELECT s."Id", s."DurationMinutes"
        INTO service_id_var, service_duration
        FROM "Services" s
        WHERE s."IsActive" = true 
          AND s."IsDeleted" = false
          AND (
              -- Для реабилитологов - реабилитационные услуги
              (staff_record."Position" = 'Реабилитолог' AND (s."Category" LIKE '%Реабилитация%' OR s."Name" LIKE '%Реабилитация%'))
              OR
              -- Для ЛФК - ЛФК услуги
              (staff_record."Position" = 'Специалист ЛФК' AND (s."Category" LIKE '%ЛФК%' OR s."Name" LIKE '%ЛФК%' OR s."Name" LIKE '%Физкультура%'))
              OR
              -- Для массажистов - массаж
              (staff_record."Position" = 'Массажист' AND (s."Category" LIKE '%Массаж%' OR s."Name" LIKE '%Массаж%'))
              OR
              -- Для психологов - психологические услуги
              (staff_record."Position" = 'Психолог' AND (s."Category" LIKE '%Психология%' OR s."Name" LIKE '%Психология%' OR s."Name" LIKE '%Консультация%'))
              OR
              -- Для врачей - консультации и процедуры
              (staff_record."Position" = 'Врач' AND (s."Category" LIKE '%Консультация%' OR s."Category" LIKE '%Процедура%' OR s."Name" LIKE '%Консультация%'))
          )
        ORDER BY s."Name"
        LIMIT 1;
        
        -- Если нет специфичной услуги, берем любую активную
        IF service_id_var IS NULL THEN
            SELECT s."Id", s."DurationMinutes"
            INTO service_id_var, service_duration
            FROM "Services" s
            WHERE s."IsActive" = true 
              AND s."IsDeleted" = false
            ORDER BY s."Name"
            LIMIT 1;
        END IF;
        
        -- Если всё ещё нет услуги, пропускаем этого сотрудника
        IF service_id_var IS NULL THEN
            CONTINUE;
        END IF;
        
        service_duration := COALESCE(service_duration, 60);
        
        -- Получаем список активных пациентов
        -- Создаем назначения для каждого рабочего дня
        work_date := start_date_var;
        
        WHILE work_date <= end_date_var LOOP
            -- Пропускаем выходные (суббота=6, воскресенье=0) с вероятностью 90%
            IF EXTRACT(DOW FROM work_date) IN (0, 6) THEN
                IF RANDOM() < 0.9 THEN
                    work_date := work_date + INTERVAL '1 day';
                    CONTINUE;
                END IF;
            END IF;
            
            -- Определяем количество назначений в день (3-6)
            appointments_per_day := 3 + FLOOR(RANDOM() * 4)::INT;
            
            -- Создаем назначения на этот день
            FOR hour_slot IN 0..(appointments_per_day - 1) LOOP
                -- Время назначения: с 9:00 до 16:00, интервалы по 60-90 минут
                appointment_time := TIME '09:00' + (hour_slot * INTERVAL '75 minutes') + (FLOOR(RANDOM() * 30)::INT * INTERVAL '1 minute');
                
                -- Формируем полную дату и время
                appointment_datetime := (work_date + appointment_time) AT TIME ZONE 'UTC';
                
                -- Проверяем, нет ли конфликта по времени у этого сотрудника
                IF EXISTS (
                    SELECT 1
                    FROM "Appointments" a
                    WHERE a."StaffId" = staff_record."Id"
                      AND a."ScheduledDateTime" < appointment_datetime + (service_duration || ' minutes')::INTERVAL
                      AND a."ScheduledDateTime" + (a."DurationMinutes" || ' minutes')::INTERVAL > appointment_datetime
                      AND NOT a."IsDeleted"
                ) THEN
                    -- Пропускаем этот слот, если есть конфликт
                    CONTINUE;
                END IF;
                
                -- Выбираем случайного пациента
                SELECT p."Id", 
                       COALESCE(rc."Id", NULL),
                       COALESCE(rc."FormType", CASE WHEN RANDOM() < 0.7 THEN 0 ELSE 1 END)
                INTO patient_id_var, course_id_var, form_type_value
                FROM "Patients" p
                LEFT JOIN "RehabilitationCourses" rc 
                    ON rc."PatientId" = p."Id" 
                   AND rc."Status" = 1 
                   AND NOT rc."IsDeleted"
                WHERE NOT p."IsDeleted"
                ORDER BY RANDOM()
                LIMIT 1;
                
                -- Если нет пациентов, пропускаем
                IF patient_id_var IS NULL THEN
                    CONTINUE;
                END IF;
                
                -- Пропускаем мобильную форму для массовых назначений
                IF form_type_value = 2 THEN
                    form_type_value := CASE WHEN RANDOM() < 0.7 THEN 0 ELSE 1 END;
                    course_id_var := NULL;
                END IF;
                
                -- Генерируем уникальный ID
                appointment_id := gen_random_uuid();
                
                -- Вставляем назначение
                INSERT INTO "Appointments" (
                    "Id",
                    "PatientId",
                    "CourseId",
                    "ServiceId",
                    "StaffId",
                    "ResourceId",
                    "FormType",
                    "ScheduledDateTime",
                    "DurationMinutes",
                    "Status",
                    "CreatedAt",
                    "IsDeleted"
                )
                VALUES (
                    appointment_id,
                    patient_id_var,
                    course_id_var,
                    service_id_var,
                    staff_record."Id",
                    CASE WHEN form_type_value != 2 THEN resource_id_var ELSE NULL END,
                    form_type_value,
                    appointment_datetime,
                    service_duration,
                    0, -- Scheduled
                    CURRENT_TIMESTAMP,
                    false
                )
                ON CONFLICT ("Id") DO NOTHING;
                
                created_count := created_count + 1;
            END LOOP;
            
            -- Переходим к следующему дню
            work_date := work_date + INTERVAL '1 day';
        END LOOP;
    END LOOP;
    
    RAISE NOTICE 'Создано назначений: %', created_count;
END $$;

-- Вставляем запись о миграции
INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20251108_SeedMonthlyAppointments', '8.0.0')
ON CONFLICT ("MigrationId") DO NOTHING;
