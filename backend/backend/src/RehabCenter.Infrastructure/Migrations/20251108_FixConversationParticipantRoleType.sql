-- Миграция: Исправление типа поля Role в таблице ConversationParticipants
-- Поле Role должно быть integer (enum), а не text

-- Сначала удаляем значение по умолчанию
ALTER TABLE "ConversationParticipants"
ALTER COLUMN "Role" DROP DEFAULT;

-- Обновляем существующие данные: конвертируем текстовые значения в числовые
UPDATE "ConversationParticipants"
SET "Role" = CASE
    WHEN "Role"::text = 'Member' OR "Role"::text = '1' THEN '1'
    WHEN "Role"::text = 'Admin' OR "Role"::text = '2' THEN '2'
    ELSE '1'  -- По умолчанию Member
END
WHERE "Role" IS NOT NULL;

-- Теперь изменяем тип столбца на integer
ALTER TABLE "ConversationParticipants"
ALTER COLUMN "Role" TYPE integer USING (
    CASE
        WHEN "Role"::text = 'Member' OR "Role"::text = '1' THEN 1
        WHEN "Role"::text = 'Admin' OR "Role"::text = '2' THEN 2
        ELSE 1
    END
);

-- Устанавливаем значение по умолчанию
ALTER TABLE "ConversationParticipants"
ALTER COLUMN "Role" SET DEFAULT 1;

-- Вставляем запись о миграции
INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20251108_FixConversationParticipantRoleType', '8.0.0')
ON CONFLICT ("MigrationId") DO NOTHING;

