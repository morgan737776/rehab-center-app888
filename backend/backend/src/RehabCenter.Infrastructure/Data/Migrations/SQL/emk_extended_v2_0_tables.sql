-- SQL миграция для расширения ЭМК (Электронная Медицинская Карта) v2.0
-- Кодировка: UTF-8
-- Дата: 2025-01-27
-- Описание: Добавление расширенных персональных данных и связанных таблиц

-- Установка кодировки
SET client_encoding = 'UTF8';

-- ========== 1. РАСШИРЕНИЕ ТАБЛИЦЫ Patients ==========

-- Добавление новых колонок в таблицу Patients
ALTER TABLE "Patients" 
ADD COLUMN IF NOT EXISTS "SocialStatus" integer NULL,
ADD COLUMN IF NOT EXISTS "EducationLevel" integer NULL,
ADD COLUMN IF NOT EXISTS "Profession" character varying(200) NULL,
ADD COLUMN IF NOT EXISTS "Workplace" character varying(500) NULL,
ADD COLUMN IF NOT EXISTS "WorkPosition" character varying(200) NULL,
ADD COLUMN IF NOT EXISTS "WorkAddress" character varying(500) NULL,
ADD COLUMN IF NOT EXISTS "WorkExperienceYears" integer NULL,
ADD COLUMN IF NOT EXISTS "MaritalStatus" integer NULL,
ADD COLUMN IF NOT EXISTS "ChildrenCount" integer NULL,
ADD COLUMN IF NOT EXISTS "PhoneSecondary" character varying(20) NULL,
ADD COLUMN IF NOT EXISTS "PhoneWork" character varying(20) NULL,
ADD COLUMN IF NOT EXISTS "EmailSecondary" character varying(256) NULL,
ADD COLUMN IF NOT EXISTS "WhatsApp" character varying(20) NULL,
ADD COLUMN IF NOT EXISTS "Telegram" character varying(100) NULL,
ADD COLUMN IF NOT EXISTS "Viber" character varying(20) NULL,
ADD COLUMN IF NOT EXISTS "HousingType" integer NULL,
ADD COLUMN IF NOT EXISTS "Floor" integer NULL,
ADD COLUMN IF NOT EXISTS "HasElevator" boolean NULL,
ADD COLUMN IF NOT EXISTS "HousingArea" double precision NULL,
ADD COLUMN IF NOT EXISTS "ResidentsCount" integer NULL,
ADD COLUMN IF NOT EXISTS "HousingConditions" character varying(500) NULL,
ADD COLUMN IF NOT EXISTS "IsAccessibleForDisabled" boolean NULL,
ADD COLUMN IF NOT EXISTS "DistanceToClinic" double precision NULL,
ADD COLUMN IF NOT EXISTS "IncomeLevel" integer NULL,
ADD COLUMN IF NOT EXISTS "IncomeSources" character varying(500) NULL,
ADD COLUMN IF NOT EXISTS "SocialBenefits" character varying(1000) NULL,
ADD COLUMN IF NOT EXISTS "HasFreeTreatmentRight" boolean NULL,
ADD COLUMN IF NOT EXISTS "FreeTreatmentBasis" character varying(500) NULL,
ADD COLUMN IF NOT EXISTS "HasPrivateInsurance" boolean NULL,
ADD COLUMN IF NOT EXISTS "PrivateInsuranceCompany" character varying(200) NULL,
ADD COLUMN IF NOT EXISTS "AllergiesDetailed" character varying(2000) NULL,
ADD COLUMN IF NOT EXISTS "FoodAllergies" character varying(500) NULL,
ADD COLUMN IF NOT EXISTS "MaterialAllergies" character varying(500) NULL,
ADD COLUMN IF NOT EXISTS "DrugIntolerances" character varying(1000) NULL,
ADD COLUMN IF NOT EXISTS "FamilyMedicalHistory" character varying(2000) NULL,
ADD COLUMN IF NOT EXISTS "GeneticRisks" character varying(1000) NULL,
ADD COLUMN IF NOT EXISTS "MobilityLimitations" character varying(1000) NULL,
ADD COLUMN IF NOT EXISTS "SelfCareLimitations" character varying(1000) NULL,
ADD COLUMN IF NOT EXISTS "CommunicationLimitations" character varying(1000) NULL,
ADD COLUMN IF NOT EXISTS "CognitiveLimitations" character varying(1000) NULL,
ADD COLUMN IF NOT EXISTS "PsychologicalState" character varying(1000) NULL;

