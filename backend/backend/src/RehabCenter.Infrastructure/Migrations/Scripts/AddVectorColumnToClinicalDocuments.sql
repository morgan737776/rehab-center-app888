-- Миграция: Добавление векторной колонки для семантического поиска в ClinicalDocuments
-- Дата: 2025-01-23
--
-- Эта миграция добавляет векторную колонку Embedding в таблицу ClinicalDocuments
-- для семантического поиска с использованием pgvector
--
-- ВАЖНО: Требуется установленное расширение pgvector (см. InstallPgvectorExtension.sql)

-- Шаг 1: Проверяем, установлено ли расширение pgvector
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_extension WHERE extname = 'vector'
    ) THEN
        RAISE EXCEPTION 'Расширение pgvector не установлено. Установите его сначала (см. InstallPgvectorExtension.sql)';
    END IF;
END $$;

-- Шаг 2: Добавляем векторную колонку Embedding (размерность 1536 для OpenAI text-embedding-ada-002)
-- Примечание: Размерность можно изменить в зависимости от используемой модели embeddings
DO $$
BEGIN
    -- Проверяем, существует ли уже колонка
    IF NOT EXISTS (
        SELECT 1 FROM information_schema.columns
        WHERE table_schema = 'clinical'
            AND table_name = 'ClinicalDocuments'
            AND column_name = 'Embedding'
    ) THEN
        -- Добавляем колонку
        ALTER TABLE clinical."ClinicalDocuments"
        ADD COLUMN "Embedding" vector(1536) NULL;

        RAISE NOTICE 'Добавлена векторная колонка Embedding в таблицу ClinicalDocuments';
    ELSE
        RAISE NOTICE 'Векторная колонка Embedding уже существует в таблице ClinicalDocuments';
    END IF;
END $$;

-- Шаг 3: Создаем индекс для оптимизации семантического поиска
-- Используем HNSW индекс для быстрого приближенного поиска
-- HNSW (Hierarchical Navigable Small World) - один из самых быстрых индексов для векторного поиска
DO $$
BEGIN
    -- Проверяем, существует ли уже индекс
    IF NOT EXISTS (
        SELECT 1 FROM pg_indexes
        WHERE schemaname = 'clinical'
            AND tablename = 'ClinicalDocuments'
            AND indexname = 'IX_ClinicalDocuments_Embedding_HNSW'
    ) THEN
        -- Создаем HNSW индекс для cosine distance (<=>)
        -- Параметры: m=16 (количество связей), ef_construction=64 (точность построения)
        CREATE INDEX "IX_ClinicalDocuments_Embedding_HNSW"
        ON clinical."ClinicalDocuments"
        USING hnsw ("Embedding" vector_cosine_ops)
        WITH (m = 16, ef_construction = 64);

        RAISE NOTICE 'Создан HNSW индекс для векторов в таблице ClinicalDocuments';
    ELSE
        RAISE NOTICE 'HNSW индекс для векторов уже существует в таблице ClinicalDocuments';
    END IF;
END $$;

-- Шаг 4: Создаем индекс для L2 distance (<->) (опционально)
-- Этот индекс может быть полезен для других типов поиска
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_indexes
        WHERE schemaname = 'clinical'
            AND tablename = 'ClinicalDocuments'
            AND indexname = 'IX_ClinicalDocuments_Embedding_HNSW_L2'
    ) THEN
        CREATE INDEX "IX_ClinicalDocuments_Embedding_HNSW_L2"
        ON clinical."ClinicalDocuments"
        USING hnsw ("Embedding" vector_l2_ops)
        WITH (m = 16, ef_construction = 64)
        WHERE "Embedding" IS NOT NULL AND "IsDeleted" = false;

        RAISE NOTICE 'Создан HNSW индекс (L2) для векторов в таблице ClinicalDocuments';
    ELSE
        RAISE NOTICE 'HNSW индекс (L2) для векторов уже существует в таблице ClinicalDocuments';
    END IF;
END $$;

-- Шаг 5: Создаем функцию для обновления векторов при изменении документа
-- Эта функция может быть вызвана триггером или вручную
CREATE OR REPLACE FUNCTION clinical.update_document_embedding_trigger()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
BEGIN
    -- Триггер будет обновлять вектор, если изменились Title, TextContent или StructuredData
    -- В реальной реализации вектор должен генерироваться через SemanticSearchService
    -- Здесь мы просто устанавливаем NULL, чтобы SemanticSearchService мог обновить его
    
    IF OLD."Title" IS DISTINCT FROM NEW."Title" OR
       OLD."TextContent" IS DISTINCT FROM NEW."TextContent" OR
       OLD."StructuredData" IS DISTINCT FROM NEW."StructuredData" THEN
        -- Сбрасываем вектор, чтобы он был пересчитан
        NEW."Embedding" := NULL;
    END IF;

    RETURN NEW;
