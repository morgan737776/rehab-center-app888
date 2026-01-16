-- Миграция для добавления CHECK constraints для валидации данных на уровне БД
-- Эта миграция добавляет только constraints без изменения схемы таблиц

-- CHECK constraints для таблицы Patients
DO $$
BEGIN
    -- Очистка невалидных данных перед созданием constraints
    -- SNILS: обнуляем, если не соответствует формату
    UPDATE "Patients"
    SET "SNILS" = NULL
    WHERE "SNILS" IS NOT NULL 
      AND (LENGTH("SNILS") != 11 OR "SNILS" !~ '^[0-9]+$');

    -- Email: обнуляем, если не соответствует формату
    UPDATE "Patients"
    SET "Email" = NULL
    WHERE "Email" IS NOT NULL 
      AND "Email" !~ '^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$';

    -- Дата рождения должна быть в прошлом и не более 150 лет назад
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint 
        WHERE conname = 'CK_Patient_DateOfBirth'
    ) THEN
        ALTER TABLE "Patients"
        ADD CONSTRAINT "CK_Patient_DateOfBirth"
        CHECK ("DateOfBirth" <= CURRENT_DATE AND "DateOfBirth" >= CURRENT_DATE - INTERVAL '150 years');
    END IF;

    -- SNILS должен быть 11 цифр, если указан
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint 
        WHERE conname = 'CK_Patient_SNILS'
    ) THEN
        ALTER TABLE "Patients"
        ADD CONSTRAINT "CK_Patient_SNILS"
        CHECK ("SNILS" IS NULL OR (LENGTH("SNILS") = 11 AND "SNILS" ~ '^[0-9]+$'));
    END IF;

    -- Email должен быть валидным, если указан
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint 
        WHERE conname = 'CK_Patient_Email'
    ) THEN
        ALTER TABLE "Patients"
        ADD CONSTRAINT "CK_Patient_Email"
        CHECK ("Email" IS NULL OR "Email" ~ '^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$');
    END IF;

    -- Координаты должны быть в допустимом диапазоне
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint 
        WHERE conname = 'CK_Patient_Latitude'
    ) THEN
        ALTER TABLE "Patients"
        ADD CONSTRAINT "CK_Patient_Latitude"
        CHECK ("AddressLatitude" IS NULL OR ("AddressLatitude" >= -90 AND "AddressLatitude" <= 90));
    END IF;

    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint 
        WHERE conname = 'CK_Patient_Longitude'
    ) THEN
        ALTER TABLE "Patients"
        ADD CONSTRAINT "CK_Patient_Longitude"
        CHECK ("AddressLongitude" IS NULL OR ("AddressLongitude" >= -180 AND "AddressLongitude" <= 180));
    END IF;

    -- Дата выдачи паспорта должна быть в прошлом
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint 
        WHERE conname = 'CK_Patient_PassportIssueDate'
    ) THEN
        ALTER TABLE "Patients"
        ADD CONSTRAINT "CK_Patient_PassportIssueDate"
        CHECK ("PassportIssueDate" IS NULL OR "PassportIssueDate" <= CURRENT_DATE);
    END IF;

    -- Дата выдачи паспорта не может быть раньше 1900 года
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint 
        WHERE conname = 'CK_Patient_PassportIssueDate_Valid'
    ) THEN
        ALTER TABLE "Patients"
        ADD CONSTRAINT "CK_Patient_PassportIssueDate_Valid"
        CHECK ("PassportIssueDate" IS NULL OR "PassportIssueDate" >= DATE '1900-01-01');
    END IF;
END $$;

-- CHECK constraints для таблицы Staff
DO $$
BEGIN
    -- Очистка невалидных данных перед созданием constraints
    -- Email: обнуляем, если не соответствует формату
    UPDATE "Staff"
    SET "Email" = NULL
    WHERE "Email" IS NOT NULL 
      AND "Email" !~ '^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$';

    -- Email должен быть валидным, если указан
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint 
        WHERE conname = 'CK_Staff_Email'
    ) THEN
        ALTER TABLE "Staff"
        ADD CONSTRAINT "CK_Staff_Email"
        CHECK ("Email" IS NULL OR "Email" ~ '^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$');
    END IF;

    -- Дата окончания действия лицензии должна быть в будущем, если указана
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint 
        WHERE conname = 'CK_Staff_LicenseExpiryDate'
    ) THEN
        ALTER TABLE "Staff"
        ADD CONSTRAINT "CK_Staff_LicenseExpiryDate"
        CHECK ("LicenseExpiryDate" IS NULL OR "LicenseExpiryDate" >= CURRENT_DATE);
    END IF;

    -- Дата найма должна быть в прошлом, если указана
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint 
        WHERE conname = 'CK_Staff_HireDate'
    ) THEN
        ALTER TABLE "Staff"
        ADD CONSTRAINT "CK_Staff_HireDate"
        CHECK ("HireDate" IS NULL OR "HireDate" <= CURRENT_DATE);
    END IF;

    -- Дата увольнения должна быть после даты найма, если указана
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint 
        WHERE conname = 'CK_Staff_TerminationDate'
    ) THEN
        ALTER TABLE "Staff"
        ADD CONSTRAINT "CK_Staff_TerminationDate"
        CHECK ("TerminationDate" IS NULL OR "HireDate" IS NULL OR "TerminationDate" >= "HireDate");
    END IF;
END $$;

-- CHECK constraints для таблицы Appointments
DO $$
BEGIN
    -- Фактическое время окончания должно быть после времени начала, если указано
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint 
        WHERE conname = 'CK_Appointment_ActualEndTime'
    ) THEN
        ALTER TABLE "Appointments"
        ADD CONSTRAINT "CK_Appointment_ActualEndTime"
        CHECK ("ActualEndTime" IS NULL OR "ActualStartTime" IS NULL OR "ActualEndTime" >= "ActualStartTime");
    END IF;

    -- Фактическое время начала должно быть после запланированного времени (или равным ему)
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint 
        WHERE conname = 'CK_Appointment_ActualStartTime'
    ) THEN
        ALTER TABLE "Appointments"
        ADD CONSTRAINT "CK_Appointment_ActualStartTime"
        CHECK ("ActualStartTime" IS NULL OR "ActualStartTime" >= "ScheduledDateTime");
    END IF;

    -- Длительность должна быть положительной
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint 
        WHERE conname = 'CK_Appointment_DurationMinutes'
    ) THEN
        ALTER TABLE "Appointments"
        ADD CONSTRAINT "CK_Appointment_DurationMinutes"
        CHECK ("DurationMinutes" > 0);
    END IF;
END $$;