-- Комментарии к новым колонкам
COMMENT ON COLUMN "Patients"."SocialStatus" IS 'Социальный статус: 0-Работающий, 1-Пенсионер, 2-Безработный, 3-Студент, 4-Инвалид, 5-Домохозяйка, 6-Не указано';
COMMENT ON COLUMN "Patients"."EducationLevel" IS 'Уровень образования: 0-Начальное, 1-Среднее, 2-Среднее полное, 3-Среднее специальное, 4-Неоконченное высшее, 5-Высшее, 6-Не указано';
COMMENT ON COLUMN "Patients"."MaritalStatus" IS 'Семейное положение: 0-Холост, 1-Женат, 2-Разведен, 3-Вдовец, 4-Гражданский брак, 5-Не указано';
COMMENT ON COLUMN "Patients"."HousingType" IS 'Тип жилья: 0-Квартира, 1-Частный дом, 2-Общежитие, 3-Интернат, 4-Временное жилье, 5-Не указано';
COMMENT ON COLUMN "Patients"."IncomeLevel" IS 'Уровень дохода: 0-Ниже ПМ, 1-На уровне ПМ, 2-Выше ПМ, 3-Не указано';

-- ========== 2. СОЗДАНИЕ ТАБЛИЦЫ PatientFamilyMembers ==========

CREATE TABLE IF NOT EXISTS "PatientFamilyMembers" (
    "Id" uuid NOT NULL DEFAULT gen_random_uuid(),
    "PatientId" uuid NOT NULL,
    "FullName" character varying(300) NOT NULL,
    "Relation" character varying(100) NOT NULL,
    "DateOfBirth" timestamp without time zone NULL,
    "Phone" character varying(20) NULL,
    "Email" character varying(256) NULL,
    "Address" character varying(500) NULL,
    "Priority" integer NOT NULL DEFAULT 1,
    "HealthStatus" character varying(1000) NULL,
    "Notes" character varying(2000) NULL,
    "CreatedAt" timestamp without time zone NOT NULL DEFAULT NOW(),
    "UpdatedAt" timestamp without time zone NULL,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp without time zone NULL,
    CONSTRAINT "PK_PatientFamilyMembers" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_PatientFamilyMembers_Patients_PatientId" FOREIGN KEY ("PatientId") 
        REFERENCES "Patients" ("Id") ON DELETE CASCADE
);

CREATE INDEX IF NOT EXISTS "IX_PatientFamilyMembers_PatientId" ON "PatientFamilyMembers" ("PatientId");
CREATE INDEX IF NOT EXISTS "IX_PatientFamilyMembers_IsDeleted" ON "PatientFamilyMembers" ("IsDeleted") WHERE "IsDeleted" = false;

COMMENT ON TABLE "PatientFamilyMembers" IS 'Члены семьи пациента';
COMMENT ON COLUMN "PatientFamilyMembers"."Priority" IS 'Приоритет контакта: 0-Основной, 1-Резервный, 2-Экстренный';

-- ========== 3. СОЗДАНИЕ ТАБЛИЦЫ PatientHospitalizations ==========

CREATE TABLE IF NOT EXISTS "PatientHospitalizations" (
    "Id" uuid NOT NULL DEFAULT gen_random_uuid(),
    "PatientId" uuid NOT NULL,
    "AdmissionDate" timestamp without time zone NOT NULL,
    "DischargeDate" timestamp without time zone NULL,
    "MedicalInstitution" character varying(500) NOT NULL,
    "Department" character varying(200) NULL,
    "Reason" character varying(1000) NOT NULL,
    "AdmissionDiagnosis" character varying(1000) NULL,
    "DischargeDiagnosis" character varying(1000) NULL,
    "Treatment" character varying(2000) NULL,
    "Outcome" character varying(1000) NULL,
    "Notes" character varying(2000) NULL,
    "CreatedAt" timestamp without time zone NOT NULL DEFAULT NOW(),
    "UpdatedAt" timestamp without time zone NULL,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp without time zone NULL,
    CONSTRAINT "PK_PatientHospitalizations" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_PatientHospitalizations_Patients_PatientId" FOREIGN KEY ("PatientId") 
        REFERENCES "Patients" ("Id") ON DELETE CASCADE
);

