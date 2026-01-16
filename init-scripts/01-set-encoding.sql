-- Инициализационный скрипт PostgreSQL
-- Устанавливает правильную кодировку UTF-8 для всех баз данных

-- Проверка и установка кодировки для базы данных rehabcenter
DO $$
BEGIN
    -- Проверяем кодировку текущей БД
    IF (SELECT pg_encoding_to_char(encoding) FROM pg_database WHERE datname = current_database()) != 'UTF8' THEN
        RAISE NOTICE 'ВНИМАНИЕ: Кодировка БД не UTF8!';
        RAISE NOTICE 'Рекомендуется пересоздать БД с кодировкой UTF8:';
        RAISE NOTICE 'CREATE DATABASE rehabcenter WITH ENCODING ''UTF8'' TEMPLATE template0;';
    ELSE
        RAISE NOTICE 'Кодировка БД: UTF8 ✓';
    END IF;
END $$;

-- Устанавливаем кодировку клиента по умолчанию
SET client_encoding = 'UTF8';

-- Комментарий для документации
-- Используем имя базы данных напрямую (rehabcenter создается по умолчанию)
DO $$
BEGIN
    EXECUTE format('COMMENT ON DATABASE %I IS %L', current_database(), 'RehabCenter Database - UTF-8 encoding required for Russian text support');
EXCEPTION
    WHEN OTHERS THEN
        -- Игнорируем ошибки при создании комментария
        NULL;
END $$;

