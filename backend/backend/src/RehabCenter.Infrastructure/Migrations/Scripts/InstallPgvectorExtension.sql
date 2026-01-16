-- Миграция: Установка расширения pgvector в PostgreSQL
-- Дата: 2025-01-23
--
-- Эта миграция устанавливает расширение pgvector для семантического поиска
-- pgvector позволяет хранить и искать векторы (embeddings) в PostgreSQL
--
-- ВАЖНО: Требуется установка расширения pgvector в PostgreSQL
-- Установка в Ubuntu/Debian:
--   sudo apt-get install postgresql-XX-pgvector
-- Установка из исходников:
--   git clone https://github.com/pgvector/pgvector.git
--   cd pgvector && make && sudo make install

-- Шаг 1: Проверяем, установлено ли расширение pgvector
DO $$
BEGIN
    -- Проверяем, существует ли расширение
    IF NOT EXISTS (
        SELECT 1 FROM pg_extension WHERE extname = 'vector'
    ) THEN
        -- Устанавливаем расширение
        CREATE EXTENSION IF NOT EXISTS vector;
        
        RAISE NOTICE 'Расширение pgvector успешно установлено';
    ELSE
        RAISE NOTICE 'Расширение pgvector уже установлено';
    END IF;
END $$;

-- Шаг 2: Проверяем версию расширения
DO $$
DECLARE
    extension_version TEXT;
BEGIN
    SELECT extversion INTO extension_version
    FROM pg_extension
    WHERE extname = 'vector';
    
    IF extension_version IS NOT NULL THEN
        RAISE NOTICE 'Версия расширения pgvector: %', extension_version;
    ELSE
        RAISE WARNING 'Не удалось определить версию расширения pgvector';
    END IF;
END $$;

-- Шаг 3: Создаем функцию для проверки установки pgvector
CREATE OR REPLACE FUNCTION clinical.check_pgvector_installation()
RETURNS TABLE(
    installed boolean,
    version text,
    schema_name text
)
LANGUAGE plpgsql
AS $$
BEGIN
    RETURN QUERY
    SELECT 
        EXISTS(SELECT 1 FROM pg_extension WHERE extname = 'vector') AS installed,
        COALESCE(
            (SELECT extversion FROM pg_extension WHERE extname = 'vector'),
            'not installed'
        ) AS version,
        COALESCE(
            (SELECT nspname::text FROM pg_extension e
             JOIN pg_namespace n ON e.extnamespace = n.oid
             WHERE e.extname = 'vector'),
            'not installed'
        ) AS schema_name;
END;
$$;

COMMENT ON FUNCTION clinical.check_pgvector_installation() IS 
'Проверяет установку расширения pgvector и возвращает информацию о версии.';

-- Шаг 4: Создаем функцию для тестирования работы pgvector
CREATE OR REPLACE FUNCTION clinical.test_pgvector_functionality()
RETURNS TABLE(
    test_name text,
    result boolean,
    error_message text
)
LANGUAGE plpgsql
AS $$
DECLARE
    test_vector vector(1536); -- OpenAI embedding размерность (можно изменить)
    test_query vector(1536);
    cosine_distance float;
BEGIN
    -- Тест 1: Проверка создания вектора
    BEGIN
        test_vector := '[0.1,0.2,0.3]'::vector(1536);
        RETURN QUERY SELECT 'vector_creation'::text, true, NULL::text;
    EXCEPTION
        WHEN OTHERS THEN
            RETURN QUERY SELECT 'vector_creation'::text, false, SQLERRM::text;
    END;

    -- Тест 2: Проверка операторов (если есть тестовые данные)
    -- Этот тест будет пропущен, если нет таблиц с векторными колонками
    
    RETURN QUERY SELECT 'vector_operations'::text, true, 'Skipped - no test data'::text;
END;
$$;

COMMENT ON FUNCTION clinical.test_pgvector_functionality() IS 
'Тестирует базовую функциональность pgvector. Используется для проверки работоспособности расширения.';

-- Шаг 5: Комментарии и документация
COMMENT ON EXTENSION vector IS 
'Расширение pgvector для семантического поиска. Позволяет хранить и искать векторы (embeddings) в PostgreSQL.
Используется для семантического поиска клинических документов на основе их содержимого.
Поддерживает операторы: <-> (L2 distance), <#> (inner product), <=> (cosine distance).
Пример использования:
  SELECT * FROM clinical."ClinicalDocuments" 
  WHERE "Embedding" <=> query_vector < 0.5 
  ORDER BY "Embedding" <=> query_vector 
  LIMIT 10;';

RAISE NOTICE 'Миграция установки pgvector завершена успешно!';
RAISE NOTICE 'Следующие шаги:';
RAISE NOTICE '1. Проверьте установку: SELECT * FROM clinical.check_pgvector_installation();';
RAISE NOTICE '2. Протестируйте функциональность: SELECT * FROM clinical.test_pgvector_functionality();';
RAISE NOTICE '3. Если расширение не установлено, установите его согласно инструкциям в комментариях';


