-- Тестовые данные для модуля "Социальный мониторинг"
-- Выполните этот скрипт в базе данных PostgreSQL

BEGIN;

-- Получаем ID оператора (первого сотрудника с ролью Operator или любого сотрудника)
DO $$
DECLARE
    operator_id uuid;
    admin_staff_id uuid;
    v_current_date date;
    call_date_time timestamp with time zone;
    scheduled_date timestamp with time zone;
BEGIN
    -- Получаем ID оператора (первого сотрудника)
    SELECT "Id" INTO operator_id 
    FROM "Staff" 
    LIMIT 1;
    
    -- Получаем ID администратора (для чёрного списка)
    SELECT "Id" INTO admin_staff_id 
    FROM "Staff" 
    LIMIT 1;
    
    -- Если нет сотрудников, создаём тестового
    IF operator_id IS NULL THEN
        RAISE EXCEPTION 'Не найдено сотрудников в таблице Staff. Сначала создайте сотрудников.';
    END IF;
    
    v_current_date := CURRENT_DATE;
    call_date_time := (v_current_date - INTERVAL '7 days')::timestamp with time zone;
    scheduled_date := (v_current_date + INTERVAL '3 days')::timestamp with time zone;
    
    -- ============================================
    -- 1. РЕЕСТР ЗВОНКОВ (CallRecords)
    -- ============================================
    
    -- Звонок 1: Новый звонок
    INSERT INTO "CallRecords" (
        "Id", "CallNumber", "FirstName", "LastName", "MiddleName", 
        "DateOfBirth", "Gender", "Phone", "Email", "Address",
        "DisabilityInfo", "DiseaseInfo", "ICD10Code", "Status", 
        "OperatorId", "Notes", "CallDateTime", "CreatedAt", "IsDeleted"
    ) VALUES (
        gen_random_uuid(),
        'CALL-' || TO_CHAR(v_current_date - INTERVAL '7 days', 'YYYYMMDD') || '-0001',
        'Иван', 'Петров', 'Сергеевич',
        (v_current_date - INTERVAL '45 years')::date, 0, -- Мужской
        '+7 (999) 123-45-67', 'ivan.petrov@example.com', 'г. Москва, ул. Ленина, д. 10, кв. 5',
        'III группа инвалидности', 'Последствия инсульта', 'I69.3',
        0, -- New
        operator_id,
        'Пациент обратился по поводу реабилитации после инсульта. Требуется консультация.',
        call_date_time,
        call_date_time,
        false
    );
    
    -- Звонок 2: Назначено ОК
    INSERT INTO "CallRecords" (
        "Id", "CallNumber", "FirstName", "LastName", "MiddleName", 
        "DateOfBirth", "Gender", "Phone", "Email", "Address",
        "DisabilityInfo", "DiseaseInfo", "ICD10Code", "Status", 
        "OperatorId", "Notes", "CallDateTime", "CreatedAt", "IsDeleted"
    ) VALUES (
        gen_random_uuid(),
        'CALL-' || TO_CHAR(v_current_date - INTERVAL '5 days', 'YYYYMMDD') || '-0002',
        'Мария', 'Иванова', 'Александровна',
        (v_current_date - INTERVAL '38 years')::date, 1, -- Женский
        '+7 (999) 234-56-78', 'maria.ivanova@example.com', 'г. Москва, ул. Пушкина, д. 20, кв. 12',
        'II группа инвалидности', 'Травма позвоночника', 'S14.1',
        1, -- ScreeningAssigned
        operator_id,
        'Пациентка после травмы позвоночника. Назначена отборочная комиссия.',
        (call_date_time + INTERVAL '2 days'),
        (call_date_time + INTERVAL '2 days'),
        false
    );
    
    -- Звонок 3: Пройдено ОК, назначено ВК
    INSERT INTO "CallRecords" (
        "Id", "CallNumber", "FirstName", "LastName", "MiddleName", 
        "DateOfBirth", "Gender", "Phone", "Email", "Address",
        "DisabilityInfo", "DiseaseInfo", "ICD10Code", "Status", 
        "OperatorId", "Notes", "CallDateTime", "CreatedAt", "IsDeleted"
    ) VALUES (
        gen_random_uuid(),
        'CALL-' || TO_CHAR(v_current_date - INTERVAL '10 days', 'YYYYMMDD') || '-0003',
        'Александр', 'Сидоров', 'Владимирович',
        (v_current_date - INTERVAL '52 years')::date, 0, -- Мужской
        '+7 (999) 345-67-89', 'alex.sidorov@example.com', 'г. Москва, ул. Гагарина, д. 15, кв. 8',
        'I группа инвалидности', 'Последствия инфаркта миокарда', 'I25.9',
        4, -- MedicalCommissionAssigned
        operator_id,
        'Пациент прошёл отборочную комиссию. Назначена врачебная комиссия.',
        (call_date_time - INTERVAL '3 days'),
        (call_date_time - INTERVAL '3 days'),
        false
    );
    
    -- Звонок 4: Прошёл ВК (готов к созданию ЭМК)
    INSERT INTO "CallRecords" (
        "Id", "CallNumber", "FirstName", "LastName", "MiddleName", 
        "DateOfBirth", "Gender", "Phone", "Email", "Address",
        "DisabilityInfo", "DiseaseInfo", "ICD10Code", "Status", 
        "OperatorId", "Notes", "CallDateTime", "CreatedAt", "IsDeleted"
    ) VALUES (
        gen_random_uuid(),
        'CALL-' || TO_CHAR(v_current_date - INTERVAL '15 days', 'YYYYMMDD') || '-0004',
        'Елена', 'Козлова', 'Николаевна',
        (v_current_date - INTERVAL '41 years')::date, 1, -- Женский
        '+7 (999) 456-78-90', 'elena.kozlova@example.com', 'г. Москва, ул. Мира, д. 5, кв. 3',
        'II группа инвалидности', 'Рассеянный склероз', 'G35',
        5, -- MedicalCommissionPassed
        operator_id,
        'Пациентка прошла врачебную комиссию. Готова к созданию ЭМК.',
        (call_date_time - INTERVAL '8 days'),
        (call_date_time - INTERVAL '8 days'),
        false
    );
    
    -- Звонок 5: Отклонено ОК
    INSERT INTO "CallRecords" (
        "Id", "CallNumber", "FirstName", "LastName", "MiddleName", 
        "DateOfBirth", "Gender", "Phone", "Email", "Address",
        "DisabilityInfo", "DiseaseInfo", "ICD10Code", "Status", 
        "OperatorId", "Notes", "CallDateTime", "CreatedAt", "IsDeleted"
    ) VALUES (
        gen_random_uuid(),
        'CALL-' || TO_CHAR(v_current_date - INTERVAL '4 days', 'YYYYMMDD') || '-0005',
        'Дмитрий', 'Смирнов', 'Игоревич',
        (v_current_date - INTERVAL '35 years')::date, 0, -- Мужской
        '+7 (999) 567-89-01', 'dmitry.smirnov@example.com', 'г. Москва, ул. Советская, д. 30, кв. 15',
        NULL, 'Грыжа межпозвоночного диска', 'M51.2',
        3, -- ScreeningRejected
        operator_id,
        'Пациент не прошёл отборочную комиссию. Не соответствует критериям.',
        (call_date_time + INTERVAL '3 days'),
        (call_date_time + INTERVAL '3 days'),
        false
    );
    
    -- Звонок 6: В чёрном списке
    INSERT INTO "CallRecords" (
        "Id", "CallNumber", "FirstName", "LastName", "MiddleName", 
        "DateOfBirth", "Gender", "Phone", "Email", "Address",
        "DisabilityInfo", "DiseaseInfo", "ICD10Code", "Status", 
        "OperatorId", "Notes", "CallDateTime", "CreatedAt", "IsDeleted"
    ) VALUES (
        gen_random_uuid(),
        'CALL-' || TO_CHAR(v_current_date - INTERVAL '2 days', 'YYYYMMDD') || '-0006',
        'Владимир', 'Чернов', 'Петрович',
        (v_current_date - INTERVAL '48 years')::date, 0, -- Мужской
        '+7 (999) 678-90-12', NULL, 'г. Москва, ул. Центральная, д. 7, кв. 22',
        NULL, NULL, NULL,
        7, -- Blacklisted
        operator_id,
        'Пациент добавлен в чёрный список за неоднократные нарушения.',
        (call_date_time + INTERVAL '5 days'),
        (call_date_time + INTERVAL '5 days'),
        false
    );
    
    -- ============================================
    -- 2. ЗАПИСИ НА КОМИССИИ (CommitteeAppointments)
    -- ============================================
    
    -- Запись на ОК (для звонка 2)
    INSERT INTO "CommitteeAppointments" (
        "Id", "CommitteeType", "Floor", "ScheduledDateTime", 
        "Status", "CallRecordId", "IsPassed", "CreatedAt", "IsDeleted"
    )
    SELECT 
        gen_random_uuid(),
        0, -- Screening (ОК)
        1, -- Floor 1
        scheduled_date + INTERVAL '9 hours', -- 9:00
        0, -- Scheduled
        "Id",
        NULL,
        CURRENT_TIMESTAMP,
        false
    FROM "CallRecords"
    WHERE "CallNumber" = 'CALL-' || TO_CHAR(v_current_date - INTERVAL '5 days', 'YYYYMMDD') || '-0002'
    LIMIT 1;
    
    -- Запись на ВК (для звонка 3)
    INSERT INTO "CommitteeAppointments" (
        "Id", "CommitteeType", "Floor", "ScheduledDateTime", 
        "Status", "CallRecordId", "IsPassed", "ResultNotes", "ResultDate",
        "CreatedAt", "IsDeleted"
    )
    SELECT 
        gen_random_uuid(),
        1, -- MedicalCommission (ВК)
        2, -- Floor 2
        scheduled_date + INTERVAL '10 hours', -- 10:00
        2, -- Completed
        "Id",
        true, -- Прошёл
        'Пациент прошёл врачебную комиссию. Рекомендована реабилитация.',
        scheduled_date + INTERVAL '10 hours',
        CURRENT_TIMESTAMP,
        false
    FROM "CallRecords"
    WHERE "CallNumber" = 'CALL-' || TO_CHAR(v_current_date - INTERVAL '10 days', 'YYYYMMDD') || '-0003'
    LIMIT 1;
    
    -- Запись на ОК завершённая (для звонка 5 - отклонено)
    INSERT INTO "CommitteeAppointments" (
        "Id", "CommitteeType", "Floor", "ScheduledDateTime", 
        "Status", "CallRecordId", "IsPassed", "ResultNotes", "ResultDate",
        "CreatedAt", "IsDeleted"
    )
    SELECT 
        gen_random_uuid(),
        0, -- Screening (ОК)
        1, -- Floor 1
        scheduled_date - INTERVAL '1 day' + INTERVAL '11 hours', -- 11:00
        2, -- Completed
        "Id",
        false, -- Отклонён
        'Пациент не соответствует критериям для реабилитации.',
        scheduled_date - INTERVAL '1 day' + INTERVAL '11 hours',
        CURRENT_TIMESTAMP,
        false
    FROM "CallRecords"
    WHERE "CallNumber" = 'CALL-' || TO_CHAR(v_current_date - INTERVAL '4 days', 'YYYYMMDD') || '-0005'
    LIMIT 1;
    
    -- ============================================
    -- 3. ЛИСТ ОЖИДАНИЯ (WaitingListEntries)
    -- ============================================
    
    -- Запись в листе ожидания для ОК (высокий приоритет)
    INSERT INTO "WaitingListEntries" (
        "Id", "CommitteeType", "Floor", "Priority", "CallRecordId",
        "AddedDate", "PreferredDate", "IsActive", "Notes", "CreatedAt", "IsDeleted"
    )
    SELECT 
        gen_random_uuid(),
        0, -- Screening (ОК)
        1, -- Floor 1
        2, -- High priority
        "Id",
        CURRENT_TIMESTAMP,
        scheduled_date + INTERVAL '5 days',
        true,
        'Пациент желает записаться на ближайшую доступную дату.',
        CURRENT_TIMESTAMP,
        false
    FROM "CallRecords"
    WHERE "CallNumber" = 'CALL-' || TO_CHAR(v_current_date - INTERVAL '7 days', 'YYYYMMDD') || '-0001'
    LIMIT 1;
    
    -- Запись в листе ожидания для ВК (обычный приоритет)
    INSERT INTO "WaitingListEntries" (
        "Id", "CommitteeType", "Floor", "Priority", "CallRecordId",
        "AddedDate", "PreferredDate", "IsActive", "Notes", "CreatedAt", "IsDeleted"
    )
    SELECT 
        gen_random_uuid(),
        1, -- MedicalCommission (ВК)
        2, -- Floor 2
        1, -- Normal priority
        "Id",
        CURRENT_TIMESTAMP,
        scheduled_date + INTERVAL '7 days',
        true,
        'Ожидание записи на врачебную комиссию.',
        CURRENT_TIMESTAMP,
        false
    FROM "CallRecords"
    WHERE "CallNumber" = 'CALL-' || TO_CHAR(v_current_date - INTERVAL '5 days', 'YYYYMMDD') || '-0002'
    LIMIT 1;
    
    -- ============================================
    -- 4. ЧЁРНЫЙ СПИСОК (Blacklists)
    -- ============================================
    
    -- Запись в чёрном списке (для звонка 6)
    INSERT INTO "Blacklists" (
        "Id", "FirstName", "LastName", "MiddleName", "Phone",
        "Reason", "AddedDate", "AddedByStaffId", "CallRecordId",
        "IsActive", "Notes", "CreatedAt", "IsDeleted"
    )
    SELECT 
        gen_random_uuid(),
        "FirstName", "LastName", "MiddleName", "Phone",
        'Неоднократные нарушения правил поведения, агрессивное поведение по отношению к персоналу',
        CURRENT_TIMESTAMP,
        admin_staff_id,
        "Id",
        true,
        'Добавлен в чёрный список после третьего инцидента.',
        CURRENT_TIMESTAMP,
        false
    FROM "CallRecords"
    WHERE "CallNumber" = 'CALL-' || TO_CHAR(v_current_date - INTERVAL '2 days', 'YYYYMMDD') || '-0006'
    LIMIT 1;
    
    -- Дополнительная запись в чёрном списке (не связанная со звонком)
    INSERT INTO "Blacklists" (
        "Id", "FirstName", "LastName", "MiddleName", "Phone", "SNILS",
        "Reason", "AddedDate", "AddedByStaffId",
        "IsActive", "Notes", "CreatedAt", "IsDeleted"
    ) VALUES (
        gen_random_uuid(),
        'Сергей', 'Новиков', 'Андреевич',
        '+7 (999) 789-01-23',
        '123-456-789 01',
        'Предоставление поддельных документов',
        CURRENT_TIMESTAMP - INTERVAL '30 days',
        admin_staff_id,
        true,
        'Обнаружены поддельные документы при попытке регистрации.',
        CURRENT_TIMESTAMP - INTERVAL '30 days',
        false
    );
    
    RAISE NOTICE 'Тестовые данные для социального мониторинга успешно добавлены!';
    RAISE NOTICE 'Создано:';
    RAISE NOTICE '  - 6 записей звонков';
    RAISE NOTICE '  - 3 записи на комиссии';
    RAISE NOTICE '  - 2 записи в листе ожидания';
    RAISE NOTICE '  - 2 записи в чёрном списке';
    
END $$;

COMMIT;

