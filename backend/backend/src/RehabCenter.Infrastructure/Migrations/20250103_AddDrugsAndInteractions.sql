-- Миграция: Добавление таблиц для справочника лекарств и взаимодействий
-- Дата: 2025-01-03

-- Создание таблицы Drugs (Справочник лекарств)
CREATE TABLE IF NOT EXISTS "Drugs" (
    "Id" UUID NOT NULL PRIMARY KEY,
    "Name" TEXT NOT NULL,
    "InternationalName" TEXT,
    "TradeName" TEXT,
    "Manufacturer" TEXT,
    "ActiveIngredient" TEXT,
    "DrugClass" TEXT,
    "ATC" TEXT,
    "Description" TEXT,
    "Indications" TEXT,
    "Contraindications" TEXT,
    "SideEffects" TEXT,
    "DosageForm" TEXT,
    "IsPrescriptionRequired" BOOLEAN NOT NULL DEFAULT false,
    "IsActive" BOOLEAN NOT NULL DEFAULT true,
    "CreatedAt" TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "UpdatedAt" TIMESTAMP WITH TIME ZONE,
    "IsDeleted" BOOLEAN NOT NULL DEFAULT false,
    "DeletedAt" TIMESTAMP WITH TIME ZONE
);

-- Индексы для таблицы Drugs
CREATE INDEX IF NOT EXISTS "IX_Drugs_Name" ON "Drugs" ("Name");
CREATE INDEX IF NOT EXISTS "IX_Drugs_InternationalName" ON "Drugs" ("InternationalName");
CREATE INDEX IF NOT EXISTS "IX_Drugs_ATC" ON "Drugs" ("ATC");
CREATE INDEX IF NOT EXISTS "IX_Drugs_IsActive" ON "Drugs" ("IsActive");

-- Создание таблицы DrugInteractions (Взаимодействия лекарств)
CREATE TABLE IF NOT EXISTS "DrugInteractions" (
    "Id" UUID NOT NULL PRIMARY KEY,
    "Drug1Id" UUID NOT NULL,
    "Drug2Id" UUID NOT NULL,
    "InteractionType" TEXT NOT NULL,
    "SeverityLevel" TEXT NOT NULL DEFAULT 'Moderate',
    "Description" TEXT NOT NULL,
    "ClinicalSignificance" TEXT,
    "Recommendations" TEXT,
    "RequiresMonitoring" BOOLEAN NOT NULL DEFAULT false,
    "CanBeTakenTogetherWithAdjustment" BOOLEAN NOT NULL DEFAULT false,
    "Source" TEXT,
    "LastUpdated" TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "CreatedAt" TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "UpdatedAt" TIMESTAMP WITH TIME ZONE,
    "IsDeleted" BOOLEAN NOT NULL DEFAULT false,
    "DeletedAt" TIMESTAMP WITH TIME ZONE,
    CONSTRAINT "FK_DrugInteractions_Drugs_Drug1Id" FOREIGN KEY ("Drug1Id") REFERENCES "Drugs" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_DrugInteractions_Drugs_Drug2Id" FOREIGN KEY ("Drug2Id") REFERENCES "Drugs" ("Id") ON DELETE CASCADE
);

-- Индексы для таблицы DrugInteractions
CREATE INDEX IF NOT EXISTS "IX_DrugInteractions_Drug1Id_Drug2Id" ON "DrugInteractions" ("Drug1Id", "Drug2Id");
CREATE INDEX IF NOT EXISTS "IX_DrugInteractions_SeverityLevel" ON "DrugInteractions" ("SeverityLevel");
CREATE INDEX IF NOT EXISTS "IX_DrugInteractions_Drug1Id" ON "DrugInteractions" ("Drug1Id");
CREATE INDEX IF NOT EXISTS "IX_DrugInteractions_Drug2Id" ON "DrugInteractions" ("Drug2Id");

-- Комментарии к таблицам
COMMENT ON TABLE "Drugs" IS 'Справочник лекарственных препаратов';
COMMENT ON TABLE "DrugInteractions" IS 'Взаимодействия между лекарственными препаратами';
COMMENT ON COLUMN "DrugInteractions"."SeverityLevel" IS 'Уровень опасности: Critical, Major, Moderate, Minor';
COMMENT ON COLUMN "DrugInteractions"."InteractionType" IS 'Тип взаимодействия: drug-drug, drug-food, drug-disease';





