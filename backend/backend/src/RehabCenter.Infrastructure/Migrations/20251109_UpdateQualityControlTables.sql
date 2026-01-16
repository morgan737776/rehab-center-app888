-- Миграция: Обновление таблиц контроля качества (добавление недостающих колонок)

-- Добавляем отсутствующие колонки в QualityIncidents
ALTER TABLE "QualityIncidents" ADD COLUMN IF NOT EXISTS "IncidentNumber" text NULL;
ALTER TABLE "QualityIncidents" ADD COLUMN IF NOT EXISTS "Type" text NULL;
ALTER TABLE "QualityIncidents" ADD COLUMN IF NOT EXISTS "RegisteredByStaffId" uuid NULL;
ALTER TABLE "QualityIncidents" ADD COLUMN IF NOT EXISTS "AppointmentId" uuid NULL;
ALTER TABLE "QualityIncidents" ADD COLUMN IF NOT EXISTS "CourseId" uuid NULL;
ALTER TABLE "QualityIncidents" ADD COLUMN IF NOT EXISTS "Resolution" text NULL;

-- Добавляем внешние ключи для новых колонок
ALTER TABLE "QualityIncidents" 
ADD CONSTRAINT "FK_QualityIncidents_Staff_RegisteredByStaffId" 
FOREIGN KEY ("RegisteredByStaffId") REFERENCES "Staff" ("Id") ON DELETE RESTRICT;

ALTER TABLE "QualityIncidents" 
ADD CONSTRAINT "FK_QualityIncidents_Appointments_AppointmentId" 
FOREIGN KEY ("AppointmentId") REFERENCES "Appointments" ("Id") ON DELETE SET NULL;

ALTER TABLE "QualityIncidents" 
ADD CONSTRAINT "FK_QualityIncidents_RehabilitationCourses_CourseId" 
FOREIGN KEY ("CourseId") REFERENCES "RehabilitationCourses" ("Id") ON DELETE SET NULL;

-- Обновляем таблицу QualityIndicators
ALTER TABLE "QualityIndicators" DROP COLUMN IF EXISTS "CurrentValue";
ALTER TABLE "QualityIndicators" DROP COLUMN IF EXISTS "MeasurementPeriod";

ALTER TABLE "QualityIndicators" ADD COLUMN IF NOT EXISTS "Code" text NOT NULL DEFAULT 'QI-' || gen_random_uuid()::text;
ALTER TABLE "QualityIndicators" ADD COLUMN IF NOT EXISTS "MeasurementUnit" text NULL;
ALTER TABLE "QualityIndicators" ADD COLUMN IF NOT EXISTS "DataSource" text NULL;
ALTER TABLE "QualityIndicators" ADD COLUMN IF NOT EXISTS "CalculationFormula" text NULL;
ALTER TABLE "QualityIndicators" ADD COLUMN IF NOT EXISTS "IsAutoCalculated" boolean NOT NULL DEFAULT false;
ALTER TABLE "QualityIndicators" ADD COLUMN IF NOT EXISTS "ResponsibleStaffId" uuid NULL;
ALTER TABLE "QualityIndicators" ADD COLUMN IF NOT EXISTS "QualityStandardId" uuid NULL;

-- Добавляем внешние ключи
ALTER TABLE "QualityIndicators" 
ADD CONSTRAINT "FK_QualityIndicators_Staff_ResponsibleStaffId" 
FOREIGN KEY ("ResponsibleStaffId") REFERENCES "Staff" ("Id") ON DELETE SET NULL;

-- Создаем индексы для новых колонок
CREATE INDEX IF NOT EXISTS "IX_QualityIncidents_RegisteredByStaffId" ON "QualityIncidents" ("RegisteredByStaffId") WHERE NOT "IsDeleted";
CREATE INDEX IF NOT EXISTS "IX_QualityIncidents_AppointmentId" ON "QualityIncidents" ("AppointmentId") WHERE NOT "IsDeleted";
CREATE INDEX IF NOT EXISTS "IX_QualityIncidents_CourseId" ON "QualityIncidents" ("CourseId") WHERE NOT "IsDeleted";
CREATE INDEX IF NOT EXISTS "IX_QualityIndicators_ResponsibleStaffId" ON "QualityIndicators" ("ResponsibleStaffId") WHERE NOT "IsDeleted";

-- Вставляем запись о миграции
INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20251109_UpdateQualityControlTables', '8.0.0')
ON CONFLICT ("MigrationId") DO NOTHING;