END;
$$;

COMMENT ON FUNCTION clinical.update_document_embedding_trigger() IS 
'Триггер для сброса вектора при изменении содержимого документа. Вектор должен быть пересчитан через SemanticSearchService.';

-- Шаг 6: Создаем триггер для автоматического обновления векторов
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_trigger
        WHERE tgname = 'trg_update_document_embedding'
        AND tgrelid = 'clinical."ClinicalDocuments"'::regclass
    ) THEN
        CREATE TRIGGER trg_update_document_embedding
        BEFORE UPDATE ON clinical."ClinicalDocuments"
        FOR EACH ROW
        WHEN (
            OLD."Title" IS DISTINCT FROM NEW."Title" OR
            OLD."TextContent" IS DISTINCT FROM NEW."TextContent" OR
            OLD."StructuredData" IS DISTINCT FROM NEW."StructuredData"
        )
        EXECUTE FUNCTION clinical.update_document_embedding_trigger();

        RAISE NOTICE 'Создан триггер для автоматического обновления векторов';
    ELSE
        RAISE NOTICE 'Триггер для автоматического обновления векторов уже существует';
    END IF;
END $$;

-- Шаг 7: Добавляем комментарии
COMMENT ON COLUMN clinical."ClinicalDocuments"."Embedding" IS 
'Вектор embeddings для семантического поиска. Генерируется из Title, TextContent и StructuredData с использованием SemanticSearchService.
Размерность: 1536 (для OpenAI text-embedding-ada-002). Используется для поиска похожих документов по содержимому.
Операторы: <=> (cosine distance), <-> (L2 distance), <#> (inner product)';

COMMENT ON INDEX "IX_ClinicalDocuments_Embedding_HNSW" IS 
'HNSW индекс для быстрого семантического поиска по векторам (cosine distance). Используется для поиска похожих документов.';

COMMENT ON INDEX "IX_ClinicalDocuments_Embedding_HNSW_L2" IS 
'HNSW индекс для быстрого семантического поиска по векторам (L2 distance). Альтернативный тип поиска.';

-- Шаг 8: Создаем функцию для получения статистики по векторам
CREATE OR REPLACE FUNCTION clinical.get_embedding_statistics()
RETURNS TABLE(
    total_documents bigint,
    documents_with_embedding bigint,
    documents_without_embedding bigint,
    embedding_coverage_percent numeric
)
LANGUAGE plpgsql
AS $$
BEGIN
    RETURN QUERY
    SELECT 
        COUNT(*)::bigint AS total_documents,
        COUNT(*) FILTER (WHERE "Embedding" IS NOT NULL)::bigint AS documents_with_embedding,
        COUNT(*) FILTER (WHERE "Embedding" IS NULL)::bigint AS documents_without_embedding,
        ROUND(
            (COUNT(*) FILTER (WHERE "Embedding" IS NOT NULL)::numeric / NULLIF(COUNT(*), 0)) * 100,
            2
        ) AS embedding_coverage_percent
    FROM clinical."ClinicalDocuments"
    WHERE "IsDeleted" = false;
END;
$$;

COMMENT ON FUNCTION clinical.get_embedding_statistics() IS 
'Возвращает статистику по векторам embeddings: общее количество документов, количество с векторами, покрытие.';

-- Шаг 9: Примеры использования семантического поиска
-- Пример 1: Поиск похожих документов по вектору
-- SELECT 
--     cd."Id",
--     cd."Title",
--     1 - (cd."Embedding" <=> query_vector::vector) as similarity
-- FROM clinical."ClinicalDocuments" cd
-- WHERE cd."IsDeleted" = false
--     AND cd."Embedding" IS NOT NULL
-- ORDER BY cd."Embedding" <=> query_vector::vector
-- LIMIT 10;

-- Пример 2: Поиск документов с порогом похожести
-- SELECT 
--     cd."Id",
--     cd."Title",
--     1 - (cd."Embedding" <=> query_vector::vector) as similarity
-- FROM clinical."ClinicalDocuments" cd
-- WHERE cd."IsDeleted" = false
--     AND cd."Embedding" IS NOT NULL
--     AND (1 - (cd."Embedding" <=> query_vector::vector)) >= 0.7
-- ORDER BY cd."Embedding" <=> query_vector::vector
-- LIMIT 10;

RAISE NOTICE 'Миграция добавления векторной колонки завершена успешно!';
RAISE NOTICE 'Следующие шаги:';
RAISE NOTICE '1. Проверьте статистику: SELECT * FROM clinical.get_embedding_statistics();';
RAISE NOTICE '2. Обновите векторы для существующих документов через SemanticSearchService.UpdateAllDocumentEmbeddingsAsync()';
RAISE NOTICE '3. Настройте провайдер embeddings в appsettings.json (AI:Provider: OpenAI или local)';


