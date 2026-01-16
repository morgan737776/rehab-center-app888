-- Тестовые данные для модуля "Социальный мониторинг"
-- Создание записей со всеми возможными параметрами

BEGIN;

-- Получаем ID активных сотрудников
DO $$
DECLARE
    staff_id_1 uuid;
    staff_id_2 uuid;
    call_record_id_1 uuid := gen_random_uuid();
    call_record_id_2 uuid := gen_random_uuid();
    call_record_id_3 uuid := gen_random_uuid();
    call_record_id_4 uuid := gen_random_uuid();
    call_record_id_5 uuid := gen_random_uuid();
    blacklist_id_1 uuid := gen_random_uuid();
    blacklist_id_2 uuid := gen_random_uuid();
    appointment_id_1 uuid := gen_random_uuid();
    appointment_id_2 uuid := gen_random_uuid();
    waiting_list_id_1 uuid := gen_random_uuid();
    waiting_list_id_2 uuid := gen_random_uuid();
BEGIN
    -- Получаем первые два активных сотрудника как операторов
    SELECT "Id" INTO staff_id_1 FROM "Staff" WHERE "IsActive" = true LIMIT 1;
    SELECT "Id" INTO staff_id_2 FROM "Staff" WHERE "IsActive" = true OFFSET 1 LIMIT 1;

    -- 1. CallRecords - Реестр звонков (разные статусы и параметры)
    
    -- Запись 1: Новый звонок с полными данными
    INSERT INTO "CallRecords" (
        "Id", "CallNumber", "FirstName", "LastName", "MiddleName", 
        "DateOfBirth", "Gender", "Phone", "Email", "Address",
        "AddressLatitude", "AddressLongitude", "DisabilityInfo", "DiseaseInfo", "ICD10Code",
        "Status", "OperatorId", "Notes", "CallDateTime", "CreatedAt", "IsDeleted"
    ) VALUES (
        call_record_id_1,
        'CALL-20251103-0001',
        'Иван',
        'Иванов',
        'Петрович',
        '1980-05-15'::timestamp with time zone,
        0, -- Male
        '+7 (999) 123-45-67',
        'ivanov@example.com',
        'г. Москва, ул. Ленина, д. 10, кв. 5',
        55.7558,
        37.6173,
        'Инвалидность 2 группы',
        'Гипертония, сахарный диабет',
        'I10',
        0, -- New
        staff_id_1,
        'Пациент обратился по телефону. Просит записаться на комиссию.',
        NOW() AT TIME ZONE 'UTC' - INTERVAL '2 days',
        NOW() AT TIME ZONE 'UTC' - INTERVAL '2 days',
        false
    );

    -- Запись 2: Звонок с минимальными данными (только ФИО)
    INSERT INTO "CallRecords" (
        "Id", "CallNumber", "FirstName", "LastName", "Status",
        "OperatorId", "CallDateTime", "CreatedAt", "IsDeleted"
    ) VALUES (
        call_record_id_2,
        'CALL-20251103-0002',
        'Мария',
        'Сидорова',
        0, -- New
        staff_id_1,
        NOW() AT TIME ZONE 'UTC' - INTERVAL '1 day',
        NOW() AT TIME ZONE 'UTC' - INTERVAL '1 day',
        false
    );

    -- Запись 3: Звонок с назначенной комиссией (ScreeningAssigned)
    INSERT INTO "CallRecords" (
        "Id", "CallNumber", "FirstName", "LastName", "MiddleName",
        "DateOfBirth", "Gender", "Phone", "Address",
        "Status", "OperatorId", "Notes", "CallDateTime", "CreatedAt", "IsDeleted"
    ) VALUES (
        call_record_id_3,
        'CALL-20251103-0003',
        'Петр',
        'Петров',
        'Иванович',
        '1975-03-20'::timestamp with time zone,
        0, -- Male
        '+7 (999) 234-56-78',
        'г. Москва, ул. Пушкина, д. 20',
        1, -- ScreeningAssigned
        staff_id_2,
        'Записан на отборочную комиссию',
        NOW() AT TIME ZONE 'UTC' - INTERVAL '3 days',
        NOW() AT TIME ZONE 'UTC' - INTERVAL '3 days',
        false
    );

    -- Запись 4: Звонок с датой рождения и гендером (женщина)
    INSERT INTO "CallRecords" (
        "Id", "CallNumber", "FirstName", "LastName", "DateOfBirth", "Gender",
        "Phone", "DisabilityInfo", "ICD10Code", "Status", "OperatorId",
        "CallDateTime", "CreatedAt", "IsDeleted"
    ) VALUES (
        call_record_id_4,
        'CALL-20251103-0004',
        'Анна',
        'Козлова',
        '1990-08-10'::timestamp with time zone,
        1, -- Female
        '+7 (999) 345-67-89',
        'Инвалидность 3 группы',
        'M79.3',
        0, -- New
        staff_id_1,
        NOW() AT TIME ZONE 'UTC' - INTERVAL '5 hours',
        NOW() AT TIME ZONE 'UTC' - INTERVAL '5 hours',
        false
    );

    -- Запись 5: Звонок с геокодированием адреса
    INSERT INTO "CallRecords" (
        "Id", "CallNumber", "FirstName", "LastName", "Phone", "Address",
        "AddressLatitude", "AddressLongitude", "Status", "OperatorId",
        "CallDateTime", "CreatedAt", "IsDeleted"
    ) VALUES (
        call_record_id_5,
        'CALL-20251103-0005',
        'Сергей',
        'Смирнов',
        '+7 (999) 456-78-90',
        'г. Санкт-Петербург, Невский проспект, д. 50',
        59.9343,
        30.3351,
        0, -- New
        staff_id_2,
        NOW() AT TIME ZONE 'UTC' - INTERVAL '1 hour',
        NOW() AT TIME ZONE 'UTC' - INTERVAL '1 hour',
        false
    );

    -- 2. Blacklist - Черный список

    -- Запись 1: Заблокированное лицо с полными данными
    INSERT INTO "Blacklists" (
        "Id", "FirstName", "LastName", "MiddleName", "Phone", "SNILS",
        "Reason", "AddedByStaffId", "CallRecordId", "Notes", "AddedDate",
        "IsActive", "CreatedAt", "IsDeleted"
    ) VALUES (
        blacklist_id_1,
        'Виктор',
        'Некрасов',
        'Александрович',
        '+7 (999) 111-22-33',
        '123-456-789 01',
        'Неоднократные нарушения правил поведения',
        staff_id_1,
        NULL,
        'Добавлен после жалоб от персонала',
        NOW() AT TIME ZONE 'UTC' - INTERVAL '10 days',
        true,
        NOW() AT TIME ZONE 'UTC' - INTERVAL '10 days',
        false
    );

    -- Запись 2: Заблокированное лицо с минимальными данными
    INSERT INTO "Blacklists" (
        "Id", "FirstName", "LastName", "Reason", "AddedByStaffId", "AddedDate",
        "IsActive", "CreatedAt", "IsDeleted"
    ) VALUES (
        blacklist_id_2,
        'Александр',
        'Блокированный',
        'Отказ от лечения, агрессивное поведение',
        staff_id_2,
        NOW() AT TIME ZONE 'UTC' - INTERVAL '5 days',
        true,
        NOW() AT TIME ZONE 'UTC' - INTERVAL '5 days',
        false
    );

    -- 3. CommitteeAppointments - Записи на комиссии

    -- Запись 1: Отборочная комиссия (Screening) на 1 этаже
    INSERT INTO "CommitteeAppointments" (
        "Id", "CommitteeType", "Floor", "ScheduledDateTime", "Status",
        "CallRecordId", "CreatedAt", "IsDeleted"
    ) VALUES (
        appointment_id_1,
        0, -- Screening
        0, -- Floor1
        (NOW() AT TIME ZONE 'UTC' + INTERVAL '2 days') AT TIME ZONE 'UTC',
        0, -- Scheduled
        call_record_id_3,
        NOW() AT TIME ZONE 'UTC',
        false
    );

    -- Запись 2: Врачебная комиссия (MedicalCommission) на 2 этаже
    INSERT INTO "CommitteeAppointments" (
        "Id", "CommitteeType", "Floor", "ScheduledDateTime", "Status",
        "CallRecordId", "IsPassed", "ResultNotes", "ResultDate", "CreatedAt", "IsDeleted"
    ) VALUES (
        appointment_id_2,
        1, -- MedicalCommission
        1, -- Floor2
        (NOW() AT TIME ZONE 'UTC' + INTERVAL '5 days') AT TIME ZONE 'UTC',
        0, -- Scheduled
        call_record_id_3,
        NULL,
        NULL,
        NULL,
        NOW() AT TIME ZONE 'UTC' - INTERVAL '1 day',
        false
    );

    -- 4. WaitingListEntries - Лист ожидания

    -- Запись 1: Высокий приоритет на отборочную комиссию
    INSERT INTO "WaitingListEntries" (
        "Id", "CallRecordId", "PatientId", "CommitteeType", "Floor",
        "Priority", "PreferredDate", "AddedDate", "Notes", "IsActive", "CreatedAt", "IsDeleted"
    ) VALUES (
        waiting_list_id_1,
        call_record_id_1,
        NULL,
        0, -- Screening
        0, -- Floor1
        2, -- High
        (NOW() AT TIME ZONE 'UTC' + INTERVAL '3 days') AT TIME ZONE 'UTC',
        NOW() AT TIME ZONE 'UTC' - INTERVAL '1 day',
        'Срочно требуется запись',
        true,
        NOW() AT TIME ZONE 'UTC' - INTERVAL '1 day',
        false
    );

    -- Запись 2: Нормальный приоритет на врачебную комиссию
    INSERT INTO "WaitingListEntries" (
        "Id", "CallRecordId", "PatientId", "CommitteeType", "Floor",
        "Priority", "PreferredDate", "AddedDate", "Notes", "IsActive", "CreatedAt", "IsDeleted"
    ) VALUES (
        waiting_list_id_2,
        call_record_id_4,
        NULL,
        1, -- MedicalCommission
        1, -- Floor2
        1, -- Normal
        (NOW() AT TIME ZONE 'UTC' + INTERVAL '7 days') AT TIME ZONE 'UTC',
        NOW() AT TIME ZONE 'UTC' - INTERVAL '2 days',
        'Ожидает освобождения слота',
        true,
        NOW() AT TIME ZONE 'UTC' - INTERVAL '2 days',
        false
    );

    RAISE NOTICE 'Тестовые данные успешно созданы:';
    RAISE NOTICE '- 5 записей звонков';
    RAISE NOTICE '- 2 записи в черном списке';
    RAISE NOTICE '- 2 записи на комиссии';
    RAISE NOTICE '- 2 записи в листе ожидания';

END $$;

COMMIT;

-- Проверка созданных данных
SELECT 
    'CallRecords' as "Таблица",
    COUNT(*) as "Количество",
    COUNT(CASE WHEN "DateOfBirth" IS NOT NULL THEN 1 END) as "С датой рождения",
    COUNT(CASE WHEN "Gender" IS NOT NULL THEN 1 END) as "С гендером",
    COUNT(CASE WHEN "AddressLatitude" IS NOT NULL THEN 1 END) as "С геокодированием"
FROM "CallRecords" WHERE "IsDeleted" = false
UNION ALL
SELECT 
    'Blacklists',
    COUNT(*),
    NULL,
    NULL,
    NULL
FROM "Blacklists" WHERE "IsActive" = true AND "IsDeleted" = false
UNION ALL
SELECT 
    'CommitteeAppointments',
    COUNT(*),
    NULL,
    NULL,
    NULL
FROM "CommitteeAppointments" WHERE "IsDeleted" = false
UNION ALL
SELECT 
    'WaitingListEntries',
    COUNT(*),
    NULL,
    NULL,
    NULL
FROM "WaitingListEntries" WHERE "IsActive" = true AND "IsDeleted" = false;

