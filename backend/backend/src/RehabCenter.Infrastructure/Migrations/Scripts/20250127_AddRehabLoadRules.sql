-- ============================================
-- МИГРАЦИЯ: Добавление правил нагрузки для реабилитации
-- Дата: 2025-01-27
-- Версия: RehabCenter v4.1
-- ============================================

-- Создание схемы rehab, если её нет
CREATE SCHEMA IF NOT EXISTS "rehab";

-- Таблица RehabLoadRules
CREATE TABLE IF NOT EXISTS "rehab"."RehabLoadRules" (
    "Id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "Name" VARCHAR(100) NOT NULL,
    "Description" VARCHAR(500),
    "MaxShrmScore" INTEGER,
    "MinShrmScore" INTEGER,
    "ICD10Code" VARCHAR(10),
    "MaxHoursPerDay" INTEGER NOT NULL DEFAULT 8,
    "MaxConsecutiveHours" INTEGER NOT NULL DEFAULT 3,
    "MinBreakMinutes" INTEGER NOT NULL DEFAULT 30,
    "MaxPhysiotherapyHours" INTEGER,
    "MaxMassageHours" INTEGER,
    "MaxOccupationalTherapyHours" INTEGER,
    "IsActive" BOOLEAN NOT NULL DEFAULT TRUE,
    "Priority" INTEGER NOT NULL DEFAULT 0,
    "CreatedAt" TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "UpdatedAt" TIMESTAMP WITH TIME ZONE,
    "IsDeleted" BOOLEAN NOT NULL DEFAULT FALSE,
    "DeletedAt" TIMESTAMP WITH TIME ZONE
);

-- Индексы
CREATE INDEX IF NOT EXISTS "IX_RehabLoadRules_IsActive_Priority" 
ON "rehab"."RehabLoadRules"("IsActive", "Priority" DESC)
WHERE "IsDeleted" = FALSE AND "IsActive" = TRUE;

CREATE INDEX IF NOT EXISTS "IX_RehabLoadRules_ShrmScore" 
ON "rehab"."RehabLoadRules"("MaxShrmScore", "MinShrmScore")
WHERE "IsDeleted" = FALSE AND "IsActive" = TRUE;

CREATE INDEX IF NOT EXISTS "IX_RehabLoadRules_ICD10Code" 
ON "rehab"."RehabLoadRules"("ICD10Code")
WHERE "IsDeleted" = FALSE AND "IsActive" = TRUE AND "ICD10Code" IS NOT NULL;

-- Комментарии
COMMENT ON TABLE "rehab"."RehabLoadRules" IS 'Правила нагрузки для реабилитации (Workload Balancing)';
COMMENT ON COLUMN "rehab"."RehabLoadRules"."MaxShrmScore" IS 'Максимальный ШРМ, для которого применяется правило';
COMMENT ON COLUMN "rehab"."RehabLoadRules"."MinShrmScore" IS 'Минимальный ШРМ, для которого применяется правило';
COMMENT ON COLUMN "rehab"."RehabLoadRules"."MaxHoursPerDay" IS 'Максимум часов процедур в день';
COMMENT ON COLUMN "rehab"."RehabLoadRules"."MaxConsecutiveHours" IS 'Максимум часов подряд без перерыва';
COMMENT ON COLUMN "rehab"."RehabLoadRules"."MinBreakMinutes" IS 'Минимальный перерыв между процедурами (минуты)';

-- Вставка предустановленных правил
INSERT INTO "rehab"."RehabLoadRules" (
    "Id", "Name", "Description", "MaxShrmScore", "MinShrmScore",
    "MaxHoursPerDay", "MaxConsecutiveHours", "MinBreakMinutes",
    "MaxPhysiotherapyHours", "MaxMassageHours", "IsActive", "Priority"
) VALUES
-- Правило для ШРМ 5 (тяжелые пациенты)
(
    gen_random_uuid(),
    'Максимальная нагрузка ШРМ 5',
    'Для пациентов с ШРМ 5: не более 3 часов процедур в день, перерыв минимум 30 минут',
    5, 5,
    3, 2, 30,
    1, 1,
    TRUE, 10
),
-- Правило для ШРМ 4
(
    gen_random_uuid(),
    'Нагрузка ШРМ 4',
    'Для пациентов с ШРМ 4: не более 4 часов процедур в день',
    4, 4,
    4, 2, 30,
    2, 1,
    TRUE, 9
),
-- Правило для ШРМ 3
(
    gen_random_uuid(),
    'Нагрузка ШРМ 3',
    'Для пациентов с ШРМ 3: не более 5 часов процедур в день',
    3, 3,
    5, 3, 20,
    2, 2,
    TRUE, 8
),
-- Правило для ШРМ 0-2 (легкие пациенты)
(
    gen_random_uuid(),
    'Нагрузка ШРМ 0-2',
    'Для пациентов с ШРМ 0-2: стандартная нагрузка до 6 часов в день',
    2, 0,
    6, 3, 15,
    3, 2,
    TRUE, 7
)
ON CONFLICT DO NOTHING;

