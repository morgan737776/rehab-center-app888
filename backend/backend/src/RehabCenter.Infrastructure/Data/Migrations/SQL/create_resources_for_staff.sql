-- Создание записей Resources для всех активных сотрудников
-- Это необходимо для работы календаря ресурсов

INSERT INTO "Resources" (
    "Id", 
    "Name", 
    "Type", 
    "Capacity", 
    "Status", 
    "AvailabilityStatus", 
    "IsActive", 
    "IsDeleted", 
    "CreatedAt", 
    "UpdatedAt", 
    "EntityId"
)
SELECT 
    gen_random_uuid(),
    TRIM(s."LastName" || ' ' || s."FirstName" || COALESCE(' ' || s."MiddleName", '')),
    '1', -- ResourceType.Staff = 1
    1,
    'Available',
    1, -- ResourceAvailabilityStatus.Available = 1
    s."IsActive",
    s."IsDeleted",
    COALESCE(s."CreatedAt", NOW()),
    COALESCE(s."UpdatedAt", NOW()),
    s."Id"
FROM "Staff" s
WHERE s."IsDeleted" = false 
  AND s."IsActive" = true
  AND s."Position" != 'System Administrator' 
  AND s."Position" != 'Системный администратор'
  AND NOT EXISTS (
      SELECT 1 
      FROM "Resources" r 
      WHERE r."EntityId" = s."Id" 
        AND r."Type" = '1'
        AND r."IsDeleted" = false
  )
ON CONFLICT DO NOTHING;

-- Обновляем существующие Resources для сотрудников, если они есть
UPDATE "Resources" r
SET 
    "Name" = TRIM(s."LastName" || ' ' || s."FirstName" || COALESCE(' ' || s."MiddleName", '')),
    "IsActive" = s."IsActive",
    "IsDeleted" = s."IsDeleted",
    "UpdatedAt" = NOW()
FROM "Staff" s
WHERE r."EntityId" = s."Id"
  AND r."Type" = '1'
  AND (r."Name" != TRIM(s."LastName" || ' ' || s."FirstName" || COALESCE(' ' || s."MiddleName", ''))
       OR r."IsActive" != s."IsActive"
       OR r."IsDeleted" != s."IsDeleted");