CREATE INDEX IF NOT EXISTS "IX_PatientHospitalizations_PatientId" ON "PatientHospitalizations" ("PatientId");
CREATE INDEX IF NOT EXISTS "IX_PatientHospitalizations_AdmissionDate" ON "PatientHospitalizations" ("AdmissionDate");
CREATE INDEX IF NOT EXISTS "IX_PatientHospitalizations_IsDeleted" ON "PatientHospitalizations" ("IsDeleted") WHERE "IsDeleted" = false;

COMMENT ON TABLE "PatientHospitalizations" IS 'История госпитализаций пациента';

-- ========== 4. СОЗДАНИЕ ТАБЛИЦЫ PatientSurgeries ==========

CREATE TABLE IF NOT EXISTS "PatientSurgeries" (
    "Id" uuid NOT NULL DEFAULT gen_random_uuid(),
    "PatientId" uuid NOT NULL,
    "SurgeryDate" timestamp without time zone NOT NULL,
    "SurgeryType" character varying(500) NOT NULL,
    "MedicalInstitution" character varying(500) NOT NULL,
    "Surgeon" character varying(300) NULL,
    "Indication" character varying(1000) NOT NULL,
    "Outcome" character varying(1000) NULL,
    "Complications" character varying(1000) NULL,
    "Notes" character varying(2000) NULL,
    "CreatedAt" timestamp without time zone NOT NULL DEFAULT NOW(),
    "UpdatedAt" timestamp without time zone NULL,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp without time zone NULL,
    CONSTRAINT "PK_PatientSurgeries" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_PatientSurgeries_Patients_PatientId" FOREIGN KEY ("PatientId") 
        REFERENCES "Patients" ("Id") ON DELETE CASCADE
);

CREATE INDEX IF NOT EXISTS "IX_PatientSurgeries_PatientId" ON "PatientSurgeries" ("PatientId");
CREATE INDEX IF NOT EXISTS "IX_PatientSurgeries_SurgeryDate" ON "PatientSurgeries" ("SurgeryDate");
CREATE INDEX IF NOT EXISTS "IX_PatientSurgeries_IsDeleted" ON "PatientSurgeries" ("IsDeleted") WHERE "IsDeleted" = false;

COMMENT ON TABLE "PatientSurgeries" IS 'История операций пациента';

-- ========== 5. СОЗДАНИЕ ТАБЛИЦЫ PatientTSRs ==========

CREATE TABLE IF NOT EXISTS "PatientTSRs" (
    "Id" uuid NOT NULL DEFAULT gen_random_uuid(),
    "PatientId" uuid NOT NULL,
    "Name" character varying(500) NOT NULL,
    "Type" character varying(200) NOT NULL,
    "ReceivedDate" timestamp without time zone NULL,
    "ExpiryDate" timestamp without time zone NULL,
    "SerialNumber" character varying(100) NULL,
    "Manufacturer" character varying(200) NULL,
    "Status" character varying(100) NOT NULL DEFAULT 'Исправен',
    "NeedsReplacement" boolean NOT NULL DEFAULT false,
    "LastServiceDate" timestamp without time zone NULL,
    "Notes" character varying(2000) NULL,
    "CreatedAt" timestamp without time zone NOT NULL DEFAULT NOW(),
    "UpdatedAt" timestamp without time zone NULL,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp without time zone NULL,
    CONSTRAINT "PK_PatientTSRs" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_PatientTSRs_Patients_PatientId" FOREIGN KEY ("PatientId") 
        REFERENCES "Patients" ("Id") ON DELETE CASCADE
);

CREATE INDEX IF NOT EXISTS "IX_PatientTSRs_PatientId" ON "PatientTSRs" ("PatientId");
CREATE INDEX IF NOT EXISTS "IX_PatientTSRs_ExpiryDate" ON "PatientTSRs" ("ExpiryDate");
CREATE INDEX IF NOT EXISTS "IX_PatientTSRs_IsDeleted" ON "PatientTSRs" ("IsDeleted") WHERE "IsDeleted" = false;

