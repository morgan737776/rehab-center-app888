-- Добавление недостающих колонок в таблицу Resources
DO $$ 
BEGIN
    -- Area (площадь для кабинетов)
    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name = 'Resources' AND column_name = 'Area') THEN
        ALTER TABLE "Resources" ADD COLUMN "Area" decimal NULL;
    END IF;

    -- Floor (этаж)
    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name = 'Resources' AND column_name = 'Floor') THEN
        ALTER TABLE "Resources" ADD COLUMN "Floor" text NULL;
    END IF;

    -- Building (здание)
    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name = 'Resources' AND column_name = 'Building') THEN
        ALTER TABLE "Resources" ADD COLUMN "Building" text NULL;
    END IF;

    -- Model (модель оборудования)
    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name = 'Resources' AND column_name = 'Model') THEN
        ALTER TABLE "Resources" ADD COLUMN "Model" text NULL;
    END IF;

    -- SerialNumber (серийный номер)
    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name = 'Resources' AND column_name = 'SerialNumber') THEN
        ALTER TABLE "Resources" ADD COLUMN "SerialNumber" text NULL;
    END IF;

    -- Manufacturer (производитель)
    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name = 'Resources' AND column_name = 'Manufacturer') THEN
        ALTER TABLE "Resources" ADD COLUMN "Manufacturer" text NULL;
    END IF;

    -- PurchaseDate (дата покупки)
    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name = 'Resources' AND column_name = 'PurchaseDate') THEN
        ALTER TABLE "Resources" ADD COLUMN "PurchaseDate" timestamp with time zone NULL;
    END IF;

    -- LastMaintenanceDate (дата последнего обслуживания)
    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name = 'Resources' AND column_name = 'LastMaintenanceDate') THEN
        ALTER TABLE "Resources" ADD COLUMN "LastMaintenanceDate" timestamp with time zone NULL;
    END IF;

    -- NextMaintenanceDate (дата следующего обслуживания)
    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name = 'Resources' AND column_name = 'NextMaintenanceDate') THEN
        ALTER TABLE "Resources" ADD COLUMN "NextMaintenanceDate" timestamp with time zone NULL;
    END IF;

    -- WorkScheduleJson (график работы в JSON)
    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name = 'Resources' AND column_name = 'WorkScheduleJson') THEN
        ALTER TABLE "Resources" ADD COLUMN "WorkScheduleJson" text NULL;
    END IF;

    -- RequiredQualificationsJson (требуемые квалификации в JSON)
    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name = 'Resources' AND column_name = 'RequiredQualificationsJson') THEN
        ALTER TABLE "Resources" ADD COLUMN "RequiredQualificationsJson" text NULL;
    END IF;

    -- CompatibleServiceIdsJson (совместимые услуги в JSON)
    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name = 'Resources' AND column_name = 'CompatibleServiceIdsJson') THEN
        ALTER TABLE "Resources" ADD COLUMN "CompatibleServiceIdsJson" text NULL;
    END IF;

    -- EntityId (ссылка на конкретную сущность)
    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name = 'Resources' AND column_name = 'EntityId') THEN
        ALTER TABLE "Resources" ADD COLUMN "EntityId" uuid NULL;
    END IF;
END $$;



