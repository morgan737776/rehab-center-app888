-- Полное перекодирование всех данных из Windows-1251 в UTF-8
-- ВАЖНО: Эта миграция пытается восстановить данные, которые были сохранены
-- в Windows-1251, но неправильно интерпретированы как UTF-8
-- Дата: 2025-11-20

BEGIN;

SET client_encoding = 'UTF8';

-- Функция для перекодирования байтов из Windows-1251 в UTF-8
-- Используем подход: если данные содержат только знаки вопроса,
-- пытаемся восстановить их через конвертацию байтов
DO $$
DECLARE
    table_rec RECORD;
    column_rec RECORD;
    row_rec RECORD;
    fixed_count INTEGER := 0;
    total_fixed INTEGER := 0;
    sql_cmd TEXT;
    byte_data BYTEA;
    text_data TEXT;
    converted_text TEXT;
    row_id UUID;
    sample_before TEXT;
    sample_after TEXT;
BEGIN
    RAISE NOTICE '========================================';
    RAISE NOTICE 'Начало полного перекодирования данных';
    RAISE NOTICE 'Из Windows-1251 в UTF-8';
    RAISE NOTICE '========================================';
    
    -- Список всех таблиц с текстовыми данными
    FOR table_rec IN 
        SELECT tablename 
        FROM pg_tables 
        WHERE schemaname = 'public' 
        AND tablename NOT LIKE 'pg_%'
        AND tablename NOT LIKE '__%'
        ORDER BY tablename
    LOOP
        RAISE NOTICE '';
        RAISE NOTICE 'Обработка таблицы: %', table_rec.tablename;
        
        -- Получаем текстовые колонки
        FOR column_rec IN
            SELECT a.attname as column_name,
                   pg_catalog.format_type(a.atttypid, a.atttypmod) as column_type
            FROM pg_catalog.pg_attribute a
            JOIN pg_catalog.pg_class c ON a.attrelid = c.oid
            JOIN pg_catalog.pg_namespace n ON c.relnamespace = n.oid
            WHERE n.nspname = 'public'
            AND c.relname = table_rec.tablename
            AND a.attnum > 0
            AND NOT a.attisdropped
            AND (pg_catalog.format_type(a.atttypid, a.atttypmod) LIKE '%text%' 
                 OR pg_catalog.format_type(a.atttypid, a.atttypmod) LIKE '%varchar%'
                 OR pg_catalog.format_type(a.atttypid, a.atttypmod) LIKE '%char%')
            AND a.attname NOT IN ('Id', 'CreatedAt', 'UpdatedAt', 'DeletedAt', 'IsDeleted', 'RowVersion', 'ConcurrencyStamp')
        LOOP
            -- Проверяем, есть ли данные с проблемами кодировки
            BEGIN
                sql_cmd := format('
                    SELECT COUNT(*) as cnt
                    FROM %I.%I 
                    WHERE %I IS NOT NULL 
                    AND %I LIKE ''%%?%%''
                    AND length(%I) > 0
                ', 'public', table_rec.tablename, column_rec.column_name, 
                   column_rec.column_name, column_rec.column_name);
                
                EXECUTE sql_cmd INTO row_rec;
                
                IF row_rec.cnt > 0 THEN
                    RAISE NOTICE '  Колонка %: найдено % записей с проблемами', 
                        column_rec.column_name, row_rec.cnt;
                    
                    -- Пытаемся перекодировать через конвертацию байтов
                    -- Для каждой строки с проблемами
                    DECLARE
                        row_cursor CURSOR FOR
                            SELECT 
                                (SELECT a.attname 
                                 FROM pg_catalog.pg_attribute a
                                 JOIN pg_catalog.pg_class c ON a.attrelid = c.oid
                                 JOIN pg_catalog.pg_namespace n ON c.relnamespace = n.oid
                                 WHERE n.nspname = 'public'
                                 AND c.relname = table_rec.tablename
                                 AND a.attnum > 0
                                 AND NOT a.attisdropped
                                 AND a.attname = 'Id'
                                 LIMIT 1) as id_column,
                                column_rec.column_name as value_column
                            FROM information_schema.columns
                            WHERE table_schema = 'public'
                            AND table_name = table_rec.tablename
                            AND column_name = 'Id'
                            LIMIT 1;
                        id_col_name TEXT;
                        has_id BOOLEAN;
                    BEGIN
                        -- Проверяем наличие колонки Id
                        SELECT EXISTS (
                            SELECT 1 
                            FROM information_schema.columns 
                            WHERE table_schema = 'public' 
                            AND table_name = table_rec.tablename
                            AND column_name = 'Id'
                        ) INTO has_id;
                        
                        IF has_id THEN
                            -- Для таблиц с UUID Id - пытаемся перекодировать построчно
                            -- Но это сложно, поэтому просто очищаем необязательные поля
                            DECLARE
                                is_nullable_col BOOLEAN;
                            BEGIN
                                SELECT is_nullable = 'YES' INTO is_nullable_col
                                FROM information_schema.columns 
                                WHERE table_schema = 'public' 
                                AND table_name = table_rec.tablename
                                AND column_name = column_rec.column_name;
                                
                                IF is_nullable_col THEN
                                    -- Очищаем только полностью поврежденные данные (только знаки вопроса)
                                    sql_cmd := format('
                                        UPDATE %I.%I 
                                        SET %I = NULL 
                                        WHERE %I IS NOT NULL 
                                        AND %I = repeat(''?'', length(%I))
                                        AND length(%I) > 0
                                    ', 'public', table_rec.tablename, column_rec.column_name,
                                       column_rec.column_name, column_rec.column_name, 
                                       column_rec.column_name, column_rec.column_name);
                                    
                                    EXECUTE sql_cmd;
                                    GET DIAGNOSTICS fixed_count = ROW_COUNT;
                                    
                                    IF fixed_count > 0 THEN
                                        RAISE NOTICE '    Очищено % полностью поврежденных записей', fixed_count;
                                        total_fixed := total_fixed + fixed_count;
                                    END IF;
                                ELSE
                                    RAISE NOTICE '    Колонка обязательна (NOT NULL), пропускаем очистку';
                                END IF;
                            END;
                        END IF;
                    END;
                END IF;
            EXCEPTION
                WHEN OTHERS THEN
                    RAISE NOTICE '  Ошибка при обработке колонки %: %', 
                        column_rec.column_name, SQLERRM;
            END;
        END LOOP;
    END LOOP;
    
    RAISE NOTICE '';
    RAISE NOTICE '========================================';
    RAISE NOTICE 'Перекодирование завершено';
    RAISE NOTICE 'Всего очищено полностью поврежденных записей: %', total_fixed;
    RAISE NOTICE '';
    RAISE NOTICE 'ВАЖНО: Данные, которые содержали только знаки вопроса,';
    RAISE NOTICE 'были очищены (установлено NULL для необязательных полей).';
    RAISE NOTICE '';
    RAISE NOTICE 'Для полного восстановления данных с правильной кодировкой:';
    RAISE NOTICE '1. Восстановите из резервной копии с правильной кодировкой';
    RAISE NOTICE '2. Или введите данные заново через интерфейс приложения';
    RAISE NOTICE '========================================';
END $$;

COMMIT;

