-- Генерация максимального количества тестовых данных для модуля "Социальный мониторинг"
-- Включает: реестр звонков, записи на комиссии, лист ожидания, черный список, члены комиссий

DO $$
DECLARE
    -- Переменные для сотрудников
    staff_ids uuid[];
    operator_ids uuid[];
    doctor_ids uuid[];
    staff_count INT;
    operator_count INT;
    doctor_count INT;
    
    -- Переменные для генерации
    i INT;
    j INT;
    call_record_id uuid;
    appointment_id uuid;
    waiting_list_id uuid;
    blacklist_id uuid;
    member_id uuid;
    random_date TIMESTAMP WITH TIME ZONE;
    random_status INT;
    random_committee_type INT;
    random_floor INT;
    random_priority INT;
    random_staff_idx INT;
    random_phone TEXT;
    random_name TEXT;
    first_names TEXT[] := ARRAY['Иван', 'Петр', 'Сергей', 'Александр', 'Дмитрий', 'Андрей', 'Михаил', 'Николай', 'Владимир', 'Алексей', 'Мария', 'Анна', 'Елена', 'Ольга', 'Татьяна', 'Наталья', 'Ирина', 'Светлана', 'Екатерина', 'Юлия'];
    last_names TEXT[] := ARRAY['Иванов', 'Петров', 'Сидоров', 'Смирнов', 'Козлов', 'Новиков', 'Морозов', 'Петров', 'Волков', 'Соколов', 'Лебедев', 'Кузнецов', 'Новиков', 'Федоров', 'Морозов', 'Волков', 'Алексеев', 'Лебедев', 'Семенов', 'Егоров'];
    middle_names TEXT[] := ARRAY['Иванович', 'Петрович', 'Сергеевич', 'Александрович', 'Дмитриевич', 'Андреевич', 'Михайлович', 'Николаевич', 'Владимирович', 'Алексеевич', 'Ивановна', 'Петровна', 'Сергеевна', 'Александровна', 'Дмитриевна', 'Андреевна', 'Михайловна', 'Николаевна', 'Владимировна', 'Алексеевна'];
    streets TEXT[] := ARRAY['Ленина', 'Пушкина', 'Гагарина', 'Мира', 'Советская', 'Центральная', 'Молодежная', 'Садовская', 'Новая', 'Заречная'];
    cities TEXT[] := ARRAY['Москва', 'Санкт-Петербург', 'Новосибирск', 'Екатеринбург', 'Казань', 'Нижний Новгород', 'Челябинск', 'Самара', 'Омск', 'Ростов-на-Дону'];
    disability_info TEXT[] := ARRAY['Инвалидность 1 группы', 'Инвалидность 2 группы', 'Инвалидность 3 группы', 'Ребенок-инвалид', 'Без инвалидности'];
    disease_info TEXT[] := ARRAY['Гипертония', 'Сахарный диабет', 'Артрит', 'Остеохондроз', 'Бронхиальная астма', 'ИБС', 'Гастрит', 'Язва желудка'];
    icd10_codes TEXT[] := ARRAY['I10', 'E11', 'M15', 'M42', 'J45', 'I20', 'K29', 'K25', 'G93', 'M79.3'];
    reasons TEXT[] := ARRAY['Неоднократные нарушения правил поведения', 'Отказ от лечения', 'Агрессивное поведение', 'Неявка на комиссию более 3 раз', 'Мошенничество', 'Нарушение договора'];
    roles TEXT[] := ARRAY['Председатель', 'Член комиссии', 'Секретарь', 'Эксперт'];
    
    -- Счетчики
    call_records_created INT := 0;
    appointments_created INT := 0;
    waiting_list_created INT := 0;
    blacklist_created INT := 0;
    members_created INT := 0;
