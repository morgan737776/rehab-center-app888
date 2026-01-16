-- ============================================
-- МИГРАЦИЯ: Добавление пакетных назначений (Order Sets)
-- Дата: 2025-01-27
-- Версия: RehabCenter v4.1
-- ============================================

-- 1. Таблица OrderSets
CREATE TABLE IF NOT EXISTS "clinical"."OrderSets" (
    "Id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "Name" VARCHAR(200) NOT NULL,
    "Description" VARCHAR(1000),
    "Category" VARCHAR(50),
    "SuggestedICD10Code" VARCHAR(10),
    "IsGlobal" BOOLEAN NOT NULL DEFAULT TRUE,
    "CreatedByStaffId" UUID,
    "UsageCount" INTEGER NOT NULL DEFAULT 0,
    "LastUsedAt" TIMESTAMP WITH TIME ZONE,
    "CreatedAt" TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "UpdatedAt" TIMESTAMP WITH TIME ZONE,
    "IsDeleted" BOOLEAN NOT NULL DEFAULT FALSE,
    "DeletedAt" TIMESTAMP WITH TIME ZONE,
    
    CONSTRAINT "FK_OrderSets_Staff_CreatedByStaffId" 
        FOREIGN KEY ("CreatedByStaffId") REFERENCES "Staff"("Id") ON DELETE SET NULL
);

-- 2. Таблица OrderSetItems
CREATE TABLE IF NOT EXISTS "clinical"."OrderSetItems" (
    "Id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "OrderSetId" UUID NOT NULL,
    "OrderType" INTEGER NOT NULL,
    "DrugId" UUID,
    "ServiceId" UUID,
    "LabTestCode" VARCHAR(100),
    "LabTestName" VARCHAR(200),
    "Instructions" VARCHAR(500),
    "SortOrder" INTEGER NOT NULL DEFAULT 0,
    "IsRequired" BOOLEAN NOT NULL DEFAULT TRUE,
    "Priority" INTEGER NOT NULL DEFAULT 0,
    "DefaultStartDateOffset" VARCHAR(50),
    "DefaultDurationDays" INTEGER,
    "MedicationDetails" VARCHAR(1000),
    "CreatedAt" TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "UpdatedAt" TIMESTAMP WITH TIME ZONE,
    "IsDeleted" BOOLEAN NOT NULL DEFAULT FALSE,
    "DeletedAt" TIMESTAMP WITH TIME ZONE,
    
    CONSTRAINT "FK_OrderSetItems_OrderSets_OrderSetId" 
        FOREIGN KEY ("OrderSetId") REFERENCES "clinical"."OrderSets"("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_OrderSetItems_Drugs_DrugId" 
        FOREIGN KEY ("DrugId") REFERENCES "Drugs"("Id") ON DELETE SET NULL,
    CONSTRAINT "FK_OrderSetItems_Services_ServiceId" 
        FOREIGN KEY ("ServiceId") REFERENCES "Services"("Id") ON DELETE SET NULL
);

-- 3. Индексы
CREATE INDEX IF NOT EXISTS "IX_OrderSets_Category" 
ON "clinical"."OrderSets"("Category")
WHERE "IsDeleted" = FALSE;

CREATE INDEX IF NOT EXISTS "IX_OrderSets_SuggestedICD10Code" 
ON "clinical"."OrderSets"("SuggestedICD10Code")
WHERE "IsDeleted" = FALSE AND "SuggestedICD10Code" IS NOT NULL;

CREATE INDEX IF NOT EXISTS "IX_OrderSets_IsGlobal_CreatedByStaffId" 
ON "clinical"."OrderSets"("IsGlobal", "CreatedByStaffId")
WHERE "IsDeleted" = FALSE;

CREATE INDEX IF NOT EXISTS "IX_OrderSetItems_OrderSetId" 
ON "clinical"."OrderSetItems"("OrderSetId")
WHERE "IsDeleted" = FALSE;

CREATE INDEX IF NOT EXISTS "IX_OrderSetItems_SortOrder" 
ON "clinical"."OrderSetItems"("OrderSetId", "SortOrder")
WHERE "IsDeleted" = FALSE;

-- Комментарии
COMMENT ON TABLE "clinical"."OrderSets" IS 'Наборы назначений (Order Sets) - шаблоны для быстрого создания группы назначений';
COMMENT ON TABLE "clinical"."OrderSetItems" IS 'Элементы набора назначений';
COMMENT ON COLUMN "clinical"."OrderSets"."SuggestedICD10Code" IS 'Код МКБ-10, для которого рекомендуется этот набор (для автопредложений)';
COMMENT ON COLUMN "clinical"."OrderSets"."IsGlobal" IS 'Является ли набор глобальным (доступен всем) или личным';
COMMENT ON COLUMN "clinical"."OrderSetItems"."IsRequired" IS 'Обязательность элемента (можно ли исключить при применении набора)';
COMMENT ON COLUMN "clinical"."OrderSetItems"."DefaultStartDateOffset" IS 'Относительное время начала (например, "Now", "+1 day", "+2 hours")';

