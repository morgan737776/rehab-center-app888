-- Исправление дубликатов пользователей по email
-- Оставляем первую запись, удаляем остальные

BEGIN;

-- Найдем дубликаты
WITH duplicates AS (
    SELECT 
        id,
        email,
        normalized_email,
        ROW_NUMBER() OVER (PARTITION BY normalized_email ORDER BY created_at, id) as rn
    FROM identity.asp_net_users
    WHERE normalized_email IS NOT NULL
)
SELECT 
    'Найдено дубликатов для удаления: ' || COUNT(*)::text
FROM duplicates
WHERE rn > 1;

-- Удаляем дубликаты (оставляем первую запись по created_at)
WITH duplicates AS (
    SELECT 
        id,
        email,
        normalized_email,
        ROW_NUMBER() OVER (PARTITION BY normalized_email ORDER BY created_at, id) as rn
    FROM identity.asp_net_users
    WHERE normalized_email IS NOT NULL
),
ids_to_delete AS (
    SELECT id
    FROM duplicates
    WHERE rn > 1
)
DELETE FROM identity.asp_net_users
WHERE id IN (SELECT id FROM ids_to_delete);

-- Проверка результата
SELECT 'Осталось пользователей: ' || COUNT(*)::text FROM identity.asp_net_users;

-- Проверка дубликатов после очистки
SELECT 
    'Дубликатов после очистки: ' || COUNT(*)::text
FROM (
    SELECT normalized_email, COUNT(*) as cnt
    FROM identity.asp_net_users
    WHERE normalized_email IS NOT NULL
    GROUP BY normalized_email
    HAVING COUNT(*) > 1
) duplicates;

COMMIT;

-- Итоговая статистика
SELECT 'Всего пользователей: ' || COUNT(*)::text FROM identity.asp_net_users
UNION ALL
SELECT 'Уникальных email: ' || COUNT(DISTINCT normalized_email)::text 
FROM identity.asp_net_users 
WHERE normalized_email IS NOT NULL;

