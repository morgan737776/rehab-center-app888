-- Миграция: Добавление таблицы для экстренного доступа (Break-glass Access)
-- Дата: 2025-01-22

-- Создание таблицы BreakGlassAccesses
CREATE TABLE IF NOT EXISTS "BreakGlassAccesses" (
    "Id" UUID NOT NULL PRIMARY KEY,
    "UserId" UUID NOT NULL,
    "ResourceId" UUID NOT NULL,
    "ResourceType" VARCHAR(50) NOT NULL,
    "Reason" VARCHAR(1000) NOT NULL,
    "AccessToken" VARCHAR(512) NOT NULL,
    "StartTime" TIMESTAMP WITH TIME ZONE NOT NULL,
    "ExpiresAt" TIMESTAMP WITH TIME ZONE NOT NULL,
    "IsActive" BOOLEAN NOT NULL DEFAULT true,
    "RevokedAt" TIMESTAMP WITH TIME ZONE,
    "RevokedByUserId" UUID,
    "RevocationReason" VARCHAR(500),
    "IpAddress" VARCHAR(50),
    "UserAgent" VARCHAR(500),
    "MetadataJson" JSONB,
    "CreatedAt" TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "UpdatedAt" TIMESTAMP WITH TIME ZONE,
    "IsDeleted" BOOLEAN NOT NULL DEFAULT false,
    "DeletedAt" TIMESTAMP WITH TIME ZONE
);

-- Индексы для таблицы BreakGlassAccesses
CREATE INDEX IF NOT EXISTS "IX_BreakGlassAccesses_UserId_ResourceId_ResourceType_IsActive" 
    ON "BreakGlassAccesses" ("UserId", "ResourceId", "ResourceType", "IsActive");

CREATE INDEX IF NOT EXISTS "IX_BreakGlassAccesses_ResourceId_ResourceType_IsActive" 
    ON "BreakGlassAccesses" ("ResourceId", "ResourceType", "IsActive");

CREATE UNIQUE INDEX IF NOT EXISTS "IX_BreakGlassAccesses_AccessToken" 
    ON "BreakGlassAccesses" ("AccessToken")
    WHERE "IsDeleted" = false;

CREATE INDEX IF NOT EXISTS "IX_BreakGlassAccesses_ExpiresAt" 
    ON "BreakGlassAccesses" ("ExpiresAt");

CREATE INDEX IF NOT EXISTS "IX_BreakGlassAccesses_StartTime" 
    ON "BreakGlassAccesses" ("StartTime");

-- Внешние ключи
ALTER TABLE "BreakGlassAccesses"
    ADD CONSTRAINT "FK_BreakGlassAccesses_User_UserId"
    FOREIGN KEY ("UserId")
    REFERENCES "AspNetUsers" ("Id")
    ON DELETE RESTRICT;

ALTER TABLE "BreakGlassAccesses"
    ADD CONSTRAINT "FK_BreakGlassAccesses_RevokedByUser_RevokedByUserId"
    FOREIGN KEY ("RevokedByUserId")
    REFERENCES "AspNetUsers" ("Id")
    ON DELETE SET NULL;

-- Комментарии к таблице и колонкам
COMMENT ON TABLE "BreakGlassAccesses" IS 'Записи об экстренном доступе (Break-glass Access). Используется для отслеживания случаев, когда пользователь получил доступ к ресурсу, к которому у него нет обычных прав доступа.';
COMMENT ON COLUMN "BreakGlassAccesses"."UserId" IS 'Пользователь, запросивший доступ';
COMMENT ON COLUMN "BreakGlassAccesses"."ResourceId" IS 'ID ресурса, к которому предоставлен доступ (например, PatientId, DocumentId, EncounterId)';
COMMENT ON COLUMN "BreakGlassAccesses"."ResourceType" IS 'Тип ресурса (Patient, Document, Encounter и т.д.)';
COMMENT ON COLUMN "BreakGlassAccesses"."Reason" IS 'Причина доступа (обязательное поле)';
COMMENT ON COLUMN "BreakGlassAccesses"."AccessToken" IS 'Токен доступа (для временного доступа)';
COMMENT ON COLUMN "BreakGlassAccesses"."ExpiresAt" IS 'Время окончания доступа (по умолчанию 30 минут после StartTime)';
COMMENT ON COLUMN "BreakGlassAccesses"."IsActive" IS 'Активен ли доступ (автоматически становится false после ExpiresAt или при отзыве)';
COMMENT ON COLUMN "BreakGlassAccesses"."RevokedAt" IS 'Время отзыва доступа (если был отозван досрочно)';
COMMENT ON COLUMN "BreakGlassAccesses"."RevokedByUserId" IS 'Пользователь, отозвавший доступ';
COMMENT ON COLUMN "BreakGlassAccesses"."IpAddress" IS 'IP адрес, с которого был запрошен доступ (для аудита)';
COMMENT ON COLUMN "BreakGlassAccesses"."UserAgent" IS 'User Agent браузера (для аудита)';

-- Функция для автоматического отключения истекших доступов (опционально, для cron job)
CREATE OR REPLACE FUNCTION deactivate_expired_break_glass_accesses()
RETURNS void AS $$
BEGIN
    UPDATE "BreakGlassAccesses"
    SET "IsActive" = false,
        "UpdatedAt" = CURRENT_TIMESTAMP
    WHERE "IsActive" = true
      AND "ExpiresAt" < CURRENT_TIMESTAMP
      AND "IsDeleted" = false
      AND "RevokedAt" IS NULL;
END;
$$ LANGUAGE plpgsql;

-- Комментарий к функции
COMMENT ON FUNCTION deactivate_expired_break_glass_accesses() IS 'Автоматически деактивирует истекшие записи экстренного доступа';

