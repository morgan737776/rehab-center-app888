-- Добавляем поле IsActive в таблицу ConversationParticipants
ALTER TABLE "ConversationParticipants" 
ADD COLUMN IF NOT EXISTS "IsActive" boolean NOT NULL DEFAULT true;

-- Добавляем поле NotificationsEnabled (если отсутствует)
ALTER TABLE "ConversationParticipants" 
ADD COLUMN IF NOT EXISTS "NotificationsEnabled" boolean NOT NULL DEFAULT true;

-- Добавляем поле LastReadAt (если отсутствует)
ALTER TABLE "ConversationParticipants" 
ADD COLUMN IF NOT EXISTS "LastReadAt" timestamp with time zone NULL;

-- Добавляем поле UnreadCount (если отсутствует)
ALTER TABLE "ConversationParticipants" 
ADD COLUMN IF NOT EXISTS "UnreadCount" integer NOT NULL DEFAULT 0;

-- Добавляем запись в историю миграций
INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20250103_AddIsActiveToConversationParticipants', '8.0.0')
ON CONFLICT ("MigrationId") DO NOTHING;




