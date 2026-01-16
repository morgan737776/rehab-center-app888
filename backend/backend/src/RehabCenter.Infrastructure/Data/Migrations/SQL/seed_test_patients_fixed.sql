-- SQL скрипт для автоматического добавления 10 тестовых пациентов
-- Кодировка: UTF-8
-- Дата: 2025-01-27

-- Установка кодировки
SET client_encoding = 'UTF8';

-- Удаление существующих тестовых пациентов (если нужно)
DELETE FROM "Patients" WHERE "Email" LIKE '%@example.com';

-- Вставка 10 тестовых пациентов
INSERT INTO "Patients" (
    "Id", "FirstName", "LastName", "MiddleName", "DateOfBirth", "Gender",
    "Phone", "Email", "Address", "RegisteredAddress", "ActualAddress",
    "PassportSeries", "PassportNumber", "PassportIssuedBy", "PassportIssueDate", "PassportSubdivisionCode",
    "SNILS", "MedicalPolicy", "DisabilityGroup", "LegalCapacityStatus",
    "GuardianFullName", "GuardianRelation", "GuardianPhone", "GuardianPassportSeries", "GuardianPassportNumber",
    "GuardianDecisionBasis", "GuardianDocumentNumber", "GuardianDocumentDate",
    "BloodType", "Height", "Weight", "Allergies", "MedicalHistory",
    "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt", "RowVersion",
    "ExternalEMKId", "IsEMKSynced"
) VALUES
-- 1. Иван Петров Сергеевич (75 лет)
(gen_random_uuid(), 'Иван', 'Петров', 'Сергеевич', '1949-03-15'::date, 0,
 '+7 (495) 123-45-67', 'ivan.petrov@example.com', NULL, 'г. Москва, ул. Ленина, д. 10, кв. 25', 'г. Москва, ул. Ленина, д. 10, кв. 25',
 '45 01', '123456', 'ОУФМС России по г. Москве', '2000-05-20'::date, '770-001',
 '123-456-789-01', '1234567890123456', 2, 0,
 NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL,
 'A(II) Rh+', 175, 82, 'Пенициллин', 'Гипертоническая болезнь III степени, ИБС, состояние после инфаркта миокарда (2018).',
 NOW() - INTERVAL '30 days', NULL, false, NULL, '\x0000000000000000'::bytea, NULL, false),
-- 2. Мария Сидорова Александровна (45 лет)
(gen_random_uuid(), 'Мария', 'Сидорова', 'Александровна', '1979-07-22'::date, 1,
 '+7 (495) 234-56-78', 'maria.sidorova@example.com', NULL, 'г. Москва, пр-т Мира, д. 25, кв. 48', 'г. Москва, пр-т Мира, д. 25, кв. 48',
 '45 02', '234567', 'ОУФМС России по г. Москве', '2002-08-15'::date, '770-002',
 '234-567-890-12', '2345678901234567', NULL, 0,
 NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL,
 'B(III) Rh+', 165, 68, NULL, 'Состояние после операции на позвоночнике (2020). Требуется реабилитация.',
 NOW() - INTERVAL '25 days', NULL, false, NULL, '\x0000000000000000'::bytea, NULL, false),
-- 3. Алексей Козлов Дмитриевич (28 лет)
(gen_random_uuid(), 'Алексей', 'Козлов', 'Дмитриевич', '1996-11-08'::date, 0,
 '+7 (495) 345-67-89', 'alexey.kozlov@example.com', NULL, 'г. Москва, ул. Тверская, д. 5, кв. 12', 'г. Москва, ул. Тверская, д. 5, кв. 12',
 '45 03', '345678', 'ОУФМС России по г. Москве', '2014-03-10'::date, '770-003',
 '345-678-901-23', '3456789012345678', NULL, 0,
 NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL,
 'O(I) Rh+', 180, 75, NULL, 'Травма коленного сустава при занятии спортом (2024). Требуется восстановительное лечение.',
 NOW() - INTERVAL '20 days', NULL, false, NULL, '\x0000000000000000'::bytea, NULL, false),
