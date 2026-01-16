-- Миграция: Добавление связи между программами реабилитации и услугами
-- Дата: 2025-01-20
-- Создает таблицу для хранения стандартных услуг и назначений в программах реабилитации

-- Создание таблицы связи RehabProgramService (many-to-many)
CREATE TABLE IF NOT EXISTS "RehabProgramServices" (
    "Id" UUID NOT NULL PRIMARY KEY DEFAULT gen_random_uuid(),
    "RehabProgramId" UUID NOT NULL,
    "ServiceId" UUID NOT NULL,
    "IsRequired" BOOLEAN NOT NULL DEFAULT true,
    "RecommendedCount" INTEGER,
    "RecommendedFrequency" TEXT, -- Например: "3 раза в неделю", "ежедневно", "2 раза в месяц"
    "RecommendedDuration" INTEGER, -- Продолжительность в минутах (если отличается от стандартной)
    "SequenceOrder" INTEGER NOT NULL DEFAULT 0, -- Порядок выполнения в программе
    "Phase" TEXT, -- Фаза реабилитации: "Начальная", "Основная", "Завершающая"
    "Indications" TEXT, -- Показания для назначения
    "Contraindications" TEXT, -- Противопоказания
    "Notes" TEXT, -- Дополнительные примечания
    "CreatedAt" TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "UpdatedAt" TIMESTAMP WITH TIME ZONE,
    "IsDeleted" BOOLEAN NOT NULL DEFAULT false,
    "DeletedAt" TIMESTAMP WITH TIME ZONE,
    CONSTRAINT "FK_RehabProgramServices_RehabPrograms_RehabProgramId" FOREIGN KEY ("RehabProgramId") REFERENCES "RehabPrograms" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_RehabProgramServices_Services_ServiceId" FOREIGN KEY ("ServiceId") REFERENCES "Services" ("Id") ON DELETE CASCADE,
    CONSTRAINT "UQ_RehabProgramServices_Program_Service" UNIQUE ("RehabProgramId", "ServiceId")
);

-- Индексы
CREATE INDEX IF NOT EXISTS "IX_RehabProgramServices_RehabProgramId" ON "RehabProgramServices" ("RehabProgramId");
CREATE INDEX IF NOT EXISTS "IX_RehabProgramServices_ServiceId" ON "RehabProgramServices" ("ServiceId");
CREATE INDEX IF NOT EXISTS "IX_RehabProgramServices_IsDeleted" ON "RehabProgramServices" ("IsDeleted");

-- Комментарии
COMMENT ON TABLE "RehabProgramServices" IS 'Связь между программами реабилитации и услугами. Хранит стандартные назначения для каждой программы согласно клиническим рекомендациям РФ';
COMMENT ON COLUMN "RehabProgramServices"."IsRequired" IS 'Обязательная ли услуга в программе';
COMMENT ON COLUMN "RehabProgramServices"."RecommendedCount" IS 'Рекомендуемое количество процедур';
COMMENT ON COLUMN "RehabProgramServices"."RecommendedFrequency" IS 'Рекомендуемая частота проведения';
COMMENT ON COLUMN "RehabProgramServices"."SequenceOrder" IS 'Порядок выполнения в программе';
COMMENT ON COLUMN "RehabProgramServices"."Phase" IS 'Фаза реабилитации: Начальная, Основная, Завершающая';

