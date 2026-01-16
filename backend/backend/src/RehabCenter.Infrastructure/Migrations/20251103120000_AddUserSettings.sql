-- Создание таблицы UserSettings
CREATE TABLE IF NOT EXISTS "UserSettings" (
    "Id" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "EmailNotifications" boolean NOT NULL DEFAULT true,
    "PushNotifications" boolean NOT NULL DEFAULT true,
    "SmsNotifications" boolean NOT NULL DEFAULT false,
    "NotificationSound" boolean NOT NULL DEFAULT true,
    "NotificationEmailDigest" boolean NOT NULL DEFAULT false,
    "NotificationEmailFrequency" text NOT NULL DEFAULT 'daily',
    "Language" text NOT NULL DEFAULT 'ru',
    "Theme" text NOT NULL DEFAULT 'light',
    "Timezone" text NOT NULL DEFAULT 'Europe/Moscow',
    "DateFormat" text NOT NULL DEFAULT 'dd.MM.yyyy',
    "TimeFormat" text NOT NULL DEFAULT '24',
    "CompactMode" boolean NOT NULL DEFAULT false,
    "Density" text NOT NULL DEFAULT 'comfortable',
    "FontSize" text NOT NULL DEFAULT 'medium',
    "TwoFactorAuth" boolean NOT NULL DEFAULT false,
    "SessionTimeout" integer NOT NULL DEFAULT 30,
    "LoginAlerts" boolean NOT NULL DEFAULT true,
    "PasswordExpiry" boolean NOT NULL DEFAULT false,
    "PasswordExpiryDays" integer NOT NULL DEFAULT 90,
    "CreatedAt" timestamp with time zone NOT NULL,
    "UpdatedAt" timestamp with time zone NULL,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp with time zone NULL,
    CONSTRAINT "PK_UserSettings" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_UserSettings_AspNetUsers_UserId" FOREIGN KEY ("UserId") REFERENCES "AspNetUsers" ("Id") ON DELETE CASCADE
);

-- Создание уникального индекса
CREATE UNIQUE INDEX IF NOT EXISTS "IX_UserSettings_UserId" ON "UserSettings" ("UserId");

-- Добавляем запись в историю миграций
INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20251103120000_AddUserSettings', '8.0.0')
ON CONFLICT ("MigrationId") DO NOTHING;