-- 4. Анна Иванова Петровна (68 лет)
(gen_random_uuid(), 'Анна', 'Иванова', 'Петровна', '1956-02-14'::date, 1,
 '+7 (495) 456-78-90', 'anna.ivanova@example.com', NULL, 'г. Москва, ул. Арбат, д. 15, кв. 7', 'г. Москва, ул. Арбат, д. 15, кв. 7',
 '45 04', '456789', 'ОУФМС России по г. Москве', '1998-06-25'::date, '770-004',
 '456-789-012-34', '4567890123456789', 3, 0,
 NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL,
 'A(II) Rh-', 160, 72, 'Аспирин, йод', 'Остеоартроз коленных суставов, сахарный диабет 2 типа. Требуется комплексная реабилитация.',
 NOW() - INTERVAL '15 days', NULL, false, NULL, '\x0000000000000000'::bytea, NULL, false),
-- 5. Дмитрий Смирнов Андреевич (12 лет) - Ребенок-инвалид
(gen_random_uuid(), 'Дмитрий', 'Смирнов', 'Андреевич', '2012-09-03'::date, 0,
 '+7 (495) 567-89-01', 'dmitry.smirnov@example.com', NULL, 'г. Москва, ул. Садовая, д. 20, кв. 33', 'г. Москва, ул. Садовая, д. 20, кв. 33',
 NULL, NULL, NULL, NULL, NULL,
 '567-890-123-45', '5678901234567890', 0, 0,
 'Смирнова Елена Викторовна', 'Мать', '+7 (495) 567-89-02', '45 05', '567890',
 'Свидетельство о рождении', 'I-МЮ №123456', '2012-09-10'::date,
 'O(I) Rh+', 145, 38, 'Молочные продукты', 'Детский церебральный паралич, спастическая диплегия. Требуется постоянная реабилитация.',
 NOW() - INTERVAL '10 days', NULL, false, NULL, '\x0000000000000000'::bytea, NULL, false),
-- 6. Елена Волкова Николаевна (52 года)
(gen_random_uuid(), 'Елена', 'Волкова', 'Николаевна', '1972-04-18'::date, 1,
 '+7 (495) 678-90-12', 'elena.volkova@example.com', NULL, 'г. Москва, ул. Пушкина, д. 8, кв. 19', 'г. Москва, ул. Пушкина, д. 8, кв. 19',
 '45 06', '678901', 'ОУФМС России по г. Москве', '2001-09-12'::date, '770-006',
 '678-901-234-56', '6789012345678901', NULL, 0,
 NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL,
 'AB(IV) Rh+', 168, 70, NULL, 'Состояние после инсульта (2023). Нарушение речи и движения правой стороны. Требуется активная реабилитация.',
 NOW() - INTERVAL '8 days', NULL, false, NULL, '\x0000000000000000'::bytea, NULL, false),
-- 7. Сергей Новиков Владимирович (35 лет)
(gen_random_uuid(), 'Сергей', 'Новиков', 'Владимирович', '1989-12-05'::date, 0,
 '+7 (495) 789-01-23', 'sergey.novikov@example.com', NULL, 'г. Москва, ул. Гагарина, д. 30, кв. 55', 'г. Москва, ул. Гагарина, д. 30, кв. 55',
 '45 07', '789012', 'ОУФМС России по г. Москве', '2007-04-20'::date, '770-007',
 '789-012-345-67', '7890123456789012', NULL, 0,
 NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL,
 'B(III) Rh-', 178, 80, NULL, 'Травма позвоночника в результате ДТП (2024). Частичный паралич нижних конечностей. Требуется интенсивная реабилитация.',
 NOW() - INTERVAL '5 days', NULL, false, NULL, '\x0000000000000000'::bytea, NULL, false),
