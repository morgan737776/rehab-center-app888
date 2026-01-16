-- Миграция: Исправление типа поля Role в таблице ConversationParticipants
-- Поле Role должно быть integer (enum), а не text

-- Проверяем текущий тип колонки и применяем миграцию только если нужно
DO $$
BEGIN
    -- Если колонка уже integer, просто обновляем значения по умолчанию
    IF EXISTS (
        SELECT 1 FROM information_schema.columns 
        WHERE table_name = 'ConversationParticipants' 
        AND column_name = 'Role' 
        AND data_type = 'integer'
    ) THEN
        -- Колонка уже integer, просто устанавливаем значение по умолчанию если его нет
        ALTER TABLE "ConversationParticipants"
        ALTER COLUMN "Role" SET DEFAULT 1;
        
        -- Обновляем NULL значения
        UPDATE "ConversationParticipants"
        SET "Role" = 1
        WHERE "Role" IS NULL;
    ELSE
        -- Колонка еще text, выполняем полную миграцию
        ALTER TABLE "ConversationParticipants"
        ALTER COLUMN "Role" DROP DEFAULT;

        -- Обновляем существующие данные: конвертируем текстовые значения в числовые
        UPDATE "ConversationParticipants"
        SET "Role" = CASE
            WHEN "Role"::text = 'Member' OR "Role"::text = '1' THEN 1
            WHEN "Role"::text = 'Admin' OR "Role"::text = '2' THEN 2
            ELSE 1  -- По умолчанию Member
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
    END IF;
END $$;

