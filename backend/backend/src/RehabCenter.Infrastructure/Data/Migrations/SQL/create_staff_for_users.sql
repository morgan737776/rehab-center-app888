-- Скрипт для создания записей Staff для всех пользователей, у которых их нет
-- Выполняется автоматически при запуске приложения или вручную через psql

-- Создаем записи Staff для пользователей, у которых их нет
INSERT INTO "Staff" (
    "Id",
    "FirstName",
    "LastName",
    "MiddleName",
    "DateOfBirth",
    "Gender",
    "Phone",
    "Email",
    "Position",
    "HireDate",
    "IsActive",
    "CreatedAt",
    "IsDeleted",
    "UserId"
)
SELECT 
    gen_random_uuid() as "Id",
    COALESCE(u."FirstName", 'Пользователь') as "FirstName",
    COALESCE(u."LastName", 'Без фамилии') as "LastName",
    u."MiddleName" as "MiddleName",
    '1990-01-01'::timestamp with time zone as "DateOfBirth", -- Дата рождения по умолчанию
    0 as "Gender", -- 0 = Unknown по умолчанию
    COALESCE(u."PhoneNumber", '') as "Phone",
    u."Email" as "Email",
    CASE 
        WHEN EXISTS (SELECT 1 FROM "AspNetUserRoles" ur JOIN "AspNetRoles" r ON ur."RoleId" = r."Id" WHERE ur."UserId" = u."Id" AND r."Name" = 'Admin') 
            THEN 'System Administrator'
        WHEN EXISTS (SELECT 1 FROM "AspNetUserRoles" ur JOIN "AspNetRoles" r ON ur."RoleId" = r."Id" WHERE ur."UserId" = u."Id" AND r."Name" = 'Doctor') 
            THEN 'Врач'
        WHEN EXISTS (SELECT 1 FROM "AspNetUserRoles" ur JOIN "AspNetRoles" r ON ur."RoleId" = r."Id" WHERE ur."UserId" = u."Id" AND r."Name" = 'Nurse') 
            THEN 'Медсестра'
        WHEN EXISTS (SELECT 1 FROM "AspNetUserRoles" ur JOIN "AspNetRoles" r ON ur."RoleId" = r."Id" WHERE ur."UserId" = u."Id" AND r."Name" = 'Therapist') 
            THEN 'Терапевт'
        ELSE 'Сотрудник'
    END as "Position",
    COALESCE(u."CreatedAt", NOW()) as "HireDate",
    COALESCE(u."IsActive", true) as "IsActive",
    COALESCE(u."CreatedAt", NOW()) as "CreatedAt",
    false as "IsDeleted",
    u."Id" as "UserId"
FROM "AspNetUsers" u
LEFT JOIN "Staff" s ON u."Id" = s."UserId"
WHERE s."Id" IS NULL
  AND (u."FirstName" IS NOT NULL OR u."LastName" IS NOT NULL OR u."Email" IS NOT NULL);

-- Выводим информацию о созданных записях
SELECT 
    COUNT(*) as "Создано записей Staff",
    COUNT(DISTINCT "UserId") as "Уникальных пользователей"
FROM "Staff"
WHERE "CreatedAt" >= NOW() - INTERVAL '1 minute';