-- 8. Николай Федоров Иванович (80 лет)
(gen_random_uuid(), 'Николай', 'Федоров', 'Иванович', '1944-01-20'::date, 0,
 '+7 (495) 890-12-34', NULL, NULL, 'г. Москва, ул. Чайковского, д. 12, кв. 4', 'г. Москва, ул. Чайковского, д. 12, кв. 4',
 '45 08', '890123', 'ОУФМС России по г. Москве', '1995-10-05'::date, '770-008',
 '890-123-456-78', '8901234567890123', 1, 0,
 NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL,
 'A(II) Rh+', 172, 78, 'Множественные лекарственные аллергии', 'Болезнь Паркинсона, деменция легкой степени, хроническая сердечная недостаточность. Требуется паллиативная помощь и реабилитация.',
 NOW() - INTERVAL '3 days', NULL, false, NULL, '\x0000000000000000'::bytea, NULL, false),
-- 9. Ольга Морозова Сергеевна (48 лет)
(gen_random_uuid(), 'Ольга', 'Морозова', 'Сергеевна', '1976-06-30'::date, 1,
 '+7 (495) 901-23-45', 'olga.morozova@example.com', NULL, 'г. Москва, ул. Ломоносова, д. 18, кв. 42', 'г. Москва, ул. Ломоносова, д. 18, кв. 42',
 '45 09', '901234', 'ОУФМС России по г. Москве', '2003-07-18'::date, '770-009',
 '901-234-567-89', '9012345678901234', NULL, 0,
 NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL,
 'O(I) Rh-', 162, 65, NULL, 'Ревматоидный артрит, множественные поражения суставов. Требуется комплексная реабилитация и физиотерапия.',
 NOW() - INTERVAL '2 days', NULL, false, NULL, '\x0000000000000000'::bytea, NULL, false),
-- 10. Андрей Лебедев Олегович (32 года)
(gen_random_uuid(), 'Андрей', 'Лебедев', 'Олегович', '1992-10-12'::date, 0,
 '+7 (495) 012-34-56', 'andrey.lebedev@example.com', NULL, 'г. Москва, ул. Свободы, д. 22, кв. 15', 'г. Москва, ул. Свободы, д. 22, кв. 15',
 '45 10', '012345', 'ОУФМС России по г. Москве', '2010-11-08'::date, '770-010',
 '012-345-678-90', '0123456789012345', NULL, 0,
 NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL,
 'B(III) Rh+', 185, 88, 'Пыльца березы', 'Состояние после эндопротезирования тазобедренного сустава (2024). Требуется восстановительное лечение и ЛФК.',
 NOW() - INTERVAL '1 day', NULL, false, NULL, '\x0000000000000000'::bytea, NULL, false);

-- Проверка количества созданных пациентов
SELECT COUNT(*) as "Всего пациентов" FROM "Patients" WHERE "IsDeleted" = false;

-- Вывод списка созданных пациентов
SELECT 
    "Id",
    "LastName" || ' ' || "FirstName" || ' ' || COALESCE("MiddleName", '') as "ФИО",
    EXTRACT(YEAR FROM AGE("DateOfBirth")) as "Возраст",
    CASE "Gender" WHEN 0 THEN 'Мужской' WHEN 1 THEN 'Женский' END as "Пол",
    CASE 
        WHEN "DisabilityGroup" = 0 THEN 'Ребенок-инвалид'
        WHEN "DisabilityGroup" = 1 THEN 'I группа'
        WHEN "DisabilityGroup" = 2 THEN 'II группа'
        WHEN "DisabilityGroup" = 3 THEN 'III группа'
        ELSE 'Нет'
    END as "Группа инвалидности"
FROM "Patients"
WHERE "Email" LIKE '%@example.com' AND "IsDeleted" = false
ORDER BY "DateOfBirth";



