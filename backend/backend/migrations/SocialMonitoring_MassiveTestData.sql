-- Массовое заполнение тестовыми данными для модуля "Социальный мониторинг"
-- Генерирует большое количество записей для тестирования
-- Выполните этот скрипт в базе данных PostgreSQL

BEGIN;

DO $$
DECLARE
    operator_id uuid;
    admin_staff_id uuid;
    v_current_date date;
    call_date_time timestamp with time zone;
    scheduled_date timestamp with time zone;
    i integer;
    call_record_id uuid;
    appointment_id uuid;
    waiting_list_id uuid;
    blacklist_id uuid;
    random_status integer;
    random_floor integer;
    random_priority integer;
    random_gender integer;
    random_age integer;
    first_names text[] := ARRAY['Иван', 'Петр', 'Александр', 'Дмитрий', 'Сергей', 'Андрей', 'Алексей', 'Михаил', 'Николай', 'Владимир', 'Мария', 'Елена', 'Анна', 'Ольга', 'Татьяна', 'Наталья', 'Ирина', 'Светлана', 'Екатерина', 'Юлия'];
    last_names text[] := ARRAY['Иванов', 'Петров', 'Сидоров', 'Смирнов', 'Кузнецов', 'Попов', 'Соколов', 'Лебедев', 'Козлов', 'Новиков', 'Морозов', 'Петрова', 'Иванова', 'Смирнова', 'Кузнецова', 'Попова', 'Соколова', 'Лебедева', 'Козлова', 'Новикова'];
    middle_names text[] := ARRAY['Сергеевич', 'Петрович', 'Александрович', 'Дмитриевич', 'Иванович', 'Андреевич', 'Алексеевич', 'Михайлович', 'Николаевич', 'Владимирович', 'Сергеевна', 'Петровна', 'Александровна', 'Дмитриевна', 'Ивановна', 'Андреевна', 'Алексеевна', 'Михайловна', 'Николаевна', 'Владимировна'];
    streets text[] := ARRAY['Ленина', 'Пушкина', 'Гагарина', 'Мира', 'Советская', 'Центральная', 'Красная', 'Молодежная', 'Садовая', 'Новая'];
    diseases text[] := ARRAY['Последствия инсульта', 'Травма позвоночника', 'Последствия инфаркта миокарда', 'Рассеянный склероз', 'Грыжа межпозвоночного диска', 'Артрит', 'Остеохондроз', 'Последствия ДТП', 'Черепно-мозговая травма', 'Паралич'];
    icd_codes text[] := ARRAY['I69.3', 'S14.1', 'I25.9', 'G35', 'M51.2', 'M15.9', 'M42.9', 'S00-T88', 'S06', 'G82'];
    disability_groups text[] := ARRAY['I группа инвалидности', 'II группа инвалидности', 'III группа инвалидности', NULL];
    phone_prefix text[] := ARRAY['+7 (999)', '+7 (495)', '+7 (812)', '+7 (916)', '+7 (903)'];
    status_distribution integer[] := ARRAY[0, 0, 0, 1, 1, 2, 2, 3, 4, 4, 5, 6, 7, 8]; -- Больше новых и назначенных
