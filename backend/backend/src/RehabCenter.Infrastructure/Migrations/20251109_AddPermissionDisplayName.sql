-- Добавление колонки DisplayName в таблицу Permissions
ALTER TABLE "Permissions" ADD COLUMN IF NOT EXISTS "DisplayName" text NULL;

-- Обновление существующих записей: копируем Name в DisplayName если DisplayName пустой
UPDATE "Permissions" SET "DisplayName" = "Name" WHERE "DisplayName" IS NULL;

