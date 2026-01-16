-- Миграция: Добавление связей Appointment и Medication
-- Дата: 2025-01-20
-- Добавляет связи для автоматизации и отслеживания

-- 1. Добавление связи Appointment → RehabProgramService
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM information_schema.columns 
        WHERE table_name = 'Appointments' AND column_name = 'RehabProgramServiceId'
    ) THEN
        ALTER TABLE "Appointments" 
        ADD COLUMN "RehabProgramServiceId" UUID;
        
        ALTER TABLE "Appointments"
        ADD CONSTRAINT "FK_Appointments_RehabProgramServices_RehabProgramServiceId" 
        FOREIGN KEY ("RehabProgramServiceId") 
        REFERENCES "RehabProgramServices"("Id") 
        ON DELETE SET NULL;
        
        CREATE INDEX IF NOT EXISTS "IX_Appointments_RehabProgramServiceId" 
        ON "Appointments"("RehabProgramServiceId");
    END IF;
END $$;

-- 2. Обновление связи Appointment → RehabilitationCourse (если CourseId существует, используем его)
DO $$
BEGIN
    -- Если CourseId уже существует, создаем алиас RehabilitationCourseId для обратной совместимости
    IF EXISTS (
        SELECT 1 FROM information_schema.columns 
        WHERE table_name = 'Appointments' AND column_name = 'CourseId'
    ) AND NOT EXISTS (
        SELECT 1 FROM information_schema.columns 
        WHERE table_name = 'Appointments' AND column_name = 'RehabilitationCourseId'
    ) THEN
        -- Создаем computed column или просто используем CourseId
        -- В EF Core мы будем использовать CourseId напрямую
        NULL; -- Ничего не делаем, используем существующий CourseId
    END IF;
END $$;

-- 3. Добавление связи Medication → ClinicalOrder
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM information_schema.columns 
        WHERE table_name = 'Medications' AND column_name = 'ClinicalOrderId'
    ) THEN
        ALTER TABLE "Medications" 
        ADD COLUMN "ClinicalOrderId" UUID;
        
        ALTER TABLE "Medications"
        ADD CONSTRAINT "FK_Medications_ClinicalOrders_ClinicalOrderId" 
        FOREIGN KEY ("ClinicalOrderId") 
        REFERENCES clinical."ClinicalOrders"("Id") 
        ON DELETE SET NULL;
        
        CREATE INDEX IF NOT EXISTS "IX_Medications_ClinicalOrderId" 
        ON "Medications"("ClinicalOrderId");
    END IF;
END $$;

-- 4. Добавление связи Medication → Appointment
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM information_schema.columns 
        WHERE table_name = 'Medications' AND column_name = 'AppointmentId'
    ) THEN
        ALTER TABLE "Medications" 
        ADD COLUMN "AppointmentId" UUID;
        
        ALTER TABLE "Medications"
        ADD CONSTRAINT "FK_Medications_Appointments_AppointmentId" 
        FOREIGN KEY ("AppointmentId") 
        REFERENCES "Appointments"("Id") 
        ON DELETE SET NULL;
        
        CREATE INDEX IF NOT EXISTS "IX_Medications_AppointmentId" 
        ON "Medications"("AppointmentId");
    END IF;
END $$;

-- 5. Добавление связи Medication → Drug
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM information_schema.columns 
        WHERE table_name = 'Medications' AND column_name = 'DrugId'
    ) THEN
        ALTER TABLE "Medications" 
        ADD COLUMN "DrugId" UUID;
        
        ALTER TABLE "Medications"
        ADD CONSTRAINT "FK_Medications_Drugs_DrugId" 
        FOREIGN KEY ("DrugId") 
        REFERENCES "Drugs"("Id") 
        ON DELETE SET NULL;
        
        CREATE INDEX IF NOT EXISTS "IX_Medications_DrugId" 
        ON "Medications"("DrugId");
    END IF;
END $$;

COMMENT ON COLUMN "Appointments"."RehabProgramServiceId" IS 'Связь с услугой из программы реабилитации для автоматизации';
COMMENT ON COLUMN "Medications"."ClinicalOrderId" IS 'Связь с клиническим назначением для отслеживания';
COMMENT ON COLUMN "Medications"."AppointmentId" IS 'Связь с назначением/приемом для контекста';
COMMENT ON COLUMN "Medications"."DrugId" IS 'Связь с препаратом из справочника для проверки взаимодействий';