COMMENT ON TABLE "PatientTSRs" IS 'Технические средства реабилитации (ТСР) пациента';
COMMENT ON COLUMN "PatientTSRs"."Status" IS 'Состояние: Исправен, Требует ремонта, Требует замены';

-- ========== 6. СОЗДАНИЕ ТАБЛИЦЫ PatientEvents ==========

CREATE TABLE IF NOT EXISTS "PatientEvents" (
    "Id" uuid NOT NULL DEFAULT gen_random_uuid(),
    "PatientId" uuid NOT NULL,
    "EventType" integer NOT NULL,
    "EventDate" timestamp without time zone NOT NULL,
    "Description" character varying(2000) NOT NULL,
    "Location" character varying(500) NULL,
    "Consequences" character varying(2000) NULL,
    "ActionsTaken" character varying(2000) NULL,
    "ReportedByStaffId" uuid NULL,
    "Notes" character varying(2000) NULL,
    "CreatedAt" timestamp without time zone NOT NULL DEFAULT NOW(),
    "UpdatedAt" timestamp without time zone NULL,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp without time zone NULL,
    CONSTRAINT "PK_PatientEvents" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_PatientEvents_Patients_PatientId" FOREIGN KEY ("PatientId") 
        REFERENCES "Patients" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_PatientEvents_Staff_ReportedByStaffId" FOREIGN KEY ("ReportedByStaffId") 
        REFERENCES "Staff" ("Id") ON DELETE SET NULL
);

CREATE INDEX IF NOT EXISTS "IX_PatientEvents_PatientId" ON "PatientEvents" ("PatientId");
CREATE INDEX IF NOT EXISTS "IX_PatientEvents_EventDate" ON "PatientEvents" ("EventDate");
CREATE INDEX IF NOT EXISTS "IX_PatientEvents_EventType" ON "PatientEvents" ("EventType");
CREATE INDEX IF NOT EXISTS "IX_PatientEvents_IsDeleted" ON "PatientEvents" ("IsDeleted") WHERE "IsDeleted" = false;

COMMENT ON TABLE "PatientEvents" IS 'События в жизни пациента (падения, обострения, госпитализации)';
COMMENT ON COLUMN "PatientEvents"."EventType" IS 'Тип события: 0-Падение, 1-Обострение, 2-Экстренная госпитализация, 3-Вызов скорой, 4-Изменение состояния, 5-Другое';

-- ========== 7. ПРОВЕРКА ==========

-- Проверка количества новых колонок в Patients
SELECT COUNT(*) as "Новых колонок в Patients"
FROM information_schema.columns
WHERE table_name = 'Patients' 
  AND column_name IN (
    'SocialStatus', 'EducationLevel', 'Profession', 'Workplace', 'WorkPosition',
    'WorkAddress', 'WorkExperienceYears', 'MaritalStatus', 'ChildrenCount',
    'PhoneSecondary', 'PhoneWork', 'EmailSecondary', 'WhatsApp', 'Telegram', 'Viber',
    'HousingType', 'Floor', 'HasElevator', 'HousingArea', 'ResidentsCount',
    'HousingConditions', 'IsAccessibleForDisabled', 'DistanceToClinic',
    'IncomeLevel', 'IncomeSources', 'SocialBenefits', 'HasFreeTreatmentRight',
    'FreeTreatmentBasis', 'HasPrivateInsurance', 'PrivateInsuranceCompany',
    'AllergiesDetailed', 'FoodAllergies', 'MaterialAllergies', 'DrugIntolerances',
    'FamilyMedicalHistory', 'GeneticRisks', 'MobilityLimitations',
    'SelfCareLimitations', 'CommunicationLimitations', 'CognitiveLimitations',
    'PsychologicalState'
  );

-- Проверка создания новых таблиц
SELECT table_name 
FROM information_schema.tables 
WHERE table_schema = 'public' 
  AND table_name IN (
    'PatientFamilyMembers', 
    'PatientHospitalizations', 
    'PatientSurgeries', 
    'PatientTSRs', 
    'PatientEvents'
  )
ORDER BY table_name;



