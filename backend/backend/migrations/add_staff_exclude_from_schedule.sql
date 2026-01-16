-- Добавление поля ExcludeFromSchedule в таблицу Staff
-- Позволяет исключить сотрудника из расписания

ALTER TABLE IF EXISTS "Staff"
    ADD COLUMN IF NOT EXISTS "ExcludeFromSchedule" boolean NOT NULL DEFAULT false;

COMMENT ON COLUMN "Staff"."ExcludeFromSchedule" IS 'Исключить сотрудника из расписания (не отображать при создании назначений)';