BEGIN
    -- Получаем ID оператора и администратора
    SELECT "Id" INTO operator_id FROM "Staff" WHERE "IsActive" = true LIMIT 1;
    SELECT "Id" INTO admin_staff_id FROM "Staff" WHERE "IsActive" = true LIMIT 1;
    
    IF operator_id IS NULL THEN
        RAISE EXCEPTION 'Не найдено сотрудников в таблице Staff. Сначала создайте сотрудников.';
    END IF;
    
    v_current_date := CURRENT_DATE;
    
    -- ============================================
    -- 1. РЕЕСТР ЗВОНКОВ (CallRecords) - 100 записей
    -- ============================================
    
    RAISE NOTICE 'Создание записей звонков...';
    
    FOR i IN 1..100 LOOP
        call_record_id := gen_random_uuid();
        random_gender := (i % 2);
        random_age := 30 + (i % 40); -- Возраст от 30 до 70
        random_status := status_distribution[1 + (i % array_length(status_distribution, 1))];
        
        -- Генерируем номер звонка
        INSERT INTO "CallRecords" (
            "Id", "CallNumber", "FirstName", "LastName", "MiddleName", 
            "DateOfBirth", "Gender", "Phone", "Email", "Address",
            "DisabilityInfo", "DiseaseInfo", "ICD10Code", "Status", 
            "OperatorId", "Notes", "CallDateTime", "CreatedAt", "IsDeleted"
        ) VALUES (
            call_record_id,
            'CALL-' || TO_CHAR(v_current_date - INTERVAL '1 day' * (i % 60), 'YYYYMMDD') || '-' || LPAD(i::text, 4, '0'),
            first_names[1 + (i % array_length(first_names, 1))],
            last_names[1 + (i % array_length(last_names, 1))],
            middle_names[1 + (i % array_length(middle_names, 1))],
            (v_current_date - INTERVAL '1 year' * random_age)::date,
            random_gender,
            phone_prefix[1 + (i % array_length(phone_prefix, 1))] || ' ' || (100 + (i % 900))::text || '-' || (10 + (i % 90))::text || '-' || (10 + (i % 90))::text,
            LOWER(first_names[1 + (i % array_length(first_names, 1))]) || '.' || LOWER(last_names[1 + (i % array_length(last_names, 1))]) || i::text || '@example.com',
            'г. Москва, ул. ' || streets[1 + (i % array_length(streets, 1))] || ', д. ' || (1 + (i % 100))::text || ', кв. ' || (1 + (i % 200))::text,
            disability_groups[1 + (i % (array_length(disability_groups, 1) + 1))],
            diseases[1 + (i % array_length(diseases, 1))],
            icd_codes[1 + (i % array_length(icd_codes, 1))],
            random_status,
            operator_id,
            'Тестовая запись звонка #' || i || '. ' || 
            CASE 
                WHEN random_status = 0 THEN 'Новое обращение, требуется обработка.'
                WHEN random_status = 1 THEN 'Назначена отборочная комиссия.'
                WHEN random_status = 2 THEN 'Пройдена отборочная комиссия успешно.'
                WHEN random_status = 3 THEN 'Отклонено на отборочной комиссии.'
                WHEN random_status = 4 THEN 'Назначена врачебная комиссия.'
                WHEN random_status = 5 THEN 'Прошёл врачебную комиссию.'
                WHEN random_status = 6 THEN 'Отклонён на врачебной комиссии.'
                WHEN random_status = 7 THEN 'Добавлен в чёрный список.'
                ELSE 'Отменено.'
            END,
            (v_current_date - INTERVAL '1 day' * (i % 60))::timestamp with time zone + (INTERVAL '1 hour' * (9 + (i % 8))),
            (v_current_date - INTERVAL '1 day' * (i % 60))::timestamp with time zone + (INTERVAL '1 hour' * (9 + (i % 8))),
            false
        );
        
        -- Создаём записи на комиссии для части звонков
        IF random_status IN (1, 2, 3, 4, 5, 6) THEN
            appointment_id := gen_random_uuid();
            random_floor := 1 + (i % 2); -- 1 или 2 этаж
            
            INSERT INTO "CommitteeAppointments" (
                "Id", "CommitteeType", "Floor", "ScheduledDateTime", 
                "Status", "CallRecordId", "IsPassed", "ResultNotes", "ResultDate",
                "CreatedAt", "IsDeleted"
            ) VALUES (
                appointment_id,
                CASE WHEN random_status IN (1, 2, 3) THEN 0 ELSE 1 END, -- 0 = ОК, 1 = ВК
                random_floor,
                (v_current_date + INTERVAL '1 day' * (1 + (i % 30)))::timestamp with time zone + (INTERVAL '1 hour' * (9 + (i % 9))),
                CASE 
                    WHEN random_status IN (2, 3, 5, 6) THEN 2 -- Completed
                    ELSE 0 -- Scheduled
                END,
                call_record_id,
                CASE 
                    WHEN random_status IN (2, 5) THEN true
                    WHEN random_status IN (3, 6) THEN false
                    ELSE NULL
                END,
                CASE 
                    WHEN random_status IN (2, 3, 5, 6) THEN 
                        CASE 
                            WHEN random_status IN (2, 5) THEN 'Пациент прошёл комиссию успешно.'
                            ELSE 'Пациент не прошёл комиссию.'
                        END
                    ELSE NULL
                END,
                CASE 
                    WHEN random_status IN (2, 3, 5, 6) THEN 
                        (v_current_date + INTERVAL '1 day' * (1 + (i % 30)))::timestamp with time zone + (INTERVAL '1 hour' * (9 + (i % 9)))
                    ELSE NULL
                END,
                CURRENT_TIMESTAMP,
                false
            );
        END IF;
        
        -- Создаём записи в листе ожидания для части звонков
        IF random_status = 0 AND (i % 5 = 0) THEN -- Каждый 5-й новый звонок
            waiting_list_id := gen_random_uuid();
            random_floor := 1 + (i % 2);
            random_priority := (i % 4); -- 0-3 приоритет
            
            INSERT INTO "WaitingListEntries" (
                "Id", "CommitteeType", "Floor", "Priority", "CallRecordId",
                "AddedDate", "PreferredDate", "IsActive", "Notes", "CreatedAt", "IsDeleted"
            ) VALUES (
                waiting_list_id,
                (i % 2), -- 0 = ОК, 1 = ВК
                random_floor,
                random_priority,
                call_record_id,
                CURRENT_TIMESTAMP,
                (v_current_date + INTERVAL '1 day' * (7 + (i % 14))),
                true,
                'Добавлен в лист ожидания автоматически. Приоритет: ' || 
                CASE random_priority
                    WHEN 0 THEN 'Низкий'
                    WHEN 1 THEN 'Обычный'
                    WHEN 2 THEN 'Высокий'
                    ELSE 'Срочный'
                END,
                CURRENT_TIMESTAMP,
                false
            );
        END IF;
        
        -- Создаём записи в чёрном списке для части звонков
        IF random_status = 7 OR (i % 20 = 0) THEN -- Каждый 20-й или со статусом Blacklisted
            blacklist_id := gen_random_uuid();
            
            INSERT INTO "Blacklists" (
                "Id", "FirstName", "LastName", "MiddleName", "Phone",
                "Reason", "AddedDate", "AddedByStaffId", "CallRecordId",
                "IsActive", "Notes", "CreatedAt", "IsDeleted"
            )
            SELECT 
                blacklist_id,
                "FirstName", "LastName", "MiddleName", "Phone",
                CASE (i % 5)
                    WHEN 0 THEN 'Неоднократные нарушения правил поведения'
                    WHEN 1 THEN 'Агрессивное поведение по отношению к персоналу'
                    WHEN 2 THEN 'Предоставление поддельных документов'
                    WHEN 3 THEN 'Неоднократные неявки на комиссии без уважительной причины'
                    ELSE 'Другие нарушения'
                END,
                CURRENT_TIMESTAMP - INTERVAL '1 day' * (i % 30),
                admin_staff_id,
                call_record_id,
                true,
                'Добавлен в чёрный список. Запись #' || i,
                CURRENT_TIMESTAMP - INTERVAL '1 day' * (i % 30),
                false
            FROM "CallRecords"
            WHERE "Id" = call_record_id;
        END IF;
    END LOOP;
    
    -- ============================================
    -- 2. ДОПОЛНИТЕЛЬНЫЕ ЗАПИСИ НА КОМИССИИ (50 записей)
    -- ============================================
    
    RAISE NOTICE 'Создание дополнительных записей на комиссии...';
    
    FOR i IN 1..50 LOOP
        -- Получаем случайный звонок
        SELECT "Id" INTO call_record_id 
        FROM "CallRecords" 
        WHERE "IsDeleted" = false 
        ORDER BY RANDOM() 
        LIMIT 1;
        
        IF call_record_id IS NOT NULL THEN
            appointment_id := gen_random_uuid();
            random_floor := 1 + (i % 2);
            random_status := (i % 5); -- 0-4 статус
            
            INSERT INTO "CommitteeAppointments" (
                "Id", "CommitteeType", "Floor", "ScheduledDateTime", 
                "Status", "CallRecordId", "IsPassed", "ResultNotes", "ResultDate",
                "CreatedAt", "IsDeleted"
            ) VALUES (
                appointment_id,
                (i % 2), -- 0 = ОК, 1 = ВК
                random_floor,
                (v_current_date + INTERVAL '1 day' * (1 + (i % 60)))::timestamp with time zone + (INTERVAL '1 hour' * (9 + (i % 9))),
                random_status,
                call_record_id,
                CASE 
                    WHEN random_status = 2 AND (i % 2 = 0) THEN true
                    WHEN random_status = 2 AND (i % 2 = 1) THEN false
                    ELSE NULL
                END,
                CASE 
                    WHEN random_status = 2 THEN 
                        CASE 
                            WHEN (i % 2 = 0) THEN 'Комиссия пройдена успешно.'
                            ELSE 'Комиссия не пройдена.'
                        END
                    ELSE NULL
                END,
                CASE 
                    WHEN random_status = 2 THEN 
                        (v_current_date + INTERVAL '1 day' * (1 + (i % 60)))::timestamp with time zone + (INTERVAL '1 hour' * (9 + (i % 9)))
                    ELSE NULL
                END,
                CURRENT_TIMESTAMP,
                false
            );
        END IF;
    END LOOP;
    
    -- ============================================
    -- 3. ДОПОЛНИТЕЛЬНЫЕ ЗАПИСИ В ЛИСТ ОЖИДАНИЯ (30 записей)
    -- ============================================
    
    RAISE NOTICE 'Создание дополнительных записей в листе ожидания...';
    
    FOR i IN 1..30 LOOP
        -- Получаем случайный звонок
        SELECT "Id" INTO call_record_id 
        FROM "CallRecords" 
        WHERE "IsDeleted" = false 
        ORDER BY RANDOM() 
        LIMIT 1;
        
        IF call_record_id IS NOT NULL THEN
            waiting_list_id := gen_random_uuid();
            random_floor := 1 + (i % 2);
            random_priority := (i % 4);
            
            INSERT INTO "WaitingListEntries" (
                "Id", "CommitteeType", "Floor", "Priority", "CallRecordId",
                "AddedDate", "PreferredDate", "IsActive", "Notes", "CreatedAt", "IsDeleted"
            ) VALUES (
                waiting_list_id,
                (i % 2), -- 0 = ОК, 1 = ВК
                random_floor,
                random_priority,
                call_record_id,
                CURRENT_TIMESTAMP - INTERVAL '1 day' * (i % 30),
                (v_current_date + INTERVAL '1 day' * (1 + (i % 30))),
                (i % 10 != 0), -- Большинство активны
                'Запись в листе ожидания #' || i || '. Приоритет: ' || 
                CASE random_priority
                    WHEN 0 THEN 'Низкий'
                    WHEN 1 THEN 'Обычный'
                    WHEN 2 THEN 'Высокий'
                    ELSE 'Срочный'
                END,
                CURRENT_TIMESTAMP - INTERVAL '1 day' * (i % 30),
                false
            );
        END IF;
    END LOOP;
    
    -- ============================================
    -- 4. ДОПОЛНИТЕЛЬНЫЕ ЗАПИСИ В ЧЁРНОМ СПИСКЕ (20 записей)
    -- ============================================
    
    RAISE NOTICE 'Создание дополнительных записей в чёрном списке...';
    
    FOR i IN 1..20 LOOP
        blacklist_id := gen_random_uuid();
        
        INSERT INTO "Blacklists" (
            "Id", "FirstName", "LastName", "MiddleName", "Phone", "SNILS",
            "Reason", "AddedDate", "AddedByStaffId",
            "IsActive", "Notes", "CreatedAt", "IsDeleted"
        ) VALUES (
            blacklist_id,
            first_names[1 + (i % array_length(first_names, 1))],
            last_names[1 + (i % array_length(last_names, 1))],
            middle_names[1 + (i % array_length(middle_names, 1))],
            phone_prefix[1 + (i % array_length(phone_prefix, 1))] || ' ' || (200 + (i % 800))::text || '-' || (10 + (i % 90))::text || '-' || (10 + (i % 90))::text,
            CASE WHEN (i % 3 = 0) THEN (100 + i)::text || '-' || (200 + i)::text || '-' || (300 + i)::text || ' ' || (10 + (i % 90))::text ELSE NULL END,
            CASE (i % 6)
                WHEN 0 THEN 'Неоднократные нарушения правил поведения'
                WHEN 1 THEN 'Агрессивное поведение по отношению к персоналу'
                WHEN 2 THEN 'Предоставление поддельных документов'
                WHEN 3 THEN 'Неоднократные неявки на комиссии'
                WHEN 4 THEN 'Мошенничество'
                ELSE 'Другие нарушения'
            END,
            CURRENT_TIMESTAMP - INTERVAL '1 day' * (i % 90),
            admin_staff_id,
            (i % 5 != 0), -- Большинство активны
            'Запись в чёрном списке #' || i || '. Добавлена администратором.',
            CURRENT_TIMESTAMP - INTERVAL '1 day' * (i % 90),
            false
        );
    END LOOP;
    
    RAISE NOTICE '✅ Массовое заполнение тестовыми данными завершено!';
    RAISE NOTICE 'Создано:';
    RAISE NOTICE '  - 100 записей звонков';
    RAISE NOTICE '  - ~50+ записей на комиссии';
    RAISE NOTICE '  - ~30+ записей в листе ожидания';
    RAISE NOTICE '  - ~20+ записей в чёрном списке';
    
END $$;

COMMIT;

