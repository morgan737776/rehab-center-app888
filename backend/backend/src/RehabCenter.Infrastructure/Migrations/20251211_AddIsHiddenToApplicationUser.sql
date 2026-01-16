-- Миграция: Добавление поля IsHidden в таблицу AspNetUsers
-- Дата: 2025-12-11
-- Описание: Добавляет поле IsHidden для скрытия пользователей из списка в администрировании

-- Добавляем колонку IsHidden, если её еще нет
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 
        FROM information_schema.columns 
        WHERE table_name = 'AspNetUsers' 
        AND column_name = 'IsHidden'
    ) THEN
        ALTER TABLE "AspNetUsers" 
        ADD COLUMN "IsHidden" boolean NOT NULL DEFAULT false;
        
        -- Добавляем комментарий к колонке
        COMMENT ON COLUMN "AspNetUsers"."IsHidden" IS 'Флаг скрытия пользователя из списка в администрировании';
        
        -- Создаем индекс для быстрого поиска скрытых/нескрытых пользователей
        CREATE INDEX IF NOT EXISTS "IX_AspNetUsers_IsHidden" ON "AspNetUsers" ("IsHidden");
        
        RAISE NOTICE 'Колонка IsHidden успешно добавлена в таблицу AspNetUsers';
    ELSE
        RAISE NOTICE 'Колонка IsHidden уже существует в таблице AspNetUsers';
    END IF;
END $$;

-- Вставляем запись о миграции
INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20251211_AddIsHiddenToApplicationUser', '8.0.0')
ON CONFLICT ("MigrationId") DO NOTHING;

