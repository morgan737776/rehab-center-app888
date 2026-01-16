-- Создание записей Resources для всего активного оборудования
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
    "EntityId",
    "Location",
    "Model",
    "Manufacturer"
)
SELECT 
    gen_random_uuid(),
    e."Name",
    '3', -- ResourceType.Equipment = 3
    1,
    'Available',
    1, -- ResourceAvailabilityStatus.Available = 1
    e."IsActive",
    e."IsDeleted",
    COALESCE(e."CreatedAt", NOW()),
    COALESCE(e."UpdatedAt", NOW()),
    e."Id",
    e."Location",
    e."Model",
    e."Manufacturer"
FROM "Equipment" e
WHERE e."IsDeleted" = false 
  AND e."IsActive" = true
  AND NOT EXISTS (
      SELECT 1 
      FROM "Resources" r 
      WHERE r."EntityId" = e."Id" 
        AND r."Type" = '3'
        AND r."IsDeleted" = false
  )
ON CONFLICT DO NOTHING;

-- Обновляем существующие Resources для оборудования, если они есть
UPDATE "Resources" r
SET 
    "Name" = e."Name",
    "IsActive" = e."IsActive",
    "IsDeleted" = e."IsDeleted",
    "Location" = e."Location",
    "Model" = e."Model",
    "Manufacturer" = e."Manufacturer",
    "UpdatedAt" = NOW()
FROM "Equipment" e
WHERE r."EntityId" = e."Id"
  AND r."Type" = '3'
  AND (r."Name" != e."Name"
       OR r."IsActive" != e."IsActive"
       OR r."IsDeleted" != e."IsDeleted"
       OR COALESCE(r."Location", '') != COALESCE(e."Location", '')
       OR COALESCE(r."Model", '') != COALESCE(e."Model", '')
       OR COALESCE(r."Manufacturer", '') != COALESCE(e."Manufacturer", ''));



