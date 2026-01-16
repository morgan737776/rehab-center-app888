-- Миграция: Добавление связей RehabProgram с ICFCode и Diagnosis
-- Дата: 2025-01-20
-- Добавляет таблицы для автоматического подбора программ реабилитации

-- 1. Таблица связи RehabProgramICFMapping
CREATE TABLE IF NOT EXISTS "RehabProgramICFMappings" (
    "Id" UUID NOT NULL PRIMARY KEY DEFAULT gen_random_uuid(),
    "RehabProgramId" UUID NOT NULL,
    "ICFCodeId" UUID NOT NULL,
    "MinScore" INTEGER,
    "MaxScore" INTEGER,
    "IsRequired" BOOLEAN NOT NULL DEFAULT false,
    "Priority" INTEGER NOT NULL DEFAULT 0,
    "Description" TEXT,
    "CreatedAt" TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "UpdatedAt" TIMESTAMP WITH TIME ZONE,
    "IsDeleted" BOOLEAN NOT NULL DEFAULT false,
    "DeletedAt" TIMESTAMP WITH TIME ZONE,
    CONSTRAINT "FK_RehabProgramICFMappings_RehabPrograms_RehabProgramId" 
        FOREIGN KEY ("RehabProgramId") REFERENCES "RehabPrograms" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_RehabProgramICFMappings_ICFCodes_ICFCodeId" 
        FOREIGN KEY ("ICFCodeId") REFERENCES "ICFCodes" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "CK_RehabProgramICFMapping_ScoreRange" 
        CHECK ("MinScore" IS NULL OR ("MinScore" >= 0 AND "MinScore" <= 4)),
    CONSTRAINT "CK_RehabProgramICFMapping_MaxScoreRange" 
        CHECK ("MaxScore" IS NULL OR ("MaxScore" >= 0 AND "MaxScore" <= 4)),
    CONSTRAINT "CK_RehabProgramICFMapping_ScoreLogic" 
        CHECK ("MinScore" IS NULL OR "MaxScore" IS NULL OR "MinScore" <= "MaxScore")
);

-- Индексы для RehabProgramICFMappings
CREATE INDEX IF NOT EXISTS "IX_RehabProgramICFMappings_RehabProgramId" 
    ON "RehabProgramICFMappings" ("RehabProgramId");
CREATE INDEX IF NOT EXISTS "IX_RehabProgramICFMappings_ICFCodeId" 
    ON "RehabProgramICFMappings" ("ICFCodeId");
CREATE UNIQUE INDEX IF NOT EXISTS "IX_RehabProgramICFMappings_RehabProgramId_ICFCodeId"
    ON "RehabProgramICFMappings" ("RehabProgramId", "ICFCodeId")
    WHERE "IsDeleted" = false;

-- 2. Таблица связи RehabProgramDiagnosisMapping
CREATE TABLE IF NOT EXISTS "RehabProgramDiagnosisMappings" (
    "Id" UUID NOT NULL PRIMARY KEY DEFAULT gen_random_uuid(),
    "RehabProgramId" UUID NOT NULL,
    "ICD10Code" VARCHAR(10) NOT NULL,
    "Type" INTEGER NOT NULL DEFAULT 0,
    "Priority" INTEGER NOT NULL DEFAULT 0,
    "Description" TEXT,
    "CreatedAt" TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "UpdatedAt" TIMESTAMP WITH TIME ZONE,
    "IsDeleted" BOOLEAN NOT NULL DEFAULT false,
    "DeletedAt" TIMESTAMP WITH TIME ZONE,
    CONSTRAINT "FK_RehabProgramDiagnosisMappings_RehabPrograms_RehabProgramId" 
        FOREIGN KEY ("RehabProgramId") REFERENCES "RehabPrograms" ("Id") ON DELETE CASCADE
);

-- Индексы для RehabProgramDiagnosisMappings
CREATE INDEX IF NOT EXISTS "IX_RehabProgramDiagnosisMappings_RehabProgramId" 
    ON "RehabProgramDiagnosisMappings" ("RehabProgramId");
CREATE INDEX IF NOT EXISTS "IX_RehabProgramDiagnosisMappings_ICD10Code" 
    ON "RehabProgramDiagnosisMappings" ("ICD10Code");
CREATE INDEX IF NOT EXISTS "IX_RehabProgramDiagnosisMappings_ICD10Code_Type"
    ON "RehabProgramDiagnosisMappings" ("ICD10Code", "Type");
CREATE UNIQUE INDEX IF NOT EXISTS "IX_RehabProgramDiagnosisMappings_Unique"
    ON "RehabProgramDiagnosisMappings" ("RehabProgramId", "ICD10Code", "Type")
    WHERE "IsDeleted" = false;

-- Комментарии
COMMENT ON TABLE "RehabProgramICFMappings" IS 'Связь между программой реабилитации и МКФ кодом для автоматического подбора программ';
COMMENT ON TABLE "RehabProgramDiagnosisMappings" IS 'Связь между программой реабилитации и диагнозом (ICD-10) для автоматического подбора программ';
COMMENT ON COLUMN "RehabProgramICFMappings"."MinScore" IS 'Минимальная оценка по МКФ (0-4)';
COMMENT ON COLUMN "RehabProgramICFMappings"."MaxScore" IS 'Максимальная оценка по МКФ (0-4)';
COMMENT ON COLUMN "RehabProgramDiagnosisMappings"."Type" IS 'Тип связи: 0=Primary, 1=Secondary, 2=Contraindication';

