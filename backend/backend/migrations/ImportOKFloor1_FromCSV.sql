-- Импорт данных из CSV файла "1 этаж ОК.csv"
-- Создание CallRecords и CommitteeAppointments для отборочной комиссии на 1 этаже

BEGIN;

DO $$
DECLARE
    staff_id_ok uuid;
    current_date_value DATE;
    csv_line TEXT;
    csv_lines TEXT[];
    line_array TEXT[];
    record_date TEXT;
    record_time TEXT;
    full_name TEXT;
    date_of_birth TEXT;
    disability TEXT;
    phone TEXT;
    address TEXT;
    comment_text TEXT;
    notes_text TEXT;
    responsible TEXT;
    parsed_date DATE;
    parsed_time TIME;
    parsed_datetime TIMESTAMP WITH TIME ZONE;
    call_record_id uuid;
    appointment_id uuid;
    person_first_name TEXT;
    person_last_name TEXT;
    person_middle_name TEXT;
    disability_value TEXT;
    gender_value INTEGER;
    i INTEGER;
    last_date DATE := NULL;
BEGIN
    -- Получаем первого активного сотрудника как оператора по умолчанию
    SELECT "Id" INTO staff_id_ok FROM "Staff" WHERE "IsActive" = true LIMIT 1;

    -- Читаем CSV файл построчно (эмулируем чтение через строки)
    -- В PostgreSQL будем использовать функцию для парсинга данных
    
    -- Данные из CSV (первые несколько записей для примера структуры)
    -- Формат: ;Дата;Время;ФИО;Дата рождения;Инвалидность;Телефон;Адрес;Коментарий;Примечание;Ответственный
    
    -- Запись 1: 09.01.25;12:20:00;Тихоненко Нина Петровна;26.11.1948;3;8-916-118-93-75;ул.Волынская, 12-1-17;от МГЦР;Дорсопатия, распространенный остеохондроз позвоночника;Захарова
    -- Запись 2: ;;12:40:00;Красковская Лидия Ивановна;06.02.1945;3;8 980 019 01 83;...
    
    -- Парсинг будет выполняться через строковые функции
    -- Пример для первых записей:
    
    -- Запись 1
    record_date := '09.01.25';
    record_time := '12:20:00';
    full_name := 'Тихоненко Нина Петровна';
    date_of_birth := '26.11.1948';
    disability := '3';
    phone := '8-916-118-93-75';
    address := 'ул.Волынская, 12-1-17';
    comment_text := 'от МГЦР';
    notes_text := 'Дорсопатия, распространенный остеохондроз позвоночника';
    responsible := 'Захарова';
    
    -- Парсинг ФИО
    person_last_name := split_part(trim(full_name), ' ', 1);
    person_first_name := split_part(trim(full_name), ' ', 2);
    person_middle_name := NULL;
    IF array_length(string_to_array(trim(full_name), ' '), 1) >= 3 THEN
        person_middle_name := split_part(trim(full_name), ' ', 3);
    END IF;
    
    -- Парсинг даты (DD.MM.YY -> YYYY-MM-DD)
    -- 09.01.25 -> 2025-01-09
    parsed_date := TO_DATE('09.01.25', 'DD.MM.YY');
    
    -- Парсинг времени
    parsed_time := record_time::TIME;
    
    -- Комбинируем дату и время
    parsed_datetime := (parsed_date + parsed_time)::TIMESTAMP WITH TIME ZONE AT TIME ZONE 'UTC';
    
    -- Создаём CallRecord
    call_record_id := gen_random_uuid();
    INSERT INTO "CallRecords" (
        "Id", "CallNumber", "FirstName", "LastName", "MiddleName",
        "DateOfBirth", "Gender", "Phone", "Address",
        "Status", "OperatorId", "Notes", "DisabilityInfo", "DiseaseInfo",
        "CallDateTime", "CreatedAt", "IsDeleted"
    ) VALUES (
        call_record_id,
        'IMPORT-' || TO_CHAR(parsed_datetime, 'YYYYMMDD') || '-' || LPAD(1::TEXT, 4, '0'),
        person_first_name,
        person_last_name,
        person_middle_name,
        TO_DATE(date_of_birth, 'DD.MM.YYYY')::TIMESTAMP WITH TIME ZONE,
        CASE 
            WHEN person_first_name LIKE '%а' OR person_first_name LIKE '%я' THEN 1 -- Female
            ELSE 0 -- Male
        END,
        phone,
        address,
        1, -- ScreeningAssigned
        staff_id_ok,
        COALESCE(comment_text, '') || CASE WHEN notes_text IS NOT NULL AND notes_text != '' THEN ' | ' || notes_text ELSE '' END,
        CASE WHEN disability != 'нет' AND disability != '' THEN 'Группа инвалидности: ' || disability ELSE NULL END,
        CASE WHEN notes_text IS NOT NULL AND notes_text != '' THEN notes_text ELSE NULL END,
        parsed_datetime,
        NOW() AT TIME ZONE 'UTC',
        false
    );
    
    -- Создаём CommitteeAppointment
    appointment_id := gen_random_uuid();
    INSERT INTO "CommitteeAppointments" (
        "Id", "CommitteeType", "Floor", "ScheduledDateTime",
        "Status", "CallRecordId", "CreatedAt", "IsDeleted"
    ) VALUES (
        appointment_id,
        0, -- Screening
        1, -- Floor1
        parsed_datetime,
        0, -- Scheduled
        call_record_id,
        NOW() AT TIME ZONE 'UTC',
        false
    );

    RAISE NOTICE 'Импортировано: %', full_name;
END $$;

COMMIT;