BEGIN
    -- Получаем всех активных сотрудников
    SELECT ARRAY_AGG("Id") INTO staff_ids
    FROM "Staff"
    WHERE "IsActive" = true AND "IsDeleted" = false;
    
    staff_count := array_length(staff_ids, 1);
    
    IF staff_count IS NULL OR staff_count = 0 THEN
        RAISE EXCEPTION 'Нет активных сотрудников в базе данных';
    END IF;
    
    -- Разделяем на операторов и врачей
    SELECT ARRAY_AGG("Id") INTO operator_ids
    FROM "Staff"
    WHERE "IsActive" = true 
      AND "IsDeleted" = false
      AND ("Position" LIKE '%Регистратор%' OR "Position" LIKE '%Оператор%' OR "Position" LIKE '%Администратор%')
    LIMIT 10;
    
    operator_count := array_length(operator_ids, 1);
    IF operator_count IS NULL OR operator_count = 0 THEN
        -- Если нет операторов, берем любых сотрудников
        operator_ids := staff_ids[1:LEAST(5, staff_count)];
        operator_count := array_length(operator_ids, 1);
    END IF;
    
    SELECT ARRAY_AGG("Id") INTO doctor_ids
    FROM "Staff"
    WHERE "IsActive" = true 
      AND "IsDeleted" = false
      AND ("Position" LIKE '%Врач%' OR "Position" LIKE '%Реабилитолог%' OR "Position" LIKE '%Психолог%')
    LIMIT 20;
    
    doctor_count := array_length(doctor_ids, 1);
    IF doctor_count IS NULL OR doctor_count = 0 THEN
        -- Если нет врачей, берем любых сотрудников
        doctor_ids := staff_ids;
        doctor_count := array_length(doctor_ids, 1);
    END IF;
    
    RAISE NOTICE 'Найдено сотрудников: %, операторов: %, врачей: %', staff_count, operator_count, doctor_count;
    
    -- ==========================================
    -- 1. ГЕНЕРАЦИЯ РЕЕСТРА ЗВОНКОВ (CallRecords)
    -- ==========================================
    -- Создаем 200 записей звонков с различными статусами и параметрами
    
    FOR i IN 1..200 LOOP
        call_record_id := gen_random_uuid();
        random_date := NOW() - (INTERVAL '1 day' * (FLOOR(RANDOM() * 90)::INT)); -- За последние 90 дней
        random_status := FLOOR(RANDOM() * 9)::INT; -- 0-8
        random_staff_idx := (FLOOR(RANDOM() * operator_count)::INT) + 1;
        
        -- Генерация случайных данных
        random_phone := '+7 (9' || LPAD(FLOOR(RANDOM() * 10)::TEXT, 1, '0') || ') ' || 
                       LPAD(FLOOR(RANDOM() * 1000)::TEXT, 3, '0') || '-' ||
                       LPAD(FLOOR(RANDOM() * 100)::TEXT, 2, '0') || '-' ||
                       LPAD(FLOOR(RANDOM() * 100)::TEXT, 2, '0');
        
        INSERT INTO "CallRecords" (
            "Id",
            "CallNumber",
            "FirstName",
            "LastName",
            "MiddleName",
            "DateOfBirth",
            "Gender",
            "Phone",
            "Email",
            "Address",
            "AddressLatitude",
            "AddressLongitude",
            "DisabilityInfo",
            "DiseaseInfo",
            "ICD10Code",
            "Status",
            "OperatorId",
            "Notes",
            "CallDateTime",
            "CreatedAt",
            "IsDeleted"
        )
        VALUES (
            call_record_id,
            'CALL-' || TO_CHAR(NOW(), 'YYYYMMDD') || '-' || LPAD(i::TEXT, 6, '0'),
            first_names[(FLOOR(RANDOM() * array_length(first_names, 1))::INT) + 1],
            last_names[(FLOOR(RANDOM() * array_length(last_names, 1))::INT) + 1],
            CASE WHEN RANDOM() < 0.8 THEN middle_names[(FLOOR(RANDOM() * array_length(middle_names, 1))::INT) + 1] ELSE NULL END,
            CASE WHEN RANDOM() < 0.7 THEN (NOW() - (INTERVAL '1 year' * (20 + FLOOR(RANDOM() * 60)::INT)))::DATE ELSE NULL END,
            CASE WHEN RANDOM() < 0.5 THEN 0 ELSE 1 END,
            CASE WHEN RANDOM() < 0.9 THEN random_phone ELSE NULL END,
            CASE WHEN RANDOM() < 0.3 THEN LOWER(first_names[(FLOOR(RANDOM() * array_length(first_names, 1))::INT) + 1]) || '.' || LOWER(last_names[(FLOOR(RANDOM() * array_length(last_names, 1))::INT) + 1]) || '@example.com' ELSE NULL END,
            CASE WHEN RANDOM() < 0.8 THEN 'г. ' || cities[(FLOOR(RANDOM() * array_length(cities, 1))::INT) + 1] || ', ул. ' || streets[(FLOOR(RANDOM() * array_length(streets, 1))::INT) + 1] || ', д. ' || (FLOOR(RANDOM() * 100)::INT + 1)::TEXT ELSE NULL END,
            CASE WHEN RANDOM() < 0.6 THEN 55.0 + (RANDOM() * 2.0) ELSE NULL END, -- Широта для Москвы и окрестностей
            CASE WHEN RANDOM() < 0.6 THEN 37.0 + (RANDOM() * 2.0) ELSE NULL END, -- Долгота
            CASE WHEN RANDOM() < 0.6 THEN disability_info[(FLOOR(RANDOM() * array_length(disability_info, 1))::INT) + 1] ELSE NULL END,
            CASE WHEN RANDOM() < 0.5 THEN disease_info[(FLOOR(RANDOM() * array_length(disease_info, 1))::INT) + 1] ELSE NULL END,
            CASE WHEN RANDOM() < 0.4 THEN icd10_codes[(FLOOR(RANDOM() * array_length(icd10_codes, 1))::INT) + 1] ELSE NULL END,
            random_status,
            operator_ids[random_staff_idx],
            CASE WHEN RANDOM() < 0.5 THEN 'Заметки оператора: ' || (ARRAY['Пациент обратился по телефону', 'Требуется срочная запись', 'Необходима консультация', 'Пациент просит перезвонить'])[(FLOOR(RANDOM() * 4)::INT) + 1] ELSE NULL END,
            random_date,
            random_date,
            false
        );
        
        call_records_created := call_records_created + 1;
    END LOOP;
    
    RAISE NOTICE 'Создано записей звонков: %', call_records_created;
    
    -- ==========================================
    -- 2. ГЕНЕРАЦИЯ ЗАПИСЕЙ НА КОМИССИИ (CommitteeAppointments)
    -- ==========================================
    -- Создаем 150 записей на комиссии для разных типов и комиссий
    
    FOR i IN 1..150 LOOP
        appointment_id := gen_random_uuid();
        random_committee_type := FLOOR(RANDOM() * 2)::INT; -- 0 = Screening, 1 = MedicalCommission
        random_floor := (FLOOR(RANDOM() * 3)::INT) + 1; -- 1, 2, 3 комиссия
        random_date := NOW() + (INTERVAL '1 day' * (FLOOR(RANDOM() * 60)::INT)); -- На ближайшие 60 дней
        random_date := (DATE_TRUNC('day', random_date) + INTERVAL '9 hours' + (INTERVAL '30 minutes' * (FLOOR(RANDOM() * 14)::INT))); -- С 9:00 до 16:00, каждые 30 минут
        random_status := CASE 
            WHEN random_date < NOW() THEN FLOOR(RANDOM() * 5)::INT -- Прошедшие: 0-4
            ELSE 0 -- Будущие: только Scheduled
        END;
        
        -- Выбираем случайную запись звонка
        SELECT "Id" INTO call_record_id
        FROM "CallRecords"
        WHERE "IsDeleted" = false
        ORDER BY RANDOM()
        LIMIT 1;
        
        IF call_record_id IS NULL THEN
            CONTINUE;
        END IF;
        
        INSERT INTO "CommitteeAppointments" (
            "Id",
            "CommitteeType",
            "Floor",
            "ScheduledDateTime",
            "ActualStartDateTime",
            "ActualEndDateTime",
            "Status",
            "CallRecordId",
            "PatientId",
            "IsPassed",
            "ResultNotes",
            "ResultDate",
            "CreatedAt",
            "IsDeleted"
        )
        VALUES (
            appointment_id,
            random_committee_type,
            random_floor,
            random_date,
            CASE WHEN random_status IN (1, 2) THEN random_date + (INTERVAL '1 minute' * (FLOOR(RANDOM() * 10)::INT - 5)) ELSE NULL END, -- ±5 минут
            CASE WHEN random_status = 2 THEN random_date + (INTERVAL '1 minute' * (30 + FLOOR(RANDOM() * 60)::INT)) ELSE NULL END, -- 30-90 минут
            random_status,
            call_record_id,
            NULL, -- PatientId будет заполнен позже, если есть связь
            CASE WHEN random_status = 2 THEN (RANDOM() < 0.8) ELSE NULL END, -- 80% проходят комиссию
            CASE WHEN random_status = 2 THEN 
                CASE WHEN RANDOM() < 0.8 THEN 
                    'Комиссия пройдена успешно. Рекомендовано назначить курс реабилитации. ' ||
                    (ARRAY['Пациент соответствует критериям', 'Рекомендована стационарная форма', 'Рекомендована амбулаторная форма', 'Требуется дополнительное обследование'])[(FLOOR(RANDOM() * 4)::INT) + 1]
                ELSE 
                    'Комиссия не пройдена. ' ||
                    (ARRAY['Недостаточно показаний для реабилитации', 'Противопоказания', 'Требуется дополнительное лечение', 'Не соответствует критериям'])[(FLOOR(RANDOM() * 4)::INT) + 1]
                END
            ELSE NULL END,
            CASE WHEN random_status = 2 THEN random_date + (INTERVAL '1 minute' * (30 + FLOOR(RANDOM() * 60)::INT)) ELSE NULL END,
            NOW() - (INTERVAL '1 day' * (FLOOR(RANDOM() * 30)::INT)),
            false
        );
        
        appointments_created := appointments_created + 1;
        
        -- Добавляем членов комиссии (3-5 человек)
        FOR j IN 1..(3 + FLOOR(RANDOM() * 3)::INT) LOOP
            member_id := gen_random_uuid();
            random_staff_idx := (FLOOR(RANDOM() * doctor_count)::INT) + 1;
            
            INSERT INTO "CommitteeMembers" (
                "Id",
                "CommitteeAppointmentId",
                "StaffId",
                "Role",
                "IsPresent",
                "Notes",
                "CreatedAt",
                "IsDeleted"
            )
            VALUES (
                member_id,
                appointment_id,
                doctor_ids[random_staff_idx],
                roles[(FLOOR(RANDOM() * array_length(roles, 1))::INT) + 1],
                CASE WHEN random_status IN (1, 2) THEN (RANDOM() < 0.9) ELSE false END, -- 90% присутствуют на завершенных
                CASE WHEN random_status = 2 AND RANDOM() < 0.3 THEN 'Присутствовал на комиссии. Голосовал за/против.' ELSE NULL END,
                NOW(),
                false
            );
            
            members_created := members_created + 1;
        END LOOP;
    END LOOP;
    
    RAISE NOTICE 'Создано записей на комиссии: %', appointments_created;
    RAISE NOTICE 'Создано членов комиссий: %', members_created;
    
    -- ==========================================
    -- 3. ГЕНЕРАЦИЯ ЛИСТА ОЖИДАНИЯ (WaitingListEntries)
    -- ==========================================
    -- Создаем 100 записей в листе ожидания
    
    FOR i IN 1..100 LOOP
        waiting_list_id := gen_random_uuid();
        random_committee_type := FLOOR(RANDOM() * 2)::INT;
        random_floor := (FLOOR(RANDOM() * 3)::INT) + 1;
        random_priority := FLOOR(RANDOM() * 4)::INT; -- 0-3
        random_date := NOW() + (INTERVAL '1 day' * (FLOOR(RANDOM() * 30)::INT));
        
        -- Выбираем случайную запись звонка, которая еще не имеет записи на комиссию
        SELECT cr."Id" INTO call_record_id
        FROM "CallRecords" cr
        LEFT JOIN "CommitteeAppointments" ca ON ca."CallRecordId" = cr."Id" AND ca."IsDeleted" = false
        WHERE cr."IsDeleted" = false
          AND cr."Status" IN (0, 1, 4) -- New, ScreeningAssigned, MedicalCommissionAssigned
          AND ca."Id" IS NULL
        ORDER BY RANDOM()
        LIMIT 1;
        
        IF call_record_id IS NULL THEN
            -- Если нет подходящих записей, берем любую
            SELECT "Id" INTO call_record_id
            FROM "CallRecords"
            WHERE "IsDeleted" = false
            ORDER BY RANDOM()
            LIMIT 1;
        END IF;
        
        IF call_record_id IS NULL THEN
            CONTINUE;
        END IF;
        
        INSERT INTO "WaitingListEntries" (
            "Id",
            "CallRecordId",
            "PatientId",
            "CommitteeType",
            "Floor",
            "Priority",
            "PreferredDate",
            "PreferredTimeRange",
            "AddedDate",
            "AssignedDate",
            "Notes",
            "IsActive",
            "CreatedAt",
            "IsDeleted"
        )
        VALUES (
            waiting_list_id,
            call_record_id,
            NULL,
            random_committee_type,
            random_floor,
            random_priority,
            random_date,
            (ARRAY['Утро (9:00-12:00)', 'День (12:00-15:00)', 'Вечер (15:00-18:00)', 'Любое время'])[(FLOOR(RANDOM() * 4)::INT) + 1],
            NOW() - (INTERVAL '1 day' * (FLOOR(RANDOM() * 60)::INT)),
            CASE WHEN RANDOM() < 0.2 THEN random_date ELSE NULL END, -- 20% уже назначены
            CASE WHEN RANDOM() < 0.5 THEN 
                'Запись в лист ожидания. ' ||
                (ARRAY['Срочно требуется запись', 'Ожидает освобождения слота', 'Предпочтительное время: утро', 'Пациент просит перезвонить'])[(FLOOR(RANDOM() * 4)::INT) + 1]
            ELSE NULL END,
            (RANDOM() < 0.85), -- 85% активны
            NOW() - (INTERVAL '1 day' * (FLOOR(RANDOM() * 60)::INT)),
            false
        );
        
        waiting_list_created := waiting_list_created + 1;
    END LOOP;
    
    RAISE NOTICE 'Создано записей в листе ожидания: %', waiting_list_created;
    
    -- ==========================================
    -- 4. ГЕНЕРАЦИЯ ЧЕРНОГО СПИСКА (Blacklists)
    -- ==========================================
    -- Создаем 30 записей в черном списке
    
    FOR i IN 1..30 LOOP
        blacklist_id := gen_random_uuid();
        random_staff_idx := (FLOOR(RANDOM() * operator_count)::INT) + 1;
        random_phone := '+7 (9' || LPAD(FLOOR(RANDOM() * 10)::TEXT, 1, '0') || ') ' || 
                       LPAD(FLOOR(RANDOM() * 1000)::TEXT, 3, '0') || '-' ||
                       LPAD(FLOOR(RANDOM() * 100)::TEXT, 2, '0') || '-' ||
                       LPAD(FLOOR(RANDOM() * 100)::TEXT, 2, '0');
        
        -- С вероятностью 30% связываем с записью звонка
        SELECT "Id" INTO call_record_id
        FROM "CallRecords"
        WHERE "IsDeleted" = false
        ORDER BY RANDOM()
        LIMIT 1;
        
        INSERT INTO "Blacklists" (
            "Id",
            "FirstName",
            "LastName",
            "MiddleName",
            "Phone",
            "SNILS",
            "Reason",
            "AddedByStaffId",
            "CommitteeAppointmentId",
            "CallRecordId",
            "Notes",
            "AddedDate",
            "IsActive",
            "CreatedAt",
            "IsDeleted"
        )
        VALUES (
            blacklist_id,
            first_names[(FLOOR(RANDOM() * array_length(first_names, 1))::INT) + 1],
            last_names[(FLOOR(RANDOM() * array_length(last_names, 1))::INT) + 1],
            CASE WHEN RANDOM() < 0.7 THEN middle_names[(FLOOR(RANDOM() * array_length(middle_names, 1))::INT) + 1] ELSE NULL END,
            CASE WHEN RANDOM() < 0.8 THEN random_phone ELSE NULL END,
            CASE WHEN RANDOM() < 0.5 THEN 
                LPAD(FLOOR(RANDOM() * 1000)::TEXT, 3, '0') || '-' ||
                LPAD(FLOOR(RANDOM() * 1000)::TEXT, 3, '0') || '-' ||
                LPAD(FLOOR(RANDOM() * 1000)::TEXT, 3, '0') || ' ' ||
                LPAD(FLOOR(RANDOM() * 100)::TEXT, 2, '0')
            ELSE NULL END,
            reasons[(FLOOR(RANDOM() * array_length(reasons, 1))::INT) + 1],
            operator_ids[random_staff_idx],
            NULL,
            CASE WHEN RANDOM() < 0.3 THEN call_record_id ELSE NULL END,
            CASE WHEN RANDOM() < 0.6 THEN 
                'Добавлен в черный список. ' ||
                (ARRAY['После жалоб от персонала', 'Нарушение правил поведения', 'Мошенничество', 'Неоднократные нарушения'])[(FLOOR(RANDOM() * 4)::INT) + 1]
            ELSE NULL END,
            NOW() - (INTERVAL '1 day' * (FLOOR(RANDOM() * 180)::INT)), -- За последние 180 дней
            (RANDOM() < 0.9), -- 90% активны
            NOW() - (INTERVAL '1 day' * (FLOOR(RANDOM() * 180)::INT)),
            false
        );
        
        blacklist_created := blacklist_created + 1;
    END LOOP;
    
    RAISE NOTICE 'Создано записей в черном списке: %', blacklist_created;
    
    -- Итоговая статистика
    RAISE NOTICE '========================================';
    RAISE NOTICE 'ИТОГОВАЯ СТАТИСТИКА:';
    RAISE NOTICE 'Записей звонков: %', call_records_created;
    RAISE NOTICE 'Записей на комиссии: %', appointments_created;
    RAISE NOTICE 'Членов комиссий: %', members_created;
    RAISE NOTICE 'Записей в листе ожидания: %', waiting_list_created;
    RAISE NOTICE 'Записей в черном списке: %', blacklist_created;
    RAISE NOTICE '========================================';
    
END $$;

-- Вставляем запись о миграции
INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20251108_SeedSocialMonitoringData', '8.0.0')
ON CONFLICT ("MigrationId") DO NOTHING;

