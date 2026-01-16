-- Миграция: Добавление таблицы для хранения токенов устройств (push уведомления)
-- Дата: 2025-01-03

-- Создание таблицы DeviceTokens
CREATE TABLE IF NOT EXISTS "DeviceTokens" (
    "Id" UUID NOT NULL PRIMARY KEY,
    "UserId" UUID NOT NULL,
    "DeviceToken" TEXT NOT NULL,
    "Platform" TEXT NOT NULL, -- "android", "ios", "web"
    "DeviceName" TEXT,
    "DeviceModel" TEXT,
    "AppVersion" TEXT,
    "IsActive" BOOLEAN NOT NULL DEFAULT TRUE,
    "LastUsedAt" TIMESTAMP WITH TIME ZONE,
    "CreatedAt" TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "UpdatedAt" TIMESTAMP WITH TIME ZONE,
    CONSTRAINT "FK_DeviceTokens_AspNetUsers_UserId" FOREIGN KEY ("UserId") REFERENCES "AspNetUsers" ("Id") ON DELETE CASCADE
);

-- Индексы для DeviceTokens
CREATE INDEX IF NOT EXISTS "IX_DeviceTokens_UserId" ON "DeviceTokens" ("UserId");
CREATE INDEX IF NOT EXISTS "IX_DeviceTokens_DeviceToken" ON "DeviceTokens" ("DeviceToken");
CREATE INDEX IF NOT EXISTS "IX_DeviceTokens_Platform" ON "DeviceTokens" ("Platform");
CREATE INDEX IF NOT EXISTS "IX_DeviceTokens_IsActive" ON "DeviceTokens" ("IsActive");

-- Комментарии
COMMENT ON TABLE "DeviceTokens" IS 'Токены устройств для push уведомлений';
COMMENT ON COLUMN "DeviceTokens"."Platform" IS 'Платформа устройства: android, ios, web';





