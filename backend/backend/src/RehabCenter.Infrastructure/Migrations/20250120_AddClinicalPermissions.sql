-- Миграция: Добавление разрешений для клинической системы (ЕМИАС)
-- Дата: 2025-01-20
-- Описание: Добавляет разрешения для работы с клиническими документами, случаями обслуживания и назначениями

-- Вставляем разрешения для клинической системы
INSERT INTO "Permissions" ("Id", "Name", "DisplayName", "Description", "Category", "CreatedAt")
VALUES
    -- Клинические документы
    (gen_random_uuid(), 'clinical.view', 'Просмотр клинических документов', 'Просмотр клинических документов и заключений', 'clinical', CURRENT_TIMESTAMP),
    (gen_random_uuid(), 'clinical.create', 'Создание клинических документов', 'Создание новых клинических документов и заключений', 'clinical', CURRENT_TIMESTAMP),
    (gen_random_uuid(), 'clinical.edit', 'Редактирование клинических документов', 'Редактирование черновиков клинических документов', 'clinical', CURRENT_TIMESTAMP),
    (gen_random_uuid(), 'clinical.delete', 'Удаление клинических документов', 'Удаление клинических документов', 'clinical', CURRENT_TIMESTAMP),
    (gen_random_uuid(), 'clinical.sign', 'Подписание клинических документов', 'Подписание клинических документов электронной подписью', 'clinical', CURRENT_TIMESTAMP),
    
    -- Случаи обслуживания (Encounters)
    (gen_random_uuid(), 'clinical.encounters', 'Управление случаями обслуживания', 'Создание и управление случаями обслуживания пациентов', 'clinical', CURRENT_TIMESTAMP),
    
    -- Клинические назначения
    (gen_random_uuid(), 'clinical.orders', 'Управление клиническими назначениями', 'Создание и управление клиническими назначениями', 'clinical', CURRENT_TIMESTAMP),
    
    -- Диагнозы в ЕМИАС
    (gen_random_uuid(), 'clinical.diagnoses', 'Управление диагнозами в ЕМИАС', 'Добавление и редактирование диагнозов в клинических документах', 'clinical', CURRENT_TIMESTAMP),
    
    -- Экспорт документов
    (gen_random_uuid(), 'clinical.export', 'Экспорт клинических документов', 'Экспорт клинических документов в PDF, DOCX и другие форматы', 'clinical', CURRENT_TIMESTAMP)
ON CONFLICT ("Name") DO NOTHING;

-- Назначение всех клинических разрешений роли Admin
DO $$
DECLARE
    admin_role_id UUID;
    perm_record RECORD;
BEGIN
    -- Получаем ID роли Admin
    SELECT "Id" INTO admin_role_id FROM "AspNetRoles" WHERE "NormalizedName" = 'ADMIN' LIMIT 1;
    
    IF admin_role_id IS NOT NULL THEN
        -- Назначаем все клинические разрешения роли Admin
        FOR perm_record IN SELECT "Id" FROM "Permissions" WHERE "Category" = 'clinical'
        LOOP
            INSERT INTO "RolePermissions" ("RoleId", "PermissionId", "GrantedAt")
            VALUES (admin_role_id, perm_record."Id", CURRENT_TIMESTAMP)
            ON CONFLICT ("RoleId", "PermissionId") DO NOTHING;
        END LOOP;
    END IF;
END $$;

-- Комментарии для документации
COMMENT ON TABLE "Permissions" IS 'Таблица разрешений системы, включая разрешения для клинической системы (ЕМИАС)';

